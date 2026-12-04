import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { StudentHomeDto } from '../core/api/models';

/** عدّادات قائمة الطالب. كل طلب مستقل: لو واحد فشل بنسيب قيمته القديمة. */
@Injectable({ providedIn: 'root' })
export class StudentBadgesStore {
    private readonly http = inject(HttpClient);

    readonly messages = signal(0);
    readonly notifications = signal(0);
    readonly certificates = signal(0);
    readonly reviews = signal(0);

    refresh(): void {
        this.http.get<{ count?: number }>('/api/chat/unread-count').subscribe({
            next: (r) => this.messages.set(r.count ?? 0),
            error: () => undefined,
        });
        this.http.get<{ count?: number }>('/api/notifications/unread-count').subscribe({
            next: (r) => this.notifications.set(r.count ?? 0),
            error: () => undefined,
        });
        this.http.get<StudentHomeDto>('/api/student/home').subscribe({
            next: (h) => {
                this.certificates.set(h.availableCertificates ?? 0);
                this.reviews.set(h.pendingReviews ?? 0);
            },
            error: () => undefined,
        });
    }

    reset(): void {
        this.messages.set(0);
        this.notifications.set(0);
        this.certificates.set(0);
        this.reviews.set(0);
    }
}