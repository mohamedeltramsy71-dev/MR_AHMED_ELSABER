import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DOCUMENT, OnDestroy, OnInit, computed, inject, input, signal } from '@angular/core';
import { DomSanitizer, SafeUrl } from '@angular/platform-browser';
import { ChatMessageDto } from '../../core/api/models';
import { ToastService } from '../../core/services/toast.service';
import { toApiError } from '../../core/utils/error-mapper';
import { safeName, saveBlob } from '../../core/utils/file.utils';

@Component({
    selector: 'app-message-attachment',
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `
    @if (isImage()) {
      @if (imgSrc(); as src) {
        <button type="button" class="img" (click)="openImage()" [attr.aria-label]="'فتح الصورة ' + name()"><img [src]="src" [alt]="name()" /></button>
      } @else if (failed()) {
        <span class="file file--bad"><i class="pi pi-image"></i><span>تعذّر تحميل الصورة</span></span>
      } @else {
        <span class="ph"><i class="pi pi-spinner pi-spin"></i></span>
      }
    } @else {
      <button type="button" class="file" (click)="download()" [disabled]="busy()">
        <i class="pi" [class.pi-file-pdf]="!busy()" [class.pi-spinner]="busy()" [class.pi-spin]="busy()"></i>
        <span dir="auto">{{ name() }}</span><i class="pi pi-download dl"></i>
      </button>
    }
  `,
    styles: `
    :host { display: block; }
    .img { display: block; padding: 0; border: 0; border-radius: var(--radius-md); background: transparent; cursor: zoom-in; overflow: hidden; }
    .img img { display: block; max-width: min(260px, 100%); max-height: 240px; object-fit: cover; }
    .ph { display: grid; place-items: center; width: 160px; height: 100px; border-radius: var(--radius-md); background: rgb(0 0 0 / 8%); }
    .file { display: inline-flex; align-items: center; gap: var(--space-2); max-width: 100%; padding: var(--space-2) var(--space-3); border: 1px solid rgb(0 0 0 / 12%); border-radius: var(--radius-md); background: rgb(255 255 255 / 85%); color: var(--text-main); font-size: var(--fs-sm); cursor: pointer; }
    .file span { overflow-wrap: anywhere; text-align: start; }
    .file .pi-file-pdf { color: var(--error-600); } .file .dl { color: var(--primary-700); }
    .file--bad { cursor: default; color: var(--error-700); }
  `,
})
export class MessageAttachmentComponent implements OnInit, OnDestroy {
    private readonly http = inject(HttpClient);
    private readonly sanitizer = inject(DomSanitizer);
    private readonly toast = inject(ToastService);
    private readonly win = inject(DOCUMENT).defaultView;

    readonly message = input.required<ChatMessageDto>();

    protected readonly name = computed(() => this.message().attachmentName ?? 'مرفق');
    protected readonly isImage = computed(() => /\.(jpe?g|png|webp)$/i.test(this.name()));
    protected readonly imgSrc = signal<SafeUrl | null>(null);
    protected readonly failed = signal(false);
    protected readonly busy = signal(false);
    private blobUrl: string | null = null;

    ngOnInit(): void {
        if (!this.isImage()) return;
        this.http.get(`/api/chat/attachments/${this.message().id}`, { responseType: 'blob' }).subscribe({
            next: (blob) => {
                this.blobUrl = URL.createObjectURL(blob);
                // blob: مش في قايمة الروابط الآمنة الافتراضية، والملف جاي من السيرفر بصلاحية المحادثة
                this.imgSrc.set(this.sanitizer.bypassSecurityTrustUrl(this.blobUrl));
            },
            error: () => this.failed.set(true),
        });
    }

    ngOnDestroy(): void {
        if (this.blobUrl) URL.revokeObjectURL(this.blobUrl);
    }

    protected openImage(): void {
        if (this.blobUrl) this.win?.open(this.blobUrl, '_blank');
    }

    protected download(): void {
        if (this.busy()) return;
        this.busy.set(true);
        this.http.get(`/api/chat/attachments/${this.message().id}`, { responseType: 'blob' }).subscribe({
            next: (blob) => {
                this.busy.set(false);
                saveBlob(blob, safeName(this.name()));
            },
            error: (err) => {
                this.busy.set(false);
                this.toast.error(toApiError(err).message);
            },
        });
    }
}