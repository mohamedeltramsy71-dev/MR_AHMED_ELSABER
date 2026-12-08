import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
    selector: 'app-public-shell',
    imports: [RouterLink],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `
        <header class="nav">
            <div class="nav__in">
                <a routerLink="/" class="nav__logo" aria-label="البشمبرمج"><img src="images/home/logo.png" alt="البشمبرمج" /></a>
                <nav class="nav__links" [class.is-open]="open()">
                    <a routerLink="/" (click)="open.set(false)">الرئيسية</a>
                    <a routerLink="/reviews" (click)="open.set(false)">آراء الطلاب</a>
                    <a routerLink="/login" class="btn btn--primary" (click)="open.set(false)">تسجيل الدخول</a>
                </nav>
                <button type="button" class="nav__burger" (click)="open.update((v) => !v)" [attr.aria-expanded]="open()" aria-label="القائمة">
                    <i class="pi" [class.pi-bars]="!open()" [class.pi-times]="open()"></i>
                </button>
            </div>
        </header>

        <ng-content />

        <footer class="foot">
            <div class="foot__in">
                <div class="foot__brand">
                    <span class="foot__logo"><img src="images/home/logo.png" alt="البشمبرمج" /></span>
                    <p>منصة تعليمية متخصصة في تدريس البرمجة بأسلوب عملي وممتع.</p>
                </div>
                <div class="foot__col">
                    <strong>روابط سريعة</strong>
                    <a routerLink="/">الرئيسية</a>
                    <a routerLink="/reviews">آراء الطلاب</a>
                    <a routerLink="/login">تسجيل الدخول</a>
                </div>
                <div class="foot__col">
                    <strong>تواصل معنا</strong>
                    <div class="soc">
                        <a href="https://www.facebook.com/share/1FVFrwvpon/" target="_blank" rel="noopener" aria-label="فيسبوك"><i class="pi pi-facebook"></i></a>
                        <a href="https://www.instagram.com/a7hmed_elsaber" target="_blank" rel="noopener" aria-label="إنستجرام"><i class="pi pi-instagram"></i></a>
                        <a href="https://www.tiktok.com/@ahmed.elsaber79" target="_blank" rel="noopener" aria-label="تيك توك"><i class="pi pi-tiktok"></i></a>
                        <a href="https://wa.me/201029024811" target="_blank" rel="noopener" aria-label="واتساب"><i class="pi pi-whatsapp"></i></a>
                    </div>
                </div>
            </div>
            <p class="foot__copy">جميع الحقوق محفوظة © {{ year }} — البشمبرمج</p>
        </footer>
    `,
    styles: `
        :host { display: block; }
        .nav { position: sticky; top: 0; z-index: 20; background: #fff; border-bottom: 1px solid var(--border-color); }
        .nav__in { position: relative; display: flex; align-items: center; justify-content: space-between; width: 100%; padding: var(--space-2) var(--space-6); }
        .nav__logo { order: 1; }
        .nav__logo img { display: block; height: 48px; width: auto; }
        .nav__links { order: 2; display: none; align-items: center; gap: var(--space-5); }
        .nav__links a:not(.btn) { color: var(--primary-900); font-weight: 700; }
        .nav__links.is-open { position: absolute; inset-inline: 0; top: 100%; display: flex; flex-direction: column; align-items: stretch; gap: var(--space-2); padding: var(--space-4); background: #fff; border-bottom: 1px solid var(--border-color); box-shadow: var(--shadow-md); }
        .nav__links.is-open a { display: flex; align-items: center; justify-content: center; min-height: 44px; }
        .nav__burger { order: 2; display: grid; place-items: center; width: 44px; height: 44px; border: 0; border-radius: var(--radius-md); background: var(--primary-50); color: var(--primary-800); font-size: 1.2rem; cursor: pointer; }
        @media (min-width: 768px) {
            .nav__links { display: flex; }
            .nav__burger { display: none; }
        }
        .foot { background: var(--primary-900); color: #fff; }
        .foot__in { display: grid; gap: var(--space-6); max-width: 1200px; margin-inline: auto; padding: var(--space-8) var(--space-4) var(--space-5); }
        .foot__logo { display: inline-block; padding: var(--space-2) var(--space-3); border-radius: var(--radius-md); background: #fff; }
        .foot__logo img { display: block; height: 52px; width: auto; }
        .foot__brand p { max-width: 360px; margin: var(--space-3) 0 0; color: rgb(255 255 255 / 75%); line-height: 1.9; }
        .foot__col { display: flex; flex-direction: column; gap: var(--space-2); }
        .foot__col strong { margin-bottom: var(--space-1); }
        .foot__col > a { color: rgb(255 255 255 / 75%); }
        .foot__col > a:hover { color: #fff; }
        .soc { display: flex; gap: var(--space-2); }
        .soc a { display: grid; place-items: center; width: 44px; height: 44px; border-radius: 50%; color: #fff; font-size: 1.2rem; transition: transform 0.15s; }
        .soc a:hover { transform: translateY(-3px); color: #fff; }
        .soc a[aria-label='فيسبوك'] { background: #1877f2; }
        .soc a[aria-label='إنستجرام'] { background: linear-gradient(45deg, #f09433, #dc2743 50%, #bc1888); }
        .soc a[aria-label='تيك توك'] { background: #000; }
        .soc a[aria-label='واتساب'] { background: #25d366; }
        .foot__copy { margin: 0; padding: var(--space-4); border-top: 1px solid rgb(255 255 255 / 12%); color: rgb(255 255 255 / 65%); font-size: var(--fs-sm); text-align: center; }
        @media (min-width: 768px) {
            .foot__in { grid-template-columns: 2fr 1fr 1fr; }
        }
    `,
})
export class PublicShellComponent {
    protected readonly open = signal(false);
    protected readonly year = new Date().getFullYear();
}