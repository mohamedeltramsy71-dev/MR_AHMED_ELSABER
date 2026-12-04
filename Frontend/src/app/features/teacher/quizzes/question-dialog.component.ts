import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { Dialog } from 'primeng/dialog';
import { QuestionDto, UpsertQuestionRequest } from '../../../core/api/models';
import { toApiError } from '../../../core/utils/error-mapper';

export type QType = 'SingleChoice' | 'MultipleChoice' | 'TrueFalse';

interface Opt { key: number; id: number | null; text: string; isCorrect: boolean; }

const TYPES: { key: QType; label: string }[] = [
    { key: 'SingleChoice', label: 'اختيار واحد' },
    { key: 'MultipleChoice', label: 'اختيار متعدد' },
    { key: 'TrueFalse', label: 'صح وخطأ' },
];

const MIN: Record<QType, number> = { SingleChoice: 2, MultipleChoice: 3, TrueFalse: 2 };
const MAX_OPTIONS = 10;

@Component({
    selector: 'app-question-dialog',
    imports: [Dialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './question-dialog.component.html',
    styleUrl: './question-dialog.component.scss',
})
export class QuestionDialogComponent implements OnInit {
    private readonly http = inject(HttpClient);

    readonly quizId = input.required<number>();
    readonly question = input<QuestionDto | null>(null);
    readonly number = input(1);
    readonly locked = input(false);
    readonly closed = output<void>();
    readonly saved = output<QuestionDto>();

    protected readonly types = TYPES;
    protected readonly maxOptions = MAX_OPTIONS;
    protected readonly isEdit = computed(() => !!this.question());

    protected readonly type = signal<QType>('SingleChoice');
    protected readonly text = signal('');
    protected readonly points = signal('1');
    protected readonly imageUrl = signal('');
    protected readonly explanation = signal('');
    protected readonly options = signal<Opt[]>([]);

    protected readonly submitted = signal(false);
    protected readonly saving = signal(false);
    protected readonly server = signal<Record<string, string>>({});
    protected readonly formError = signal<string | null>(null);

    private nextKey = 1;
    private key(): number { return this.nextKey++; }

    protected readonly minOptions = computed(() => MIN[this.type()]);

    protected readonly rule = computed(() => {
        switch (this.type()) {
            case 'SingleChoice': return 'اختيار واحد: اختياران على الأقل، وإجابة صحيحة واحدة بالضبط.';
            case 'MultipleChoice': return 'اختيار متعدد: 3 اختيارات على الأقل، وإجابة صحيحة واحدة أو أكثر.';
            default: return 'صح وخطأ: اختياران ثابتان، وحدد الإجابة الصحيحة منهما.';
        }
    });

    // ===== الأخطاء =====
    protected readonly textError = computed(() => {
        if (this.server()['text']) return this.server()['text'];
        if (!this.submitted()) return null;
        const t = this.text().trim();
        return !t ? 'نص السؤال مطلوب' : t.length > 2000 ? 'الحد الأقصى 2000 حرف' : null;
    });

    protected readonly pointsError = computed(() => {
        if (this.server()['points']) return this.server()['points'];
        if (!this.submitted()) return null;
        const n = Number(this.points());
        return !this.points().trim() || Number.isNaN(n) || n <= 0 || n > 100 ? 'الدرجة لازم تكون أكبر من 0 وحتى 100' : null;
    });

    protected readonly imageError = computed(() => {
        if (this.server()['imageUrl']) return this.server()['imageUrl'];
        if (!this.submitted()) return null;
        const u = this.imageUrl().trim();
        if (!u) return null;
        return /^https?:\/\/\S+$/i.test(u) && u.length <= 500 ? null : 'رابط الصورة غير صحيح (لازم يبدأ بـ https://)';
    });

    protected readonly explanationError = computed(() => {
        if (this.server()['explanation']) return this.server()['explanation'];
        if (!this.submitted()) return null;
        return this.explanation().trim().length > 1000 ? 'الحد الأقصى 1000 حرف' : null;
    });

    protected readonly optionsError = computed(() => {
        if (this.server()['options']) return this.server()['options'];
        if (!this.submitted()) return null;
        const o = this.options();
        const t = this.type();
        if (o.length < MIN[t]) {
            return t === 'MultipleChoice' ? 'السؤال المتعدد يحتاج 3 اختيارات على الأقل' : 'لازم يكون فيه اختياران على الأقل';
        }
        if (o.some((x) => !x.text.trim())) return 'اكتب نص كل الاختيارات';
        if (o.some((x) => x.text.trim().length > 1000)) return 'نص الاختيار الواحد أقصاه 1000 حرف';
        const correct = o.filter((x) => x.isCorrect).length;
        if (t !== 'MultipleChoice' && correct !== 1) return 'لازم تحدد إجابة صحيحة واحدة بالضبط';
        if (t === 'MultipleChoice' && correct < 1) return 'حدد إجابة صحيحة واحدة على الأقل';
        return null;
    });

    ngOnInit(): void {
        const q = this.question();
        if (!q) {
            this.options.set([this.blank(), this.blank()]);
            return;
        }
        this.type.set((q.questionType as QType) ?? 'SingleChoice');
        this.text.set(q.text ?? '');
        this.points.set(String(q.points ?? 1));
        this.imageUrl.set(q.imageUrl ?? '');
        this.explanation.set(q.explanation ?? '');
        this.options.set(
            [...(q.options ?? [])]
                .sort((a, b) => (a.sortOrder ?? 0) - (b.sortOrder ?? 0))
                .map((o) => ({ key: this.key(), id: o.id ?? null, text: o.text ?? '', isCorrect: !!o.isCorrect })),
        );
    }

    private blank(): Opt {
        return { key: this.key(), id: null, text: '', isCorrect: false };
    }

    protected clear(field: string): void {
        if (!this.server()[field]) return;
        this.server.update((s) => {
            const { [field]: _removed, ...rest } = s;
            return rest;
        });
    }

    // ===== النوع =====
    protected setType(t: QType): void {
        if (this.locked() || t === this.type()) return;
        const cur = this.options();
        let next: Opt[];

        if (t === 'TrueFalse') {
            const correctIdx = cur.findIndex((o) => o.isCorrect);
            next = [
                { key: this.key(), id: null, text: 'صح', isCorrect: correctIdx !== 1 },
                { key: this.key(), id: null, text: 'خطأ', isCorrect: correctIdx === 1 },
            ];
        } else {
            const wasTf = this.type() === 'TrueFalse';
            next = cur.map((o) => ({ ...o, id: null, text: wasTf ? '' : o.text }));
            while (next.length < MIN[t]) next.push(this.blank());
            if (t === 'SingleChoice') {
                const first = next.findIndex((o) => o.isCorrect);
                next = next.map((o, i) => ({ ...o, isCorrect: i === first }));
            }
        }
        this.type.set(t);
        this.options.set(next);
        this.clear('options');
    }

    // ===== الاختيارات =====
    protected setOptText(i: number, value: string): void {
        this.options.update((l) => l.map((o, idx) => (idx === i ? { ...o, text: value } : o)));
        this.clear('options');
    }

    protected toggleCorrect(i: number): void {
        if (this.locked()) return;
        this.options.update((l) =>
            this.type() === 'MultipleChoice'
                ? l.map((o, idx) => (idx === i ? { ...o, isCorrect: !o.isCorrect } : o))
                : l.map((o, idx) => ({ ...o, isCorrect: idx === i })),
        );
        this.clear('options');
    }

    protected addOption(): void {
        if (this.locked() || this.options().length >= MAX_OPTIONS || this.type() === 'TrueFalse') return;
        this.options.update((l) => [...l, this.blank()]);
    }

    protected removeOption(i: number): void {
        if (this.locked() || this.type() === 'TrueFalse' || this.options().length <= MIN[this.type()]) return;
        this.options.update((l) => l.filter((_, idx) => idx !== i));
        this.clear('options');
    }

    // ===== الحفظ =====
    protected save(): void {
        if (this.saving()) return;
        this.submitted.set(true);
        this.formError.set(null);
        this.server.set({});
        if (this.textError() || this.pointsError() || this.imageError() || this.explanationError() || this.optionsError()) return;

        const body: UpsertQuestionRequest = {
            text: this.text().trim(),
            questionType: this.type(),
            points: Number(this.points()),
            imageUrl: this.imageUrl().trim() || null,
            explanation: this.explanation().trim() || null,
            options: this.options().map((o) => ({ id: o.id, text: o.text.trim(), isCorrect: o.isCorrect })),
        };

        const q = this.question();
        const req$ = q
            ? this.http.put<QuestionDto>(`/api/questions/${q.id}`, body)
            : this.http.post<QuestionDto>(`/api/quizzes/${this.quizId()}/questions`, body);

        this.saving.set(true);
        req$.subscribe({
            next: (res) => {
                this.saving.set(false);
                this.saved.emit(res);
                this.closed.emit();
            },
            error: (err) => {
                this.saving.set(false);
                this.showError(err);
            },
        });
    }

    private showError(err: unknown): void {
        const e = toApiError(err);
        const map: Record<string, string> = {};
        const rest: string[] = [];
        for (const [key, messages] of Object.entries(e.errors ?? {})) {
            const m = messages?.[0];
            if (!m) continue;
            const k = key.charAt(0).toLowerCase() + key.slice(1);
            const field = k.startsWith('options') ? 'options' : k;
            if (['text', 'points', 'options', 'imageUrl', 'explanation'].includes(field)) map[field] ??= m;
            else rest.push(m);
        }
        this.server.set(map);
        if (!Object.keys(map).length || rest.length) this.formError.set(rest[0] ?? e.message);
    }
}