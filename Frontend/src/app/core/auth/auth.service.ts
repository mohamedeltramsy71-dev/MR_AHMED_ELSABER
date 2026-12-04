import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject } from '@angular/core';
import { Router } from '@angular/router';
import {
    Observable, catchError, defer, finalize, firstValueFrom, from, map, of, shareReplay, tap,
} from 'rxjs';
import { LoginResponse, UserDto } from '../api/models';
import { SessionSync } from './session-sync';
import { TokenStore } from './token.store';

@Injectable({ providedIn: 'root' })
export class AuthService {
    private readonly http = inject(HttpClient);
    private readonly router = inject(Router);
    private readonly store = inject(TokenStore);
    private readonly sync = inject(SessionSync);

    readonly user = this.store.user.asReadonly();
    readonly isAuthenticated = computed(() => this.user() !== null);
    readonly role = computed(() => this.user()?.role ?? null);

    private inflight$: Observable<void> | null = null;

    constructor() {
        this.sync.listen((msg) => {
            if (msg.type === 'session') {
                this.store.setAccess(msg.accessToken, msg.expiresAt, msg.user);
            } else {
                this.store.clear();
                this.goToLogin();
            }
        });
    }

    get accessToken(): string | null {
        return this.store.access;
    }

    /** عنده جلسة (Refresh Token محفوظ) */
    hasSession(): boolean {
        return !!this.store.refresh;
    }
    /** تحديث بيانات المستخدم الحالي (الاسم / الصورة) بعد تعديل الملف الشخصي */
    patchUser(patch: Partial<UserDto>): void {
        this.store.user.update((u) => (u ? { ...u, ...patch } : u));
    }

    needsRefresh(): boolean {
        return this.hasSession() && !this.store.isFresh();
    }

    login(userName: string, password: string): Observable<LoginResponse> {
        return this.http
            .post<LoginResponse>('/api/auth/login', { userName, password })
            .pipe(tap((res) => this.applyLogin(res)));
    }

    changePassword(currentPassword: string, newPassword: string): Observable<LoginResponse> {
        return this.http
            .post<LoginResponse>('/api/auth/change-password', { currentPassword, newPassword })
            .pipe(tap((res) => this.applyLogin(res)));
    }

    /** تجديد واحد فقط حتى لو اتنادى من أكتر من طلب في نفس اللحظة */
    refresh(): Observable<void> {
        if (!this.inflight$) {
            this.inflight$ = defer(() => from(this.refreshLocked())).pipe(
                finalize(() => (this.inflight$ = null)),
                shareReplay({ bufferSize: 1, refCount: false }),
            );
        }
        return this.inflight$;
    }

    /** عند فتح التطبيق: استرجاع الجلسة من الـ Refresh Token */
    restore(): Promise<void> {
        if (!this.hasSession()) return Promise.resolve();
        return firstValueFrom(
            this.refresh().pipe(catchError(() => of(undefined))),
            { defaultValue: undefined },
        );
    }

    logout(): Observable<void> {
        const refreshToken = this.store.refresh;
        const call$ = refreshToken
            ? this.http.post<void>('/api/auth/logout', { refreshToken }).pipe(catchError(() => of(null)))
            : of(null);

        return call$.pipe(
            map(() => undefined),
            finalize(() => {
                this.store.clear();
                this.sync.post({ type: 'logout' });
                this.goToLogin();
            }),
        );
    }

    // ---------- داخلي ----------

    private applyLogin(res: LoginResponse): void {
        this.store.setSession(res);
        if (res.accessToken && res.expiresAt) {
            this.sync.post({
                type: 'session',
                accessToken: res.accessToken,
                expiresAt: res.expiresAt,
                user: res.user ?? null,
            });
        }
    }

    private async refreshLocked(): Promise<void> {
        const before = this.store.access;

        const run = async (): Promise<void> => {
            // تبويب تاني ممكن يكون جدّد وإحنا مستنيين دورنا في القفل
            if (this.store.access !== before && this.store.isFresh()) return;

            const refreshToken = this.store.refresh; // دايمًا أحدث قيمة
            if (!refreshToken) throw new Error('NO_REFRESH_TOKEN');

            const res = await firstValueFrom(
                this.http.post<LoginResponse>('/api/auth/refresh', { refreshToken }),
            );
            this.applyLogin(res);
        };

        try {
            if (typeof navigator !== 'undefined' && 'locks' in navigator) {
                await navigator.locks.request('lms-refresh', run);
            } else {
                await run();
            }
        } catch (e) {
            // نطرد المستخدم فقط لو التوكن نفسه مرفوض، مش لو النت مقطوع
            const rejected =
                (e instanceof HttpErrorResponse && [400, 401, 403].includes(e.status)) ||
                (e instanceof Error && e.message === 'NO_REFRESH_TOKEN');
            if (rejected) this.expireSession();
            throw e;
        }
    }

    private expireSession(): void {
        this.store.clear();
        this.sync.post({ type: 'logout' });
        this.goToLogin();
    }

    private goToLogin(): void {
        // أثناء إقلاع التطبيق الـ Guards هي اللي بتحوّل
        if (this.router.navigated && !this.router.url.startsWith('/login')) {
            void this.router.navigate(['/login']);
        }
    }
}