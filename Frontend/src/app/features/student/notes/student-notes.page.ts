import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { MyCourseDto, NoteFileDto, NoteRequestDto } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { cairoDate, parseUtc } from '../../../core/utils/date.utils';
import { toApiError } from '../../../core/utils/error-mapper';
import { fileSize, safeName, saveBlob } from '../../../core/utils/file.utils';

type Filter = 'all' | 'Pending' | 'Delivered' | 'Rejected';

const STATUS: Record<string, string> = { Pending: 'قيد المراجعة', Delivered: 'تم التسليم', Rejected: 'مرفوض' };

@Component({
    selector: 'app-student-notes-page',
    imports: [RouterLink],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './student-notes.page.html',
    styleUrl: './student-notes.page.scss',
})
export class StudentNotesPage {
    private readonly http = inject(HttpClient);
    private readonly toast = inject(ToastService);

    protected readonly fileSize = fileSize;
    protected readonly skeletons = [1, 2];

    protected readonly data = signal<NoteRequestDto[] | null>(null);
    protected readonly courses = signal<MyCourseDto[] | null>(null);
    protected readonly failed = signal(false);

    protected readonly courseId = signal<number | null>(null);
    protected readonly message = signal('');
    protected readonly submitted = signal(false);
    protected readonly saving = signal(false);
    protected readonly formError = signal<string | null>(null);

    protected readonly filter = signal<Filter>('all');
    protected readonly downloadingId = signal<number | null>(null);

    protected readonly items = computed(() =>
        [...(this.data() ?? [])].sort((a, b) => (parseUtc(b.requestedAt)?.getTime() ?? 0) - (parseUtc(a.requestedAt)?.getTime() ?? 0)),
    );
    protected readonly filtered = computed(() => this.items().filter((n) => this.filter() === 'all' || n.status === this.filter()));
    protected readonly counts = computed(() => ({
        all: this.items().length,
        Pending: this.items().filter((n) => n.status === 'Pending').length,
        Delivered: this.items().filter((n) => n.status === 'Delivered').length,
        Rejected: this.items().filter((n) => n.status === 'Rejected').length,
    }));

    protected readonly pendingForSelected = computed(
        () => this.courseId() !== null && this.items().some((n) => n.courseId === this.courseId() && n.status === 'Pending'),
    );
    protected readonly courseError = computed(() => (this.submitted() && this.courseId() === null ? 'اختر الكورس' : null));

    constructor() {
        this.load();
    }

    protected load(): void {
        this.failed.set(false);
        this.data.set(null);
        this.courses.set(null);
        this.http.get<NoteRequestDto[]>('/api/student/notes').subscribe({
            next: (l) => this.data.set(l ?? []),
            error: () => this.failed.set(true),
        });
        this.http.get<MyCourseDto[]>('/api/student/my-courses').subscribe({
            next: (l) => this.courses.set(l ?? []),
            error: () => this.failed.set(true),
        });
    }

    protected onCourse(v: string): void {
        this.courseId.set(v ? Number(v) : null);
        this.formError.set(null);
    }

    protected statusText(s: string | undefined): string { return STATUS[s ?? ''] ?? '—'; }
    protected date(iso: string | null | undefined): string { return cairoDate(iso); }

    protected submit(): void {
        this.submitted.set(true);
        this.formError.set(null);
        if (this.courseError() || this.pendingForSelected() || this.saving()) return;

        this.saving.set(true);
        this.http
            .post<NoteRequestDto>('/api/student/notes', { courseId: this.courseId(), message: this.message().trim() || null })
            .pipe(finalize(() => this.saving.set(false)))
            .subscribe({
                next: (n) => {
                    this.data.update((l) => [n, ...(l ?? [])]);
                    this.message.set('');
                    this.submitted.set(false);
                    this.toast.success('تم إرسال طلب المذكرة للمدرس');
                },
                error: (err) => {
                    const e = toApiError(err);
                    this.formError.set(
                        e.code === 'NOTE_ALREADY_PENDING' ? 'عندك طلب مذكرة معلّق لهذا الكورس، استنى رد المدرس.' : (e.errors?.['message']?.[0] ?? e.message),
                    );
                },
            });
    }

    protected download(f: NoteFileDto): void {
        if (this.downloadingId() !== null) return;
        this.downloadingId.set(f.id!);
        this.http
            .get(`/api/student/notes/files/${f.id}`, { responseType: 'blob' })
            .pipe(finalize(() => this.downloadingId.set(null)))
            .subscribe({
                next: (blob) => saveBlob(blob, safeName(f.fileName)),
                error: (err) => this.toast.error(toApiError(err).message),
            });
    }
}