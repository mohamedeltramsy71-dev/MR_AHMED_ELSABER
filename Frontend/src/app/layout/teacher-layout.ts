import { ChangeDetectionStrategy, Component, DOCUMENT, DestroyRef, computed, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { RealtimeService } from '../core/realtime/realtime.service';
import { ToastService } from '../core/services/toast.service';
import { AppShell } from './app-shell';
import { NavItem } from './nav.types';
import { TeacherBadgesStore } from './teacher-badges.store';

const ITEMS: NavItem[] = [
    { label: 'لوحة التحكم', icon: 'th-large', route: '/teacher/dashboard' },
    { label: 'الطلاب', icon: 'users', route: '/teacher/students' },
    { label: 'المستويات', icon: 'chart-line', route: '/teacher/levels' },
    { label: 'الكورسات', icon: 'book', route: '/teacher/courses' },
    { label: 'الرسائل', icon: 'comments', route: '/teacher/chat', badge: 'messages', badgeTone: 'primary' },
    { label: 'المذكرات', icon: 'file-edit', route: '/teacher/notes', badge: 'notes', badgeTone: 'warning' },
    { label: 'الشهادات', icon: 'verified', route: '/teacher/certificates' },
    { label: 'التقييمات', icon: 'star', route: '/teacher/reviews', badge: 'reviews', badgeTone: 'success' },
    { label: 'الملف الشخصي', icon: 'user', route: '/teacher/profile' },
];

const BOTTOM: NavItem[] = [
    { label: 'الرئيسية', icon: 'home', route: '/teacher/dashboard' },
    { label: 'الكورسات', icon: 'book', route: '/teacher/courses' },
    { label: 'الطلاب', icon: 'users', route: '/teacher/students' },
    { label: 'الرسائل', icon: 'comments', route: '/teacher/chat', badge: 'messages', badgeTone: 'primary' },
    { label: 'حسابي', icon: 'user', route: '/teacher/profile' },
];

@Component({
    selector: 'app-teacher-layout',
    imports: [AppShell],
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { '(document:visibilitychange)': 'onVisibilityChange()' },
    template: `
    <app-shell
      [items]="items"
      [bottomItems]="bottomItems"
      [badges]="badges()"
      roleLabel="مدرس"
      homeRoute="/teacher/dashboard"
      profileRoute="/teacher/profile"
      notificationsRoute="/teacher/notifications"
      [notificationsCount]="store.notifications()"
    />
  `,
})
export class TeacherLayout {
    protected readonly store = inject(TeacherBadgesStore);
    private readonly doc = inject(DOCUMENT);
    private readonly rt = inject(RealtimeService);
    private readonly toast = inject(ToastService);
    private readonly router = inject(Router);

    protected readonly items = ITEMS;
    protected readonly bottomItems = BOTTOM;
    protected readonly badges = computed(() => ({
        messages: this.store.messages(),
        notes: this.store.notes(),
        reviews: this.store.reviews(),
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