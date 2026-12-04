import { HttpClient, HttpEventType } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Dialog } from 'primeng/dialog';
import { TeacherNoteDetailsDto, TeacherNoteDto } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { cairoDate } from '../../../core/utils/date.utils';
import { toApiError } from '../../../core/utils/error-mapper';
import { fileSize } from '../../../core/utils/file.utils';

const ALLOWED = /\.(pdf|docx|pptx|zip|jpe?g|png)$/i;
const MAX_FILES = 5;
const MAX_FILE = 25 * 1_048_576;
const MAX_TOTAL = 30 * 1_048_576;

@Component({
    selector: 'app-note-process-dialog',
    imports: [Dialog, RouterLink],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './note-process-dialog.component.html',
    styleUrl: './note-process-dialog.component.scss',
})
export class NoteProcessDialogComponent implements OnInit {
    private readonly http = inject(HttpClient);
    private readonly toast = inject(ToastService);

    readonly note = input.required<TeacherNoteDto>();
    readonly closed = output<void>();
    readonly changed = output<void>();

    protected readonly fileSize = fileSize;
    protected readonly isPending = computed(() => this.note().status === 'Pending');
    protected readonly details = signal<TeacherNoteDetailsDto | null>(null);

    protected readonly mode = signal<'deliver' | 'reject'>('deliver');
    protected readonly files = signal<File[]>([]);
    protected readonly reply = signal('');
    protected readonly dragging = signal(false);
    protected readonly busy = signal(false);
    protected readonly progress = signal<number | null>(null);
    protected readonly error = signal<string | null>(null);
    protected readonly fileError = signal<string | null>(null);
    protected readonly total = computed(() => this.files().reduce((s, f) => s + f.size, 0));

    ngOnInit(): void {
        if (!this.isPending()) {
            this.http.get<TeacherNoteDetailsDto>(`/api/teacher/notes/${this.note().id}`).subscribe({
                next: (d) => this.details.set(d),
                error: () => undefined,
            });
        }
    }

    protected date(iso: string | null | undefined): string { return cairoDate(iso); }

    // ===== الملفات =====
    protected onPick(event: Event): void {
        const input = event.target as HTMLInputElement;
        this.addFiles(Array.from(input.files ?? []));
        input.value = '';
    }

    protected onDrop(event: DragEvent): void {
        event.preventDefault();
        this.dragging.set(false);
        this.addFiles(Array.from(event.dataTransfer?.files ?? []));
    }

    private addFiles(list: File[]): void {
        this.fileError.set(null);
        const next = [...this.files()];
        for (const f of list) {
            if (!ALLOWED.test(f.name)) { this.fileError.set(`«${f.name}»: نوع الملف غير مسموح`); continue; }
            if (f.size > MAX_FILE) { this.fileError.set(`«${f.name}» أكبر من 25 ميجا`); continue; }
            if (next.length >= MAX_FILES) { this.fileError.set('الحد الأقصى 5 ملفات'); break; }
            if (next.reduce((s, x) => s + x.size, 0) + f.size > MAX_TOTAL) { this.fileError.set('إجمالي الحجم أكبر من 30 ميجا'); continue; }
            if (next.some((x) => x.name === f.name && x.size === f.size)) continue;
            next.push(f);
        }
        this.files.set(next);
    }

    protected removeFile(i: number): void {
        this.files.update((l) => l.filter((_, idx) => idx !== i));
        this.fileError.set(null);
    }

    // ===== التنفيذ =====
    protected submit(): void {
        if (this.busy()) return;
        this.error.set(null);
        if (this.mode() === 'deliver') this.deliver();
        else this.reject();
    }

    private deliver(): void {
        if (this.files().length === 0) {
            this.fileError.set('اختر ملفًا واحدًا على الأقل');
            return;
        }
        const body = new FormData();
        this.files().forEach((f) => body.append('files', f));
        const r = this.reply().trim();
        if (r) body.append('Reply', r);

        this.busy.set(true);
        this.progress.set(0);
        this.http
            .post<TeacherNoteDetailsDto>(`/api/teacher/notes/${this.note().id}/deliver`, body, { reportProgress: true, observe: 'events' })
            .subscribe({
                next: (ev) => {
                    if (ev.type === HttpEventType.UploadProgress && ev.total) this.progress.set(Math.round((ev.loaded / ev.total) * 100));
                    else if (ev.type === HttpEventType.Response) this.finish('تم تسليم المذكرة للطالب');
                },
                error: (err) => this.fail(err),
            });
    }

    private reject(): void {
        this.busy.set(true);
        this.http
            .patch<TeacherNoteDetailsDto>(`/api/teacher/notes/${this.note().id}/reject`, { reply: this.reply().trim() || null })
            .subscribe({ next: () => this.finish('تم رفض الطلب'), error: (err) => this.fail(err) });
    }

    private finish(message: string): void {
        this.busy.set(false);
        this.progress.set(null);
        this.toast.success(message);
        this.changed.emit();
        this.closed.emit();
    }

    private fail(err: unknown): void {
        this.busy.set(false);
        this.progress.set(null);
        const e = toApiError(err);
        if (e.code === 'NOTE_NOT_PENDING') {
            this.toast.error('الطلب ده اتعالج قبل كده');
            this.changed.emit();
            this.closed.emit();
            return;
        }
        this.error.set(Object.values(e.errors ?? {}).flat()[0] ?? e.message);
    }
}