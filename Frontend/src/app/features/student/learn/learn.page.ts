import { NgTemplateOutlet } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DOCUMENT, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Dialog } from 'primeng/dialog';
import { finalize, map } from 'rxjs';
import {
    LearnDto, LearnLessonDto, LearnSectionDto, LessonCompleteResultDto, MyCourseDto,
} from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { formatDuration } from '../../../core/utils/ar-format';
import { toApiError } from '../../../core/utils/error-mapper';
import { StudentBadgesStore } from '../../../layout/student-badges.store';
import { LessonViewerComponent } from './lesson-viewer.component';

interface Flat { lesson: LearnLessonDto; sectionId: number; sectionTitle: string; sectionNo: number; }
type ErrKind = 'notEnrolled' | 'notfound' | 'other';

@Component({
    selector: 'app-learn-page',
    imports: [RouterLink, NgTemplateOutlet, Dialog, LessonViewerComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './learn.page.html',
    styleUrl: './learn.page.scss',
})
export class LearnPage {
    private readonly http = inject(HttpClient);
    private readonly route = inject(ActivatedRoute);
    private readonly router = inject(Router);
    private readonly toast = inject(ToastService);
    private readonly badges = inject(StudentBadgesStore);
    private readonly win = inject(DOCUMENT).defaultView;

    protected readonly courseId = Number(this.route.snapshot.paramMap.get('courseId'));
    protected readonly duration = formatDuration;

    protected readonly data = signal<LearnDto | null>(null);
    protected readonly loading = signal(true);
    protected readonly error = signal<{ message: string; kind: ErrKind } | null>(null);

    protected readonly done = signal<ReadonlySet<number>>(new Set());
    protected readonly progress = signal(0);
    protected readonly completed = signal(false);
    protected readonly certAvailable = signal(false);
    protected readonly completing = signal(false);
    protected readonly open = signal<ReadonlySet<number>>(new Set());
    protected readonly drawerOpen = signal(false);

    private readonly lessonParam = toSignal(
        this.route.queryParamMap.pipe(map((p) => Number(p.get('lesson')) || null)),
        { initialValue: null },
    );

    protected readonly flat = computed<Flat[]>(() => {
        const out: Flat[] = [];
        (this.data()?.sections ?? []).forEach((s, si) =>
            (s.lessons ?? []).forEach((l) => out.push({ lesson: l, sectionId: s.id!, sectionTitle: s.title ?? '', sectionNo: si + 1 })),
        );
        return out;
    });

    protected readonly current = computed<Flat | null>(() => {
        const flat = this.flat();
        if (!flat.length) return null;
        for (const id of [this.lessonParam(), this.data()?.resumeLessonId ?? null]) {
            const f = id ? flat.find((x) => x.lesson.id === id) : undefined;
            if (f) return f;
        }
        return flat[0];
    });

    protected readonly index = computed(() => {
        const c = this.current();
        return c ? this.flat().findIndex((x) => x.lesson.id === c.lesson.id) : -1;
    });
    protected readonly prev = computed(() => this.flat()[this.index() - 1] ?? null);
    protected readonly next = computed(() => this.flat()[this.index() + 1] ?? null);
    protected readonly doneCount = computed(() => this.flat().filter((f) => this.done().has(f.lesson.id!)).length);
    protected readonly currentDone = computed(() => this.done().has(this.current()?.lesson.id ?? -1));
    protected readonly currentId = computed(() => this.current()?.lesson.id ?? null);

    constructor() {
        effect(() => {
            const c = this.current();
            if (!c) return;
            this.open.update((s) => (s.has(c.sectionId) ? s : new Set(s).add(c.sectionId)));
            this.win?.scrollTo({ top: 0, behavior: 'auto' });
        });
        this.load();
    }

    protected load(): void {
        this.loading.set(true);
        this.error.set(null);

        this.http.get<LearnDto>(`/api/student/courses/${this.courseId}/learn`).subscribe({
            next: (d) => {
                this.data.set(d);
                this.progress.set(d.progressPercent ?? 0);
                this.done.set(
                    new Set((d.sections ?? []).flatMap((s) => s.lessons ?? []).filter((l) => l.isCompleted).map((l) => l.id!)),
                );
                this.loading.set(false);
            },
            error: (err: unknown) => {
                const e = toApiError(err);
                this.error.set({
                    message: e.message,
                    kind: e.status === 404 ? 'notfound' : e.code === 'NOT_ENROLLED' || e.status === 403 ? 'notEnrolled' : 'other',
                });
                this.loading.set(false);
            },
        });

        // هل الكورس مكتمل؟ (عشان نعرض بطاقة الإنهاء حتى بعد إعادة التحميل)
        this.http.get<MyCourseDto[]>('/api/student/my-courses').subscribe({
            next: (l) => this.completed.set(!!l?.find((c) => c.courseId === this.courseId)?.isCompleted),
            error: () => undefined,
        });
    }

    protected select(id: number): void {
        this.drawerOpen.set(false);
        void this.router.navigate([], { relativeTo: this.route, queryParams: { lesson: id }, queryParamsHandling: 'merge' });
    }

    protected isDone(id: number): boolean { return this.done().has(id); }
    protected isOpen(id: number): boolean { return this.open().has(id); }

    protected toggle(id: number): void {
        this.open.update((s) => {
            const n = new Set(s);
            if (!n.delete(id)) n.add(id);
            return n;
        });
    }

    protected sectionDone(s: LearnSectionDto): number {
        return (s.lessons ?? []).filter((l) => this.done().has(l.id!)).length;
    }

    protected complete(): void {
        const c = this.current();
        if (!c || this.completing() || this.currentDone()) return;
        const id = c.lesson.id!;
        const goNext = this.next();

        this.completing.set(true);
        this.http
            .post<LessonCompleteResultDto>(`/api/student/lessons/${id}/complete`, null)
            .pipe(finalize(() => this.completing.set(false)))
            .subscribe({
                next: (r) => {
                    this.done.update((s) => new Set(s).add(id));
                    this.progress.set(r.progressPercent ?? this.progress());
                    if (r.courseCompleted) {
                        this.completed.set(true);
                        this.certAvailable.set(!!r.certificateAvailable);
                    }
                    this.badges.refresh();
                    if (r.courseCompleted) this.toast.success('مبروك! أنهيت الكورس');
                    else this.toast.success('تم إتمام الدرس');
                    if (goNext && !r.courseCompleted) this.select(goNext.lesson.id!);
                },
                error: (err) => this.toast.error(toApiError(err).message),
            });
    }

    protected icon(t: string | undefined): string { return t === 'Pdf' ? 'file-pdf' : t === 'Text' ? 'align-left' : 'play-circle'; }
    protected label(t: string | undefined): string { return t === 'Pdf' ? 'ملف PDF' : t === 'Text' ? 'نص' : 'فيديو'; }
}