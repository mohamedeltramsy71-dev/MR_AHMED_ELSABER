import { HttpClient, HttpParams } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, map, of } from 'rxjs';
import { CourseListItemDto, CourseListItemDtoPagedResult, TeacherNoteDto, TeacherNoteDtoPagedResult } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { timeAgo } from '../../../core/utils/date.utils';
import { TeacherBadgesStore } from '../../../layout/teacher-badges.store';
import { PagerComponent } from '../../../shared/ui/pager.component';
import { NoteProcessDialogComponent } from './note-process-dialog.component';

type Filter = 'all' | 'Pending' | 'Delivered' | 'Rejected';
const STATUS: Record<string, string> = { Pending: 'قيد المراجعة', Delivered: 'تم التسليم', Rejected: 'مرفوض' };

@Component({
    selector: 'app-notes-requests-page',
    imports: [RouterLink, PagerComponent, NoteProcessDialogComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './notes-requests.page.html',
    styleUrl: './notes-requests.page.scss',
})
export class NotesRequestsPage {
    private readonly http = inject(HttpClient);
    private readonly toast = inject(ToastService);
    private readonly badges = inject(TeacherBadgesStore);

    protected readonly sizes = [10, 20, 50];
    protected readonly skeletons = [1, 2, 3];

    protected readonly data = signal<TeacherNoteDtoPagedResult | null>(null);
    protected readonly loading = signal(true);
    protected readonly failed = signal(false);
    protected readonly counts = signal<{ all: number | null; Pending: number | null; Delivered: number | null; Rejected: number | null }>({ all: null, Pending: null, Delivered: null, Rejected: null });
    protected readonly courses = signal<CourseListItemDto[]>([]);

    protected readonly status = signal<Filter>('all');
    protected readonly courseId = signal<number | null>(null);
    protected readonly page = signal(1);
    protected readonly pageSize = signal(10);
    protected readonly target = signal<TeacherNoteDto | null>(null);
    private seq = 0;

    protected readonly items = computed(() => this.data()?.items ?? []);
    protected readonly total = computed(() => this.data()?.total ?? 0);
    protected readonly effectiveSize = computed(() => this.data()?.pageSize || this.pageSize());

    constructor() {
        this.http.get<CourseListItemDtoPagedResult>('/api/courses', { params: { page: 1, pageSize: 100 } }).subscribe({
            next: (r) => this.courses.set(r.items ?? []),
            error: () => undefined,
        });
        this.reloadAll();
    }

    protected reloadAll(): void {
        this.load();
        this.loadCounts();
    }

    protected load(silent = false): void {
        const id = ++this.seq;
        if (!silent) this.loading.set(true);
        this.failed.set(false);

        let p = new HttpParams().set('page', this.page()).set('pageSize', this.pageSize());
        if (this.status() !== 'all') p = p.set('status', this.status());
        if (this.courseId() !== null) p = p.set('courseId', this.courseId()!);

        this.http.get<TeacherNoteDtoPagedResult>('/api/teacher/notes', { params: p }).subscribe({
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

    private loadCounts(): void {
        const one = (status?: string) => {
            let p = new HttpParams().set('page', 1).set('pageSize', 1);
            if (status) p = p.set('status', status);
            if (this.courseId() !== null) p = p.set('courseId', this.courseId()!);
            return this.http.get<TeacherNoteDtoPagedResult>('/api/teacher/notes', { params: p }).pipe(map((r) => r.total ?? 0), catchError(() => of(null)));
        };
        forkJoin({ all: one(), Pending: one('Pending'), Delivered: one('Delivered'), Rejected: one('Rejected') }).subscribe((c) => this.counts.set(c));
    }

    protected setStatus(s: Filter): void { this.status.set(s); this.page.set(1); this.load(true); }
    protected onCourse(v: string): void { this.courseId.set(v ? Number(v) : null); this.page.set(1); this.reloadAll(); }
    protected goTo(p: number): void { this.page.set(p); this.load(true); }
    protected onSize(n: number): void { this.pageSize.set(n); this.page.set(1); this.load(true); }

    protected onChanged(): void {
        this.reloadAll();
        this.badges.refresh();
    }

    protected statusText(s: string | undefined): string { return STATUS[s ?? ''] ?? '—'; }
    protected ago(iso: string | null | undefined): string { return timeAgo(iso); }
}