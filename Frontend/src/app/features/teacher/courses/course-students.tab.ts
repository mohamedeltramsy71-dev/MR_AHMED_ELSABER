import { DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CourseDetailsDto, CourseStudentDto } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { formatCode } from '../../../core/utils/course-code';
import { cairoDate } from '../../../core/utils/date.utils';
import { PagerComponent } from '../../../shared/ui/pager.component';

type StatusFilter = 'all' | 'learning' | 'done';
type CertFilter = 'all' | 'available' | 'claimed' | 'none';
type SortKey = 'newest' | 'progress' | 'name';
type State = 'done' | 'waiting' | 'learning';

@Component({
    selector: 'app-course-students-tab',
    imports: [RouterLink, DecimalPipe, PagerComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './course-students.tab.html',
    styleUrl: './course-students.tab.scss',
})
export class CourseStudentsTab implements OnInit {
    private readonly http = inject(HttpClient);
    private readonly toast = inject(ToastService);

    readonly course = input.required<CourseDetailsDto>();

    protected readonly data = signal<CourseStudentDto[] | null>(null);
    protected readonly failed = signal(false);
    protected readonly skeletons = [1, 2, 3, 4, 5];

    // ===== الفلاتر والترقيم (كلها في الواجهة) =====
    protected readonly search = signal('');
    protected readonly status = signal<StatusFilter>('all');
    protected readonly cert = signal<CertFilter>('all');
    protected readonly sort = signal<SortKey>('newest');
    protected readonly page = signal(1);
    protected readonly pageSize = signal(20);
    protected readonly filtersOpen = signal(false);
    protected readonly copied = signal(false);

    protected readonly code = computed(() => formatCode(this.course().accessCode));

    // ===== ملخص =====
    protected readonly summary = computed(() => {
        const list = this.data() ?? [];
        const done = list.filter((s) => s.completedAt).length;
        const avg = list.length
            ? Math.round(list.reduce((sum, s) => sum + (s.progressPercent ?? 0), 0) / list.length)
            : 0;
        return {
            total: list.length,
            done,
            learning: list.length - done,
            avg,
            claimed: list.filter((s) => s.certificateStatus === 'Claimed').length,
            available: list.filter((s) => s.certificateStatus === 'Available').length,
        };
    });

    // ===== القائمة المعروضة =====
    protected readonly filtered = computed(() => {
        const q = this.search().trim().toLowerCase();
        const status = this.status();
        const cert = this.cert();

        let list = (this.data() ?? []).filter((s) => {
            if (q && !`${s.fullName ?? ''} ${s.userName ?? ''}`.toLowerCase().includes(q)) return false;
            if (status === 'done' && !s.completedAt) return false;
            if (status === 'learning' && s.completedAt) return false;
            if (cert === 'available' && s.certificateStatus !== 'Available') return false;
            if (cert === 'claimed' && s.certificateStatus !== 'Claimed') return false;
            if (cert === 'none' && s.certificateStatus) return false;
            return true;
        });

        const sort = this.sort();
        list = [...list].sort((a, b) =>
            sort === 'name'
                ? (a.fullName ?? '').localeCompare(b.fullName ?? '', 'ar')
                : sort === 'progress'
                    ? (b.progressPercent ?? 0) - (a.progressPercent ?? 0)
                    : Date.parse(b.enrolledAt ?? '') - Date.parse(a.enrolledAt ?? ''),
        );
        return list;
    });

    protected readonly paged = computed(() => {
        const start = (this.page() - 1) * this.pageSize();
        return this.filtered().slice(start, start + this.pageSize());
    });

    protected readonly activeFilters = computed(
        () => (this.status() !== 'all' ? 1 : 0) + (this.cert() !== 'all' ? 1 : 0),
    );
    protected readonly hasFilters = computed(() => !!this.search().trim() || this.activeFilters() > 0);

    ngOnInit(): void {
        this.load();
    }

    protected load(): void {
        this.failed.set(false);
        this.http.get<CourseStudentDto[]>(`/api/courses/${this.course().id}/students`).subscribe({
            next: (list) => this.data.set(list ?? []),
            error: () => this.failed.set(true),
        });
    }

    // ===== أحداث الفلاتر (كل تغيير يرجّع للصفحة الأولى) =====
    protected onSearch(v: string): void { this.search.set(v); this.page.set(1); }
    protected onStatus(v: string): void { this.status.set(v as StatusFilter); this.page.set(1); }
    protected onCert(v: string): void { this.cert.set(v as CertFilter); this.page.set(1); }
    protected onSort(v: string): void { this.sort.set(v as SortKey); this.page.set(1); }
    protected onSize(n: number): void { this.pageSize.set(n); this.page.set(1); }

    protected reset(): void {
        this.search.set('');
        this.status.set('all');
        this.cert.set('all');
        this.page.set(1);
    }

    // ===== عرض =====
    protected stateOf(s: CourseStudentDto): State {
        return s.completedAt ? 'done' : (s.progressPercent ?? 0) >= 100 ? 'waiting' : 'learning';
    }

    protected date(iso: string | null | undefined): string { return cairoDate(iso); }
    protected initial(name: string | null | undefined): string { return (name ?? '').trim().charAt(0) || '؟'; }

    protected async copyCode(): Promise<void> {
        if (!this.code()) return;
        try {
            await navigator.clipboard.writeText(this.code());
            this.copied.set(true);
            setTimeout(() => this.copied.set(false), 1800);
        } catch {
            this.toast.error('تعذّر النسخ، انسخ الكود يدويًا');
        }
    }
}