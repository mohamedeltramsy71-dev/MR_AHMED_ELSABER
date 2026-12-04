import { DecimalPipe } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { ReviewSummaryDto, TeacherReviewDto, TeacherReviewDtoPagedResult } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { cairoDate, timeAgo } from '../../../core/utils/date.utils';
import { toApiError } from '../../../core/utils/error-mapper';
import { TeacherBadgesStore } from '../../../layout/teacher-badges.store';
import { PagerComponent } from '../../../shared/ui/pager.component';

@Component({
    selector: 'app-teacher-reviews-page',
    imports: [RouterLink, DecimalPipe, PagerComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './reviews.page.html',
    styleUrl: './reviews.page.scss',
})
export class TeacherReviewsPage {
    private readonly http = inject(HttpClient);
    private readonly toast = inject(ToastService);
    private readonly badges = inject(TeacherBadgesStore);

    protected readonly stars = [1, 2, 3, 4, 5];
    protected readonly sizes = [10, 20, 50];
    protected readonly skeletons = [1, 2, 3];

    protected readonly summary = signal<ReviewSummaryDto | null>(null);
    protected readonly summaryFailed = signal(false);
    protected readonly data = signal<TeacherReviewDtoPagedResult | null>(null);
    protected readonly loading = signal(true);
    protected readonly failed = signal(false);
    protected readonly unseen = signal(0);

    protected readonly courseId = signal<number | null>(null);
    protected readonly rating = signal<number | null>(null);
    protected readonly withComment = signal(false);
    protected readonly unseenOnly = signal(false);
    protected readonly page = signal(1);
    protected readonly pageSize = signal(10);
    protected readonly busyIds = signal<ReadonlySet<number>>(new Set());
    protected readonly markAllBusy = signal(false);
    private seq = 0;

    protected readonly items = computed(() => this.data()?.items ?? []);
    protected readonly total = computed(() => this.data()?.total ?? 0);
    protected readonly effectiveSize = computed(() => this.data()?.pageSize || this.pageSize());
    protected readonly perCourse = computed(() => [...(this.summary()?.perCourse ?? [])].sort((a, b) => (b.count ?? 0) - (a.count ?? 0)));
    protected readonly avgRounded = computed(() => Math.round(this.summary()?.averageRating ?? 0));
    protected readonly hasFilters = computed(() => this.courseId() !== null || this.rating() !== null || this.withComment() || this.unseenOnly());

    protected readonly bars = computed(() => {
        const s = this.summary();
        const dist: Record<string, number> = s?.distribution ?? {};
        const total = s?.count ?? 0;
        return [5, 4, 3, 2, 1].map((star) => {
            const n = dist[String(star)] ?? 0;
            return { star, n, width: total ? (n / total) * 100 : 0 };
        });
    });

    constructor() {
        this.loadSummary();
        this.reloadFeed();
    }

    protected loadSummary(): void {
        this.summaryFailed.set(false);
        this.http.get<ReviewSummaryDto>('/api/teacher/reviews/summary').subscribe({
            next: (s) => this.summary.set(s),
            error: () => this.summaryFailed.set(true),
        });
    }

    private params(page: number, size: number, forceUnseen = false): HttpParams {
        let p = new HttpParams().set('page', page).set('pageSize', size);
        if (this.courseId() !== null) p = p.set('courseId', this.courseId()!);
        if (this.rating() !== null) p = p.set('rating', this.rating()!);
        if (this.withComment()) p = p.set('hasComment', true);
        if (this.unseenOnly() || forceUnseen) p = p.set('unseenOnly', true);
        return p;
    }

    protected reloadFeed(): void {
        this.load();
        this.http.get<TeacherReviewDtoPagedResult>('/api/teacher/reviews', {
            params: new HttpParams().set('page', 1).set('pageSize', 1).set('unseenOnly', true).set('courseId', this.courseId() ?? ''),
        }).subscribe({ next: (r) => this.unseen.set(r.total ?? 0), error: () => undefined });
    }

    protected load(silent = false): void {
        const id = ++this.seq;
        if (!silent) this.loading.set(true);
        this.failed.set(false);
        this.http.get<TeacherReviewDtoPagedResult>('/api/teacher/reviews', { params: this.params(this.page(), this.pageSize()) }).subscribe({
            next: (r) => {
                if (id !== this.seq) return;
                this.data.set(r);
                this.loading.set(false);
                const last = Math.max(1, Math.ceil((r.total ?? 0) / (r.pageSize || this.pageSize())));
                if (this.page() > last) { this.page.set(last); this.load(true); }
            },
            error: () => {
                if (id !== this.seq) return;
                this.loading.set(false);
                if (this.data()) this.toast.error('تعذّر تحديث القائمة'); else this.failed.set(true);
            },
        });
    }

    protected onCourse(v: string): void { this.courseId.set(v ? Number(v) : null); this.page.set(1); this.reloadFeed(); }
    protected onRating(v: string): void { this.rating.set(v ? Number(v) : null); this.page.set(1); this.reloadFeed(); }
    protected onComment(c: boolean): void { this.withComment.set(c); this.page.set(1); this.reloadFeed(); }
    protected onUnseen(c: boolean): void { this.unseenOnly.set(c); this.page.set(1); this.reloadFeed(); }
    protected goTo(p: number): void { this.page.set(p); this.load(true); }
    protected onSize(n: number): void { this.pageSize.set(n); this.page.set(1); this.load(true); }

    protected reset(): void {
        this.courseId.set(null); this.rating.set(null); this.withComment.set(false); this.unseenOnly.set(false);
        this.page.set(1);
        this.reloadFeed();
    }

    protected markSeen(r: TeacherReviewDto): void {
        const id = r.id!;
        if (this.busyIds().has(id)) return;
        this.busyIds.update((s) => new Set(s).add(id));
        this.http.patch<void>(`/api/teacher/reviews/${id}/seen`, null)
            .pipe(finalize(() => this.busyIds.update((s) => { const n = new Set(s); n.delete(id); return n; })))
            .subscribe({
                next: () => {
                    this.data.update((d) => (d ? { ...d, items: (d.items ?? []).map((x) => (x.id === id ? { ...x, isSeen: true } : x)) } : d));
                    this.unseen.update((n) => Math.max(0, n - 1));
                    this.badges.refresh();
                    if (this.unseenOnly()) this.load(true);
                },
                error: (err) => this.toast.error(toApiError(err).message),
            });
    }

    protected markAll(): void {
        if (this.markAllBusy()) return;
        this.markAllBusy.set(true);
        let p = new HttpParams();
        if (this.courseId() !== null) p = p.set('courseId', this.courseId()!);
        this.http.post<{ marked?: number }>('/api/teacher/reviews/seen-all', null, { params: p })
            .pipe(finalize(() => this.markAllBusy.set(false)))
            .subscribe({
                next: () => {
                    this.unseen.set(0);
                    this.badges.refresh();
                    this.toast.success('تم تعليم التقييمات كمقروءة');
                    this.load(true);
                },
                error: (err) => this.toast.error(toApiError(err).message),
            });
    }

    protected ago(iso: string | null | undefined): string { return timeAgo(iso); }
    protected date(iso: string | null | undefined): string { return cairoDate(iso); }
    protected isBusy(id: number | undefined): boolean { return id !== undefined && this.busyIds().has(id); }
    protected rounded(n: number | undefined): number { return Math.round(n ?? 0); }
}