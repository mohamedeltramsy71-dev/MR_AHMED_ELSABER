import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DOCUMENT, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { catchError, map, of, switchMap } from 'rxjs';
import { PublicShellComponent } from './public-shell.component';
import { StarsComponent } from './stars.component';

interface PubReview { id?: number; rating?: number; likedText?: string | null; createdAt?: string; }
interface PubPage { items?: PubReview[] | null; }

const STEPS = [
    { icon: 'user-plus', title: 'استلم حسابك', text: 'يسجّل لك المدرس حسابك ويعطيك بيانات الدخول.' },
    { icon: 'sign-in', title: 'سجّل دخولك', text: 'ادخل بحسابك وغيّر كلمة المرور.' },
    { icon: 'key', title: 'ادخل الكورس', text: 'اكتب كود الكورس الذي يعطيه لك المدرس.' },
    { icon: 'play-circle', title: 'تعلّم', text: 'شاهد الدروس من فيديوهات وملفات PDF وشروحات مكتوبة.' },
    { icon: 'file-edit', title: 'اختبر نفسك', text: 'حلّ الاختبارات واعرف مستواك.' },
    { icon: 'star', title: 'قيّم الكورس', text: 'شاركنا رأيك بعد إنهاء الكورس.' },
    { icon: 'verified', title: 'استلم شهادتك', text: 'احصل على شهادة PDF يمكن التحقق منها.' },
];

const LEVELS = [
    { name: 'ثالثة إعدادي', img: 'images/home/level-3.jpg' },
    { name: 'أولى ثانوي', img: 'images/home/level-1.jpg' },
    { name: 'تانية بكالوريا', img: 'images/home/level-2.jpg' },
];

@Component({
    selector: 'app-home-page',
    imports: [RouterLink, DatePipe, PublicShellComponent, StarsComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './home.page.html',
    styleUrl: './home.page.scss',
})
export class HomePage {
    private readonly http = inject(HttpClient);
    private readonly doc = inject(DOCUMENT);

    protected readonly steps = STEPS;
    protected readonly levels = LEVELS;
    protected readonly reviews = signal<PubReview[]>([]);

    constructor() {
        const get = (rating: number) =>
            this.http
                .get<PubPage>('/api/public/reviews', { params: { rating, page: 1, pageSize: 3 } })
                .pipe(map((p) => p.items ?? []), catchError(() => of([] as PubReview[])));

        get(5)
            .pipe(
                switchMap((five) =>
                    five.length >= 3 ? of(five) : get(4).pipe(map((four) => [...five, ...four].slice(0, 3))),
                ),
            )
            .subscribe((list) => this.reviews.set(list));
    }

    protected scrollTo(id: string): void {
        this.doc.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }
}