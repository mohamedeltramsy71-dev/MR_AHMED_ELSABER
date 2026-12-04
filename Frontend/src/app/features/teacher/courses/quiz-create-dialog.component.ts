import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { Dialog } from 'primeng/dialog';
import { finalize } from 'rxjs';
import { QuizDto, SectionDto, UpsertQuizRequest } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { toApiError } from '../../../core/utils/error-mapper';
import { applyServerErrors } from '../../../core/utils/form-errors';

type Field = 'title' | 'description' | 'passingPercent' | 'timeLimitMinutes' | 'maxAttempts';

const noBlank = (c: AbstractControl): ValidationErrors | null =>
    String(c.value ?? '').trim() ? null : { blank: true };

/** فاضي أو رقم صحيح أكبر من صفر */
const optionalPositive = (c: AbstractControl): ValidationErrors | null => {
    const v = c.value;
    if (v === null || v === undefined || v === '') return null;
    return Number.isInteger(Number(v)) && Number(v) > 0 ? null : { positive: true };
};

@Component({
    selector: 'app-quiz-create-dialog',
    imports: [ReactiveFormsModule, Dialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './quiz-create-dialog.component.html',
    styleUrl: './quiz-create-dialog.component.scss',
})
export class QuizCreateDialogComponent {
    private readonly http = inject(HttpClient);
    private readonly fb = inject(FormBuilder);
    private readonly toast = inject(ToastService);

    readonly courseId = input.required<number>();
    readonly sections = input<SectionDto[]>([]);
    readonly closed = output<void>();
    readonly created = output<QuizDto>();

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

    protected errorOf(name: Field): string | null {
        this.formEvents(); // تبعية للـ OnPush
        const c = this.form.controls[name];
        if (!c.errors) return null;
        if (c.errors['server']) return c.errors['server'];
        if (!c.touched) return null;

        switch (name) {
            case 'title':
                return c.errors['required'] || c.errors['blank'] ? 'عنوان الاختبار مطلوب' : 'الحد الأقصى 200 حرف';
            case 'description':
                return 'الحد الأقصى 1000 حرف';
            case 'passingPercent':
                return c.errors['required'] ? 'نسبة النجاح مطلوبة' : 'أدخل رقمًا صحيحًا من 1 إلى 100';
            case 'timeLimitMinutes':
            case 'maxAttempts':
                return 'أدخل رقمًا صحيحًا أكبر من صفر، أو اتركه فاضيًا';
        }
    }

    protected save(): void {
        this.formError.set(null);
        this.form.markAllAsTouched();
        if (this.form.invalid || this.saving()) return;

        const v = this.form.getRawValue();
        const body: UpsertQuizRequest = {
            title: v.title.trim(),
            description: v.description.trim() || null,
            sectionId: v.sectionId,
            passingPercent: Number(v.passingPercent),
            timeLimitMinutes: v.timeLimitMinutes === null || v.timeLimitMinutes === ('' as unknown) ? null : Number(v.timeLimitMinutes),
            maxAttempts: v.maxAttempts === null || v.maxAttempts === ('' as unknown) ? null : Number(v.maxAttempts),
            shuffleQuestions: v.shuffleQuestions,
            showCorrectAnswers: v.showCorrectAnswers,
            isRequiredForCertificate: v.isRequiredForCertificate,
        };

        this.saving.set(true);
        this.http
            .post<QuizDto>(`/api/courses/${this.courseId()}/quizzes`, body)
            .pipe(finalize(() => this.saving.set(false)))
            .subscribe({
                next: (quiz) => {
                    this.toast.success('تم إنشاء الاختبار');
                    this.created.emit(quiz);
                    this.closed.emit();
                },
                error: (err) => {
                    const e = toApiError(err);
                    const rest = applyServerErrors(this.form, e.errors);
                    if (e.errors && rest.length === 0) return;
                    this.formError.set(rest[0] ?? e.message);
                },
            });
    }
}