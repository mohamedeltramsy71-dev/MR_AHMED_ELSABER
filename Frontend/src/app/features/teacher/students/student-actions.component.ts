import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { Dialog } from 'primeng/dialog';
import { finalize } from 'rxjs';
import { LevelDto } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { toApiError } from '../../../core/utils/error-mapper';
import { generatePassword, passwordRuleStates, passwordValidator } from '../../../core/utils/password.utils';

export interface ActionStudent {
    id: number;
    fullName: string;
    levelId: number | null;
    isActive: boolean;
}

/** نوافذ إجراءات الطالب (مستوى، كلمة مرور، تعطيل، حذف). الصفحة بتفتحها بالدوال العامة. */
@Component({
    selector: 'app-student-actions',
    imports: [ReactiveFormsModule, Dialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './student-actions.component.html',
    styleUrl: './student-actions.component.scss',
})
export class StudentActionsComponent {
    private readonly http = inject(HttpClient);
    private readonly toast = inject(ToastService);

    readonly student = input.required<ActionStudent>();
    readonly levelChanged = output<{ levelId: number; levelName: string | null }>();
    readonly statusChanged = output<boolean>();
    readonly deleted = output<void>();

    // ===== المستوى =====
    protected readonly levelOpen = signal(false);
    protected readonly levelBusy = signal(false);
    protected readonly levels = signal<LevelDto[]>([]);
    protected readonly levelControl = new FormControl<number | null>(null);

    // ===== كلمة المرور =====
    protected readonly pwdOpen = signal(false);
    protected readonly pwdBusy = signal(false);
    protected readonly pwdVisible = signal(false);
    protected readonly pwdError = signal<string | null>(null);
    protected readonly pwdControl = new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, passwordValidator],
    });
    private readonly pwdValue = toSignal(this.pwdControl.valueChanges, { initialValue: '' });
    protected readonly pwdRules = computed(() => passwordRuleStates(this.pwdValue()));

    // ===== التعطيل والحذف =====
    protected readonly disableOpen = signal(false);
    protected readonly statusBusy = signal(false);
    protected readonly deleteOpen = signal(false);
    protected readonly deleteBusy = signal(false);

    // ---------- المستوى ----------
    openLevel(): void {
        this.levelControl.setValue(null);
        this.levelOpen.set(true);
        this.http.get<LevelDto[]>('/api/levels').subscribe({
            next: (l) => {
                this.levels.set(l ?? []);
                if (l?.some((x) => x.id === this.student().levelId)) {
                    this.levelControl.setValue(this.student().levelId);
                }
            },
            error: () => this.toast.error('تعذّر تحميل المستويات'),
        });
    }

    protected canSaveLevel(): boolean {
        const v = this.levelControl.value;
        return v !== null && v !== this.student().levelId;
    }

    protected saveLevel(): void {
        const levelId = this.levelControl.value;
        if (levelId === null || this.levelBusy() || !this.canSaveLevel()) return;

        this.levelBusy.set(true);
        this.http
            .patch<void>(`/api/students/${this.student().id}/level`, { levelId })
            .pipe(finalize(() => this.levelBusy.set(false)))
            .subscribe({
                next: () => {
                    const name = this.levels().find((l) => l.id === levelId)?.name ?? null;
                    this.levelOpen.set(false);
                    this.toast.success('تم تغيير المستوى');
                    this.levelChanged.emit({ levelId, levelName: name });
                },
                error: (err) => this.toast.error(toApiError(err).message),
            });
    }

    // ---------- كلمة المرور ----------
    openPassword(): void {
        this.pwdControl.reset('');
        this.pwdVisible.set(false);
        this.pwdError.set(null);
        this.pwdOpen.set(true);
    }

    protected generate(): void {
        this.pwdControl.setValue(generatePassword());
        this.pwdControl.markAsTouched();
        this.pwdVisible.set(true);
        this.pwdError.set(null);
    }

    protected async copyPassword(): Promise<void> {
        const v = this.pwdControl.value;
        if (!v) return;
        try {
            await navigator.clipboard.writeText(v);
            this.toast.success('تم نسخ كلمة المرور');
        } catch {
            this.toast.error('تعذّر النسخ، انسخها يدويًا');
        }
    }

    protected savePassword(): void {
        if (this.pwdBusy()) return;
        this.pwdControl.markAsTouched();
        this.pwdError.set(null);
        if (this.pwdControl.invalid) return;

        this.pwdBusy.set(true);
        this.http
            .post<void>(`/api/students/${this.student().id}/reset-password`, { newPassword: this.pwdControl.value })
            .pipe(finalize(() => this.pwdBusy.set(false)))
            .subscribe({
                next: () => {
                    this.pwdOpen.set(false);
                    this.toast.success('تمت إعادة تعيين كلمة المرور');
                },
                error: (err) => {
                    const e = toApiError(err);
                    this.pwdError.set(e.errors?.['newPassword']?.[0] ?? e.message);
                },
            });
    }

    // ---------- التعطيل / التفعيل ----------
    askDisable(): void {
        this.disableOpen.set(true);
    }

    enable(): void {
        this.setStatus(true);
    }

    protected confirmDisable(): void {
        this.setStatus(false);
    }

    private setStatus(isActive: boolean): void {
        if (this.statusBusy()) return;
        this.statusBusy.set(true);
        this.http
            .patch<void>(`/api/students/${this.student().id}/status`, { isActive })
            .pipe(finalize(() => this.statusBusy.set(false)))
            .subscribe({
                next: () => {
                    this.disableOpen.set(false);
                    this.toast.success(isActive ? 'تم تفعيل الحساب' : 'تم تعطيل الحساب');
                    this.statusChanged.emit(isActive);
                },
                error: (err) => {
                    this.disableOpen.set(false);
                    this.toast.error(toApiError(err).message);
                },
            });
    }

    // ---------- الحذف ----------
    askDelete(): void {
        this.deleteOpen.set(true);
    }

    protected confirmDelete(): void {
        if (this.deleteBusy()) return;
        this.deleteBusy.set(true);
        this.http
            .delete<void>(`/api/students/${this.student().id}`)
            .pipe(finalize(() => this.deleteBusy.set(false)))
            .subscribe({
                next: () => {
                    this.deleteOpen.set(false);
                    this.toast.success('تم حذف الطالب');
                    this.deleted.emit();
                },
                error: (err) => {
                    this.deleteOpen.set(false);
                    this.toast.error(toApiError(err).message);
                },
            });
    }
}