import { DOCUMENT } from '@angular/common';
import {
    ChangeDetectionStrategy, Component, ElementRef, SecurityContext, afterNextRender, inject, input, output,
    signal, viewChild,
} from '@angular/core';
import { DomSanitizer } from '@angular/platform-browser';

const LINK_RE = /^https?:\/\/[^\s]+\.[^\s]{2,}$/i;

/** محرر نص بسيط: عناوين، عريض، مائل، قوائم، رابط. النص يتنضّف في السيرفر كمان. */
@Component({
    selector: 'app-rich-text',
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `
    <div class="rt" [class.is-invalid]="invalid()">
      <div class="rt__bar" role="toolbar" aria-label="أدوات التنسيق">
        <button type="button" (mousedown)="$event.preventDefault()" (click)="cmd('formatBlock', 'H2')" title="عنوان رئيسي"><b>ع١</b></button>
        <button type="button" (mousedown)="$event.preventDefault()" (click)="cmd('formatBlock', 'H3')" title="عنوان فرعي"><b>ع٢</b></button>
        <button type="button" (mousedown)="$event.preventDefault()" (click)="cmd('formatBlock', 'P')" title="فقرة عادية"><i class="pi pi-align-right"></i></button>
        <span class="rt__sep"></span>
        <button type="button" (mousedown)="$event.preventDefault()" (click)="cmd('bold')" title="عريض"><i class="pi pi-bold"></i></button>
        <button type="button" (mousedown)="$event.preventDefault()" (click)="cmd('italic')" title="مائل"><i class="pi pi-italic"></i></button>
        <span class="rt__sep"></span>
        <button type="button" (mousedown)="$event.preventDefault()" (click)="cmd('insertUnorderedList')" title="قائمة نقطية"><i class="pi pi-list"></i></button>
        <button type="button" (mousedown)="$event.preventDefault()" (click)="cmd('insertOrderedList')" title="قائمة مرقّمة"><i class="pi pi-sort-numeric-down"></i></button>
        <span class="rt__sep"></span>
        <button type="button" (mousedown)="$event.preventDefault()" (click)="openLink()" title="إضافة رابط"><i class="pi pi-link"></i></button>
        <button type="button" (mousedown)="$event.preventDefault()" (click)="cmd('removeFormat')" title="مسح التنسيق"><i class="pi pi-eraser"></i></button>
      </div>

      @if (linkOpen()) {
        <div class="rt__link">
          <input type="url" dir="ltr" [value]="linkUrl()" (input)="linkUrl.set($any($event.target).value); linkError.set(false)"
            (keydown.enter)="$event.preventDefault(); applyLink()" placeholder="https://example.com" aria-label="الرابط" />
          <button type="button" class="ok" (click)="applyLink()">إضافة</button>
          <button type="button" (click)="linkOpen.set(false)">إلغاء</button>
          @if (linkError()) { <small>الرابط غير صحيح، لازم يبدأ بـ https://</small> }
        </div>
      }

      <div #editor class="rt__editor" contenteditable="true" role="textbox" aria-multiline="true"
        aria-label="محتوى الدرس" dir="rtl" (input)="emit()" (paste)="onPaste($event)"></div>
    </div>
  `,
    styles: `
    .rt { border: 1px solid var(--gray-300); border-radius: var(--radius-md); background: #fff; overflow: hidden; }
    .rt:focus-within { border-color: var(--primary-500); box-shadow: 0 0 0 3px rgb(72 202 228 / 25%); }
    .rt.is-invalid { border-color: var(--error-400); }
    .rt__bar { display: flex; flex-wrap: wrap; align-items: center; gap: 2px; padding: 6px; background: var(--gray-50); border-bottom: 1px solid var(--border-color); }
    .rt__bar button { min-width: 36px; height: 36px; border: 0; border-radius: var(--radius-sm); background: transparent; color: var(--gray-700); cursor: pointer; }
    .rt__bar button:hover { background: var(--primary-50); color: var(--primary-700); }
    .rt__sep { width: 1px; height: 22px; margin-inline: 4px; background: var(--gray-300); }
    .rt__link { display: flex; flex-wrap: wrap; align-items: center; gap: var(--space-2); padding: 8px; background: var(--primary-50); border-bottom: 1px solid var(--border-color); }
    .rt__link input { flex: 1 1 200px; min-width: 0; height: 38px; padding: 0 var(--space-3); border: 1px solid var(--gray-300); border-radius: var(--radius-sm); }
    .rt__link button { height: 38px; padding-inline: var(--space-3); border: 0; border-radius: var(--radius-sm); background: #fff; color: var(--gray-700); font-weight: 700; cursor: pointer; }
    .rt__link button.ok { background: var(--primary-700); color: #fff; }
    .rt__link small { flex-basis: 100%; color: var(--error-600); }
    .rt__editor { min-height: 190px; max-height: 360px; overflow-y: auto; padding: var(--space-3) var(--space-4); outline: none; line-height: 1.8; }
    .rt__editor:empty::before { content: 'اكتب محتوى الدرس هنا...'; color: var(--gray-400); }
    .rt__editor ::ng-deep h2 { font-size: var(--fs-xl); margin: 0.6em 0 0.3em; color: var(--primary-900); }
    .rt__editor ::ng-deep h3 { font-size: var(--fs-lg); margin: 0.6em 0 0.3em; color: var(--primary-900); }
    .rt__editor ::ng-deep ul, .rt__editor ::ng-deep ol { padding-inline-start: 1.5rem; }
    .rt__editor ::ng-deep a { color: var(--primary-700); text-decoration: underline; }
  `,
})
export class RichTextComponent {
    private readonly sanitizer = inject(DomSanitizer);
    private readonly doc = inject(DOCUMENT);

    readonly html = input('');
    readonly invalid = input(false);
    readonly changed = output<string>();

    private readonly editor = viewChild.required<ElementRef<HTMLDivElement>>('editor');
    protected readonly linkOpen = signal(false);
    protected readonly linkUrl = signal('https://');
    protected readonly linkError = signal(false);
    private saved: Range | null = null;

    constructor() {
        afterNextRender(() => {
            // المحتوى المحفوظ يتنضّف قبل ما يتحط في المحرر
            this.editor().nativeElement.innerHTML =
                this.sanitizer.sanitize(SecurityContext.HTML, this.html()) ?? '';
        });
    }

    protected cmd(name: string, value?: string): void {
        this.editor().nativeElement.focus();
        this.doc.execCommand(name, false, value);
        this.emit();
    }

    protected emit(): void {
        const el = this.editor().nativeElement;
        this.changed.emit(el.textContent?.trim() ? el.innerHTML : '');
    }

    protected onPaste(event: ClipboardEvent): void {
        event.preventDefault(); // نص عادي بس، من غير تنسيقات جاية من Word أو المواقع
        this.doc.execCommand('insertText', false, event.clipboardData?.getData('text/plain') ?? '');
        this.emit();
    }

    protected openLink(): void {
        const sel = this.doc.getSelection();
        const inside = !!sel && sel.rangeCount > 0 && this.editor().nativeElement.contains(sel.anchorNode);
        this.saved = inside ? sel!.getRangeAt(0).cloneRange() : null;
        this.linkUrl.set('https://');
        this.linkError.set(false);
        this.linkOpen.set(true);
    }

    protected applyLink(): void {
        const url = this.linkUrl().trim();
        if (!LINK_RE.test(url)) {
            this.linkError.set(true);
            return;
        }
        const el = this.editor().nativeElement;
        el.focus();
        const sel = this.doc.getSelection();
        if (!sel) return;

        sel.removeAllRanges();
        const range = this.saved ?? (() => {
            const r = this.doc.createRange();
            r.selectNodeContents(el);
            r.collapse(false);
            return r;
        })();
        sel.addRange(range);

        if (range.collapsed) {
            const a = this.doc.createElement('a');
            a.href = url;
            a.textContent = url;
            a.rel = 'noopener noreferrer';
            range.insertNode(a);
            range.setStartAfter(a);
            range.collapse(true);
        } else {
            this.doc.execCommand('createLink', false, url);
        }
        this.linkOpen.set(false);
        this.emit();
    }
}