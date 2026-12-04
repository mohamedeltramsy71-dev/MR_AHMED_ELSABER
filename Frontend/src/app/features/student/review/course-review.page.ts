import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import {
    MyReviewDto, ReviewDto, StudentCourseDetailsDto, UpsertReviewRequest,
} from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { cairoDate } from '../../../core/utils/date.utils';
import { toApiError } from '../../../core/utils/error-mapper';
import { StarInputComponent } from '../../../shared/ui/star-input.component';
import { StudentBadgesStore } from '../../../layout/student-badges.store';

const RATE_TEXT = ['', 'ضعيف', 'مقبول', 'جيد', 'جيد جدًا', 'ممتاز'];

@Component({
    selector: 'app-course-review-page',
    imports: [RouterLink, StarInputComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './course-review.page.html',
    styleUrl: './course-review.page.scss',
})
export class CourseReviewPage {
    private readonly http = inject(HttpClient);
    private readonly toast = inject(ToastService);
    private readonly badges = inject(StudentBadgesStore);

    protected readonly courseId = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

    protected readonly loading = signal(true);
    protected readonly error = signal<string | null>(null);
    protected readonly canReview = signal(false);
    protected readonly existing = signal<ReviewDto | null>(null);
    protected readonly course = signal<StudentCourseDetailsDto | null>(null);

    // النموذج
    protected readonly rating = signal<number | null>(null);
    protected readonly content = signal<number | null>(null);
    protected readonly explanation = signal<number | null>(null);
    protected readonly liked = signal('');
    protected readonly improve = signal('');
    protected readonly recommend = signal<boolean | null>(null);
    protected readonly anonymous = signal(false);

    protected readonly submitted = signal(false);
    protected readonly saving = signal(false);
    protected readonly formError = signal<string | null>(null);
    protected readonly done = signal<'created' | 'updated' | null>(null);

    protected readonly locked = computed(() => !this.canReview() && !this.existing());
    protected readonly ratingError = computed(() => (this.submitted() && this.rating() === null ? 'اختر تقييمك العام للكورس' : null));
    protected readonly rateText = computed(() => RATE_TEXT[this.rating() ?? 0]);

    constructor() {
        this.load();
    }

    protected load(): void {
        this.loading.set(true);
        this.error.set(null);

        this.http.get<MyReviewDto>(`/api/student/courses/${this.courseId}/review`).subscribe({
            next: (m) => {
                this.canReview.set(!!m.canReview);
                this.existing.set(m.review ?? null);
                if (m.review) this.fill(m.review);
                this.loading.set(false);
            },
            error: (err) => {
                this.error.set(toApiError(err).message);
                this.loading.set(false);
            },
        });

        this.http.get<StudentCourseDetailsDto>(`/api/student/courses/${this.courseId}`).subscribe({
            next: (c) => this.course.set(c),
            error: () => undefined,
        });
    }

    private fill(r: ReviewDto): void {
        this.rating.set(r.rating ?? null);
        this.content.set(r.contentRating ?? null);
        this.explanation.set(r.explanationRating ?? null);
        this.liked.set(r.likedText ?? '');
        this.improve.set(r.improveText ?? '');
        this.recommend.set(r.wouldRecommend ?? null);
        this.anonymous.set(!!r.isAnonymous);
    }

    protected toggleRecommend(v: boolean): void {
        this.recommend.set(this.recommend() === v ? null : v);
    }

    protected date(iso: string | null | undefined): string { return cairoDate(iso); }

    protected submit(): void {
        this.submitted.set(true);
        this.formError.set(null);
        if (this.ratingError() || this.saving()) return;

        const body: UpsertReviewRequest = {
            rating: this.rating()!,
            contentRating: this.content(),
            explanationRating: this.explanation(),
            likedText: this.liked().trim() || null,
            improveText: this.improve().trim() || null,
            wouldRecommend: this.recommend(),
            isAnonymous: this.anonymous(),
        };

        const isUpdate = !!this.existing();
        const url = `/api/student/courses/${this.courseId}/review`;

        this.saving.set(true);
        (isUpdate ? this.http.put<ReviewDto>(url, body) : this.http.post<ReviewDto>(url, body))
            .pipe(finalize(() => this.saving.set(false)))
            .subscribe({
                next: (res) => {
                    this.existing.set(res);
                    this.canReview.set(true);
                    this.badges.refresh();
                    this.done.set(isUpdate ? 'updated' : 'created');
                },
                error: (err) => {
                    const e = toApiError(err);
                    if (e.code === 'REVIEW_ALREADY_EXISTS') {
                        this.toast.info('عندك تقييم سابق للكورس، حمّلناه عشان تعدّله.');
                        this.load();
                        return;
                    }
                    if (e.code === 'REVIEW_NOT_ALLOWED') this.canReview.set(false);
                    this.formError.set(Object.values(e.errors ?? {}).flat()[0] ?? e.message);
                },
            });
    }
}