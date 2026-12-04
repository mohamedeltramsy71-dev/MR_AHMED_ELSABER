import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Dialog } from 'primeng/dialog';
import { finalize, map } from 'rxjs';
import { CourseDetailsDto, CourseStudentDto } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { toApiError } from '../../../core/utils/error-mapper';
import { CourseInfoTab } from './course-info.tab';
import { CourseCurriculumTab } from './course-curriculum.tab';
import { CourseSettingsTab } from './course-settings.tab';
import { CourseStudentsTab } from './course-students.tab';
import { CourseReviewsTab } from './course-reviews.tab';
import { CourseQuizzesTab } from './course-quizzes.tab';

const TABS = ['info', 'curriculum', 'quizzes', 'students', 'reviews', 'settings'] as const;
type TabKey = (typeof TABS)[number];

@Component({
    selector: 'app-course-manage-page',
    imports: [
        RouterLink, Dialog, CourseInfoTab, CourseCurriculumTab, CourseSettingsTab,
        CourseStudentsTab, CourseReviewsTab, CourseQuizzesTab,
    ],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './course-manage.page.html',
    styleUrl: './course-manage.page.scss',
})
export class CourseManagePage {
    private readonly http = inject(HttpClient);
    private readonly route = inject(ActivatedRoute);
    private readonly toast = inject(ToastService);

    protected readonly id = Number(this.route.snapshot.paramMap.get('id'));

    protected readonly course = signal<CourseDetailsDto | null>(null);
    protected readonly loading = signal(true);
    protected readonly error = signal<{ message: string; notFound: boolean } | null>(null);
    protected readonly studentsCount = signal<number | null>(null);

    protected readonly tab = toSignal(
        this.route.queryParamMap.pipe(
            map((p) => {
                const t = p.get('tab');
                return (TABS as readonly string[]).includes(t ?? '') ? (t as TabKey) : 'info';
            }),
        ),
        { initialValue: 'info' as TabKey },
    );

    // ===== أرقام محسوبة من بيانات الكورس =====
    protected readonly sectionsCount = computed(() => this.course()?.sections?.length ?? 0);
    protected readonly lessonsCount = computed(() =>
        (this.course()?.sections ?? []).reduce((s, x) => s + (x.lessons?.length ?? 0), 0),
    );
    protected readonly quizzesCount = computed(() => {
        const c = this.course();
        const inSections = (c?.sections ?? []).reduce((s, x) => s + (x.quizzes?.length ?? 0), 0);
        return inSections + (c?.generalQuizzes?.length ?? 0);
    });

    protected readonly tabs = computed(() => [
        { key: 'info' as TabKey, label: 'البيانات الأساسية', icon: 'sliders-h', count: null as number | null },
        { key: 'curriculum' as TabKey, label: 'المنهج', icon: 'sitemap', count: this.lessonsCount() },
        { key: 'quizzes' as TabKey, label: 'الاختبارات', icon: 'file-edit', count: this.quizzesCount() },
        { key: 'students' as TabKey, label: 'الطلاب', icon: 'users', count: this.studentsCount() },
        { key: 'reviews' as TabKey, label: 'التقييمات', icon: 'star', count: null },
        { key: 'settings' as TabKey, label: 'الإعدادات', icon: 'cog', count: null },
    ]);

    // ===== النشر =====
    protected readonly publishBusy = signal(false);
    protected readonly blockedOpen = signal(false);
    protected readonly unpublishOpen = signal(false);

    constructor() {
        this.load();
    }

    protected load(silent = false): void {
        if (!silent) {
            this.loading.set(true);
            this.error.set(null);
        }
        this.http.get<CourseDetailsDto>(`/api/courses/${this.id}`).subscribe({
            next: (c) => {
                this.course.set(c);
                this.loading.set(false);
                if (!silent) this.loadStudents();
            },
            error: (err: unknown) => {
                if (silent) {
                    this.toast.error('تعذّر تحديث بيانات الكورس');
                    return;
                }
                this.error.set({
                    message: toApiError(err).message,
                    notFound: err instanceof HttpErrorResponse && err.status === 404,
                });
                this.loading.set(false);
            },
        });
    }

    private loadStudents(): void {
        this.http.get<CourseStudentDto[]>(`/api/courses/${this.id}/students`).subscribe({
            next: (list) => this.studentsCount.set(list?.length ?? 0),
            error: () => undefined,
        });
    }

    protected onSaved(c: CourseDetailsDto): void {
        this.course.set(c);
    }

    protected onPatch(p: Partial<CourseDetailsDto>): void {
        this.course.update((c) => (c ? { ...c, ...p } : c));
    }

    protected publish(): void {
        if (this.lessonsCount() === 0) {
            this.blockedOpen.set(true);
            return;
        }
        this.setPublished(true);
    }

    protected confirmUnpublish(): void {
        this.setPublished(false);
    }

    private setPublished(value: boolean): void {
        if (this.publishBusy()) return;
        this.publishBusy.set(true);
        this.http
            .patch<void>(`/api/courses/${this.id}/${value ? 'publish' : 'unpublish'}`, null)
            .pipe(finalize(() => this.publishBusy.set(false)))
            .subscribe({
                next: () => {
                    this.course.update((c) => (c ? { ...c, isPublished: value } : c));
                    this.unpublishOpen.set(false);
                    this.toast.success(value ? 'تم نشر الكورس' : 'تم إلغاء نشر الكورس');
                },
                error: (err) => {
                    this.unpublishOpen.set(false);
                    this.toast.error(toApiError(err).message);
                },
            });
    }
}