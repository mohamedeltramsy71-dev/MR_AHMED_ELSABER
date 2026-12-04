import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
    AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators,
} from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { homeFor } from '../../core/auth/roles';
import { toApiError } from '../../core/utils/error-mapper';

type Field = 'currentPassword' | 'newPassword' | 'confirmPassword';

function passwordRules(c: AbstractControl): ValidationErrors | null {
    const v: string = c.value ?? '';
    if (!v) return null; // required بيتكفل بالفاضي
    const ok = v.length >= 8 && v.length <= 64 && /[A-Za-z]/.test(v) && /\d/.test(v);
    return ok ? null : { rules: true };
}

function matchPasswords(group: AbstractControl): ValidationErrors | null {
    const n = group.get('newPassword')?.value;
    const c = group.get('confirmPassword')?.value;
    return n && c && n !== c ? { mismatch: true } : null;
}

@Component({
    selector: 'app-change-password-page',
    imports: [ReactiveFormsModule, ButtonModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './change-password.page.html',
    styleUrls: ['./login.page.scss', './change-password.page.scss'],
})
export class ChangePasswordPage {
    private readonly fb = inject(FormBuilder);
    private readonly auth = inject(AuthService);
    private readonly router = inject(Router);

    protected readonly forced = computed(() => this.auth.user()?.mustChangePassword === true);
    protected readonly loading = signal(false);
    protected readonly errorMessage = signal<string | null>(null);
    protected readonly visible = signal<Record<Field, boolean>>({
        currentPassword: false,
        newPassword: false,
        confirmPassword: false,
    });

    protected readonly form = this.fb.nonNullable.group(
        {
            currentPassword: ['', [Validators.required]],
            newPassword: ['', [Validators.required, passwordRules]],
            confirmPassword: ['', [Validators.required]],
        },
        { validators: matchPasswords },
    );

    private readonly newValue = toSignal(this.form.controls.newPassword.valueChanges, {
        initialValue: '',
    });
    private readonly currentValue = toSignal(this.form.controls.currentPassword.valueChanges, {
        initialValue: '',
    });

    /** شروط الباسورد بتتلوّن وهو بيكتب */
    /** شروط الباسورد: رمادي قبل الكتابة، أخضر لو اتحقق، أحمر لو لسه */
    protected readonly rules = computed(() => {
        const v = this.newValue();
        const state = (ok: boolean): 'idle' | 'ok' | 'bad' =>
            !v ? 'idle' : ok ? 'ok' : 'bad';

        return [
            { label: '8 أحرف على الأقل', state: state(v.length >= 8) },
            { label: 'تحتوي على حرف إنجليزي', state: state(/[A-Za-z]/.test(v)) },
            { label: 'تحتوي على رقم', state: state(/\d/.test(v)) },
        ];
    });

    protected readonly sameAsCurrent = computed(
        () => !!this.newValue() && this.newValue() === this.currentValue(),
    );

    protected readonly features = [
        { icon: 'pi-shield', label: 'أمان عالٍ وموثوقية' },
        { icon: 'pi-bolt', label: 'سهولة في الاستخدام' },
        { icon: 'pi-chart-bar', label: 'متابعة دقيقة للتقدّم' },
    ];

    protected toggle(field: Field): void {
        this.visible.update((v) => ({ ...v, [field]: !v[field] }));
    }

    protected isInvalid(field: Field): boolean {
        const c = this.form.controls[field];
        return c.invalid && c.touched;
    }

    protected showMismatch(): boolean {
        return this.form.hasError('mismatch') && this.form.controls.confirmPassword.touched;
    }

    protected back(): void {
        void this.router.navigateByUrl(homeFor(this.auth.role()));
    }

    protected logout(): void {
        this.auth.logout().subscribe();
    }

    protected submit(): void {
        this.errorMessage.set(null);
        this.form.markAllAsTouched();
        if (this.form.invalid || this.sameAsCurrent() || this.loading()) return;

        this.loading.set(true);
        const { currentPassword, newPassword } = this.form.getRawValue();

        this.auth
            .changePassword(currentPassword, newPassword)
            .pipe(finalize(() => this.loading.set(false)))
            .subscribe({
                next: (res) => void this.router.navigateByUrl(homeFor(res.user?.role)),
                error: (err) => {
                    const e = toApiError(err);
                    const detail = e.errors ? Object.values(e.errors).flat().join('، ') : '';
                    this.errorMessage.set(detail || e.message);
                },
            });
    }
}