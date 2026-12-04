import { DecimalPipe } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import {
    ChangeDetectionStrategy, Component, DOCUMENT, computed, inject, signal, viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { MenuItem } from 'primeng/api';
import { Dialog } from 'primeng/dialog';
import { Menu } from 'primeng/menu';
import { Subject, catchError, debounceTime, distinctUntilChanged, finalize, of, switchMap, tap } from 'rxjs';
import {
    CourseListItemDto, CourseListItemDtoPagedResult, LevelDto,
} from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { formatCode } from '../../../core/utils/course-code';
import { toApiError } from '../../../core/utils/error-mapper';
import { PagerComponent } from '../../../shared/ui/pager.component';

type StatusFilter = 'all' | 'published' | 'draft';

@Component({
    selector: 'app-courses-list-page',
    imports: [RouterLink, DecimalPipe, Dialog, Menu, PagerComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './courses-list.page.html',
    styleUrl: './courses-list.page.scss',
})
export class CoursesListPage {
    private readonly http = inject(HttpClient);
    private readonly router = inject(Router);
    private readonly toast = inject(ToastService);
    private readonly doc = inject(DOCUMENT);

    protected readonly sizes = [9, 12, 24];
    protected readonly skeletons = [1, 2, 3, 4, 5, 6];

    // ===== الحالة =====
    protected readonly data = signal<CourseListItemDtoPagedResult | null>(null);
    protected readonly loading = signal(true);
    protected readonly failed = signal(false);
    protected readonly levels = signal<LevelDto[]>([]);

    protected readonly searchText = signal('');
    private readonly search = signal('');
    protected readonly levelId = signal<number | null>(null);
    protected readonly status = signal<StatusFilter>('all');
    protected readonly page = signal(1);
    protected readonly pageSize = signal(12);
    protected readonly filtersOpen = signal(false);

    protected readonly broken = signal<ReadonlySet<number>>(new Set());
    protected readonly copiedId = signal<number | null>(null);

    private readonly fetch$ = new Subject<void>();
    private readonly search$ = new Subject<string>();

    // ===== القائمة والنوافذ =====
    private readonly rowMenu = viewChild.required<Menu>('rowMenu');
    protected readonly menuItems = signal<MenuItem[]>([]);

    protected readonly blockedTarget = signal<CourseListItemDto | null>(null);
    protected readonly unpublishTarget = signal<CourseListItemDto | null>(null);
    protected readonly unpublishBusy = signal(false);
    protected readonly deleteTarget = signal<CourseListItemDto | null>(null);
    protected readonly deleteBusy = signal(false);

    // ===== بيانات معروضة =====
    protected readonly items = computed(() => this.data()?.items ?? []);
    protected readonly total = computed(() => this.data()?.total ?? 0);
    protected readonly effectiveSize = computed(() => this.data()?.pageSize || this.pageSize());

    protected readonly activeFilters = computed(
        () => (this.levelId() !== null ? 1 : 0) + (this.status() !== 'all' ? 1 : 0),
    );
    protected readonly hasFilters = computed(() => !!this.search() || this.activeFilters() > 0);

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
                        .get<CourseListItemDtoPagedResult>('/api/courses', { params: this.buildParams() })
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
        if (this.status() !== 'all') p = p.set('isPublished', this.status() === 'published');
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

    protected onSize(size: number): void {
        this.pageSize.set(size);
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
        this.page.set(p);
        this.reload();
        this.doc.defaultView?.scrollTo({ top: 0, behavior: 'smooth' });
    }

    // ===== عرض =====
    protected code(c: CourseListItemDto): string {
        return formatCode(c.accessCode);
    }

    protected markBroken(id: number): void {
        this.broken.update((s) => new Set(s).add(id));
    }

    protected async copyCode(c: CourseListItemDto): Promise<void> {
        try {
            await navigator.clipboard.writeText(this.code(c));
            this.copiedId.set(c.id ?? null);
            setTimeout(() => this.copiedId.update((v) => (v === c.id ? null : v)), 1800);
        } catch {
            this.toast.error('تعذّر النسخ، انسخ الكود يدويًا');
        }
    }

    // ===== قائمة الإجراءات =====
    protected openMenu(event: Event, c: CourseListItemDto): void {
        this.menuItems.set(this.buildMenu(c));
        this.rowMenu().toggle(event);
    }

    private buildMenu(c: CourseListItemDto): MenuItem[] {
        const id = c.id!;
        return [
            {
                label: 'تعديل التفاصيل', icon: 'pi pi-pencil',
                command: () => void this.router.navigate(['/teacher/courses', id], { queryParams: { tab: 'info' } }),
            },
            c.isPublished
                ? { label: 'إلغاء النشر', icon: 'pi pi-eye-slash', command: () => this.askUnpublish(c) }
                : { label: 'نشر الكورس', icon: 'pi pi-send', command: () => this.publish(c) },
            { separator: true },
            { label: 'حذف الكورس', icon: 'pi pi-trash', styleClass: 'menu-danger', command: () => this.deleteTarget.set(c) },
        ];
    }

    private patchRow(id: number | undefined, patch: Partial<CourseListItemDto>): void {
        this.data.update((d) =>
            d ? { ...d, items: (d.items ?? []).map((x) => (x.id === id ? { ...x, ...patch } : x)) } : d,
        );
    }

    // ===== نشر / إلغاء نشر =====
    protected publish(c: CourseListItemDto): void {
        if ((c.lessonsCount ?? 0) === 0) {
            this.blockedTarget.set(c);
            return;
        }
        this.http.patch<void>(`/api/courses/${c.id}/publish`, null).subscribe({
            next: () => {
                this.patchRow(c.id, { isPublished: true });
                this.toast.success('تم نشر الكورس');
                if (this.status() !== 'all') this.reload();
            },
            error: (err) => this.toast.error(toApiError(err).message),
        });
    }

    protected askUnpublish(c: CourseListItemDto): void {
        if ((c.studentsCount ?? 0) > 0) this.unpublishTarget.set(c);
        else this.unpublish(c);
    }

    protected confirmUnpublish(): void {
        const c = this.unpublishTarget();
        if (c) this.unpublish(c);
    }

    private unpublish(c: CourseListItemDto): void {
        if (this.unpublishBusy()) return;
        this.unpublishBusy.set(true);
        this.http
            .patch<void>(`/api/courses/${c.id}/unpublish`, null)
            .pipe(finalize(() => this.unpublishBusy.set(false)))
            .subscribe({
                next: () => {
                    this.patchRow(c.id, { isPublished: false });
                    this.unpublishTarget.set(null);
                    this.toast.success('تم إلغاء نشر الكورس');
                    if (this.status() !== 'all') this.reload();
                },
                error: (err) => {
                    this.unpublishTarget.set(null);
                    this.toast.error(toApiError(err).message);
                },
            });
    }

    // ===== حذف =====
    protected confirmDelete(): void {
        const c = this.deleteTarget();
        if (!c || this.deleteBusy()) return;

        this.deleteBusy.set(true);
        this.http
            .delete<void>(`/api/courses/${c.id}`)
            .pipe(finalize(() => this.deleteBusy.set(false)))
            .subscribe({
                next: () => {
                    this.deleteTarget.set(null);
                    this.toast.success('تم حذف الكورس');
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