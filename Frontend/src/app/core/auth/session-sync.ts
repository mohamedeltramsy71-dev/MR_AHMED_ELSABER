import { Injectable } from '@angular/core';
import { UserDto } from '../api/models';

export type SyncMessage =
    | { type: 'session'; accessToken: string; expiresAt: string; user: UserDto | null }
    | { type: 'logout' };

@Injectable({ providedIn: 'root' })
export class SessionSync {
    private readonly channel =
        typeof BroadcastChannel !== 'undefined' ? new BroadcastChannel('lms-session') : null;

    post(message: SyncMessage): void {
        this.channel?.postMessage(message);
    }

    listen(handler: (message: SyncMessage) => void): void {
        if (this.channel) {
            this.channel.onmessage = (e: MessageEvent<SyncMessage>) => handler(e.data);
        }
    }
}