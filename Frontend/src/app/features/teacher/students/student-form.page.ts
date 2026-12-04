import { DOCUMENT } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Dialog } from 'primeng/dialog';
import { finalize } from 'rxjs';
import {
    CreateStudentRequest, LevelDto, StudentDetailsDto, StudentListItemDto, UpdateStudentRequest,
} from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { suggestEmail } from '../../../core/utils/email-typos';
import { toApiError } from '../../../core/utils/error-mapper';
import { applyServerErrors } from '../../../core/utils/form-errors';
import { generatePassword, passwordRuleStates, passwordValidator } from '../../../core/utils/password.utils';

type Field = 'fullName' | 'userName' | 'email' | 'phone' | 'levelId' | 'password';

const noBlank = (c: AbstractControl): ValidationErrors | null =>
    String(c.value ?? '').trim() ? null : { blank: true };

const emailFormat = (c: AbstractControl): ValidationErrors | null => {
    const v = String(c.value ?? '').trim();
    return !v || /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(v) ? null : { format: true };
};

const noTypo = (c: AbstractControl): ValidationErrors | null =>
    suggestEmail(c.value) ? { typo: true } : null;

interface Created {
    fullName: string;
    userName: string;
    password: string;
    levelName: string;
    welcomeQueued: boolean;
}

@Component({
    selector: 'app-student-form-page',
    imports: [ReactiveFormsModule, RouterLink, Dialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './student-form.page.html',
    styleUrl: './student-form.page.scss',
})
export class StudentFormPage {
    private readonly http = inject(HttpClient);
    private readonly fb = inject(FormBuilder);
    private readonly router = inject(Router);
    private readonly toast = inject(ToastService);
    private readonly doc = inject(DOCUMENT);

    protected readonly studentId = Number(inject(ActivatedRoute).snapshot.paramMap.get('id')) || null;
    protected readonly isEdit = this.studentId !== null;

    protected readonly loading = signal(true);
    protected readonly failed = signal<string | null>(null);
    protected readonly saving = signal(false);
    protected readonly formError = signal<string | null>(null);
    protected readonly levels = signal<LevelDto[]>([]);
    protected readonly levelName = signal('');
    protected readonly pwdVisible = signal(false);
    protected readonly created = signal<Created | null>(null);

    protected readonly form = this.fb.nonNullable.group({
        fullName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(150), noBlank]],
        userName: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(50), Validators.pattern(/^[A-Za-z0-9._-]+$/)]],
        email: ['', [Validators.required, Validators.maxLength(256), emailFormat, noTypo]],
        phone: ['', [Validators.pattern(/^[0-9+]{7,20}$/)]],
        levelId: [null as number | null, [Validators.required]],
        password: ['', [Validators.required, passwordValidator]],
        sendWelcomeEmail: [true],
    });

    // أي تغيير في النموذج (حتى setErrors) يعيد رسم رسائل الأخطاء
    private readonly formEvents = toSignal(this.form.events, { initialValue: null });
    private readonly emailValue = toSignal(this.form.controls.email.valueChanges, { initialValue: '' });
    private readonly pwdValue = toSignal(this.form.controls.password.valueChanges, { initialValue: '' });

    protected readonly emailSuggestion = computed(() => suggestEmail(this.emailValue()));
    protected readonly pwdRules = computed(() => passwordRuleStates(this.pwdValue()));
    protected readonly activeLevels = computed(() => this.levels().filter((l) => l.isActive));

    constructor() {
        if (this.isEdit) {
            this.form.controls.userName.disable();
            this.form.controls.levelId.disable();
            this.form.controls.password.disable();
            this.loadStudent();
        } else {
            this.http.get<LevelDto[]>('/api/levels').subscribe({
                next: (l) => {
                    this.levels.set(l ?? []);
                    this.loading.set(false);
                },
                error: () => this.failed.set('تعذّر تحميل المستويات'),
            });
        }
    }

    protected loadStudent(): void {
        this.loading.set(true);
        this.failed.set(null);
        this.http.get<StudentDetailsDto>(`/api/students/${this.studentId}`).subscribe({
            next: (s) => {
                this.form.patchValue({
                    fullName: s.fullName ?? '',
                    userName: s.userName ?? '',
                    email: s.email ?? '',
                    phone: s.phone ?? '',
                    levelId: s.levelId ?? null,
                });
                this.levelName.set(s.levelName ?? '—');
                this.loading.set(false);
            },
            error: (err) => this.failed.set(toApiError(err).message),
        });
    }

    protected retry(): void {
        if (this.isEdit) this.loadStudent();
        else this.doc.defaultView?.location.reload();
    }

    protected errorOf(name: Field): string | null {
        this.formEvents(); // تبعية للـ OnPush
        const c = this.form.controls[name];
        if (!c.errors) return null;
        if (c.errors['server']) return c.errors['server'];
        if (!c.touched && !(name === 'email' && c.errors['typo'] && c.dirty)) return null;

        const e = c.errors;
        switch (name) {
            case 'fullName':
                return e['required'] || e['blank'] ? 'الاسم الكامل مطلوب'
                    : e['minlength'] ? 'الاسم قصير جدًا (حرفان على الأقل)' : 'الحد الأقصى 150 حرفًا';
            case 'userName':
                return e['required'] ? 'اسم المستخدم مطلوب'
                    : e['minlength'] ? 'اسم المستخدم 3 أحرف على الأقل'
                        : e['pattern'] ? 'حروف إنجليزية وأرقام و . _ - فقط' : 'الحد الأقصى 50 حرفًا';
            case 'email':
                return e['required'] ? 'البريد الإلكتروني مطلوب'
                    : e['typo'] ? 'صيغة البريد تبدو غير دقيقة'
                        : e['format'] ? 'صيغة البريد الإلكتروني غير صحيحة' : 'الحد الأقصى 256 حرفًا';
            case 'phone':
                return 'أرقام و + فقط، من 7 إلى 20 رقمًا';
            case 'levelId':
                return 'اختر المستوى';
            case 'password':
                return e['required'] ? 'كلمة المرور مطلوبة' : 'كلمة المرور لا تحقق الشروط';
        }
    }

    protected fixEmail(): void {
        const fixed = this.emailSuggestion();
        if (!fixed) return;
        this.form.controls.email.setValue(fixed);
        this.form.controls.email.markAsTouched();
    }

    protected generate(): void {
        this.form.controls.password.setValue(generatePassword());
        this.form.controls.password.markAsTouched();
        this.pwdVisible.set(true);
    }

    protected async copyPassword(): Promise<void> {
        const v = this.form.controls.password.value;
        if (!v) return;
        await this.copy(v, 'تم نسخ كلمة المرور');
    }

    protected async copyCredentials(): Promise<void> {
        const c = this.created();
        if (!c) return;
        const loginUrl = `${this.doc.location.origin}/login`;
        await this.copy(
            `اسم المستخدم: ${c.userName}\nكلمة المرور: ${c.password}\nرابط الدخول: ${loginUrl}`,
            'تم نسخ بيانات الدخول',
        );
    }

    private async copy(text: string, okMessage: string): Promise<void> {
        try {
            await navigator.clipboard.writeText(text);
            this.toast.success(okMessage);
        } catch {
            this.toast.error('تعذّر النسخ، انسخها يدويًا');
        }
    }

    protected save(): void {
        this.formError.set(null);
        this.form.markAllAsTouched();
        if (this.form.invalid || this.saving()) return;

        const v = this.form.getRawValue();
        this.saving.set(true);

        if (this.isEdit) {
            const body: UpdateStudentRequest = {
                fullName: v.fullName.trim(),
                email: v.email.trim(),
                phone: v.phone.trim() || null,
            };
            this.http
                .put<StudentListItemDto>(`/api/students/${this.studentId}`, body)
                .pipe(finalize(() => this.saving.set(false)))
                .subscribe({
                    next: () => {
                        this.toast.success('تم حفظ التعديلات');
                        void this.router.navigateByUrl('/teacher/students');
                    },
                    error: (err) => this.handleError(err),
                });
            return;
        }

        const body: CreateStudentRequest = {
            fullName: v.fullName.trim(),
            userName: v.userName.trim(),
            email: v.email.trim(),
            phone: v.phone.trim() || null,
            password: v.password,
            levelId: v.levelId!,
            sendWelcomeEmail: v.sendWelcomeEmail,
        };
        this.http
            .post<StudentListItemDto>('/api/students', body)
            .pipe(finalize(() => this.saving.set(false)))
            .subscribe({
                next: (s) =>
                    this.created.set({
                        fullName: s.fullName ?? body.fullName ?? '',
                        userName: s.userName ?? body.userName?.toLowerCase() ?? '',
                        password: v.password,
                        levelName: s.levelName ?? this.levels().find((l) => l.id === v.levelId)?.name ?? '',
                        welcomeQueued: v.sendWelcomeEmail,
                    }),
                error: (err) => this.handleError(err),
            });
    }

    private handleError(err: unknown): void {
        const e = toApiError(err);
        if (e.code === 'USERNAME_TAKEN') {
            const c = this.form.controls.userName;
            c.setErrors({ server: 'اسم المستخدم مستخدم بالفعل' });
            c.markAsTouched();
            return;
        }
        const rest = applyServerErrors(this.form, e.errors);
        if (e.errors && rest.length === 0) return;
        this.formError.set(rest[0] ?? e.message);
    }

    // ===== بعد النجاح =====
    protected addAnother(): void {
        const keep = this.form.controls.levelId.value;
        const welcome = this.form.controls.sendWelcomeEmail.value;
        this.created.set(null);
        this.form.reset({
            fullName: '', userName: '', email: '', phone: '', password: '',
            levelId: keep, sendWelcomeEmail: welcome,
        });
        this.pwdVisible.set(false);
        this.doc.defaultView?.scrollTo({ top: 0, behavior: 'smooth' });
    }

    protected toList(): void {
        this.created.set(null);
        void this.router.navigateByUrl('/teacher/students');
    }
}