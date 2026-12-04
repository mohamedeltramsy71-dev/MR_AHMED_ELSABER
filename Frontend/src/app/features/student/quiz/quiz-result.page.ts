import { DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AttemptResultDto, StudentQuizDto } from '../../../core/api/models';
import { cairoDate } from '../../../core/utils/date.utils';
import { toApiError } from '../../../core/utils/error-mapper';

type Filter = 'all' | 'correct' | 'wrong';
type ErrKind = 'notSubmitted' | 'notfound' | 'other';

@Component({
    selector: 'app-quiz-result-page',
    imports: [RouterLink, DecimalPipe],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './quiz-result.page.html',
    styleUrl: './quiz-result.page.scss',
})
export class QuizResultPage {
    private readonly http = inject(HttpClient);
    protected readonly id = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

    protected readonly result = signal<AttemptResultDto | null>(null);
    protected readonly quiz = signal<StudentQuizDto | null>(null);
    protected readonly loading = signal(true);
    protected readonly error = signal<{ message: string; kind: ErrKind } | null>(null);
    protected readonly filter = signal<Filter>('all');

    protected readonly review = computed(() => this.result()?.review ?? null);
    protected readonly correct = computed(() => (this.review() ?? []).filter((q) => q.isCorrect).length);
    protected readonly wrong = computed(() => (this.review() ?? []).length - this.correct());

    protected readonly shown = computed(() => {
        const f = this.filter();
        return (this.review() ?? [])
            .map((q, i) => ({ q, n: i + 1 }))
            .filter(({ q }) => f === 'all' || (f === 'correct' ? q.isCorrect : !q.isCorrect));
    });

    protected readonly canRetry = computed(() => {
        const q = this.quiz();
        return !!q && (q.attemptsLeft == null || q.attemptsLeft > 0);
    });

    protected readonly pct = computed(() => `${Math.min(100, Math.max(0, this.result()?.percent ?? 0))}%`);

    constructor() {
        this.load();
    }

    protected load(): void {
        this.loading.set(true);
        this.error.set(null);
        this.http.get<AttemptResultDto>(`/api/student/attempts/${this.id}`).subscribe({
            next: (r) => {
                this.result.set(r);
                this.loading.set(false);
                if (r.quizId) {
                    this.http.get<StudentQuizDto>(`/api/student/quizzes/${r.quizId}`).subscribe({
                        next: (q) => this.quiz.set(q),
                        error: () => undefined,
                    });
                }
            },
            error: (err: unknown) => {
                const e = toApiError(err);
                this.error.set({
                    message: e.message,
                    kind: e.code === 'ATTEMPT_NOT_SUBMITTED' ? 'notSubmitted' : e.status === 404 ? 'notfound' : 'other',
                });
                this.loading.set(false);
            },
        });
    }

    protected date(iso: string | null | undefined): string { return cairoDate(iso); }
}