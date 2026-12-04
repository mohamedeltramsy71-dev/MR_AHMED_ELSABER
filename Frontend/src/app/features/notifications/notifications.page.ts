import { HttpClient, HttpParams } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { NotificationDto, NotificationDtoPagedResult } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth.service';
import { ToastService } from '../../core/services/toast.service';
import { timeAgo } from '../../core/utils/date.utils';
import { toApiError } from '../../core/utils/error-mapper';
import { StudentBadgesStore } from '../../layout/student-badges.store';
import { TeacherBadgesStore } from '../../layout/teacher-badges.store';
import { PagerComponent } from '../../shared/ui/pager.component';

const META: Record<string, { icon: string; tone: string }> = {
    StudentEnrolled: { icon: 'user-plus', tone: 'primary' },
    ChatMessage: { icon: 'comments', tone: 'sky' },
    NoteRequested: { icon: 'file-edit', tone: 'warning' },
    NoteDelivered: { icon: 'file', tone: 'success' },
    NoteRejected: { icon: 'file-excel', tone: 'error' },
    CertificateAvailable: { icon: 'verified', tone: 'success' },
    CertificateClaimed: { icon: 'verified', tone: 'success' },
    AccountCreated: { icon: 'user', tone: 'primary' },
    ReviewRequested: { icon: 'star', tone: 'warning' },
    ReviewSubmitted: { icon: 'star-fill', tone: 'warning' },
};

@Component({
    selector: 'app-notifications-page',
    imports: [PagerComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './notifications.page.html',
    styleUrl: './notifications.page.scss',
})
export class NotificationsPage {
    private readonly http = inject(HttpClient);
    private readonly router = inject(Router);
    private readonly toast = inject(ToastService);
    private readonly auth = inject(AuthService);
    private readonly teacherBadges = inject(TeacherBadgesStore);
    private readonly studentBadges = inject(StudentBadgesStore);

    protected readonly sizes = [10, 20, 50];
    protected readonly skeletons = [1, 2, 3];

    protected readonly data = signal<NotificationDtoPagedResult | null>(null);
    protected readonly loading = signal(true);
    protected readonly failed = signal(false);
    protected readonly unread = signal(0);
    protected readonly filter = signal<'all' | 'unread'>('all');
    protected readonly page = signal(1);
    protected readonly pageSize = signal(20);
    protected readonly busy = signal(false);
    private seq = 0;

    protected readonly items = computed(() => this.data()?.items ?? []);
    protected readonly total = computed(() => this.data()?.total ?? 0);
    protected readonly effectiveSize = computed(() => this.data()?.pageSize || this.pageSize());

    constructor() {
        this.load();
    }

    protected load(silent = false): void {
        const id = ++this.seq;
        if (!silent) this.loading.set(true);
        this.failed.set(false);

        const params = new HttpParams()
            .set('unreadOnly', this.filter() === 'unread')
            .set('page', this.page())
            .set('pageSize', this.pageSize());

        this.http.get<NotificationDtoPagedResult>('/api/notifications', { params }).subscribe({
            next: (r) => {
                if (id !== this.seq) return;
                this.data.set(r);
                this.loading.set(false);
                const last = Math.max(1, Math.ceil((r.total ?? 0) / (r.pageSize || this.pageSize())));
                if (this.page() > last) {
                    this.page.set(last);
                    this.load(true);
                }
            },
            error: () => {
                if (id !== this.seq) return;
                this.loading.set(false);
                if (this.data()) this.toast.error('تعذّر تحديث القائمة');
                else this.failed.set(true);
            },
        });

        this.http.get<{ count?: number }>('/api/notifications/unread-count').subscribe({
            next: (r) => this.unread.set(r.count ?? 0),
            error: () => undefined,
        });
    }

    protected setFilter(f: 'all' | 'unread'): void {
        this.filter.set(f);
        this.page.set(1);
        this.load();
    }

    protected goTo(p: number): void { this.page.set(p); this.load(true); }
    protected onSize(n: number): void { this.pageSize.set(n); this.page.set(1); this.load(true); }

    protected meta(n: NotificationDto): { icon: string; tone: string } { return META[n.type ?? ''] ?? { icon: 'bell', tone: 'primary' }; }
    protected ago(iso: string | null | undefined): string { return timeAgo(iso); }

    private refreshBadges(): void {
        if (this.auth.role() === 'Teacher') this.teacherBadges.refresh();
        else this.studentBadges.refresh();
    }

    protected open(n: NotificationDto): void {
        if (!n.isRead) this.markRead(n);
        // نفتح روابط من داخل التطبيق بس
        if (n.actionUrl && /^\/(?!\/)/.test(n.actionUrl)) void this.router.navigateByUrl(n.actionUrl);
    }

    private markRead(n: NotificationDto): void {
        this.http.patch<void>(`/api/notifications/${n.id}/read`, null).subscribe({
            next: () => {
                this.data.update((d) => (d ? { ...d, items: (d.items ?? []).map((x) => (x.id === n.id ? { ...x, isRead: true } : x)) } : d));
                this.unread.update((v) => Math.max(0, v - 1));
                this.refreshBadges();
                if (this.filter() === 'unread') this.load(true);
            },
            error: () => undefined,
        });
    }

    protected markAll(): void {
        if (this.busy() || this.unread() === 0) return;
        this.busy.set(true);
        this.http.post<void>('/api/notifications/read-all', null).subscribe({
            next: () => {
                this.busy.set(false);
                this.unread.set(0);
                this.data.update((d) => (d ? { ...d, items: (d.items ?? []).map((x) => ({ ...x, isRead: true })) } : d));
                this.refreshBadges();
                this.toast.success('تم تعليم كل الإشعارات كمقروءة');
                if (this.filter() === 'unread') this.load(true);
            },
            error: (err) => {
                this.busy.set(false);
                this.toast.error(toApiError(err).message);
            },
        });
    }

    protected remove(n: NotificationDto): void {
        this.http.delete<void>(`/api/notifications/${n.id}`).subscribe({
            next: () => {
                if (!n.isRead) this.unread.update((v) => Math.max(0, v - 1));
                this.refreshBadges();
                if (this.items().length === 1 && this.page() > 1) this.page.update((p) => p - 1);
                this.load(true);
            },
            error: (err) => this.toast.error(toApiError(err).message),
        });
    }
}