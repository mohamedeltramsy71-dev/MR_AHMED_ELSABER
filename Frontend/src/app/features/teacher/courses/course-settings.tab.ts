import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Dialog } from 'primeng/dialog';
import { finalize } from 'rxjs';
import { AccessCodeDto, CourseDetailsDto, CourseSettingsRequest } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { formatCode } from '../../../core/utils/course-code';
import { cairoDate, timeAgo } from '../../../core/utils/date.utils';
import { toApiError } from '../../../core/utils/error-mapper';

type SettingKey = 'certificateEnabled' | 'reviewRequiredForCertificate';

const norm = (s: string) => s.replace(/\s+/g, ' ').trim();

@Component({
    selector: 'app-course-settings-tab',
    imports: [RouterLink, Dialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './course-settings.tab.html',
    styleUrl: './course-settings.tab.scss',
})
export class CourseSettingsTab {
    private readonly http = inject(HttpClient);
    private readonly router = inject(Router);
    private readonly toast = inject(ToastService);

    readonly course = input.required<CourseDetailsDto>();
    readonly studentsCount = input<number | null>(null);
    readonly lessons = input(0);
    readonly publishBusy = input(false);

    /** تحديث جزئي لبيانات الكورس في الصفحة الأم */
    readonly patch = output<Partial<CourseDetailsDto>>();
    readonly publishClick = output<void>();
    readonly unpublishClick = output<void>();

    // ===== كود الدخول =====
    protected readonly code = computed(() => formatCode(this.course().accessCode));
    protected readonly updated = computed(() => {
        const iso = this.course().accessCodeUpdatedAt;
        return iso ? `${timeAgo(iso)} (${cairoDate(iso)})` : '';
    });
    protected readonly copied = signal(false);
    protected readonly regenOpen = signal(false);
    protected readonly regenBusy = signal(false);

    // ===== المفاتيح =====
    protected readonly busyKey = signal<SettingKey | null>(null);

    // ===== الحذف =====
    protected readonly delOpen = signal(false);
    protected readonly delText = signal('');
    protected readonly delBusy = signal(false);
    protected readonly delMatches = computed(() => {
        const title = norm(this.course().title ?? '');
        return !!title && norm(this.delText()) === title;
    });

    protected async copy(): Promise<void> {
        const v = this.code();
        if (!v) return;
        try {
            await navigator.clipboard.writeText(v);
            this.copied.set(true);
            setTimeout(() => this.copied.set(false), 1800);
        } catch {
            this.toast.error('تعذّر النسخ، انسخ الكود يدويًا');
        }
    }

    protected confirmRegenerate(): void {
        if (this.regenBusy()) return;
        this.regenBusy.set(true);
        this.http
            .post<AccessCodeDto>(`/api/courses/${this.course().id}/access-code/regenerate`, null)
            .pipe(finalize(() => this.regenBusy.set(false)))
            .subscribe({
                next: (res) => {
                    this.patch.emit({ accessCode: res.accessCode, accessCodeUpdatedAt: res.accessCodeUpdatedAt });
                    this.regenOpen.set(false);
                    this.toast.success('تم تجديد كود الدخول');
                },
                error: (err) => {
                    this.regenOpen.set(false);
                    this.toast.error(toApiError(err).message);
                },
            });
    }

    protected toggle(key: SettingKey, event: Event): void {
        const input = event.target as HTMLInputElement;
        const next = input.checked;
        const c = this.course();
        const body: CourseSettingsRequest = {
            certificateEnabled: key === 'certificateEnabled' ? next : !!c.certificateEnabled,
            reviewRequiredForCertificate:
                key === 'reviewRequiredForCertificate' ? next : !!c.reviewRequiredForCertificate,
        };
        const patch: Partial<CourseDetailsDto> =
            key === 'certificateEnabled' ? { certificateEnabled: next } : { reviewRequiredForCertificate: next };

        this.busyKey.set(key);
        this.http
            .patch<void>(`/api/courses/${c.id}/settings`, body)
            .pipe(finalize(() => this.busyKey.set(null)))
            .subscribe({
                next: () => {
                    this.patch.emit(patch);
                    this.toast.success('تم حفظ الإعداد');
                },
                error: (err) => {
                    input.checked = !next; // نرجّع المفتاح لحالته
                    this.toast.error(toApiError(err).message);
                },
            });
    }

    protected openDelete(): void {
        this.delText.set('');
        this.delOpen.set(true);
    }

    protected confirmDelete(): void {
        if (!this.delMatches() || this.delBusy()) return;
        this.delBusy.set(true);
        this.http
            .delete<void>(`/api/courses/${this.course().id}`)
            .pipe(finalize(() => this.delBusy.set(false)))
            .subscribe({
                next: () => {
                    this.delOpen.set(false);
                    this.toast.success('تم حذف الكورس');
                    void this.router.navigateByUrl('/teacher/courses');
                },
                error: (err) => {
                    this.delOpen.set(false);
                    this.toast.error(toApiError(err).message);
                },
            });
    }
}