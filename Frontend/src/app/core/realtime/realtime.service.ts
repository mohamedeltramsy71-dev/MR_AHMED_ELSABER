import { Injectable, inject, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { Subject, firstValueFrom } from 'rxjs';
import { ChatMessageDto, NotificationDto } from '../api/models';
import { AuthService } from '../auth/auth.service';

export type RtStatus = 'disconnected' | 'connecting' | 'connected' | 'reconnecting';

/** الأحداث ممكن توصل كمعاملات منفصلة أو ككائن واحد، فبنقبل الشكلين */
function named<K extends string>(args: unknown[], keys: readonly K[]): Record<K, unknown> {
    const out = {} as Record<K, unknown>;
    const first = args[0];
    if (first && typeof first === 'object' && !Array.isArray(first)) {
        const o = first as Record<string, unknown>;
        for (const k of keys) out[k] = o[k] ?? o[k.charAt(0).toUpperCase() + k.slice(1)];
    } else {
        keys.forEach((k, i) => (out[k] = args[i]));
    }
    return out;
}

const num = (v: unknown): number | null => (typeof v === 'number' && Number.isFinite(v) ? v : null);

@Injectable({ providedIn: 'root' })
export class RealtimeService {
    private readonly auth = inject(AuthService);

    readonly status = signal<RtStatus>('disconnected');
    /** المستخدمين المتصلين اللي وصلنا عنهم PresenceChanged */
    readonly online = signal<ReadonlySet<number>>(new Set());

    private readonly message = new Subject<ChatMessageDto>();
    private readonly read = new Subject<{ conversationId: number }>();
    private readonly typingSub = new Subject<{ conversationId: number; isTyping: boolean }>();
    private readonly presence = new Subject<{ userId: number; isOnline: boolean }>();
    private readonly notification = new Subject<NotificationDto>();
    private readonly unread = new Subject<{ notifications: number; messages: number }>();
    private readonly reconnected = new Subject<void>();

    readonly message$ = this.message.asObservable();
    readonly read$ = this.read.asObservable();
    readonly typing$ = this.typingSub.asObservable();
    readonly presence$ = this.presence.asObservable();
    readonly notification$ = this.notification.asObservable();
    readonly unread$ = this.unread.asObservable();
    readonly reconnected$ = this.reconnected.asObservable();

    private hub: HubConnection | null = null;
    private wanted = false;
    private everConnected = false;
    private attempt = 0;
    private timer: ReturnType<typeof setTimeout> | null = null;

    get connected(): boolean {
        return this.hub?.state === HubConnectionState.Connected;
    }

    connect(): void {
        if (this.hub || !this.auth.hasSession()) return;
        this.wanted = true;
        this.hub = this.build();
        void this.start();
    }

    disconnect(): void {
        this.wanted = false;
        if (this.timer) clearTimeout(this.timer);
        this.timer = null;
        const h = this.hub;
        this.hub = null;
        this.everConnected = false;
        this.attempt = 0;
        this.online.set(new Set());
        this.status.set('disconnected');
        if (h) void h.stop().catch(() => undefined);
    }

    // ===== أوامر العميل =====
    async send(conversationId: number, content: string): Promise<ChatMessageDto> {
        if (!this.hub || !this.connected) throw new Error('OFFLINE');
        return this.hub.invoke<ChatMessageDto>('SendMessage', conversationId, content);
    }

    async markAsRead(conversationId: number): Promise<void> {
        if (!this.hub || !this.connected) throw new Error('OFFLINE');
        await this.hub.invoke('MarkAsRead', conversationId);
    }

    typing(conversationId: number, isTyping: boolean): void {
        if (this.hub && this.connected) this.hub.invoke('Typing', conversationId, isTyping).catch(() => undefined);
    }

    // ===== داخلي =====
    private async token(): Promise<string> {
        if (this.auth.needsRefresh()) {
            try {
                await firstValueFrom(this.auth.refresh());
            } catch {
                /* الباك هيرفض لو التوكن منتهي، وهنعيد المحاولة */
            }
        }
        return this.auth.accessToken ?? '';
    }

    private build(): HubConnection {
        const hub = new HubConnectionBuilder()
            .withUrl('/hubs/app', { accessTokenFactory: () => this.token() })
            .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
            .configureLogging(LogLevel.Warning)
            .build();

        hub.on('ReceiveMessage', (m: ChatMessageDto) => this.message.next(m));

        hub.on('MessagesRead', (...a: unknown[]) => {
            const v = named(a, ['conversationId', 'readAt'] as const);
            const id = num(v.conversationId);
            if (id !== null) this.read.next({ conversationId: id });
        });

        hub.on('UserTyping', (...a: unknown[]) => {
            const v = named(a, ['conversationId', 'isTyping'] as const);
            const id = num(v.conversationId);
            if (id !== null) this.typingSub.next({ conversationId: id, isTyping: !!v.isTyping });
        });

        hub.on('PresenceChanged', (...a: unknown[]) => {
            const v = named(a, ['userId', 'isOnline'] as const);
            const id = num(v.userId);
            if (id === null) return;
            const on = !!v.isOnline;
            this.online.update((s) => {
                const n = new Set(s);
                if (on) n.add(id);
                else n.delete(id);
                return n;
            });
            this.presence.next({ userId: id, isOnline: on });
        });

        hub.on('ReceiveNotification', (n: NotificationDto) => this.notification.next(n));

        hub.on('UnreadCountChanged', (...a: unknown[]) => {
            const v = named(a, ['notifications', 'messages'] as const);
            const n = num(v.notifications);
            const m = num(v.messages);
            if (n !== null && m !== null) this.unread.next({ notifications: n, messages: m });
        });

        hub.onreconnecting(() => this.status.set('reconnecting'));
        hub.onreconnected(() => {
            this.status.set('connected');
            this.reconnected.next();
        });
        hub.onclose(() => {
            if (!this.wanted || hub !== this.hub) return;
            this.schedule();
        });

        return hub;
    }

    private async start(): Promise<void> {
        const hub = this.hub;
        if (!hub || !this.wanted) return;
        this.status.set(this.everConnected ? 'reconnecting' : 'connecting');
        try {
            await hub.start();
            if (hub !== this.hub) return;
            this.attempt = 0;
            this.status.set('connected');
            if (this.everConnected) this.reconnected.next();
            this.everConnected = true;
        } catch {
            if (!this.wanted || hub !== this.hub) return;
            this.schedule();
        }
    }

    private schedule(): void {
        this.status.set('reconnecting');
        const delay = Math.min(30_000, 2000 * 2 ** this.attempt++);
        if (this.timer) clearTimeout(this.timer);
        this.timer = setTimeout(() => void this.start(), delay);
    }
}