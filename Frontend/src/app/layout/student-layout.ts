import { ChangeDetectionStrategy, Component, DOCUMENT, DestroyRef, computed, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { RealtimeService } from '../core/realtime/realtime.service';
import { ToastService } from '../core/services/toast.service';
import { AppShell } from './app-shell';
import { NavItem } from './nav.types';
import { StudentBadgesStore } from './student-badges.store';

const ITEMS: NavItem[] = [
    { label: 'الرئيسية', icon: 'home', route: '/student/home' },
    { label: 'استكشاف الكورسات', icon: 'compass', route: '/student/explore' },
    { label: 'كورساتي', icon: 'book', route: '/student/my-courses' },
    { label: 'المذكرات', icon: 'file-edit', route: '/student/notes' },
    { label: 'الشهادات', icon: 'verified', route: '/student/certificates', badge: 'certificates', badgeTone: 'success' },
    { label: 'الرسائل', icon: 'comments', route: '/student/chat', badge: 'messages', badgeTone: 'primary' },
    { label: 'الإشعارات', icon: 'bell', route: '/student/notifications', badge: 'notifications', badgeTone: 'warning' },
    { label: 'الملف الشخصي', icon: 'user', route: '/student/profile' },
];

const BOTTOM: NavItem[] = [
    { label: 'الرئيسية', icon: 'home', route: '/student/home' },
    { label: 'استكشاف', icon: 'compass', route: '/student/explore' },
    { label: 'كورساتي', icon: 'book', route: '/student/my-courses' },
    { label: 'الرسائل', icon: 'comments', route: '/student/chat', badge: 'messages', badgeTone: 'primary' },
    { label: 'حسابي', icon: 'user', route: '/student/profile' },
];

@Component({
    selector: 'app-student-layout',
    imports: [AppShell],
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { '(document:visibilitychange)': 'onVisibilityChange()' },
    template: `
    <app-shell
      [items]="items"
      [bottomItems]="bottomItems"
      [badges]="badges()"
      roleLabel="طالب"
      homeRoute="/student/home"
      profileRoute="/student/profile"
      notificationsRoute="/student/notifications"
      [notificationsCount]="store.notifications()"
    />
  `,
})
export class StudentLayout {
    protected readonly store = inject(StudentBadgesStore);
    private readonly doc = inject(DOCUMENT);
    private readonly rt = inject(RealtimeService);
    private readonly toast = inject(ToastService);
    private readonly router = inject(Router);

    protected readonly items = ITEMS;
    protected readonly bottomItems = BOTTOM;
    protected readonly badges = computed(() => ({
        messages: this.store.messages(),
        notifications: this.store.notifications(),
        certificates: this.store.certificates(),
    }));

    constructor() {
        this.store.refresh();
        this.rt.connect();

        this.rt.unread$.pipe(takeUntilDestroyed()).subscribe((u) => {
            this.store.notifications.set(u.notifications);
            this.store.messages.set(u.messages);
        });
        this.rt.notification$.pipe(takeUntilDestroyed()).subscribe((n) => {
            if (n.type !== 'ChatMessage') this.store.refresh();
            if (n.type !== 'ChatMessage' || !this.router.url.includes('/chat')) this.toast.info(n.title ?? 'إشعار جديد');
        });
        this.rt.reconnected$.pipe(takeUntilDestroyed()).subscribe(() => this.store.refresh());

        inject(DestroyRef).onDestroy(() => {
            this.store.reset();
            this.rt.disconnect();
        });
    }

    onVisibilityChange(): void {
        if (this.doc.visibilityState === 'visible') this.store.refresh();
    }
}