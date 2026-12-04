import { DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { StudentCourseDetailsDto } from '../../../core/api/models';
import { formatDuration, lessonsText, quizzesText } from '../../../core/utils/ar-format';
import { toApiError } from '../../../core/utils/error-mapper';
import { JoinCodeFormComponent } from '../join-code-form.component';

type ErrorKind = 'notfound' | 'level' | 'other';

@Component({
    selector: 'app-course-details-page',
    imports: [RouterLink, DecimalPipe, JoinCodeFormComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './course-details.page.html',
    styleUrl: './course-details.page.scss',
})
export class CourseDetailsPage {
    private readonly http = inject(HttpClient);
    protected readonly id = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

    protected readonly course = signal<StudentCourseDetailsDto | null>(null);
    protected readonly loading = signal(true);
    protected readonly error = signal<{ message: string; kind: ErrorKind } | null>(null);
    protected readonly open = signal<ReadonlySet<number>>(new Set());
    protected readonly coverBroken = signal(false);

    protected readonly lessonsText = lessonsText;
    protected readonly quizzesText = quizzesText;
    protected readonly duration = formatDuration;

    protected readonly sections = computed(() => this.course()?.sections ?? []);
    protected readonly general = computed(() => this.course()?.generalQuizzes ?? []);
    protected readonly done = computed(() => (this.course()?.progressPercent ?? 0) >= 100);

    constructor() {
        this.load();
    }

    protected load(silent = false): void {
        if (!silent) {
            this.loading.set(true);
            this.error.set(null);
        }
        this.http.get<StudentCourseDetailsDto>(`/api/student/courses/${this.id}`).subscribe({
            next: (c) => {
                this.course.set(c);
                this.loading.set(false);
                if (!silent) {
                    const first = c.sections?.[0]?.id;
                    this.open.set(new Set(first != null ? [first] : []));
                }
            },
            error: (err: unknown) => {
                if (silent) return;
                const e = toApiError(err);
                this.error.set({
                    message: e.message,
                    kind: e.status === 404 ? 'notfound' : e.code === 'LEVEL_MISMATCH' ? 'level' : 'other',
                });
                this.loading.set(false);
            },
        });
    }

    protected isOpen(id: number): boolean { return this.open().has(id); }

    protected toggle(id: number): void {
        this.open.update((s) => {
            const next = new Set(s);
            if (!next.delete(id)) next.add(id);
            return next;
        });
    }

    protected onJoined(): void {
        this.load(true); // الكورس يتحوّل لحالة "مسجّل"
    }

    protected icon(t: string | undefined): string { return t === 'Pdf' ? 'file-pdf' : t === 'Text' ? 'align-left' : 'play-circle'; }
    protected label(t: string | undefined): string { return t === 'Pdf' ? 'ملف PDF' : t === 'Text' ? 'نص' : 'فيديو'; }
}