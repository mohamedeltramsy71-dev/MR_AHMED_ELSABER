import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { ProfileDto, UpdateProfileRequest } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { ToastService } from '../../core/services/toast.service';
import { cairoDate } from '../../core/utils/date.utils';
import { toApiError } from '../../core/utils/error-mapper';
import { applyServerErrors } from '../../core/utils/form-errors';

type Field = 'fullName' | 'email' | 'phone';

const noBlank = (c: AbstractControl): ValidationErrors | null => (String(c.value ?? '').trim() ? null : { blank: true });
const emailFormat = (c: AbstractControl): ValidationErrors | null => {
    const v = String(c.value ?? '').trim();
    return !v || /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(v) ? null : { format: true };
};

@Component({
    selector: 'app-profile-page',
    imports: [ReactiveFormsModule, RouterLink],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './profile.page.html',
    styleUrl: './profile.page.scss',
})
export class ProfilePage {
    private readonly http = inject(HttpClient);
    private readonly fb = inject(FormBuilder);
    private readonly toast = inject(ToastService);
    private readonly auth = inject(AuthService);

    protected readonly profile = signal<ProfileDto | null>(null);
    protected readonly loading = signal(true);
    protected readonly error = signal<string | null>(null);
    protected readonly saving = signal(false);
    protected readonly formError = signal<string | null>(null);
    protected readonly uploading = signal(false);
    protected readonly avatarVersion = signal(0);
    protected readonly avatarBroken = signal(false);

    protected readonly isTeacher = computed(() => this.profile()?.role === 'Teacher');
    protected readonly initial = computed(() => (this.profile()?.fullName ?? '').trim().charAt(0) || '؟');
    protected readonly avatarSrc = computed(() => {
        const url = this.profile()?.avatarUrl;
        if (!url) return null;
        const v = this.avatarVersion();
        return v ? `${url}${url.includes('?') ? '&' : '?'}v=${v}` : url;
    });

    protected readonly form = this.fb.nonNullable.group({
        fullName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(150), noBlank]],
        email: ['', [Validators.required, Validators.maxLength(256), emailFormat]],
        phone: ['', [Validators.pattern(/^[0-9+]{7,20}$/)]],
    });
    private readonly formEvents = toSignal(this.form.events, { initialValue: null });

    constructor() {
        this.load();
    }

    protected load(): void {
        this.loading.set(true);
        this.error.set(null);
        this.http.get<ProfileDto>('/api/profile').subscribe({
            next: (p) => {
                this.profile.set(p);
                this.fill(p);
                this.loading.set(false);
            },
            error: (err) => {
                this.error.set(toApiError(err).message);
                this.loading.set(false);
            },
        });
    }

    private fill(p: ProfileDto): void {
        this.form.reset({ fullName: p.fullName ?? '', email: p.email ?? '', phone: p.phone ?? '' });
        // البريد قابل للتعديل للمدرس فقط
        if (p.role === 'Teacher') this.form.controls.email.enable();
        else this.form.controls.email.disable();
        this.formError.set(null);
    }

    protected discard(): void {
        const p = this.profile();
        if (p) this.fill(p);
    }

    protected date(iso: string | null | undefined): string { return cairoDate(iso); }

    protected errorOf(name: Field): string | null {
        this.formEvents(); // تبعية للـ OnPush
        const c = this.form.controls[name];
        if (!c.errors) return null;
        if (c.errors['server']) return c.errors['server'];
        if (!c.touched) return null;
        switch (name) {
            case 'fullName': return c.errors['required'] || c.errors['blank'] ? 'الاسم مطلوب' : c.errors['minlength'] ? 'الاسم قصير جدًا' : 'الحد الأقصى 150 حرفًا';
            case 'email': return c.errors['required'] ? 'البريد الإلكتروني مطلوب' : c.errors['format'] ? 'صيغة البريد غير صحيحة' : 'الحد الأقصى 256 حرفًا';
            case 'phone': return 'أرقام و + فقط، من 7 إلى 20 رقمًا';
        }
    }

    protected save(): void {
        this.formError.set(null);
        this.form.markAllAsTouched();
        if (this.form.invalid || this.saving() || !this.form.dirty) return;

        const v = this.form.getRawValue();
        const body: UpdateProfileRequest = { fullName: v.fullName.trim(), phone: v.phone.trim() || null, email: v.email.trim() };

        this.saving.set(true);
        this.http
            .put<ProfileDto>('/api/profile', body)
            .pipe(finalize(() => this.saving.set(false)))
            .subscribe({
                next: (p) => {
                    this.profile.set(p);
                    this.fill(p);
                    this.auth.patchUser({ fullName: p.fullName });
                    this.toast.success('تم حفظ التعديلات');
                },
                error: (err) => {
                    const e = toApiError(err);
                    const rest = applyServerErrors(this.form, e.errors);
                    if (e.errors && rest.length === 0) return;
                    this.formError.set(rest[0] ?? e.message);
                },
            });
    }

    protected onAvatar(event: Event): void {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        input.value = '';
        if (!file || this.uploading()) return;

        if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type)) {
            this.toast.error('نوع الملف غير مسموح، اختر صورة jpg أو png أو webp');
            return;
        }
        if (file.size > 1_048_576) {
            this.toast.error('حجم الصورة أكبر من 1 ميجا');
            return;
        }

        const body = new FormData();
        body.append('file', file);
        this.uploading.set(true);
        this.http
            .post<{ avatarUrl?: string }>('/api/profile/avatar', body)
            .pipe(finalize(() => this.uploading.set(false)))
            .subscribe({
                next: (r) => {
                    const url = r.avatarUrl ?? this.profile()?.avatarUrl ?? null;
                    this.profile.update((p) => (p ? { ...p, avatarUrl: url } : p));
                    this.auth.patchUser({ avatarUrl: url });
                    this.avatarVersion.set(Date.now());
                    this.avatarBroken.set(false);
                    this.toast.success('تم تغيير الصورة');
                },
                error: (err) => this.toast.error(toApiError(err).message),
            });
    }
}