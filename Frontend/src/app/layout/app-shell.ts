import { NgTemplateOutlet } from '@angular/common';
import {
    ChangeDetectionStrategy, Component, DOCUMENT, DestroyRef, ElementRef, Injector,
    afterNextRender, computed, effect, inject, input, signal, viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
    ActivatedRouteSnapshot, NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet,
} from '@angular/router';
import { MenuItem } from 'primeng/api';
import { Menu } from 'primeng/menu';
import { filter, map, startWith } from 'rxjs';
import { AuthService } from '../core/auth/auth.service';
import { NavItem } from './nav.types';

@Component({
    selector: 'app-shell',
    imports: [RouterOutlet, RouterLink, RouterLinkActive, NgTemplateOutlet, Menu],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './app-shell.html',
    styleUrl: './app-shell.scss',
    host: {
        '(document:keydown.escape)': 'onEscape()',
        '(window:resize)': 'onResize()',
    },
})
export class AppShell {
    private readonly auth = inject(AuthService);
    private readonly router = inject(Router);
    private readonly doc = inject(DOCUMENT);
    private readonly injector = inject(Injector);

    readonly items = input.required<NavItem[]>();
    readonly bottomItems = input.required<NavItem[]>();
    readonly badges = input<Record<string, number>>({});
    readonly roleLabel = input('');
    readonly homeRoute = input.required<string>();
    readonly profileRoute = input.required<string>();
    readonly notificationsRoute = input.required<string>();
    readonly notificationsCount = input(0);

    protected readonly user = this.auth.user;
    protected readonly initial = computed(
        () => (this.user()?.fullName ?? '').trim().charAt(0) || '؟',
    );

    protected readonly drawerOpen = signal(false);
    private readonly closeBtn = viewChild<ElementRef<HTMLButtonElement>>('closeBtn');
    private readonly menuBtn = viewChild<ElementRef<HTMLButtonElement>>('menuBtn');

    protected readonly userMenuItems = computed<MenuItem[]>(() => [
        { label: 'الملف الشخصي', icon: 'pi pi-user', routerLink: this.profileRoute() },
        { label: 'تغيير كلمة المرور', icon: 'pi pi-key', routerLink: '/change-password' },
        { separator: true },
        { label: 'تسجيل الخروج', icon: 'pi pi-sign-out', command: () => this.logout() },
    ]);

    /** عنوان الصفحة من data.heading في المسار */
    protected readonly heading = toSignal(
        this.router.events.pipe(
            filter((e) => e instanceof NavigationEnd),
            startWith(null),
            map(() => this.deepestHeading()),
        ),
        { initialValue: '' },
    );

    constructor() {
        this.router.events
            .pipe(filter((e) => e instanceof NavigationEnd), takeUntilDestroyed())
            .subscribe(() => this.drawerOpen.set(false));

        // تجميد سكرول الصفحة والقائمة مفتوحة
        effect(() => {
            this.doc.body.style.overflow = this.drawerOpen() ? 'hidden' : '';
        });
        inject(DestroyRef).onDestroy(() => (this.doc.body.style.overflow = ''));
    }

    protected badgeOf(item: NavItem): number {
        return item.badge ? (this.badges()[item.badge] ?? 0) : 0;
    }

    protected badgeText(n: number): string {
        return n > 99 ? '99+' : String(n);
    }

    protected openDrawer(): void {
        this.drawerOpen.set(true);
        afterNextRender(() => this.closeBtn()?.nativeElement.focus(), { injector: this.injector });
    }

    protected closeDrawer(): void {
        if (!this.drawerOpen()) return;
        this.drawerOpen.set(false);
        this.menuBtn()?.nativeElement.focus();
    }

    onEscape(): void {
        this.closeDrawer();
    }

    onResize(): void {
        // لو الشاشة كبرت والقائمة مفتوحة نقفلها
        if ((this.doc.defaultView?.innerWidth ?? 0) >= 1024) this.drawerOpen.set(false);
    }

    protected logout(): void {
        this.auth.logout().subscribe();
    }

    private deepestHeading(): string {
        let route: ActivatedRouteSnapshot | null = this.router.routerState.snapshot.root;
        let heading = '';
        while (route) {
            const value = route.data['heading'];
            if (typeof value === 'string') heading = value;
            route = route.firstChild;
        }
        return heading;
    }
}