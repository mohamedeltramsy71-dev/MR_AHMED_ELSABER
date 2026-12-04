import { HttpClient, HttpEventType } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { Dialog } from 'primeng/dialog';
import { LessonDto, UpsertLessonRequest } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { toApiError } from '../../../core/utils/error-mapper';
import { RichTextComponent } from '../../../shared/ui/rich-text.component';

type LType = 'Video' | 'Pdf' | 'Text';

const TYPES: { key: LType; label: string; icon: string }[] = [
    { key: 'Video', label: 'فيديو', icon: 'video' },
    { key: 'Pdf', label: 'ملف PDF', icon: 'file-pdf' },
    { key: 'Text', label: 'نص', icon: 'align-left' },
];

const MAX_PDF = 20 * 1024 * 1024;

@Component({
    selector: 'app-lesson-dialog',
    imports: [Dialog, RichTextComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './lesson-dialog.component.html',
    styleUrl: './lesson-dialog.component.scss',
})
export class LessonDialogComponent implements OnInit {
    private readonly http = inject(HttpClient);
    private readonly toast = inject(ToastService);

    readonly sectionId = input.required<number>();
    readonly lesson = input<LessonDto | null>(null);
    readonly closed = output<void>();
    readonly done = output<void>();

    protected readonly types = TYPES;
    protected readonly isEdit = computed(() => !!this.lesson());

    protected readonly type = signal<LType>('Video');
    protected readonly title = signal('');
    protected readonly url = signal('');
    protected readonly minutes = signal('');
    protected readonly seconds = signal('');
    protected readonly html = signal('');
    protected readonly initialHtml = signal('');
    protected readonly file = signal<File | null>(null);
    protected readonly dragging = signal(false);

    protected readonly submitted = signal(false);
    protected readonly saving = signal(false);
    protected readonly progress = signal<number | null>(null);
    protected readonly server = signal<Record<string, string>>({});
    protected readonly formError = signal<string | null>(null);

    protected readonly hasFile = computed(() => !!this.lesson()?.contentUrl);

    // ===== الأخطاء =====
    protected readonly titleError = computed(() => {
        if (this.server()['title']) return this.server()['title'];
        if (!this.submitted()) return null;
        const t = this.title().trim();
        return !t ? 'عنوان الدرس مطلوب' : t.length > 200 ? 'الحد الأقصى 200 حرف' : null;
    });

    protected readonly urlError = computed(() => {
        if (this.server()['contentUrl']) return this.server()['contentUrl'];
        if (!this.submitted() || this.type() !== 'Video') return null;
        const u = this.url().trim();
        return !u ? 'رابط الفيديو مطلوب' : !/^https:\/\/\S+$/i.test(u) ? 'الرابط لازم يبدأ بـ https://' : null;
    });

    protected readonly durError = computed(() => {
        if (this.server()['durationSeconds']) return this.server()['durationSeconds'];
        if (!this.submitted() || this.type() !== 'Video') return null;
        return this.parseDuration() === undefined ? 'مدة غير صحيحة (الثواني من 0 إلى 59)' : null;
    });

    protected readonly textError = computed(() => {
        if (this.server()['textContent']) return this.server()['textContent'];
        if (!this.submitted() || this.type() !== 'Text') return null;
        const plain = new DOMParser().parseFromString(this.html(), 'text/html').body.textContent ?? '';
        return plain.trim() ? null : 'محتوى الدرس مطلوب';
    });

    protected readonly fileError = computed(() => {
        if (!this.submitted() || this.type() !== 'Pdf') return null;
        return !this.isEdit() && !this.file() ? 'اختر ملف PDF' : null;
    });

    ngOnInit(): void {
        const l = this.lesson();
        if (!l) return;
        this.type.set((l.lessonType as LType) ?? 'Video');
        this.title.set(l.title ?? '');
        if (l.lessonType === 'Video') {
            this.url.set(l.contentUrl ?? '');
            if (l.durationSeconds) {
                this.minutes.set(String(Math.floor(l.durationSeconds / 60)));
                this.seconds.set(String(l.durationSeconds % 60));
            }
        }
        if (l.lessonType === 'Text') {
            this.initialHtml.set(l.textContent ?? '');
            this.html.set(l.textContent ?? '');
        }
    }

    protected setType(t: LType): void {
        if (!this.isEdit()) this.type.set(t);
    }

    protected clear(key: string): void {
        if (!this.server()[key]) return;
        this.server.update((s) => {
            const { [key]: _removed, ...rest } = s;
            return rest;
        });
    }

    /** المدة بالثواني، null لو فاضية، undefined لو غلط */
    private parseDuration(): number | null | undefined {
        const m = this.minutes().trim();
        const s = this.seconds().trim();
        if (!m && !s) return null;
        if ((m && !/^\d{1,4}$/.test(m)) || (s && !/^\d{1,2}$/.test(s))) return undefined;
        if (s && Number(s) > 59) return undefined;
        return Number(m || 0) * 60 + Number(s || 0);
    }

    // ===== الملف =====
    protected onPick(event: Event): void {
        const input = event.target as HTMLInputElement;
        this.takeFile(input.files?.[0]);
        input.value = '';
    }

    protected onDragOver(event: DragEvent): void {
        event.preventDefault();
        this.dragging.set(true);
    }

    protected onDrop(event: DragEvent): void {
        event.preventDefault();
        this.dragging.set(false);
        this.takeFile(event.dataTransfer?.files?.[0]);
    }

    private takeFile(f: File | undefined): void {
        if (!f) return;
        if (f.type !== 'application/pdf' && !f.name.toLowerCase().endsWith('.pdf')) {
            this.toast.error('الملف لازم يكون PDF');
            return;
        }
        if (f.size > MAX_PDF) {
            this.toast.error('حجم الملف أكبر من 20 ميجا');
            return;
        }
        this.file.set(f);
    }

    protected size(bytes: number): string {
        return `${(bytes / 1048576).toFixed(1)} ميجا`;
    }

    // ===== الحفظ =====
    protected save(): void {
        if (this.saving()) return;
        this.submitted.set(true);
        this.formError.set(null);
        this.server.set({});
        if (this.titleError() || this.urlError() || this.durError() || this.textError() || this.fileError()) return;

        const type = this.type();
        const body: UpsertLessonRequest = { title: this.title().trim(), lessonType: type };
        if (type === 'Video') {
            body.contentUrl = this.url().trim();
            body.durationSeconds = this.parseDuration() ?? null;
        } else if (type === 'Text') {
            body.textContent = this.html();
        } else if (this.isEdit()) {
            body.contentUrl = this.lesson()?.contentUrl ?? null; // نحافظ على مسار الملف الحالي
        }

        const l = this.lesson();
        const req$ = l
            ? this.http.put<LessonDto>(`/api/lessons/${l.id}`, body)
            : this.http.post<LessonDto>(`/api/sections/${this.sectionId()}/lessons`, body);

        this.saving.set(true);
        req$.subscribe({
            next: (saved) => {
                const file = this.file();
                if (type === 'Pdf' && file) this.upload(saved.id ?? l!.id!, file);
                else this.finish();
            },
            error: (err) => {
                this.saving.set(false);
                this.showError(err);
            },
        });
    }

    private upload(lessonId: number, file: File): void {
        const body = new FormData();
        body.append('file', file);
        this.progress.set(0);

        this.http
            .post(`/api/lessons/${lessonId}/file`, body, { reportProgress: true, observe: 'events' })
            .subscribe({
                next: (ev) => {
                    if (ev.type === HttpEventType.UploadProgress && ev.total) {
                        this.progress.set(Math.round((ev.loaded / ev.total) * 100));
                    } else if (ev.type === HttpEventType.Response) {
                        this.finish();
                    }
                },
                error: (err) => {
                    this.progress.set(null);
                    const msg = toApiError(err).message;
                    if (this.isEdit()) {
                        this.saving.set(false);
                        this.formError.set(msg);
                        return;
                    }
                    // الدرس اتنشأ فعلًا، فنقفل ونخلّي المدرس يرفع الملف من الدرس نفسه
                    this.toast.error(`تم إنشاء الدرس لكن فشل رفع الملف: ${msg}. افتح الدرس وارفع الملف من جديد.`);
                    this.done.emit();
                    this.closed.emit();
                },
            });
    }

    private finish(): void {
        this.saving.set(false);
        this.progress.set(null);
        this.toast.success(this.isEdit() ? 'تم حفظ الدرس' : 'تمت إضافة الدرس');
        this.done.emit();
        this.closed.emit();
    }

    private showError(err: unknown): void {
        const e = toApiError(err);
        const map: Record<string, string> = {};
        const rest: string[] = [];
        for (const [key, messages] of Object.entries(e.errors ?? {})) {
            const k = key.charAt(0).toLowerCase() + key.slice(1);
            const msg = messages?.[0];
            if (!msg) continue;
            if (['title', 'contentUrl', 'textContent', 'durationSeconds'].includes(k)) map[k] = msg;
            else rest.push(msg);
        }
        this.server.set(map);
        if (!Object.keys(map).length || rest.length) this.formError.set(rest[0] ?? e.message);
    }
}