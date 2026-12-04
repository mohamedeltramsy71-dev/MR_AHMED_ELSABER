import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { catchError, forkJoin, map, of } from 'rxjs';
import { TeacherNoteDtoPagedResult, TeacherReviewDtoPagedResult } from '../core/api/models';

/** عدّادات القائمة والجرس. التحديث اللحظي بيتضاف في مرحلة الوقت الفعلي. */
@Injectable({ providedIn: 'root' })
export class TeacherBadgesStore {
    private readonly http = inject(HttpClient);

    readonly messages = signal(0);
    readonly notes = signal(0);
    readonly reviews = signal(0);
    readonly notifications = signal(0);

    refresh(): void {
        // لو طلب فشل بنسيب القيمة القديمة بدل ما نصفّرها
        const safe = <T>(value: T | null) => value;

        forkJoin({
            messages: this.http.get<{ count?: number }>('/api/chat/unread-count').pipe(
                map((r) => r.count ?? 0), catchError(() => of(null)),
            ),
            notifications: this.http.get<{ count?: number }>('/api/notifications/unread-count').pipe(
                map((r) => r.count ?? 0), catchError(() => of(null)),
            ),
            notes: this.http
                .get<TeacherNoteDtoPagedResult>('/api/teacher/notes', {
                    params: { status: 'Pending', page: 1, pageSize: 1 },
                })
                .pipe(map((r) => r.total ?? 0), catchError(() => of(null))),
            reviews: this.http
                .get<TeacherReviewDtoPagedResult>('/api/teacher/reviews', {
                    params: { unseenOnly: true, page: 1, pageSize: 1 },
                })
                .pipe(map((r) => r.total ?? 0), catchError(() => of(null))),
        }).subscribe((r) => {
            if (safe(r.messages) !== null) this.messages.set(r.messages as number);
            if (safe(r.notifications) !== null) this.notifications.set(r.notifications as number);
            if (safe(r.notes) !== null) this.notes.set(r.notes as number);
            if (safe(r.reviews) !== null) this.reviews.set(r.reviews as number);
        });
    }

    reset(): void {
        this.messages.set(0);
        this.notes.set(0);
        this.reviews.set(0);
        this.notifications.set(0);
    }
}