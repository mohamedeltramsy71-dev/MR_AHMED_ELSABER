import { DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
    AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators,
} from '@angular/forms';
import { Dialog } from 'primeng/dialog';
import { finalize } from 'rxjs';
import { LevelDto, UpsertLevelRequest } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { toApiError } from '../../../core/utils/error-mapper';

const COLORS = [
    'var(--primary-700)', 'var(--primary-900)', 'var(--primary-400)',
    'var(--primary-600)', 'var(--primary-200)', 'var(--primary-800)',
];

const noBlank = (c: AbstractControl): ValidationErrors | null =>
    String(c.value ?? '').trim() ? null : { blank: true };

@Component({
    selector: 'app-levels-page',
    imports: [ReactiveFormsModule, Dialog, DecimalPipe],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './levels.page.html',
    styleUrl: './levels.page.scss',
})
export class LevelsPage {
    private readonly http = inject(HttpClient);
    private readonly fb = inject(FormBuilder);
    private readonly toast = inject(ToastService);

    protected readonly loading = signal(true);
    protected readonly failed = signal(false);
    private readonly all = signal<LevelDto[]>([]);
    protected readonly showInactive = signal(false);
    protected readonly busyId = signal<number | null>(null);
    protected readonly skeletons = [1, 2, 3];

    // نافذة الإضافة/التعديل
    protected readonly formOpen = signal(false);
    protected readonly editing = signal<LevelDto | null>(null);
    protected readonly saving = signal(false);
    protected readonly serverNameError = signal<string | null>(null);
    protected readonly formError = signal<string | null>(null);

    // نافذة الحذف
    protected readonly deleting = signal<LevelDto | null>(null);
    protected readonly deleteBusy = signal(false);

    protected readonly form = this.fb.nonNullable.group({
        name: ['', [Validators.required, Validators.maxLength(100), noBlank]],
        sortOrder: [1, [Validators.required, Validators.min(0), Validators.max(9999)]],
        isActive: [true],
    });

    private readonly nameValue = toSignal(this.form.controls.name.valueChanges, { initialValue: '' });
    protected readonly nameLength = computed(() => this.nameValue().length);

    // ===== بيانات معروضة =====
    protected readonly sorted = computed(() =>
        [...this.all()].sort(
            (a, b) =>
                (a.sortOrder ?? 0) - (b.sortOrder ?? 0) ||
                (a.name ?? '').localeCompare(b.name ?? '', 'ar'),
        ),
    );

    protected readonly visible = computed(() =>
        this.showInactive() ? this.sorted() : this.sorted().filter((l) => l.isActive),
    );

    protected readonly inactiveCount = computed(() => this.sorted().filter((l) => !l.isActive).length);
    protected readonly totalStudents = computed(() => this.sorted().reduce((s, l) => s + (l.studentsCount ?? 0), 0));
    protected readonly totalCourses = computed(() => this.sorted().reduce((s, l) => s + (l.coursesCount ?? 0), 0));
    protected readonly activeCount = computed(() => this.sorted().filter((l) => l.isActive).length);

    protected readonly distribution = computed(() => {
        const total = this.totalStudents();
        if (!total) return [];
        return this.sorted()
            .map((l, i) => ({ l, i }))
            .filter(({ l }) => (l.studentsCount ?? 0) > 0)
            .map(({ l, i }) => {
                const count = l.studentsCount ?? 0;
                return {
                    name: l.name ?? '—',
                    count,
                    percent: Math.round((count / total) * 100),
                    width: (count / total) * 100,
                    color: COLORS[i % COLORS.length],
                };
            });
    });

    protected readonly nameErrorText = computed(() => {
        const server = this.serverNameError();
        if (server) return server;
        const c = this.form.controls.name;
        if (!c.touched) return null;
        if (c.hasError('required') || c.hasError('blank')) return 'اسم المستوى مطلوب';
        if (c.hasError('maxlength')) return 'الحد الأقصى 100 حرف';
        return null;
    });

    constructor() {
        this.load();
    }

    protected load(): void {
        this.loading.set(true);
        this.failed.set(false);
        this.http
            .get<LevelDto[]>('/api/levels', { params: { includeInactive: true } })
            .subscribe({
                next: (list) => {
                    this.all.set(list ?? []);
                    this.loading.set(false);
                },
                error: () => {
                    this.failed.set(true);
                    this.loading.set(false);
                },
            });
    }

    protected inUse(l: LevelDto): boolean {
        return (l.studentsCount ?? 0) > 0 || (l.coursesCount ?? 0) > 0;
    }

    // ===== إضافة / تعديل =====
    protected openCreate(): void {
        const next = Math.max(0, ...this.all().map((l) => l.sortOrder ?? 0)) + 1;
        this.editing.set(null);
        this.resetErrors();
        this.form.reset({ name: '', sortOrder: next, isActive: true });
        this.formOpen.set(true);
    }

    protected openEdit(l: LevelDto): void {
        this.editing.set(l);
        this.resetErrors();
        this.form.reset({ name: l.name ?? '', sortOrder: l.sortOrder ?? 0, isActive: l.isActive ?? true });
        this.formOpen.set(true);
    }

    protected save(): void {
        this.resetErrors();
        this.form.markAllAsTouched();
        if (this.form.invalid || this.saving()) return;

        const v = this.form.getRawValue();
        const body: UpsertLevelRequest = { name: v.name.trim(), sortOrder: v.sortOrder, isActive: v.isActive };
        const current = this.editing();

        const request$ = current
            ? this.http.put<LevelDto>(`/api/levels/${current.id}`, body)
            : this.http.post<LevelDto>('/api/levels', body);

        this.saving.set(true);
        request$.pipe(finalize(() => this.saving.set(false))).subscribe({
            next: (res) => {
                const saved: LevelDto = {
                    studentsCount: current?.studentsCount ?? 0,
                    coursesCount: current?.coursesCount ?? 0,
                    ...res,
                };
                this.all.update((list) =>
                    current ? list.map((x) => (x.id === saved.id ? saved : x)) : [...list, saved],
                );
                this.formOpen.set(false);
                this.toast.success(current ? 'تم حفظ التعديلات' : 'تمت إضافة المستوى');
            },
            error: (err) => {
                const e = toApiError(err);
                const nameMsg = e.errors?.['name']?.[0] ?? (e.status === 409 ? 'اسم المستوى موجود بالفعل' : null);
                if (nameMsg) this.serverNameError.set(nameMsg);
                else this.formError.set(e.message);
            },
        });
    }

    private resetErrors(): void {
        this.serverNameError.set(null);
        this.formError.set(null);
    }

    // ===== تفعيل / تعطيل =====
    protected toggle(l: LevelDto, event: Event): void {
        const input = event.target as HTMLInputElement;
        const next = input.checked;
        this.busyId.set(l.id ?? null);

        const body: UpsertLevelRequest = { name: l.name, sortOrder: l.sortOrder, isActive: next };
        this.http
            .put<LevelDto>(`/api/levels/${l.id}`, body)
            .pipe(finalize(() => this.busyId.set(null)))
            .subscribe({
                next: (res) => {
                    this.all.update((list) =>
                        list.map((x) => (x.id === l.id ? { ...x, ...res, isActive: next } : x)),
                    );
                    this.toast.success(next ? 'تم تفعيل المستوى' : 'تم تعطيل المستوى');
                },
                error: (err) => {
                    input.checked = !next; // نرجّع المفتاح لحالته
                    this.toast.error(toApiError(err).message);
                },
            });
    }

    // ===== حذف =====
    protected askDelete(l: LevelDto): void {
        this.deleting.set(l);
    }

    protected confirmDelete(): void {
        const l = this.deleting();
        if (!l || this.deleteBusy()) return;

        this.deleteBusy.set(true);
        this.http
            .delete<void>(`/api/levels/${l.id}`)
            .pipe(finalize(() => this.deleteBusy.set(false)))
            .subscribe({
                next: () => {
                    this.all.update((list) => list.filter((x) => x.id !== l.id));
                    this.deleting.set(null);
                    this.toast.success('تم حذف المستوى');
                },
                error: (err) => {
                    const e = toApiError(err);
                    this.deleting.set(null);
                    this.toast.error(e.message);
                    if (e.code === 'LEVEL_IN_USE') this.load(); // الأرقام كانت قديمة
                },
            });
    }
}