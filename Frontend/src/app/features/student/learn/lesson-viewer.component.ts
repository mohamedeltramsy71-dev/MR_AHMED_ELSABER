import { HttpClient } from '@angular/common/http';
import {
    ChangeDetectionStrategy, Component, DOCUMENT, ElementRef, OnDestroy, OnInit, inject, input, signal, viewChild,
} from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { LearnLessonDto } from '../../../core/api/models';
import { formatDuration } from '../../../core/utils/ar-format';
import { toApiError } from '../../../core/utils/error-mapper';

const SAVE_EVERY_MS = 10_000;
const MAX_SECONDS = 86_400;
const PLAYER_VERSION = '0.0.11';

/** عارض الدرس (فيديو / PDF / نص). المشغّل بيعمل نسخة جديدة منه لكل درس. */
@Component({
    selector: 'app-lesson-viewer',
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './lesson-viewer.component.html',
    styleUrl: './lesson-viewer.component.scss',
})
export class LessonViewerComponent implements OnInit, OnDestroy {
    private readonly http = inject(HttpClient);
    private readonly sanitizer = inject(DomSanitizer);
    private readonly doc = inject(DOCUMENT);

    readonly lesson = input.required<LearnLessonDto>();
    private readonly frame = viewChild<ElementRef<HTMLIFrameElement>>('frame');

    protected readonly duration = formatDuration;

    // فيديو
    protected readonly videoSrc = signal<SafeResourceUrl | null>(null);
    protected readonly resumedAt = signal(0);
    private origin = '*';
    private seconds = 0;
    private savedAt = 0;
    private playing = false;
    private timer: ReturnType<typeof setInterval> | null = null;

    // PDF
    protected readonly pdfState = signal<'loading' | 'ready' | 'error'>('loading');
    protected readonly pdfSrc = signal<SafeResourceUrl | null>(null);
    protected readonly pdfError = signal('');
    private pdfUrl: string | null = null;

    ngOnInit(): void {
        const l = this.lesson();
        if (l.lessonType === 'Video') this.initVideo(l);
        else if (l.lessonType === 'Pdf') this.loadPdf();
    }

    ngOnDestroy(): void {
        this.doc.defaultView?.removeEventListener('message', this.onMessage);
        if (this.timer) clearInterval(this.timer);
        this.save();
        if (this.pdfUrl) URL.revokeObjectURL(this.pdfUrl);
    }

    // ===== الفيديو =====
    private initVideo(l: LearnLessonDto): void {
        const url = (l.contentUrl ?? '').trim();
        if (!/^https:\/\/\S+$/i.test(url)) return; // مش بنعرض إلا روابط https
        try {
            this.origin = new URL(url).origin;
        } catch {
            return;
        }
        this.seconds = l.lastPositionSeconds ?? 0;
        this.savedAt = this.seconds;
        this.videoSrc.set(this.sanitizer.bypassSecurityTrustResourceUrl(url));
        this.doc.defaultView?.addEventListener('message', this.onMessage);
        this.timer = setInterval(() => {
            if (this.playing) this.save();
        }, SAVE_EVERY_MS);
    }

    private readonly onMessage = (e: MessageEvent): void => {
        const win = this.frame()?.nativeElement.contentWindow;
        if (!win || e.source !== win) return;

        let msg: { context?: string; event?: string; value?: { seconds?: number } };
        try {
            msg = typeof e.data === 'string' ? JSON.parse(e.data) : e.data;
        } catch {
            return;
        }
        if (!msg || msg.context !== 'player.js') return;

        switch (msg.event) {
            case 'ready':
                for (const ev of ['timeupdate', 'play', 'pause', 'ended']) this.post('addEventListener', ev);
                if ((this.lesson().lastPositionSeconds ?? 0) > 5) {
                    this.post('setCurrentTime', this.lesson().lastPositionSeconds);
                    this.resumedAt.set(this.lesson().lastPositionSeconds ?? 0);
                }
                break;
            case 'timeupdate':
                if (typeof msg.value?.seconds === 'number') this.seconds = Math.floor(msg.value.seconds);
                this.playing = true;
                break;
            case 'play':
                this.playing = true;
                break;
            case 'pause':
            case 'ended':
                this.playing = false;
                this.save();
                break;
        }
    };

    private post(method: string, value?: unknown): void {
        const win = this.frame()?.nativeElement.contentWindow;
        if (!win) return;
        win.postMessage(
            JSON.stringify({
                context: 'player.js', version: PLAYER_VERSION, method, value,
                listener: typeof value === 'string' ? value : undefined,
            }),
            this.origin,
        );
    }

    private save(): void {
        const s = Math.min(MAX_SECONDS, Math.max(0, Math.floor(this.seconds)));
        if (s <= 0 || s === this.savedAt) return;
        this.savedAt = s;
        this.http
            .put<void>(`/api/student/lessons/${this.lesson().id}/position`, { seconds: s })
            .subscribe({ error: () => undefined });
    }

    // ===== PDF =====
    protected loadPdf(): void {
        const l = this.lesson();
        if (!l.contentUrl) {
            this.pdfState.set('error');
            this.pdfError.set('المدرس لم يرفع ملف هذا الدرس بعد.');
            return;
        }
        this.pdfState.set('loading');
        this.http.get(`/api/student/lessons/${l.id}/file`, { responseType: 'blob' }).subscribe({
            next: (blob) => {
                if (this.pdfUrl) URL.revokeObjectURL(this.pdfUrl);
                this.pdfUrl = URL.createObjectURL(new Blob([blob], { type: 'application/pdf' }));
                this.pdfSrc.set(this.sanitizer.bypassSecurityTrustResourceUrl(this.pdfUrl));
                this.pdfState.set('ready');
            },
            error: (err) => {
                this.pdfError.set(toApiError(err).message);
                this.pdfState.set('error');
            },
        });
    }

    protected openPdf(): void {
        if (this.pdfUrl) this.doc.defaultView?.open(this.pdfUrl, '_blank');
    }

    protected downloadPdf(): void {
        if (!this.pdfUrl) return;
        const a = this.doc.createElement('a');
        a.href = this.pdfUrl;
        a.download = `${this.lesson().title ?? 'lesson'}.pdf`;
        a.click();
    }
}