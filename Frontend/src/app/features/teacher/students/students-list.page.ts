import { DOCUMENT, DecimalPipe } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import {
    ChangeDetectionStrategy, Component, computed, inject, signal, viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MenuItem } from 'primeng/api';
import { Dialog } from 'primeng/dialog';
import { Menu } from 'primeng/menu';
import {
    Subject, catchError, debounceTime, distinctUntilChanged, finalize, of, switchMap, tap,
} from 'rxjs';
import {
    LevelDto, StudentListItemDto, StudentListItemDtoPagedResult,
} from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { timeAgo } from '../../../core/utils/date.utils';
import { toApiError } from '../../../core/utils/error-mapper';
import {
    generatePassword, passwordRuleStates, passwordValidator,
} from '../../../core/utils/password.utils';

type StatusFilter = 'all' | 'active' | 'inactive';

@Component({
    selector: 'app-students-list-page',
    imports: [ReactiveFormsModule, RouterLink, DecimalPipe, Dialog, Menu],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './students-list.page.html',
    styleUrl: './students-list.page.scss',
})
export class StudentsListPage {
    private readonly http = inject(HttpClient);
    private readonly router = inject(Router);
    private readonly toast = inject(ToastService);
    private readonly doc = inject(DOCUMENT);

    // ===== الحالة =====
    protected readonly data = signal<StudentListItemDtoPagedResult | null>(null);
    protected readonly loading = signal(true);
    protected readonly failed = signal(false);
    protected readonly levels = signal<LevelDto[]>([]);

    protected readonly searchText = signal('');
    private readonly search = signal('');
    protected readonly levelId = signal<number | null>(null);
    protected readonly status = signal<StatusFilter>('all');
    protected readonly page = signal(1);
    protected readonly pageSize = signal(20);
    protected readonly filtersOpen = signal(false);
    protected readonly skeletons = [1, 2, 3, 4, 5, 6];

    private readonly fetch$ = new Subject<void>();
    private readonly search$ = new Subject<string>();

    // ===== قائمة الإجراءات =====
    private readonly rowMenu = viewChild.required<Menu>('rowMenu');
    protected readonly menuItems = signal<MenuItem[]>([]);

    // ===== نافذة تغيير المستوى =====
    protected readonly levelTarget = signal<StudentListItemDto | null>(null);
    protected readonly levelControl = new FormControl<number | null>(null);
    protected readonly levelBusy = signal(false);

    // ===== نافذة إعادة تعيين كلمة المرور =====
    protected readonly pwdTarget = signal<StudentListItemDto | null>(null);
    protected readonly pwdControl = new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, passwordValidator],
    });
    protected readonly pwdVisible = signal(false);
    protected readonly pwdBusy = signal(false);
    protected readonly pwdError = signal<string | null>(null);
    private readonly pwdValue = toSignal(this.pwdControl.valueChanges, { initialValue: '' });
    protected readonly pwdRules = computed(() => passwordRuleStates(this.pwdValue()));

    // ===== نوافذ التأكيد =====
    protected readonly statusTarget = signal<StudentListItemDto | null>(null);
    protected readonly statusBusy = signal(false);
    protected readonly deleteTarget = signal<StudentListItemDto | null>(null);
    protected readonly deleteBusy = signal(false);

    // ===== بيانات معروضة =====
    protected readonly items = computed(() => this.data()?.items ?? []);
    protected readonly total = computed(() => this.data()?.total ?? 0);
    protected readonly effectiveSize = computed(() => this.data()?.pageSize || this.pageSize());
    protected readonly pages = computed(() =>
        Math.max(1, Math.ceil(this.total() / this.effectiveSize())),
    );
    protected readonly from = computed(() =>
        this.total() === 0 ? 0 : (this.page() - 1) * this.effectiveSize() + 1,
    );
    protected readonly to = computed(() =>
        Math.min(this.total(), this.page() * this.effectiveSize()),
    );

    protected readonly activeLevels = computed(() => this.levels().filter((l) => l.isActive));

    protected readonly activeFilters = computed(
        () => (this.levelId() !== null ? 1 : 0) + (this.status() !== 'all' ? 1 : 0),
    );
    protected readonly hasFilters = computed(
        () => !!this.search() || this.activeFilters() > 0,
    );

    /** أرقام الصفحات مع فجوات (0 = نقاط) */
    protected readonly pageList = computed<number[]>(() => {
        const p = this.page();
        const n = this.pages();
        const set = new Set<number>([1, n, p - 1, p, p + 1]);
        if (p <= 3) [2, 3, 4].forEach((x) => set.add(x));
        if (p >= n - 2) [n - 1, n - 2, n - 3].forEach((x) => set.add(x));
        const sorted = [...set].filter((x) => x >= 1 && x <= n).sort((a, b) => a - b);
        const out: number[] = [];
        sorted.forEach((x, i) => {
            if (i > 0 && x - sorted[i - 1] > 1) out.push(0);
            out.push(x);
        });
        return out;
    });

    protected readonly pwdMismatchHint = computed(
        () => this.pwdControl.touched && this.pwdControl.invalid,
    );

    constructor() {
        // طلب واحد نشط دائمًا: أي طلب قديم بيتلغي لو جه أحدث منه
        this.fetch$
            .pipe(
                tap(() => {
                    this.loading.set(true);
                    this.failed.set(false);
                }),
                switchMap(() =>
                    this.http
                        .get<StudentListItemDtoPagedResult>('/api/students', { params: this.buildParams() })
                        .pipe(catchError(() => of(null))),
                ),
                takeUntilDestroyed(),
            )
            .subscribe((res) => {
                this.loading.set(false);
                if (!res) {
                    if (this.data()) this.toast.error('تعذّر تحديث القائمة');
                    else this.failed.set(true);
                    return;
                }
                this.data.set(res);
                // لو الصفحة الحالية بقت أكبر من عدد الصفحات (بعد حذف مثلًا)
                const last = Math.max(1, Math.ceil((res.total ?? 0) / (res.pageSize || this.pageSize())));
                if (this.page() > last) {
                    this.page.set(last);
                    this.reload();
                }
            });

        this.search$
            .pipe(debounceTime(350), distinctUntilChanged(), takeUntilDestroyed())
            .subscribe((value) => {
                this.search.set(value.trim());
                this.page.set(1);
                this.reload();
            });

        this.http
            .get<LevelDto[]>('/api/levels', { params: { includeInactive: true } })
            .subscribe({ next: (l) => this.levels.set(l ?? []), error: () => undefined });

        this.reload();
    }

    protected reload(): void {
        this.fetch$.next();
    }

    private buildParams(): HttpParams {
        let p = new HttpParams().set('page', this.page()).set('pageSize', this.pageSize());
        if (this.search()) p = p.set('search', this.search());
        if (this.levelId() !== null) p = p.set('levelId', this.levelId()!);
        if (this.status() !== 'all') p = p.set('isActive', this.status() === 'active');
        return p;
    }

    // ===== البحث والفلاتر =====
    protected onSearch(value: string): void {
        this.searchText.set(value);
        this.search$.next(value);
    }

    protected onLevel(value: string): void {
        this.levelId.set(value ? Number(value) : null);
        this.page.set(1);
        this.reload();
    }

    protected onStatus(value: string): void {
        this.status.set(value as StatusFilter);
        this.page.set(1);
        this.reload();
    }

    protected onSize(value: string): void {
        this.pageSize.set(Number(value));
        this.page.set(1);
        this.reload();
    }

    protected resetFilters(): void {
        this.searchText.set('');
        this.search.set('');
        this.levelId.set(null);
        this.status.set('all');
        this.page.set(1);
        this.reload();
    }

    protected goTo(p: number): void {
        const target = Math.min(Math.max(1, p), this.pages());
        if (target === this.page()) return;
        this.page.set(target);
        this.reload();
        this.doc.defaultView?.scrollTo({ top: 0, behavior: 'smooth' });
    }

    // ===== عرض =====
    protected initial(name: string | null | undefined): string {
        return (name ?? '').trim().charAt(0) || '؟';
    }

    protected ago(iso: string | null | undefined): string {
        return timeAgo(iso);
    }

    // ===== قائمة الإجراءات =====
    protected openMenu(event: Event, s: StudentListItemDto): void {
        this.menuItems.set(this.buildMenu(s));
        this.rowMenu().toggle(event);
    }

    private buildMenu(s: StudentListItemDto): MenuItem[] {
        const id = s.id!;
        return [
            { label: 'عرض التفاصيل', icon: 'pi pi-eye', command: () => void this.router.navigate(['/teacher/students', id]) },
            { label: 'تعديل البيانات', icon: 'pi pi-pencil', command: () => void this.router.navigate(['/teacher/students', id, 'edit']) },
            { label: 'تغيير المستوى', icon: 'pi pi-arrow-right-arrow-left', command: () => this.openLevel(s) },
            { label: 'فتح المحادثة', icon: 'pi pi-comments', command: () => void this.router.navigate(['/teacher/chat'], { queryParams: { student: id } }) },
            { label: 'إعادة تعيين كلمة المرور', icon: 'pi pi-key', command: () => this.openPwd(s) },
            { separator: true },
            s.isActive
                ? { label: 'تعطيل الحساب', icon: 'pi pi-ban', styleClass: 'menu-warning', command: () => this.statusTarget.set(s) }
                : { label: 'تفعيل الحساب', icon: 'pi pi-check-circle', command: () => this.setStatus(s, true) },
            { separator: true },
            { label: 'حذف الطالب', icon: 'pi pi-trash', styleClass: 'menu-danger', command: () => this.deleteTarget.set(s) },
        ];
    }

    private patchRow(id: number | undefined, patch: Partial<StudentListItemDto>): void {
        this.data.update((d) =>
            d ? { ...d, items: (d.items ?? []).map((x) => (x.id === id ? { ...x, ...patch } : x)) } : d,
        );
    }

    // ===== تغيير المستوى =====
    protected openLevel(s: StudentListItemDto): void {
        const stillActive = this.activeLevels().some((l) => l.id === s.levelId);
        this.levelControl.setValue(stillActive ? (s.levelId ?? null) : null);
        this.levelTarget.set(s);
    }

    protected canSaveLevel(): boolean {
        const v = this.levelControl.value;
        return v !== null && v !== this.levelTarget()?.levelId;
    }

    protected saveLevel(): void {
        const s = this.levelTarget();
        const levelId = this.levelControl.value;
        if (!s || levelId === null || this.levelBusy() || !this.canSaveLevel()) return;

        this.levelBusy.set(true);
        this.http
            .patch<void>(`/api/students/${s.id}/level`, { levelId })
            .pipe(finalize(() => this.levelBusy.set(false)))
            .subscribe({
                next: () => {
                    const name = this.levels().find((l) => l.id === levelId)?.name ?? null;
                    this.patchRow(s.id, { levelId, levelName: name });
                    this.levelTarget.set(null);
                    this.toast.success('تم تغيير المستوى');
                    if (this.levelId() !== null) this.reload(); // الطالب ممكن يخرج من الفلتر
                },
                error: (err) => this.toast.error(toApiError(err).message),
            });
    }

    // ===== إعادة تعيين كلمة المرور =====
    protected openPwd(s: StudentListItemDto): void {
        this.pwdControl.reset('');
        this.pwdVisible.set(false);
        this.pwdError.set(null);
        this.pwdTarget.set(s);
    }

    protected generate(): void {
        this.pwdControl.setValue(generatePassword());
        this.pwdControl.markAsTouched();
        this.pwdVisible.set(true);
        this.pwdError.set(null);
    }

    protected async copyPwd(): Promise<void> {
        const v = this.pwdControl.value;
        if (!v) return;
        try {
            await navigator.clipboard.writeText(v);
            this.toast.success('تم نسخ كلمة المرور');
        } catch {
            this.toast.error('تعذّر النسخ، انسخها يدويًا');
        }
    }

    protected savePwd(): void {
        const s = this.pwdTarget();
        if (!s || this.pwdBusy()) return;
        this.pwdControl.markAsTouched();
        this.pwdError.set(null);
        if (this.pwdControl.invalid) return;

        this.pwdBusy.set(true);
        this.http
            .post<void>(`/api/students/${s.id}/reset-password`, { newPassword: this.pwdControl.value })
            .pipe(finalize(() => this.pwdBusy.set(false)))
            .subscribe({
                next: () => {
                    this.pwdTarget.set(null);
                    this.toast.success('تمت إعادة تعيين كلمة المرور');
                },
                error: (err) => {
                    const e = toApiError(err);
                    this.pwdError.set(e.errors?.['newPassword']?.[0] ?? e.message);
                },
            });
    }

    // ===== تفعيل / تعطيل =====
    protected confirmDisable(): void {
        const s = this.statusTarget();
        if (s) this.setStatus(s, false);
    }

    protected setStatus(s: StudentListItemDto, isActive: boolean): void {
        if (this.statusBusy()) return;
        this.statusBusy.set(true);
        this.http
            .patch<void>(`/api/students/${s.id}/status`, { isActive })
            .pipe(finalize(() => this.statusBusy.set(false)))
            .subscribe({
                next: () => {
                    this.patchRow(s.id, { isActive });
                    this.statusTarget.set(null);
                    this.toast.success(isActive ? 'تم تفعيل الحساب' : 'تم تعطيل الحساب');
                    if (this.status() !== 'all') this.reload();
                },
                error: (err) => {
                    this.statusTarget.set(null);
                    this.toast.error(toApiError(err).message);
                },
            });
    }

    // ===== حذف =====
    protected confirmDelete(): void {
        const s = this.deleteTarget();
        if (!s || this.deleteBusy()) return;

        this.deleteBusy.set(true);
        this.http
            .delete<void>(`/api/students/${s.id}`)
            .pipe(finalize(() => this.deleteBusy.set(false)))
            .subscribe({
                next: () => {
                    this.deleteTarget.set(null);
                    this.toast.success('تم حذف الطالب');
                    if (this.items().length === 1 && this.page() > 1) this.page.update((p) => p - 1);
                    this.reload();
                },
                error: (err) => {
                    this.deleteTarget.set(null);
                    this.toast.error(toApiError(err).message);
                },
            });
    }
}