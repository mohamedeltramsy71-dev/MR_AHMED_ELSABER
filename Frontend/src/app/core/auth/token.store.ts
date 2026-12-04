import { Injectable, signal } from '@angular/core';
import { LoginResponse, UserDto } from '../api/models';

const REFRESH_KEY = 'lms.refreshToken';
const FRESH_MARGIN_MS = 60_000; // نجدّد قبل الانتهاء بدقيقة

@Injectable({ providedIn: 'root' })
export class TokenStore {
    private accessToken: string | null = null;
    private expiresAtMs = 0;

    readonly user = signal<UserDto | null>(null);

    get access(): string | null {
        return this.accessToken;
    }

    get refresh(): string | null {
        try {
            return localStorage.getItem(REFRESH_KEY);
        } catch {
            return null;
        }
    }

    /** التوكن موجود وباقي عليه أكتر من دقيقة */
    isFresh(): boolean {
        return !!this.accessToken && this.expiresAtMs - Date.now() > FRESH_MARGIN_MS;
    }

    setSession(res: LoginResponse): void {
        if (!res.accessToken || !res.refreshToken || !res.expiresAt) {
            throw new Error('INVALID_LOGIN_RESPONSE');
        }
        this.accessToken = res.accessToken;
        this.expiresAtMs = Date.parse(res.expiresAt);
        try {
            localStorage.setItem(REFRESH_KEY, res.refreshToken);
        } catch {
            /* التخزين غير متاح: الجلسة تعيش في الذاكرة فقط */
        }
        this.user.set(res.user ?? null);
    }

    /** تحديث الذاكرة فقط (تجديد تم في تبويب آخر) */
    setAccess(accessToken: string, expiresAt: string, user: UserDto | null): void {
        this.accessToken = accessToken;
        this.expiresAtMs = Date.parse(expiresAt);
        this.user.set(user);
    }

    clear(): void {
        this.accessToken = null;
        this.expiresAtMs = 0;
        this.user.set(null);
        try {
            localStorage.removeItem(REFRESH_KEY);
        } catch {
            /* ignore */
        }
    }
}