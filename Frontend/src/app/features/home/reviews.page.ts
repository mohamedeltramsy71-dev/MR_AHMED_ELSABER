import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PublicShellComponent } from './public-shell.component';
import { StarsComponent } from './stars.component';

interface PubReview { id?: number; rating?: number; likedText?: string | null; createdAt?: string; }
interface PubPage { items?: PubReview[] | null; total?: number; page?: number; pageSize?: number; }
interface PubSummary {
    count?: number; averageRating?: number | null; recommendPercent?: number | null;
    distribution?: Record<string, number> | null;
}

const PAGE_SIZE = 12;

@Component({
    selector: 'app-reviews-page',
    imports: [RouterLink, DatePipe, PublicShellComponent, StarsComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './reviews.page.html',
    styleUrl: './reviews.page.scss',
})
export class ReviewsPage {
    private readonly http = inject(HttpClient);

    protected readonly stars = [5, 4, 3, 2, 1];
    protected readonly items = signal<PubReview[]>([]);
    protected readonly total = signal(0);
    protected readonly page = signal(1);
    protected readonly rating = signal<number | null>(null);
    protected readonly loading = signal(true);
    protected readonly failed = signal(false);
    protected readonly summary = signal<PubSummary | null>(null);

    protected readonly pages = computed(() => Math.max(1, Math.ceil(this.total() / PAGE_SIZE)));
    protected readonly avg = computed(() => (this.summary()?.averageRating ?? 0).toFixed(1));

    constructor() {
        this.http.get<PubSummary>('/api/public/reviews/summary').subscribe({
            next: (s) => this.summary.set(s),
            error: () => undefined,
        });
        this.load();
    }

    protected pct(star: number): number {
        const s = this.summary();
        const n = s?.distribution?.[String(star)] ?? 0;
        return s?.count ? Math.round((n / s.count) * 100) : 0;
    }

    protected filter(r: number | null): void {
        this.rating.set(r);
        this.page.set(1);
        this.load();
    }

    protected go(p: number): void {
        if (p < 1 || p > this.pages()) return;
        this.page.set(p);
        this.load();
    }

    protected load(): void {
        this.loading.set(true);
        this.failed.set(false);
        const params: Record<string, number> = { page: this.page(), pageSize: PAGE_SIZE };
        if (this.rating() !== null) params['rating'] = this.rating()!;
        this.http.get<PubPage>('/api/public/reviews', { params }).subscribe({
            next: (p) => {
                this.items.set(p.items ?? []);
                this.total.set(p.total ?? 0);
                this.loading.set(false);
            },
            error: () => {
                this.failed.set(true);
                this.loading.set(false);
            },
        });
    }
}