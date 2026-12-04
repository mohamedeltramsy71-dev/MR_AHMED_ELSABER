import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import {
    ChangeDetectionStrategy, Component, DOCUMENT, ElementRef, Injector, OnDestroy, OnInit, afterNextRender,
    computed, inject, input, output, signal, viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { firstValueFrom } from 'rxjs';
import { ChatMessageDto, ConversationDto } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { ToastService } from '../../core/services/toast.service';
import { parseUtc } from '../../core/utils/date.utils';
import { toApiError } from '../../core/utils/error-mapper';
import { fileSize } from '../../core/utils/file.utils';
import { StudentBadgesStore } from '../../layout/student-badges.store';
import { TeacherBadgesStore } from '../../layout/teacher-badges.store';
import { MessageAttachmentComponent } from './message-attachment.component';

const PAGE = 30;
const MAX_LEN = 4000;
const MAX_FILE = 10 * 1_048_576;
const ALLOWED = /\.(jpe?g|png|webp|pdf)$/i;

const dayKey = new Intl.DateTimeFormat('en-CA', { timeZone: 'Africa/Cairo' });
const dayLong = new Intl.DateTimeFormat('ar-EG', { timeZone: 'Africa/Cairo', weekday: 'long', day: 'numeric', month: 'long' });
const timeFmt = new Intl.DateTimeFormat('ar-EG', { timeZone: 'Africa/Cairo', hour: 'numeric', minute: '2-digit' });

const byId = (a: ChatMessageDto, b: ChatMessageDto) => (a.id ?? 0) - (b.id ?? 0);
const merge = (a: ChatMessageDto[], b: ChatMessageDto[]): ChatMessageDto[] => {
    const map = new Map<number, ChatMessageDto>();
    for (const m of [...a, ...b]) if (m.id != null) map.set(m.id, m);
    return [...map.values()].sort(byId);
};

@Component({
    selector: 'app-chat-thread',
    imports: [MessageAttachmentComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './chat-thread.component.html',
    styleUrl: './chat-thread.component.scss',
    host: { '(document:visibilitychange)': 'onVisible()' },
})
export class ChatThreadComponent implements OnInit, OnDestroy {
    private readonly http = inject(HttpClient);
    private readonly rt = inject(RealtimeService);
    private readonly auth = inject(AuthService);
    private readonly toast = inject(ToastService);
    private readonly doc = inject(DOCUMENT);
    private readonly injector = inject(Injector);
    private readonly teacherBadges = inject(TeacherBadgesStore);
    private readonly studentBadges = inject(StudentBadgesStore);

    readonly conversation = input.required<ConversationDto>();
    readonly showBack = input(false);
    readonly back = output<void>();
    readonly read = output<number>();
    readonly activity = output<{ conversationId: number; preview: string; at: string }>();

    private readonly scroller = viewChild<ElementRef<HTMLDivElement>>('scroller');
    private readonly composer = viewChild<ElementRef<HTMLTextAreaElement>>('composer');

    protected readonly fileSize = fileSize;
    protected readonly maxLen = MAX_LEN;

    protected readonly cid = computed(() => this.conversation().id!);
    protected readonly me = computed(() => this.auth.user()?.id ?? 0);
    protected readonly isTeacher = computed(() => this.auth.role() === 'Teacher');
    protected readonly peerId = computed(() => (this.isTeacher() ? this.conversation().studentId : this.conversation().teacherId) ?? 0);
    protected readonly peerName = computed(() => (this.isTeacher() ? this.conversation().studentName : this.conversation().teacherName) ?? '—');
    private readonly presence = signal<boolean | null>(null);
    protected readonly peerOnline = computed(() => this.presence() ?? this.conversation().isOnline ?? false);
    protected readonly reconnecting = computed(() => this.rt.status() === 'reconnecting');

    protected readonly messages = signal<ChatMessageDto[]>([]);
    protected readonly loading = signal(true);
    protected readonly loadingMore = signal(false);
    protected readonly hasMore = signal(false);
    protected readonly failed = signal(false);
    protected readonly peerTyping = signal(false);
    protected readonly newCount = signal(0);

    protected readonly draft = signal('');
    protected readonly file = signal<File | null>(null);
    protected readonly sending = signal(false);
    protected readonly sendError = signal<string | null>(null);

    protected readonly canSend = computed(
        () => (!!this.draft().trim() || !!this.file()) && this.draft().length <= MAX_LEN && !this.sending(),
    );

    protected readonly groups = computed(() => {
        const out: { key: string; label: string; items: ChatMessageDto[] }[] = [];
        const today = dayKey.format(new Date());
        const yesterday = dayKey.format(new Date(Date.now() - 86_400_000));
        for (const m of this.messages()) {
            const d = parseUtc(m.sentAt) ?? new Date();
            const key = dayKey.format(d);
            let g = out[out.length - 1];
            if (!g || g.key !== key) {
                g = { key, label: key === today ? 'اليوم' : key === yesterday ? 'أمس' : dayLong.format(d), items: [] };
                out.push(g);
            }
            g.items.push(m);
        }
        return out;
    });

    private lastTyping = 0;
    private typingOff: ReturnType<typeof setTimeout> | null = null;
    private peerTimer: ReturnType<typeof setTimeout> | null = null;

    constructor() {
        this.rt.message$.pipe(takeUntilDestroyed()).subscribe((m) => this.onIncoming(m));
        this.rt.read$.pipe(takeUntilDestroyed()).subscribe((e) => {
            if (e.conversationId !== this.cid()) return;
            this.messages.update((l) => l.map((x) => (x.senderId === this.me() && !x.isRead ? { ...x, isRead: true } : x)));
        });
        this.rt.typing$.pipe(takeUntilDestroyed()).subscribe((e) => {
            if (e.conversationId === this.cid()) this.setPeerTyping(e.isTyping);
        });
        this.rt.presence$.pipe(takeUntilDestroyed()).subscribe((e) => {
            if (e.userId === this.peerId()) this.presence.set(e.isOnline);
        });
        this.rt.reconnected$.pipe(takeUntilDestroyed()).subscribe(() => this.catchUp());
    }

    ngOnInit(): void {
        this.load();
    }

    ngOnDestroy(): void {
        this.stopTyping();
        if (this.peerTimer) clearTimeout(this.peerTimer);
    }

    // ===== التحميل =====
    protected load(): void {
        this.loading.set(true);
        this.failed.set(false);
        this.http.get<ChatMessageDto[]>(`/api/chat/conversations/${this.cid()}/messages`, { params: { take: PAGE } }).subscribe({
            next: (list) => {
                this.messages.set([...(list ?? [])].sort(byId));
                this.hasMore.set((list?.length ?? 0) >= PAGE);
                this.loading.set(false);
                this.scrollBottom(false);
                this.markRead();
            },
            error: () => {
                this.failed.set(true);
                this.loading.set(false);
            },
        });
    }

    protected loadMore(): void {
        const first = this.messages()[0]?.id;
        if (!first || this.loadingMore()) return;
        const el = this.scroller()?.nativeElement;
        const heightBefore = el?.scrollHeight ?? 0;
        const topBefore = el?.scrollTop ?? 0;

        this.loadingMore.set(true);
        this.http.get<ChatMessageDto[]>(`/api/chat/conversations/${this.cid()}/messages`, { params: { beforeId: first, take: PAGE } }).subscribe({
            next: (list) => {
                this.messages.update((l) => merge(list ?? [], l));
                this.hasMore.set((list?.length ?? 0) >= PAGE);
                this.loadingMore.set(false);
                // نثبّت مكان القراءة بدل ما الشاشة تقفز
                afterNextRender(() => {
                    const e = this.scroller()?.nativeElement;
                    if (e) e.scrollTop = topBefore + (e.scrollHeight - heightBefore);
                }, { injector: this.injector });
            },
            error: (err) => {
                this.loadingMore.set(false);
                this.toast.error(toApiError(err).message);
            },
        });
    }

    /** بعد إعادة الاتصال: نجيب الرسائل اللي فاتتنا */
    private catchUp(): void {
        if (this.loading()) return;
        this.http.get<ChatMessageDto[]>(`/api/chat/conversations/${this.cid()}/messages`, { params: { take: PAGE } }).subscribe({
            next: (list) => {
                const near = this.nearBottom();
                this.messages.update((l) => merge(l, list ?? []));
                if (near) this.scrollBottom(false);
                if (this.visible()) this.markRead();
            },
            error: () => undefined,
        });
    }

    // ===== الاستقبال =====
    private onIncoming(m: ChatMessageDto): void {
        if (m.conversationId !== this.cid()) return;
        const near = this.nearBottom();
        this.messages.update((l) => merge(l, [m]));

        if (m.senderId !== this.me()) {
            this.setPeerTyping(false);
            if (this.visible()) this.markRead();
            if (near) this.scrollBottom(true);
            else this.newCount.update((n) => n + 1);
        } else {
            this.scrollBottom(true);
        }
    }

    private setPeerTyping(on: boolean): void {
        if (this.peerTimer) clearTimeout(this.peerTimer);
        this.peerTyping.set(on);
        if (on) {
            if (this.nearBottom()) this.scrollBottom(true);
            this.peerTimer = setTimeout(() => this.peerTyping.set(false), 5000); // لو ما وصلش false
        }
    }

    // ===== القراءة =====
    private visible(): boolean { return this.doc.visibilityState === 'visible'; }

    onVisible(): void {
        if (this.visible() && !this.loading()) this.markRead();
    }

    private markRead(): void {
        const id = this.cid();
        const done = () => {
            this.read.emit(id);
            this.refreshMessagesBadge();
        };
        const viaRest = () =>
            this.http.post<void>(`/api/chat/conversations/${id}/read`, null).subscribe({ next: done, error: () => undefined });

        if (this.rt.connected) this.rt.markAsRead(id).then(done).catch(viaRest);
        else viaRest();
    }

    private refreshMessagesBadge(): void {
        this.http.get<{ count?: number }>('/api/chat/unread-count').subscribe({
            next: (r) => (this.isTeacher() ? this.teacherBadges : this.studentBadges).messages.set(r.count ?? 0),
            error: () => undefined,
        });
    }

    // ===== التمرير =====
    private nearBottom(): boolean {
        const el = this.scroller()?.nativeElement;
        return !el || el.scrollHeight - el.scrollTop - el.clientHeight < 140;
    }

    protected onScroll(): void {
        if (this.newCount() > 0 && this.nearBottom()) this.newCount.set(0);
    }

    private scrollBottom(smooth: boolean): void {
        afterNextRender(() => {
            const el = this.scroller()?.nativeElement;
            if (el) el.scrollTo({ top: el.scrollHeight, behavior: smooth ? 'smooth' : 'auto' });
            this.newCount.set(0);
        }, { injector: this.injector });
    }

    protected toBottom(): void { this.scrollBottom(true); }

    // ===== الكتابة =====
    protected onInput(event: Event): void {
        const el = event.target as HTMLTextAreaElement;
        this.draft.set(el.value);
        el.style.height = 'auto';
        el.style.height = `${Math.min(el.scrollHeight, 140)}px`;
        this.sendError.set(null);

        if (!el.value.trim()) {
            this.stopTyping();
            return;
        }
        const now = Date.now();
        if (now - this.lastTyping > 2500) {
            this.lastTyping = now;
            this.rt.typing(this.cid(), true);
        }
        if (this.typingOff) clearTimeout(this.typingOff);
        this.typingOff = setTimeout(() => this.stopTyping(), 4000);
    }

    protected stopTyping(): void {
        if (this.typingOff) clearTimeout(this.typingOff);
        this.typingOff = null;
        if (this.lastTyping) {
            this.lastTyping = 0;
            this.rt.typing(this.cid(), false);
        }
    }

    protected onKeydown(e: KeyboardEvent): void {
        if (e.key !== 'Enter' || e.shiftKey || e.isComposing) return;
        // على الموبايل Enter بيعمل سطر جديد
        if (this.doc.defaultView?.matchMedia('(pointer: coarse)').matches) return;
        e.preventDefault();
        void this.send();
    }

    protected onFile(event: Event): void {
        const input = event.target as HTMLInputElement;
        const f = input.files?.[0];
        input.value = '';
        if (!f) return;
        if (!ALLOWED.test(f.name)) {
            this.toast.error('نوع الملف غير مسموح، اختر صورة (jpg / png / webp) أو PDF');
            return;
        }
        if (f.size > MAX_FILE) {
            this.toast.error('حجم الملف أكبر من 10 ميجا');
            return;
        }
        this.file.set(f);
    }

    // ===== الإرسال =====
    protected async send(): Promise<void> {
        if (!this.canSend()) return;
        const id = this.cid();
        const text = this.draft().trim();
        const file = this.file();

        this.sending.set(true);
        this.sendError.set(null);
        try {
            let msg: ChatMessageDto;
            if (file) {
                const body = new FormData();
                body.append('file', file);
                if (text) body.append('content', text);
                msg = await firstValueFrom(this.http.post<ChatMessageDto>(`/api/chat/conversations/${id}/attachment`, body));
            } else {
                msg = await this.sendText(id, text);
            }

            this.messages.update((l) => merge(l, [msg]));
            this.draft.set('');
            this.file.set(null);
            const box = this.composer()?.nativeElement;
            if (box) box.style.height = 'auto';
            this.stopTyping();
            this.scrollBottom(true);
            this.activity.emit({ conversationId: id, preview: text || file?.name || '', at: msg.sentAt ?? new Date().toISOString() });
        } catch (err) {
            this.sendError.set(this.errorText(err)); // النص بيفضل في الحقل عشان تعيد الإرسال
        } finally {
            this.sending.set(false);
        }
    }

    private async sendText(id: number, text: string): Promise<ChatMessageDto> {
        if (this.rt.connected) {
            try {
                return await this.rt.send(id, text);
            } catch (e) {
                if (!(e instanceof Error) || e.message !== 'OFFLINE') throw e; // مش بنكرر الإرسال بعد فشل غامض عشان ما يتكررش
            }
        }
        return firstValueFrom(this.http.post<ChatMessageDto>(`/api/chat/conversations/${id}/messages`, { content: text }));
    }

    private errorText(err: unknown): string {
        if (err instanceof HttpErrorResponse) return toApiError(err).message;
        const msg = err instanceof Error ? err.message : '';
        const m = /([A-Z][A-Z_]{2,}):\s*(.*)$/.exec(msg);
        if (m?.[1] === 'RATE_LIMITED') return 'بتبعت رسائل كتير، استنى شوية وحاول تاني.';
        if (m?.[2]) return m[2];
        return 'تعذّر إرسال الرسالة، حاول تاني.';
    }

    protected time(m: ChatMessageDto): string {
        const d = parseUtc(m.sentAt);
        return d ? timeFmt.format(d) : '';
    }
}