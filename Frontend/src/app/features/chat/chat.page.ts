import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DOCUMENT, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { ChatMessageDto, ConversationDto } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { parseUtc, timeAgo } from '../../core/utils/date.utils';
import { toApiError } from '../../core/utils/error-mapper';
import { ChatThreadComponent } from './chat-thread.component';

type Filter = 'all' | 'unread';

@Component({
    selector: 'app-chat-page',
    imports: [ChatThreadComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './chat.page.html',
    styleUrl: './chat.page.scss',
})
export class ChatPage implements OnInit {
    private readonly http = inject(HttpClient);
    private readonly rt = inject(RealtimeService);
    private readonly auth = inject(AuthService);
    private readonly route = inject(ActivatedRoute);
    private readonly win = inject(DOCUMENT).defaultView;

    protected readonly isTeacher = computed(() => this.auth.role() === 'Teacher');
    protected readonly me = computed(() => this.auth.user()?.id ?? 0);

    protected readonly list = signal<ConversationDto[]>([]);
    protected readonly selected = signal<ConversationDto | null>(null);
    protected readonly loading = signal(true);
    protected readonly error = signal<string | null>(null);
    protected readonly search = signal('');
    protected readonly filter = signal<Filter>('all');
    protected readonly mobile = signal(false);
    private readonly online = signal<Record<number, boolean>>({});
    private loaded = false;

    protected readonly unreadTotal = computed(() => this.list().filter((c) => (c.unreadCount ?? 0) > 0).length);

    protected readonly filtered = computed(() => {
        const q = this.search().trim().toLowerCase();
        const onlyUnread = this.filter() === 'unread';
        return this.list()
            .filter((c) => (!onlyUnread || (c.unreadCount ?? 0) > 0) && (!q || (c.studentName ?? '').toLowerCase().includes(q)))
            .sort((a, b) => this.ts(b) - this.ts(a));
    });

    constructor() {
        const mq = this.win?.matchMedia('(max-width: 899px)');
        if (mq) {
            this.mobile.set(mq.matches);
            mq.addEventListener('change', (e) => this.mobile.set(e.matches));
        }

        this.rt.message$.pipe(takeUntilDestroyed()).subscribe((m) => this.onMessage(m));
        this.rt.presence$.pipe(takeUntilDestroyed()).subscribe((e) => {
            if (e.userId != null) this.online.update((o) => ({ ...o, [e.userId]: e.isOnline }));
        });
        this.rt.reconnected$.pipe(takeUntilDestroyed()).subscribe(() => {
            if (this.isTeacher()) this.fetchList(false);
        });
        this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe(() => {
            if (this.loaded && this.isTeacher()) this.openFromQuery();
        });
    }

    ngOnInit(): void {
        if (this.isTeacher()) this.fetchList(true);
        else this.loadMine();
    }

    // ===== الطالب =====
    protected loadMine(): void {
        this.loading.set(true);
        this.error.set(null);
        this.http.get<ConversationDto>('/api/chat/conversation').subscribe({
            next: (c) => {
                this.selected.set(c);
                this.loading.set(false);
            },
            error: (err) => {
                this.error.set(toApiError(err).message);
                this.loading.set(false);
            },
        });
    }

    // ===== المدرس =====
    protected fetchList(showSkeleton: boolean): void {
        if (showSkeleton) this.loading.set(true);
        this.error.set(null);
        this.http.get<ConversationDto[]>('/api/chat/conversations').subscribe({
            next: (l) => {
                this.list.set(l ?? []);
                this.loading.set(false);
                this.loaded = true;
                if (showSkeleton) this.openFromQuery();
            },
            error: (err) => {
                if (showSkeleton) this.error.set(toApiError(err).message);
                this.loading.set(false);
            },
        });
    }

    private openFromQuery(): void {
        const id = Number(this.route.snapshot.queryParamMap.get('student'));
        if (!id) return;
        const existing = this.list().find((c) => c.studentId === id);
        if (existing) {
            this.open(existing);
            return;
        }
        this.http.post<ConversationDto>(`/api/chat/conversations/with/${id}`, null).subscribe({
            next: (c) => {
                this.list.update((l) => [c, ...l.filter((x) => x.id !== c.id)]);
                this.open(c);
            },
            error: () => undefined,
        });
    }

    protected open(c: ConversationDto): void {
        this.selected.set(c);
    }

    protected backToList(): void {
        this.selected.set(null);
    }

    protected threadOf(): ConversationDto[] {
        const s = this.selected();
        return s ? [s] : [];
    }

    // ===== تحديثات حية للقايمة =====
    private onMessage(m: ChatMessageDto): void {
        if (!this.isTeacher()) return;
        const cid = m.conversationId;
        if (!this.list().some((c) => c.id === cid)) {
            this.fetchList(false); // طالب جديد بعت لأول مرة
            return;
        }
        const mine = m.senderId === this.me();
        const viewing = this.selected()?.id === cid;
        this.list.update((l) =>
            l.map((c) =>
                c.id !== cid
                    ? c
                    : {
                        ...c,
                        lastMessagePreview: m.content || m.attachmentName || '',
                        lastMessageAt: m.sentAt,
                        unreadCount: mine || viewing ? (c.unreadCount ?? 0) : (c.unreadCount ?? 0) + 1,
                    },
            ),
        );
    }

    protected onRead(cid: number): void {
        this.list.update((l) => l.map((c) => (c.id === cid ? { ...c, unreadCount: 0 } : c)));
    }

    protected onActivity(e: { conversationId: number; preview: string; at: string }): void {
        this.list.update((l) =>
            l.map((c) => (c.id === e.conversationId ? { ...c, lastMessagePreview: e.preview, lastMessageAt: e.at } : c)),
        );
    }

    // ===== مساعدات للـ template =====
    protected isOnline(c: ConversationDto): boolean {
        return this.online()[c.studentId ?? 0] ?? c.isOnline ?? false;
    }

    protected when(c: ConversationDto): string {
        return c.lastMessageAt ? timeAgo(c.lastMessageAt) : '';
    }

    private ts(c: ConversationDto): number {
        return parseUtc(c.lastMessageAt)?.getTime() ?? 0;
    }
}