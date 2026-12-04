import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { homeFor } from '../../core/auth/roles';
import { toApiError } from '../../core/utils/error-mapper';

@Component({
    selector: 'app-login-page',
    imports: [ReactiveFormsModule, ButtonModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './login.page.html',
    styleUrl: './login.page.scss',
})
export class LoginPage {
    private readonly fb = inject(FormBuilder);
    private readonly auth = inject(AuthService);
    private readonly router = inject(Router);

    protected readonly showPassword = signal(false);
    protected readonly loading = signal(false);
    protected readonly errorMessage = signal<string | null>(null);

    protected readonly form = this.fb.nonNullable.group({
        userName: ['', [Validators.required]],
        password: ['', [Validators.required]],
    });

    protected readonly features = [
        { icon: 'pi-shield', label: 'أمان عالٍ وموثوقية' },
        { icon: 'pi-bolt', label: 'سهولة في الاستخدام' },
        { icon: 'pi-chart-bar', label: 'متابعة دقيقة للتقدّم' },
    ];

    protected togglePassword(): void {
        this.showPassword.update((v) => !v);
    }

    protected isInvalid(name: 'userName' | 'password'): boolean {
        const c = this.form.controls[name];
        return c.invalid && c.touched;
    }

    protected submit(): void {
        this.errorMessage.set(null);
        this.form.markAllAsTouched();
        if (this.form.invalid || this.loading()) return;

        this.loading.set(true);
        const { userName, password } = this.form.getRawValue();

        this.auth
            .login(userName.trim(), password)
            .pipe(finalize(() => this.loading.set(false)))
            .subscribe({
                next: (res) => {
                    const user = res.user;
                    void this.router.navigateByUrl(
                        user?.mustChangePassword ? '/change-password' : homeFor(user?.role),
                    );
                },
                error: (err) => {
                    const e = toApiError(err);
                    const wait = e.retryAfterSeconds
                        ? ` (حاول بعد ${Math.ceil(e.retryAfterSeconds / 60)} دقيقة)`
                        : '';
                    this.errorMessage.set(e.message + wait);
                },
            });
    }
}