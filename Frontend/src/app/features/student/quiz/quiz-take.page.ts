import { DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import {
    ChangeDetectionStrategy, Component, OnDestroy, computed, effect, inject, signal, untracked,
} from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Dialog } from 'primeng/dialog';
import { finalize } from 'rxjs';
import {
    AttemptResultDto, StartAttemptResponse, StudentQuestionDto, StudentQuizDto, SubmitAttemptRequest,
} from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { parseUtc } from '../../../core/utils/date.utils';
import { toApiError } from '../../../core/utils/error-mapper';
import { StudentBadgesStore } from '../../../layout/student-badges.store';

const draftKey = (attemptId: number) => `lms.quiz.draft.${attemptId}`;
const timeFmt = new Intl.DateTimeFormat('ar-EG', { timeZone: 'Africa/Cairo', hour: 'numeric', minute: '2-digit' });

@Component({
    selector: 'app-quiz-take-page',
    imports: [RouterLink, DecimalPipe, Dialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './quiz-take.page.html',
    styleUrl: './quiz-take.page.scss',
    host: { '(window:beforeunload)': 'onBeforeUnload($event)' },
})
export class QuizTakePage implements OnDestroy {
    private readonly http = inject(HttpClient);
    private readonly router = inject(Router);
    private readonly toast = inject(ToastService);
    private readonly badges = inject(StudentBadgesStore);

    protected readonly id = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

    protected readonly quiz = signal<StudentQuizDto | null>(null);
    protected readonly loading = signal(true);
    protected readonly error = signal<{ message: string; notFound: boolean } | null>(null);

    protected readonly attempt = signal<StartAttemptResponse | null>(null);
    protected readonly starting = signal(false);
    protected readonly startError = signal<string | null>(null);

    protected readonly answers = signal<Readonly<Record<number, number[]>>>({});
    protected readonly flags = signal<ReadonlySet<number>>(new Set());
    protected readonly index = signal(0);
    protected readonly navOpen = signal(false);

    protected readonly submitting = signal(false);
    protected readonly submitError = signal<string | null>(null);
    protected readonly confirmOpen = signal(false);

    private readonly now = signal(Date.now());
    private readonly skew = signal(0);
    private readonly endsAt = signal<number | null>(null);
    private timer: ReturnType<typeof setInterval> | null = null;
    private autoTried = false;

    // ===== مشتقات =====
    protected readonly questions = computed(() => this.attempt()?.questions ?? []);
    protected readonly q = computed(() => this.questions()[this.index()] ?? null);

    protected readonly answeredCount = computed(
        () => this.questions().filter((x) => (this.answers()[x.id!]?.length ?? 0) > 0).length,
    );
    protected readonly unanswered = computed(() =>
        this.questions().map((x, i) => ({ x, i })).filter(({ x }) => !(this.answers()[x.id!]?.length)).map(({ i }) => i),
    );
    protected readonly progressPct = computed(() =>
        this.questions().length ? (this.answeredCount() / this.questions().length) * 100 : 0,
    );

    /** الثواني المتبقية (null لو الاختبار بدون وقت) */
    protected readonly remaining = computed<number | null>(() => {
        const e = this.endsAt();
        return e === null ? null : Math.max(0, Math.ceil((e - (this.now() + this.skew())) / 1000));
    });
    protected readonly clock = computed(() => {
        const s = this.remaining() ?? 0;
        const h = Math.floor(s / 3600);
        const m = Math.floor((s % 3600) / 60);
        const pad = (n: number) => String(n).padStart(2, '0');
        return h ? `${h}:${pad(m)}:${pad(s % 60)}` : `${pad(m)}:${pad(s % 60)}`;
    });
    protected readonly timeState = computed<'ok' | 'warn' | 'danger'>(() => {
        const r = this.remaining();
        return r === null ? 'ok' : r <= 60 ? 'danger' : r <= 300 ? 'warn' : 'ok';
    });

    protected readonly exhausted = computed(() => {
        const qz = this.quiz();
        return !!qz && qz.attemptsLeft === 0 && !qz.openAttemptId;
    });

    constructor() {
        this.load();

        // تسليم تلقائي لما الوقت يخلص (مرة واحدة)
        effect(() => {
            if (this.remaining() === 0 && this.attempt() && !this.autoTried) {
                this.autoTried = true;
                untracked(() => this.submit(true));
            }
        });

        // مسودة الإجابات في المتصفح
        effect(() => {
            const a = this.attempt();
            if (!a) return;
            const payload = JSON.stringify({ answers: this.answers(), flags: [...this.flags()] });
            try {
                localStorage.setItem(draftKey(a.attemptId!), payload);
            } catch {
                /* التخزين غير متاح */
            }
        });
    }

    ngOnDestroy(): void {
        this.stopTimer();
    }

    onBeforeUnload(e: BeforeUnloadEvent): void {
        if (this.attempt() && !this.submitting()) e.preventDefault();
    }

    protected load(): void {
        this.loading.set(true);
        this.error.set(null);
        this.http.get<StudentQuizDto>(`/api/student/quizzes/${this.id}`).subscribe({
            next: (qz) => {
                this.quiz.set(qz);
                this.loading.set(false);
            },
            error: (err: unknown) => {
                const e = toApiError(err);
                this.error.set({ message: e.message, notFound: e.status === 404 });
                this.loading.set(false);
            },
        });
    }

    // ===== البدء =====
    protected start(): void {
        if (this.starting()) return;
        this.starting.set(true);
        this.startError.set(null);

        this.http
            .post<StartAttemptResponse>(`/api/student/quizzes/${this.id}/start`, null, { observe: 'response' })
            .pipe(finalize(() => this.starting.set(false)))
            .subscribe({
                next: (res) => {
                    const body = res.body;
                    if (!body) return;
                    const server = Date.parse(res.headers.get('Date') ?? '');
                    if (!Number.isNaN(server)) this.skew.set(server - Date.now());
                    this.enter(body);
                },
                error: (err) => this.startError.set(toApiError(err).message),
            });
    }

    private enter(a: StartAttemptResponse): void {
        this.answers.set({});
        this.flags.set(new Set());
        this.restore(a);
        this.index.set(0);
        this.endsAt.set(a.endsAt ? (parseUtc(a.endsAt)?.getTime() ?? null) : null);
        this.now.set(Date.now());
        this.timer ??= setInterval(() => this.now.set(Date.now()), 1000);
        this.attempt.set(a);
    }

    private restore(a: StartAttemptResponse): void {
        try {
            const raw = localStorage.getItem(draftKey(a.attemptId!));
            if (!raw) return;
            const d = JSON.parse(raw) as { answers?: Record<string, number[]>; flags?: number[] };
            const valid: Record<number, number[]> = {};
            for (const q of a.questions ?? []) {
                const saved = d.answers?.[String(q.id)];
                if (!Array.isArray(saved)) continue;
                const ids = new Set((q.options ?? []).map((o) => o.id));
                const ok = saved.filter((x) => ids.has(x));
                if (ok.length) valid[q.id!] = ok;
            }
            this.answers.set(valid);
            const qids = new Set((a.questions ?? []).map((q) => q.id));
            this.flags.set(new Set((d.flags ?? []).filter((x) => qids.has(x))));
        } catch {
            /* مسودة تالفة: نتجاهلها */
        }
    }

    private stopTimer(): void {
        if (this.timer) clearInterval(this.timer);
        this.timer = null;
    }

    // ===== الإجابات =====
    protected multi(q: StudentQuestionDto): boolean { return q.questionType === 'MultipleChoice'; }

    protected hint(q: StudentQuestionDto): string {
        return q.questionType === 'MultipleChoice' ? 'اختر كل ما ينطبق' : q.questionType === 'TrueFalse' ? 'صح أو خطأ' : 'اختر إجابة واحدة';
    }

    protected isSel(qid: number, oid: number): boolean { return this.answers()[qid]?.includes(oid) ?? false; }

    protected pick(q: StudentQuestionDto, oid: number): void {
        this.answers.update((all) => {
            const cur = all[q.id!] ?? [];
            const next = this.multi(q) ? (cur.includes(oid) ? cur.filter((x) => x !== oid) : [...cur, oid]) : [oid];
            return { ...all, [q.id!]: next };
        });
    }

    protected clearAnswer(q: StudentQuestionDto): void {
        this.answers.update((all) => {
            const { [q.id!]: _removed, ...rest } = all;
            return rest;
        });
    }

    protected toggleFlag(qid: number): void {
        this.flags.update((s) => {
            const n = new Set(s);
            if (!n.delete(qid)) n.add(qid);
            return n;
        });
    }

    protected go(i: number): void {
        this.index.set(Math.min(Math.max(0, i), this.questions().length - 1));
        this.navOpen.set(false);
        this.confirmOpen.set(false);
    }

    protected isAnswered(x: StudentQuestionDto): boolean { return (this.answers()[x.id!]?.length ?? 0) > 0; }

    // ===== التسليم =====
    protected askSubmit(): void { this.confirmOpen.set(true); }

    protected submit(auto = false): void {
        const a = this.attempt();
        if (!a || this.submitting()) return;

        this.confirmOpen.set(false);
        this.submitting.set(true);
        this.submitError.set(null);

        const body: SubmitAttemptRequest = {
            answers: (a.questions ?? []).map((q) => ({ questionId: q.id, optionIds: this.answers()[q.id!] ?? [] })),
        };

        this.http.post<AttemptResultDto>(`/api/student/attempts/${a.attemptId}/submit`, body).subscribe({
            next: () => this.finish(a.attemptId!),
            error: (err) => {
                const e = toApiError(err);
                if (e.code === 'ATTEMPT_ALREADY_SUBMITTED') {
                    this.finish(a.attemptId!);
                    return;
                }
                this.submitting.set(false);
                this.submitError.set(auto ? `انتهى الوقت وتعذّر التسليم التلقائي: ${e.message}` : e.message);
                this.toast.error(e.message);
            },
        });
    }

    private finish(attemptId: number): void {
        try {
            localStorage.removeItem(draftKey(attemptId));
        } catch {
            /* ignore */
        }
        this.stopTimer();
        this.badges.refresh();
        void this.router.navigate(['/student/attempts', attemptId], { replaceUrl: true });
    }

    protected timeOf(iso: string | null | undefined): string {
        const d = parseUtc(iso);
        return d ? timeFmt.format(d) : '';
    }
}