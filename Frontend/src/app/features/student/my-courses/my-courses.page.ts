import { DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { EnrollResultDto, MyCourseDto, PendingReviewDto } from '../../../core/api/models';
import { cairoDate, parseUtc, timeAgo } from '../../../core/utils/date.utils';
import { JoinCodeDialogComponent } from '../join-code-dialog.component';

type Filter = 'all' | 'learning' | 'done';

const stamp = (c: MyCourseDto) => parseUtc(c.lastAccessedAt ?? c.enrolledAt)?.getTime() ?? 0;

@Component({
    selector: 'app-my-courses-page',
    imports: [RouterLink, DecimalPipe, JoinCodeDialogComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './my-courses.page.html',
    styleUrl: './my-courses.page.scss',
})
export class MyCoursesPage {
    private readonly http = inject(HttpClient);
    private readonly router = inject(Router);

    protected readonly skeletons = [1, 2, 3];
    protected readonly data = signal<MyCourseDto[] | null>(null);
    protected readonly pending = signal<ReadonlySet<number>>(new Set());
    protected readonly failed = signal(false);
    protected readonly search = signal('');
    protected readonly filter = signal<Filter>('all');
    protected readonly joinOpen = signal(false);
    protected readonly broken = signal<ReadonlySet<number>>(new Set());

    protected readonly all = computed(() => [...(this.data() ?? [])].sort((a, b) => stamp(b) - stamp(a)));

    protected readonly counts = computed(() => {
        const list = this.all();
        const done = list.filter((c) => c.isCompleted).length;
        return { total: list.length, done, learning: list.length - done };
    });

    protected readonly visible = computed(() => {
        const q = this.search().trim().toLowerCase();
        const f = this.filter();
        return this.all().filter((c) => {
            if (q && !(c.title ?? '').toLowerCase().includes(q)) return false;
            return f === 'all' || (f === 'done' ? !!c.isCompleted : !c.isCompleted);
        });
    });

    protected readonly hasFilters = computed(() => !!this.search().trim() || this.filter() !== 'all');

    constructor() {
        this.load();
    }

    protected load(): void {
        this.failed.set(false);
        this.data.set(null);
        this.http.get<MyCourseDto[]>('/api/student/my-courses').subscribe({
            next: (l) => this.data.set(l ?? []),
            error: () => this.failed.set(true),
        });
        this.http.get<PendingReviewDto[]>('/api/student/reviews/pending').subscribe({
            next: (l) => this.pending.set(new Set((l ?? []).map((x) => x.courseId!))),
            error: () => undefined,
        });
    }

    protected reset(): void {
        this.search.set('');
        this.filter.set('all');
    }

    protected needsReview(c: MyCourseDto): boolean { return !!c.isCompleted && this.pending().has(c.courseId!); }
    protected date(iso: string | null | undefined): string { return cairoDate(iso); }
    protected ago(iso: string | null | undefined): string { return timeAgo(iso); }

    protected markBroken(id: number): void {
        this.broken.update((s) => new Set(s).add(id));
    }

    protected onJoined(r: EnrollResultDto): void {
        void this.router.navigate(['/student/courses', r.courseId]);
    }
}