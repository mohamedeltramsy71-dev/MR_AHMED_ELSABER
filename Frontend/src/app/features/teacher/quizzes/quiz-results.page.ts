import { DecimalPipe } from '@angular/common';
import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { QuizAttemptListItemDto, QuizAttemptsReportDto, QuizDto } from '../../../core/api/models';
import { cairoDate, timeAgo } from '../../../core/utils/date.utils';
import { toApiError } from '../../../core/utils/error-mapper';
import { PagerComponent } from '../../../shared/ui/pager.component';

type ResultFilter = 'all' | 'passed' | 'failed' | 'open';
type State = 'passed' | 'failed' | 'open';

@Component({
    selector: 'app-quiz-results-page',
    imports: [RouterLink, DecimalPipe, PagerComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './quiz-results.page.html',
    styleUrl: './quiz-results.page.scss',
})
export class QuizResultsPage {
    private readonly http = inject(HttpClient);
    protected readonly id = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

    protected readonly sizes = [10, 20, 50];
    protected readonly skeletons = [1, 2, 3, 4];

    protected readonly quiz = signal<QuizDto | null>(null);
    protected readonly report = signal<QuizAttemptsReportDto | null>(null);
    protected readonly loading = signal(true);
    protected readonly refreshing = signal(false);
    protected readonly error = signal<{ message: string; notFound: boolean } | null>(null);

    protected readonly page = signal(1);
    protected readonly pageSize = signal(20);

    // فلاتر على الصفحة المعروضة
    protected readonly search = signal('');
    protected readonly result = signal<ResultFilter>('all');
    protected readonly filtersOpen = signal(false);

    protected readonly summary = computed(() => this.report()?.summary ?? null);
    protected readonly items = computed(() => this.report()?.attempts?.items ?? []);
    protected readonly total = computed(() => this.report()?.attempts?.total ?? 0);
    protected readonly effectiveSize = computed(() => this.report()?.attempts?.pageSize || this.pageSize());
    protected readonly multiPage = computed(() => this.total() > this.effectiveSize());

    protected readonly visible = computed(() => {
        const q = this.search().trim().toLowerCase();
        const f = this.result();
        return this.items().filter((a) => {
            if (q && !(a.studentName ?? '').toLowerCase().includes(q)) return false;
            return f === 'all' || this.stateOf(a) === f;
        });
    });

    protected readonly hasFilters = computed(() => !!this.search().trim() || this.result() !== 'all');
    protected readonly activeFilters = computed(() => (this.result() !== 'all' ? 1 : 0));

    protected readonly passRate = computed(() => Math.round(this.summary()?.passRatePercent ?? 0));
    protected readonly avg = computed(() => this.summary()?.averagePercent ?? null);

    constructor() {
        this.http.get<QuizDto>(`/api/quizzes/${this.id}`).subscribe({
            next: (q) => this.quiz.set(q),
            error: () => undefined,
        });
        this.load();
    }

    protected load(silent = false): void {
        if (silent) this.refreshing.set(true);
        else {
            this.loading.set(true);
            this.error.set(null);
        }

        const params = new HttpParams().set('page', this.page()).set('pageSize', this.pageSize());
        this.http.get<QuizAttemptsReportDto>(`/api/quizzes/${this.id}/attempts`, { params }).subscribe({
            next: (r) => {
                this.report.set(r);
                this.loading.set(false);
                this.refreshing.set(false);
                const last = Math.max(1, Math.ceil((r.attempts?.total ?? 0) / (r.attempts?.pageSize || this.pageSize())));
                if (this.page() > last) {
                    this.page.set(last);
                    this.load(true);
                }
            },
            error: (err: unknown) => {
                this.refreshing.set(false);
                this.loading.set(false);
                if (silent && this.report()) return;
                this.error.set({
                    message: toApiError(err).message,
                    notFound: err instanceof HttpErrorResponse && err.status === 404,
                });
            },
        });
    }

    protected goTo(p: number): void { this.page.set(p); this.load(true); }
    protected onSize(n: number): void { this.pageSize.set(n); this.page.set(1); this.load(true); }

    protected reset(): void {
        this.search.set('');
        this.result.set('all');
    }

    // ===== عرض =====
    protected stateOf(a: QuizAttemptListItemDto): State {
        return !a.submittedAt ? 'open' : a.isPassed ? 'passed' : 'failed';
    }

    protected barWidth(a: QuizAttemptListItemDto): number {
        return Math.min(100, Math.max(0, a.percent ?? 0));
    }

    protected ago(iso: string | null | undefined): string { return timeAgo(iso); }
    protected date(iso: string | null | undefined): string { return cairoDate(iso); }
    protected initial(name: string | null | undefined): string { return (name ?? '').trim().charAt(0) || '؟'; }
}