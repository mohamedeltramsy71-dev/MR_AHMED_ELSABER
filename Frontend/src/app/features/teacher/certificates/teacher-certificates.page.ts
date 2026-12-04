import { HttpClient, HttpParams } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, map, of } from 'rxjs';
import {
    CourseListItemDto, CourseListItemDtoPagedResult, TeacherCertificateDtoPagedResult,
} from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { cairoDate } from '../../../core/utils/date.utils';
import { PagerComponent } from '../../../shared/ui/pager.component';

type StatusFilter = 'all' | 'Available' | 'Claimed';

@Component({
    selector: 'app-teacher-certificates-page',
    imports: [RouterLink, PagerComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './teacher-certificates.page.html',
    styleUrl: './teacher-certificates.page.scss',
})
export class TeacherCertificatesPage {
    private readonly http = inject(HttpClient);
    private readonly toast = inject(ToastService);

    protected readonly sizes = [10, 20, 50];
    protected readonly skeletons = [1, 2, 3];

    protected readonly data = signal<TeacherCertificateDtoPagedResult | null>(null);
    protected readonly loading = signal(true);
    protected readonly failed = signal(false);
    protected readonly counts = signal<{ all: number | null; Claimed: number | null; Available: number | null }>({ all: null, Claimed: null, Available: null });
    protected readonly courses = signal<CourseListItemDto[]>([]);

    protected readonly status = signal<StatusFilter>('all');
    protected readonly courseId = signal<number | null>(null);
    protected readonly from = signal('');
    protected readonly to = signal('');
    protected readonly page = signal(1);
    protected readonly pageSize = signal(20);
    private seq = 0;

    protected readonly items = computed(() => this.data()?.items ?? []);
    protected readonly total = computed(() => this.data()?.total ?? 0);
    protected readonly effectiveSize = computed(() => this.data()?.pageSize || this.pageSize());
    protected readonly hasFilters = computed(() => this.status() !== 'all' || this.courseId() !== null || !!this.from() || !!this.to());

    constructor() {
        this.http.get<CourseListItemDtoPagedResult>('/api/courses', { params: { page: 1, pageSize: 100 } }).subscribe({
            next: (r) => this.courses.set(r.items ?? []),
            error: () => undefined,
        });
        this.reloadAll();
    }

    private iso(v: string, end: boolean): string | null {
        if (!v) return null;
        const d = new Date(`${v}T${end ? '23:59:59' : '00:00:00'}`);
        return Number.isNaN(d.getTime()) ? null : d.toISOString();
    }

    private params(status: string | null, page: number, size: number): HttpParams {
        let p = new HttpParams().set('page', page).set('pageSize', size);
        if (status) p = p.set('status', status);
        if (this.courseId() !== null) p = p.set('courseId', this.courseId()!);
        const f = this.iso(this.from(), false);
        const t = this.iso(this.to(), true);
        if (f) p = p.set('from', f);
        if (t) p = p.set('to', t);
        return p;
    }

    protected reloadAll(): void {
        this.load();
        const one = (s: string | null) =>
            this.http.get<TeacherCertificateDtoPagedResult>('/api/teacher/certificates', { params: this.params(s, 1, 1) }).pipe(map((r) => r.total ?? 0), catchError(() => of(null)));
        forkJoin({ all: one(null), Claimed: one('Claimed'), Available: one('Available') }).subscribe((c) => this.counts.set(c));
    }

    protected load(silent = false): void {
        const id = ++this.seq;
        if (!silent) this.loading.set(true);
        this.failed.set(false);
        const s = this.status() === 'all' ? null : this.status();
        this.http.get<TeacherCertificateDtoPagedResult>('/api/teacher/certificates', { params: this.params(s, this.page(), this.pageSize()) }).subscribe({
            next: (r) => {
                if (id !== this.seq) return;
                this.data.set(r);
                this.loading.set(false);
                const last = Math.max(1, Math.ceil((r.total ?? 0) / (r.pageSize || this.pageSize())));
                if (this.page() > last) { this.page.set(last); this.load(true); }
            },
            error: () => {
                if (id !== this.seq) return;
                this.loading.set(false);
                if (this.data()) this.toast.error('تعذّر تحديث القائمة'); else this.failed.set(true);
            },
        });
    }

    protected onStatus(v: string): void { this.status.set(v as StatusFilter); this.page.set(1); this.reloadAll(); }
    protected onCourse(v: string): void { this.courseId.set(v ? Number(v) : null); this.page.set(1); this.reloadAll(); }
    protected onFrom(v: string): void { this.from.set(v); this.page.set(1); this.reloadAll(); }
    protected onTo(v: string): void { this.to.set(v); this.page.set(1); this.reloadAll(); }
    protected goTo(p: number): void { this.page.set(p); this.load(true); }
    protected onSize(n: number): void { this.pageSize.set(n); this.page.set(1); this.load(true); }

    protected reset(): void {
        this.status.set('all');
        this.courseId.set(null);
        this.from.set('');
        this.to.set('');
        this.page.set(1);
        this.reloadAll();
    }

    protected date(iso: string | null | undefined): string { return cairoDate(iso); }
    protected initial(n: string | null | undefined): string { return (n ?? '').trim().charAt(0) || '؟'; }
}