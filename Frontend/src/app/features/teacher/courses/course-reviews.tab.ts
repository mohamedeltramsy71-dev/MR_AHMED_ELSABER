import { DecimalPipe } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Subject, catchError, finalize, of, switchMap, tap } from 'rxjs';
import {
    CourseDetailsDto, ReviewSummaryDto, TeacherReviewDto, TeacherReviewDtoPagedResult,
} from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { cairoDate, timeAgo } from '../../../core/utils/date.utils';
import { toApiError } from '../../../core/utils/error-mapper';
import { TeacherBadgesStore } from '../../../layout/teacher-badges.store';
import { PagerComponent } from '../../../shared/ui/pager.component';

type CommentFilter = 'all' | 'with';

@Component({
    selector: 'app-course-reviews-tab',
    imports: [RouterLink, DecimalPipe, PagerComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './course-reviews.tab.html',
    styleUrl: './course-reviews.tab.scss',
})
export class CourseReviewsTab implements OnInit {
    private readonly http = inject(HttpClient);
    private readonly toast = inject(ToastService);
    private readonly badges = inject(TeacherBadgesStore);

    readonly course = input.required<CourseDetailsDto>();

    protected readonly stars = [1, 2, 3, 4, 5];
    protected readonly sizes = [10, 20, 50];
    protected readonly skeletons = [1, 2, 3];

    // ===== الحالة =====
    protected readonly summary = signal<ReviewSummaryDto | null>(null);
    protected readonly summaryFailed = signal(false);
    protected readonly unseen = signal(0);

    protected readonly data = signal<TeacherReviewDtoPagedResult | null>(null);
    protected readonly loading = signal(true);
    protected readonly failed = signal(false);

    protected readonly rating = signal<number | null>(null);
    protected readonly comment = signal<CommentFilter>('all');
    protected readonly unseenOnly = signal(false);
    protected readonly page = signal(1);
    protected readonly pageSize = signal(10);
    protected readonly filtersOpen = signal(false);

    protected readonly busyIds = signal<ReadonlySet<number>>(new Set());
    protected readonly markAllBusy = signal(false);

    private readonly fetch$ = new Subject<void>();

    // ===== بيانات معروضة =====
    protected readonly items = computed(() => this.data()?.items ?? []);
    protected readonly total = computed(() => this.data()?.total ?? 0);
    protected readonly effectiveSize = computed(() => this.data()?.pageSize || this.pageSize());

    protected readonly activeFilters = computed(
        () => (this.rating() !== null ? 1 : 0) + (this.comment() !== 'all' ? 1 : 0) + (this.unseenOnly() ? 1 : 0),
    );
    protected readonly hasFilters = computed(() => this.activeFilters() > 0);

    /** توزيع النجوم من 5 لـ 1 */
    protected readonly bars = computed(() => {
        const s = this.summary();
        const dist: Record<string, number> = s?.distribution ?? {};
        const total = s?.count ?? 0;
        return [5, 4, 3, 2, 1].map((star) => {
            const n = dist[String(star)] ?? 0;
            return { star, n, width: total ? (n / total) * 100 : 0 };
        });
    });

    protected readonly avgRounded = computed(() => Math.round(this.summary()?.averageRating ?? 0));

    constructor() {
        // طلب واحد نشط دائمًا: أي طلب قديم بيتلغي لو جه أحدث منه
        this.fetch$
            .pipe(
                tap(() => {
                    this.loading.set(true);
                    this.failed.set(false);
                }),
                switchMap(() =>
                    this.http
                        .get<TeacherReviewDtoPagedResult>('/api/teacher/reviews', { params: this.buildParams() })
                        .pipe(catchError(() => of(null))),
                ),
                takeUntilDestroyed(),
            )
            .subscribe((res) => {
                this.loading.set(false);
                if (!res) {
                    if (this.data()) this.toast.error('تعذّر تحديث القائمة');
                    else this.failed.set(true);
                    return;
                }
                this.data.set(res);
                const last = Math.max(1, Math.ceil((res.total ?? 0) / (res.pageSize || this.pageSize())));
                if (this.page() > last) {
                    this.page.set(last);
                    this.reload();
                }
            });
    }

    ngOnInit(): void {
        this.loadSummary();
        this.loadUnseen();
        this.reload();
    }

    protected reload(): void {
        this.fetch$.next();
    }

    protected loadSummary(): void {
        this.summaryFailed.set(false);
        this.http
            .get<ReviewSummaryDto>('/api/teacher/reviews/summary', {
                params: new HttpParams().set('courseId', this.course().id!),
            })
            .subscribe({
                next: (s) => this.summary.set(s),
                error: () => this.summaryFailed.set(true),
            });
    }

    private loadUnseen(): void {
        const params = new HttpParams()
            .set('courseId', this.course().id!)
            .set('unseenOnly', true)
            .set('page', 1)
            .set('pageSize', 1);
        this.http.get<TeacherReviewDtoPagedResult>('/api/teacher/reviews', { params }).subscribe({
            next: (r) => this.unseen.set(r.total ?? 0),
            error: () => undefined,
        });
    }

    private buildParams(): HttpParams {
        let p = new HttpParams()
            .set('courseId', this.course().id!)
            .set('page', this.page())
            .set('pageSize', this.pageSize());
        if (this.rating() !== null) p = p.set('rating', this.rating()!);
        if (this.comment() === 'with') p = p.set('hasComment', true);
        if (this.unseenOnly()) p = p.set('unseenOnly', true);
        return p;
    }

    // ===== الفلاتر =====
    protected onRating(v: string): void { this.rating.set(v ? Number(v) : null); this.page.set(1); this.reload(); }
    protected onComment(v: string): void { this.comment.set(v as CommentFilter); this.page.set(1); this.reload(); }
    protected onUnseen(checked: boolean): void { this.unseenOnly.set(checked); this.page.set(1); this.reload(); }
    protected onSize(n: number): void { this.pageSize.set(n); this.page.set(1); this.reload(); }
    protected goTo(p: number): void { this.page.set(p); this.reload(); }

    protected reset(): void {
        this.rating.set(null);
        this.comment.set('all');
        this.unseenOnly.set(false);
        this.page.set(1);
        this.reload();
    }

    // ===== تعليم كمقروء =====
    protected markSeen(r: TeacherReviewDto): void {
        const id = r.id!;
        if (this.busyIds().has(id)) return;
        this.busyIds.update((s) => new Set(s).add(id));

        this.http
            .patch<void>(`/api/teacher/reviews/${id}/seen`, null)
            .pipe(
                finalize(() =>
                    this.busyIds.update((s) => {
                        const next = new Set(s);
                        next.delete(id);
                        return next;
                    }),
                ),
            )
            .subscribe({
                next: () => {
                    this.data.update((d) =>
                        d ? { ...d, items: (d.items ?? []).map((x) => (x.id === id ? { ...x, isSeen: true } : x)) } : d,
                    );
                    this.unseen.update((n) => Math.max(0, n - 1));
                    this.badges.refresh();
                    if (this.unseenOnly()) this.reload();
                },
                error: (err) => this.toast.error(toApiError(err).message),
            });
    }

    protected markAll(): void {
        if (this.markAllBusy()) return;
        this.markAllBusy.set(true);

        this.http
            .post<{ marked?: number }>('/api/teacher/reviews/seen-all', null, {
                params: new HttpParams().set('courseId', this.course().id!),
            })
            .pipe(finalize(() => this.markAllBusy.set(false)))
            .subscribe({
                next: () => {
                    this.data.update((d) =>
                        d ? { ...d, items: (d.items ?? []).map((x) => ({ ...x, isSeen: true })) } : d,
                    );
                    this.unseen.set(0);
                    this.badges.refresh();
                    this.toast.success('تم تعليم كل التقييمات كمقروءة');
                    if (this.unseenOnly()) this.reload();
                },
                error: (err) => this.toast.error(toApiError(err).message),
            });
    }

    // ===== عرض =====
    protected ago(iso: string | null | undefined): string { return timeAgo(iso); }
    protected date(iso: string | null | undefined): string { return cairoDate(iso); }
    protected initial(name: string | null | undefined): string { return (name ?? '').trim().charAt(0) || '؟'; }
    protected isBusy(id: number | undefined): boolean { return id !== undefined && this.busyIds().has(id); }
}