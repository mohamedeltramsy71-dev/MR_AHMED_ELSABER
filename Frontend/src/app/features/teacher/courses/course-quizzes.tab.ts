import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Dialog } from 'primeng/dialog';
import { finalize } from 'rxjs';
import { CourseDetailsDto } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { toApiError } from '../../../core/utils/error-mapper';
import { QuizCreateDialogComponent } from './quiz-create-dialog.component';

interface Row {
    id: number;
    title: string;
    sectionId: number | null;
    sectionTitle: string | null;
    isPublished: boolean;
    passing: number;
    required: boolean;
    questions: number;
}

const bySort = (a: { sortOrder?: number }, b: { sortOrder?: number }) =>
    (a.sortOrder ?? 0) - (b.sortOrder ?? 0);

@Component({
    selector: 'app-course-quizzes-tab',
    imports: [RouterLink, Dialog, QuizCreateDialogComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './course-quizzes.tab.html',
    styleUrl: './course-quizzes.tab.scss',
})
export class CourseQuizzesTab {
    private readonly http = inject(HttpClient);
    private readonly toast = inject(ToastService);

    readonly course = input.required<CourseDetailsDto>();
    readonly refresh = output<void>();

    protected readonly search = signal('');
    protected readonly sectionFilter = signal<string>('all'); // all | general | رقم القسم
    protected readonly createOpen = signal(false);
    protected readonly busyId = signal<number | null>(null);

    protected readonly blocked = signal<Row | null>(null);
    protected readonly deleting = signal<Row | null>(null);
    protected readonly deleteBusy = signal(false);

    protected readonly sections = computed(() => [...(this.course().sections ?? [])].sort(bySort));

    /** كل الاختبارات: اختبارات الأقسام بترتيب الأقسام، وبعدها العامة */
    protected readonly rows = computed<Row[]>(() => {
        const c = this.course();
        const out: Row[] = [];
        const map = (q: NonNullable<CourseDetailsDto['generalQuizzes']>[number], sId: number | null, sTitle: string | null): Row => ({
            id: q.id!,
            title: q.title ?? '—',
            sectionId: sId,
            sectionTitle: sTitle,
            isPublished: !!q.isPublished,
            passing: q.passingPercent ?? 0,
            required: !!q.isRequiredForCertificate,
            questions: q.questionsCount ?? 0,
        });
        for (const s of this.sections()) {
            for (const q of [...(s.quizzes ?? [])].sort(bySort)) out.push(map(q, s.id ?? null, s.title ?? null));
        }
        for (const q of [...(c.generalQuizzes ?? [])].sort(bySort)) out.push(map(q, null, null));
        return out;
    });

    protected readonly filtered = computed(() => {
        const q = this.search().trim().toLowerCase();
        const f = this.sectionFilter();
        return this.rows().filter((r) => {
            if (q && !r.title.toLowerCase().includes(q)) return false;
            if (f === 'general') return r.sectionId === null;
            if (f !== 'all') return r.sectionId === Number(f);
            return true;
        });
    });

    protected readonly summary = computed(() => {
        const list = this.rows();
        return {
            total: list.length,
            inSections: list.filter((r) => r.sectionId !== null).length,
            general: list.filter((r) => r.sectionId === null).length,
            published: list.filter((r) => r.isPublished).length,
            required: list.filter((r) => r.required).length,
        };
    });

    protected readonly hasFilters = computed(() => !!this.search().trim() || this.sectionFilter() !== 'all');

    protected reset(): void {
        this.search.set('');
        this.sectionFilter.set('all');
    }

    // ===== نشر / إلغاء نشر =====
    protected publish(r: Row): void {
        if (r.questions === 0) {
            this.blocked.set(r);
            return;
        }
        this.setPublished(r, true);
    }

    protected unpublish(r: Row): void {
        this.setPublished(r, false);
    }

    private setPublished(r: Row, value: boolean): void {
        if (this.busyId() !== null) return;
        this.busyId.set(r.id);
        this.http
            .patch<void>(`/api/quizzes/${r.id}/${value ? 'publish' : 'unpublish'}`, null)
            .pipe(finalize(() => this.busyId.set(null)))
            .subscribe({
                next: () => {
                    this.toast.success(value ? 'تم نشر الاختبار' : 'تم إلغاء نشر الاختبار');
                    this.refresh.emit();
                },
                error: (err) => this.toast.error(toApiError(err).message),
            });
    }

    // ===== حذف =====
    protected confirmDelete(): void {
        const r = this.deleting();
        if (!r || this.deleteBusy()) return;
        this.deleteBusy.set(true);
        this.http
            .delete<void>(`/api/quizzes/${r.id}`)
            .pipe(finalize(() => this.deleteBusy.set(false)))
            .subscribe({
                next: () => {
                    this.deleting.set(null);
                    this.toast.success('تم حذف الاختبار');
                    this.refresh.emit();
                },
                error: (err) => {
                    const e = toApiError(err);
                    this.deleting.set(null);
                    this.toast.error(
                        e.code === 'QUIZ_HAS_ATTEMPTS'
                            ? 'لا يمكن حذف اختبار عليه محاولات طلاب. ألغِ نشره بدلًا من حذفه.'
                            : e.message,
                    );
                },
            });
    }
}