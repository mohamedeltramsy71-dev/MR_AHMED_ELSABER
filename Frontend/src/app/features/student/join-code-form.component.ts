import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, output, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { EnrollResultDto } from '../../core/api/models';
import { ToastService } from '../../core/services/toast.service';
import { toApiError } from '../../core/utils/error-mapper';

function attemptsText(n: number): string {
    return n === 1 ? 'محاولة واحدة' : n === 2 ? 'محاولتان' : `${n} محاولات`;
}

/** حقل كود الدخول: بينضم لكورس معيّن لو courseId موجود، وإلا بيحدد السيرفر الكورس من الكود */
@Component({
    selector: 'app-join-code-form',
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './join-code-form.component.html',
    styleUrl: './join-code-form.component.scss',
})
export class JoinCodeFormComponent {
    private readonly http = inject(HttpClient);
    private readonly toast = inject(ToastService);

    readonly courseId = input<number | null>(null);
    readonly joined = output<EnrollResultDto>();

    protected readonly code = signal('');
    protected readonly submitted = signal(false);
    protected readonly busy = signal(false);
    protected readonly error = signal<string | null>(null);
    protected readonly lockLeft = signal(0);

    private timer: ReturnType<typeof setInterval> | null = null;
    private readonly raw = computed(() => this.code().replace('-', ''));

    protected readonly locked = computed(() => this.lockLeft() > 0);
    protected readonly countdown = computed(() => {
        const s = this.lockLeft();
        return `${String(Math.floor(s / 60)).padStart(2, '0')}:${String(s % 60).padStart(2, '0')}`;
    });

    protected readonly fieldError = computed(() => {
        if (this.error()) return this.error();
        if (this.submitted() && this.raw().length !== 8) return 'كود الدخول مكوّن من 8 أحرف وأرقام';
        return null;
    });

    constructor() {
        inject(DestroyRef).onDestroy(() => this.stopTimer());
    }

    /** بيرتّب الكود لوحده: حروف كبيرة وشرطة بعد أول 4 */
    protected onInput(event: Event): void {
        const el = event.target as HTMLInputElement;
        const raw = el.value.toUpperCase().replace(/[^A-Z0-9]/g, '').slice(0, 8);
        const formatted = raw.length > 4 ? `${raw.slice(0, 4)}-${raw.slice(4)}` : raw;
        el.value = formatted;
        this.code.set(formatted);
        if (!this.locked()) this.error.set(null);
    }

    protected submit(): void {
        if (this.busy() || this.locked()) return;
        this.submitted.set(true);
        this.error.set(null);
        if (this.raw().length !== 8) return;

        const id = this.courseId();
        const url = id ? `/api/student/courses/${id}/enroll` : '/api/student/courses/join';

        this.busy.set(true);
        this.http
            .post<EnrollResultDto>(url, { accessCode: this.raw() })
            .pipe(finalize(() => this.busy.set(false)))
            .subscribe({
                next: (res) => {
                    this.toast.success(res.alreadyEnrolled ? 'أنت مسجّل في هذا الكورس بالفعل' : 'تم الانضمام للكورس بنجاح');
                    this.joined.emit(res);
                },
                error: (err) => this.showError(err),
            });
    }

    private showError(err: unknown): void {
        const e = toApiError(err);

        if (e.retryAfterSeconds) {
            this.startLock(e.retryAfterSeconds);
            this.error.set('تم إيقاف إدخال الكود مؤقتًا بسبب محاولات خاطئة كثيرة.');
            return;
        }
        if (e.code === 'INVALID_ACCESS_CODE') {
            this.error.set(
                e.attemptsLeft != null
                    ? `كود الدخول غير صحيح. باقي لك ${attemptsText(e.attemptsLeft)}.`
                    : 'كود الدخول غير صحيح.',
            );
            return;
        }
        this.error.set(e.errors?.['accessCode']?.[0] ?? e.message);
    }

    private startLock(seconds: number): void {
        this.stopTimer();
        this.lockLeft.set(Math.max(1, Math.ceil(seconds)));
        this.timer = setInterval(() => {
            this.lockLeft.update((v) => v - 1);
            if (this.lockLeft() <= 0) {
                this.stopTimer();
                this.error.set(null);
            }
        }, 1000);
    }

    private stopTimer(): void {
        if (this.timer) clearInterval(this.timer);
        this.timer = null;
    }
}