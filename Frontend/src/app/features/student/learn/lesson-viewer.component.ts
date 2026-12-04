import { HttpClient } from '@angular/common/http';
import {
    ChangeDetectionStrategy, Component, DOCUMENT, OnDestroy, OnInit, inject, input, signal,
} from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { LearnLessonDto } from '../../../core/api/models';
import { toApiError } from '../../../core/utils/error-mapper';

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

    // فيديو
    protected readonly videoSrc = signal<SafeResourceUrl | null>(null);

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
        if (this.pdfUrl) URL.revokeObjectURL(this.pdfUrl);
    }

    // ===== الفيديو =====
    private initVideo(l: LearnLessonDto): void {
        const url = (l.embedUrl ?? '').trim();
        if (!/^https:\/\/\S+$/i.test(url)) return; // null أو رابط غير صالح: نعرض "غير متاح"
        this.videoSrc.set(this.sanitizer.bypassSecurityTrustResourceUrl(url));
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