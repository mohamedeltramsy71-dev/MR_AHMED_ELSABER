import { CdkDrag, CdkDragDrop, CdkDragHandle, CdkDropList } from '@angular/cdk/drag-drop';
import { DecimalPipe } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Dialog } from 'primeng/dialog';
import { finalize } from 'rxjs';
import {
    OptionDto, QuestionDto, QuizAttemptsReportDto, QuizDto, SectionDto, UpsertQuizRequest, CourseDetailsDto,
} from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { toApiError } from '../../../core/utils/error-mapper';
import { applyServerErrors } from '../../../core/utils/form-errors';
import { QuestionDialogComponent } from './question-dialog.component';

type Field = 'title' | 'description' | 'passingPercent' | 'timeLimitMinutes' | 'maxAttempts';

const bySort = (a: { sortOrder?: number }, b: { sortOrder?: number }) => (a.sortOrder ?? 0) - (b.sortOrder ?? 0);

function move<T>(list: readonly T[], from: number, to: number): T[] {
    const copy = [...list];
    const [item] = copy.splice(from, 1);
    copy.splice(to, 0, item);
    return copy;
}

const noBlank = (c: AbstractControl): ValidationErrors | null =>
    String(c.value ?? '').trim() ? null : { blank: true };

const optionalPositive = (c: AbstractControl): ValidationErrors | null => {
    const v = c.value;
    if (v === null || v === undefined || v === '') return null;
    return Number.isInteger(Number(v)) && Number(v) > 0 ? null : { positive: true };
};

const TYPE_LABEL: Record<string, string> = {
    SingleChoice: 'اختيار واحد',
    MultipleChoice: 'اختيار متعدد',
    TrueFalse: 'صح وخطأ',
};

@Component({
    selector: 'app-quiz-editor-page',
    imports: [
        ReactiveFormsModule, RouterLink, DecimalPipe, Dialog, CdkDropList, CdkDrag, CdkDragHandle, QuestionDialogComponent,
    ],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './quiz-editor.page.html',
    styleUrl: './quiz-editor.page.scss',
})
export class QuizEditorPage {
    private readonly http = inject(HttpClient);
    private readonly fb = inject(FormBuilder);
    private readonly toast = inject(ToastService);
    private readonly id = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

    protected readonly quiz = signal<QuizDto | null>(null);
    protected readonly questions = signal<QuestionDto[]>([]);
    protected readonly sections = signal<SectionDto[]>([]);
    protected readonly attempts = signal<number | null>(null);
    protected readonly loading = signal(true);
    protected readonly error = signal<{ message: string; notFound: boolean } | null>(null);

    protected readonly hasAttempts = computed(() => !!this.quiz()?.hasAttempts);
    protected readonly totalPoints = computed(() => this.questions().reduce((s, q) => s + (q.points ?? 0), 0));

    // ===== الإعدادات =====
    protected readonly settingsOpen = signal(false);
    protected readonly saving = signal(false);
    protected readonly formError = signal<string | null>(null);

    protected readonly form = this.fb.group({
        title: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(200), noBlank]),
        description: this.fb.nonNullable.control('', [Validators.maxLength(1000)]),
        sectionId: this.fb.control<number | null>(null),
        passingPercent: this.fb.control<number | null>(60, [
            Validators.required, Validators.min(1), Validators.max(100),
            (c: AbstractControl) => (Number.isInteger(Number(c.value)) ? null : { integer: true }),
        ]),
        timeLimitMinutes: this.fb.control<number | null>(null, [optionalPositive]),
        maxAttempts: this.fb.control<number | null>(null, [optionalPositive]),
        shuffleQuestions: this.fb.nonNullable.control(false),
        showCorrectAnswers: this.fb.nonNullable.control(true),
        isRequiredForCertificate: this.fb.nonNullable.control(true),
    });

    // أي تغيير في النموذج (حتى setErrors) يعيد رسم رسائل الأخطاء
    private readonly formEvents = toSignal(this.form.events, { initialValue: null });

    protected readonly sectionOptions = computed(() => {
        const list = this.sections().map((s) => ({ id: s.id!, title: s.title ?? '—' }));
        const cur = this.quiz()?.sectionId;
        if (cur != null && !list.some((s) => s.id === cur)) list.unshift({ id: cur, title: 'القسم الحالي' });
        return list;
    });

    // ===== الأسئلة =====
    protected readonly reorderMode = signal(false);
    protected readonly reorderBusy = signal(false);
    protected readonly dlg = signal<{ question: QuestionDto | null; number: number } | null>(null);
    protected readonly delTarget = signal<QuestionDto | null>(null);
    protected readonly delBusy = signal(false);

    // ===== النشر =====
    protected readonly publishBusy = signal(false);
    protected readonly blockedOpen = signal(false);

    constructor() {
        this.load();
    }

    protected load(silent = false): void {
        if (!silent) {
            this.loading.set(true);
            this.error.set(null);
        }
        this.http.get<QuizDto>(`/api/quizzes/${this.id}`).subscribe({
            next: (q) => {
                this.quiz.set(q);
                this.questions.set(
                    [...(q.questions ?? [])].sort(bySort).map((x) => ({ ...x, options: [...(x.options ?? [])].sort(bySort) })),
                );
                this.resetForm();
                this.loading.set(false);
                if (!silent) this.loadSections(q.courseId!);
                if (q.hasAttempts) this.loadAttempts();
            },
            error: (err: unknown) => {
                if (silent) {
                    this.toast.error('تعذّر تحديث الاختبار');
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

    private loadSections(courseId: number): void {
        this.http.get<CourseDetailsDto>(`/api/courses/${courseId}`).subscribe({
            next: (c) => this.sections.set([...(c.sections ?? [])].sort(bySort)),
            error: () => undefined,
        });
    }

    private loadAttempts(): void {
        this.http
            .get<QuizAttemptsReportDto>(`/api/quizzes/${this.id}/attempts`, { params: { page: 1, pageSize: 1 } })
            .subscribe({
                next: (r) => this.attempts.set(r.summary?.attemptsCount ?? null),
                error: () => undefined,
            });
    }

    private resetForm(): void {
        const q = this.quiz();
        if (!q) return;
        this.form.reset({
            title: q.title ?? '',
            description: q.description ?? '',
            sectionId: q.sectionId ?? null,
            passingPercent: q.passingPercent ?? 60,
            timeLimitMinutes: q.timeLimitMinutes ?? null,
            maxAttempts: q.maxAttempts ?? null,
            shuffleQuestions: !!q.shuffleQuestions,
            showCorrectAnswers: !!q.showCorrectAnswers,
            isRequiredForCertificate: !!q.isRequiredForCertificate,
        });
    }

    protected discard(): void {
        this.formError.set(null);
        this.resetForm();
    }

    protected errorOf(name: Field): string | null {
        this.formEvents(); // تبعية للـ OnPush
        const c = this.form.controls[name];
        if (!c.errors) return null;
        if (c.errors['server']) return c.errors['server'];
        if (!c.touched) return null;

        switch (name) {
            case 'title': return c.errors['required'] || c.errors['blank'] ? 'عنوان الاختبار مطلوب' : 'الحد الأقصى 200 حرف';
            case 'description': return 'الحد الأقصى 1000 حرف';
            case 'passingPercent': return c.errors['required'] ? 'نسبة النجاح مطلوبة' : 'أدخل رقمًا صحيحًا من 1 إلى 100';
            default: return 'أدخل رقمًا صحيحًا أكبر من صفر، أو اتركه فاضيًا';
        }
    }

    protected saveSettings(): void {
        this.formError.set(null);
        this.form.markAllAsTouched();
        if (this.form.invalid || this.saving() || !this.form.dirty) return;

        const v = this.form.getRawValue();
        const num = (x: number | null) => (x === null || (x as unknown) === '' ? null : Number(x));
        const body: UpsertQuizRequest = {
            title: v.title.trim(),
            description: v.description.trim() || null,
            sectionId: v.sectionId,
            passingPercent: Number(v.passingPercent),
            timeLimitMinutes: num(v.timeLimitMinutes),
            maxAttempts: num(v.maxAttempts),
            shuffleQuestions: v.shuffleQuestions,
            showCorrectAnswers: v.showCorrectAnswers,
            isRequiredForCertificate: v.isRequiredForCertificate,
        };

        this.saving.set(true);
        this.http
            .put<QuizDto>(`/api/quizzes/${this.id}`, body)
            .pipe(finalize(() => this.saving.set(false)))
            .subscribe({
                next: (res) => {
                    this.quiz.update((q) => (q ? { ...q, ...res, questions: q.questions } : res));
                    this.resetForm();
                    this.toast.success('تم حفظ إعدادات الاختبار');
                },
                error: (err) => {
                    const e = toApiError(err);
                    const rest = applyServerErrors(this.form, e.errors);
                    if (e.errors && rest.length === 0) return;
                    this.formError.set(rest[0] ?? e.message);
                },
            });
    }

    // ===== الأسئلة =====
    protected openQuestion(q: QuestionDto | null, index: number): void {
        this.dlg.set({ question: q, number: index + 1 });
    }

    protected onSaved(q: QuestionDto): void {
        const saved = { ...q, options: [...(q.options ?? [])].sort(bySort) };
        this.questions.update((list) =>
            list.some((x) => x.id === saved.id) ? list.map((x) => (x.id === saved.id ? saved : x)) : [...list, saved],
        );
        this.toast.success('تم حفظ السؤال');
    }

    protected confirmDelete(): void {
        const q = this.delTarget();
        if (!q || this.delBusy()) return;
        this.delBusy.set(true);
        this.http
            .delete<void>(`/api/questions/${q.id}`)
            .pipe(finalize(() => this.delBusy.set(false)))
            .subscribe({
                next: () => {
                    this.questions.update((l) => l.filter((x) => x.id !== q.id));
                    this.delTarget.set(null);
                    this.toast.success('تم حذف السؤال');
                },
                error: (err) => {
                    this.delTarget.set(null);
                    this.toast.error(toApiError(err).message);
                },
            });
    }

    protected dropQuestion(e: CdkDragDrop<unknown>): void {
        if (e.previousIndex !== e.currentIndex) this.reorder(e.previousIndex, e.currentIndex);
    }

    protected moveQuestion(index: number, delta: number): void {
        this.reorder(index, index + delta);
    }

    private reorder(from: number, to: number): void {
        if (this.reorderBusy() || to < 0 || to >= this.questions().length) return;
        const list = move(this.questions(), from, to);
        this.questions.set(list);

        this.reorderBusy.set(true);
        this.http
            .put<void>(`/api/quizzes/${this.id}/questions/reorder`, list.map((q, i) => ({ id: q.id, sortOrder: i + 1 })))
            .pipe(finalize(() => this.reorderBusy.set(false)))
            .subscribe({
                error: (err) => {
                    this.toast.error(toApiError(err).message);
                    this.load(true); // نرجّع آخر ترتيب محفوظ
                },
            });
    }

    // ===== النشر =====
    protected publish(): void {
        if (this.questions().length === 0) {
            this.blockedOpen.set(true);
            return;
        }
        this.setPublished(true);
    }

    protected unpublish(): void {
        this.setPublished(false);
    }

    private setPublished(value: boolean): void {
        if (this.publishBusy()) return;
        this.publishBusy.set(true);
        this.http
            .patch<void>(`/api/quizzes/${this.id}/${value ? 'publish' : 'unpublish'}`, null)
            .pipe(finalize(() => this.publishBusy.set(false)))
            .subscribe({
                next: () => {
                    this.quiz.update((q) => (q ? { ...q, isPublished: value } : q));
                    this.toast.success(value ? 'تم نشر الاختبار' : 'تم إلغاء نشر الاختبار');
                },
                error: (err) => this.toast.error(toApiError(err).message),
            });
    }

    // ===== عرض =====
    protected typeLabel(t: string | undefined): string { return TYPE_LABEL[t ?? ''] ?? '—'; }
    protected opts(q: QuestionDto): OptionDto[] { return q.options ?? []; }
}