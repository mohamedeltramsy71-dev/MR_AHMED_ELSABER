import { HttpClient, HttpParams } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DOCUMENT, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { Subject, catchError, debounceTime, distinctUntilChanged, of, switchMap, tap } from 'rxjs';
import { EnrollResultDto, ExploreItemDtoPagedResult } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { PagerComponent } from '../../../shared/ui/pager.component';
import { JoinCodeDialogComponent } from '../join-code-dialog.component';

@Component({
    selector: 'app-explore-page',
    imports: [RouterLink, PagerComponent, JoinCodeDialogComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './explore.page.html',
    styleUrl: './explore.page.scss',
})
export class ExplorePage {
    private readonly http = inject(HttpClient);
    private readonly router = inject(Router);
    private readonly toast = inject(ToastService);
    private readonly doc = inject(DOCUMENT);

    protected readonly sizes = [12, 24, 48];
    protected readonly skeletons = [1, 2, 3, 4, 5, 6];

    protected readonly data = signal<ExploreItemDtoPagedResult | null>(null);
    protected readonly loading = signal(true);
    protected readonly failed = signal(false);

    protected readonly searchText = signal('');
    private readonly search = signal('');
    protected readonly page = signal(1);
    protected readonly pageSize = signal(12);
    protected readonly joinOpen = signal(false);
    protected readonly broken = signal<ReadonlySet<number>>(new Set());

    private readonly fetch$ = new Subject<void>();
    private readonly search$ = new Subject<string>();

    protected readonly items = computed(() => this.data()?.items ?? []);
    protected readonly total = computed(() => this.data()?.total ?? 0);
    protected readonly effectiveSize = computed(() => this.data()?.pageSize || this.pageSize());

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
                        .get<ExploreItemDtoPagedResult>('/api/student/explore', { params: this.buildParams() })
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
            });

        this.search$
            .pipe(debounceTime(350), distinctUntilChanged(), takeUntilDestroyed())
            .subscribe((v) => {
                this.search.set(v.trim());
                this.page.set(1);
                this.reload();
            });

        this.reload();
    }

    protected reload(): void {
        this.fetch$.next();
    }

    private buildParams(): HttpParams {
        let p = new HttpParams().set('page', this.page()).set('pageSize', this.pageSize());
        if (this.search()) p = p.set('search', this.search());
        return p;
    }

    protected onSearch(v: string): void {
        this.searchText.set(v);
        this.search$.next(v);
    }

    protected clearSearch(): void {
        this.searchText.set('');
        this.search.set('');
        this.page.set(1);
        this.reload();
    }

    protected onSize(n: number): void { this.pageSize.set(n); this.page.set(1); this.reload(); }

    protected goTo(p: number): void {
        this.page.set(p);
        this.reload();
        this.doc.defaultView?.scrollTo({ top: 0, behavior: 'smooth' });
    }

    protected markBroken(id: number): void {
        this.broken.update((s) => new Set(s).add(id));
    }

    protected onJoined(r: EnrollResultDto): void {
        void this.router.navigate(['/student/courses', r.courseId]);
    }
}