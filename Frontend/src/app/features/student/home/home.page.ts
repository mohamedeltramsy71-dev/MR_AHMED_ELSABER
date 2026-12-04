import { DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import {
    EnrollResultDto,
    ExploreItemDto,
    ExploreItemDtoPagedResult,
    PendingReviewDto,
    StudentHomeDto,
} from '../../../core/api/models';
import { AuthService } from '../../../core/auth/auth.service';
import { JoinCodeDialogComponent } from '../join-code-dialog.component';

interface Task {
    key: string;
    icon: string;
    tone: 'success' | 'warning' | 'primary' | 'sky';
    title: string;
    text: string;
    cta: string;
    link: unknown[];
}

@Component({
    selector: 'app-student-home-page',
    imports: [RouterLink, DecimalPipe, JoinCodeDialogComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './home.page.html',
    styleUrl: './home.page.scss',
})
export class HomePage {
    private readonly http = inject(HttpClient);
    private readonly router = inject(Router);
    private readonly auth = inject(AuthService);

    protected readonly data = signal<StudentHomeDto | null>(null);
    protected readonly pending = signal<PendingReviewDto[]>([]);
    protected readonly loading = signal(true);
    protected readonly failed = signal(false);
    protected readonly joinOpen = signal(false);
    protected readonly coverBroken = signal(false);
    protected readonly suggested = signal<ExploreItemDto[]>([]);
    protected readonly brokenIds = signal<ReadonlySet<number>>(new Set());

    protected readonly name = computed(() => (this.auth.user()?.fullName ?? '').trim().split(/\s+/)[0] || '');
    protected readonly last = computed(() => this.data()?.lastCourse ?? null);
    protected readonly lastDone = computed(() => (this.last()?.progressPercent ?? 0) >= 100);

    protected readonly tasks = computed<Task[]>(() => {
        const d = this.data();
        if (!d) return [];
        const out: Task[] = [];

        const certs = d.availableCertificates ?? 0;
        if (certs > 0) {
            out.push({
                key: 'cert', icon: 'verified', tone: 'success',
                title: certs === 1 ? 'شهادة جاهزة للاستلام' : `${certs} شهادات جاهزة للاستلام`,
                text: 'مبروك على إتمام الكورس، استلم شهادتك وحمّلها بصيغة PDF.',
                cta: 'استلام الشهادة', link: ['/student/certificates'],
            });
        }

        const reviews = d.pendingReviews ?? 0;
        if (reviews > 0) {
            const first = this.pending()[0];
            out.push({
                key: 'review', icon: 'star', tone: 'warning',
                title: reviews === 1 ? 'قيّم الكورس اللي أنهيته' : `${reviews} كورسات تنتظر تقييمك`,
                text: first
                    ? `${first.courseTitle}${reviews > 1 ? ` و${reviews - 1} آخرين` : ''}`
                    : 'شاركنا رأيك في الكورسات اللي أنهيتها.',
                cta: 'قيّم الآن',
                link: first && reviews === 1 ? ['/student/courses', first.courseId, 'review'] : ['/student/my-courses'],
            });
        }

        const msgs = d.unreadMessages ?? 0;
        if (msgs > 0) {
            out.push({
                key: 'msg', icon: 'comments', tone: 'primary',
                title: msgs === 1 ? 'رسالة جديدة من المدرس' : `${msgs} رسائل جديدة`,
                text: 'المدرس بعتلك رسالة، تقدر تقراها وترد عليها.',
                cta: 'قراءة الرسائل', link: ['/student/chat'],
            });
        }

        const notes = d.unreadNotifications ?? 0;
        if (notes > 0) {
            out.push({
                key: 'notif', icon: 'bell', tone: 'sky',
                title: notes === 1 ? 'إشعار جديد' : `${notes} إشعارات جديدة`,
                text: 'تابع آخر المستجدات على حسابك.',
                cta: 'عرض الإشعارات', link: ['/student/notifications'],
            });
        }
        return out;
    });

    constructor() {
        this.load();
    }

    protected load(): void {
        this.loading.set(true);
        this.failed.set(false);
        this.http.get<StudentHomeDto>('/api/student/home').subscribe({
            next: (d) => {
                this.data.set(d);
                this.loading.set(false);
                this.loadSuggested();
                if ((d.pendingReviews ?? 0) > 0) {
                    this.http.get<PendingReviewDto[]>('/api/student/reviews/pending').subscribe({
                        next: (list) => this.pending.set(list ?? []),
                        error: () => undefined,
                    });
                }
            },
            error: () => {
                this.failed.set(true);
                this.loading.set(false);
            },
        });
    }

    private loadSuggested(): void {
        this.http
            .get<ExploreItemDtoPagedResult>('/api/student/explore', { params: { page: 1, pageSize: 12 } })
            .subscribe({
                next: (r) => this.suggested.set((r.items ?? []).filter((c) => !c.isEnrolled).slice(0, 3)),
                error: () => undefined, // القسم اختياري، لو فشل مش بنزعج الطالب
            });
    }

    protected markBroken(id: number): void {
        this.brokenIds.update((s) => new Set(s).add(id));
    }

    protected onJoined(r: EnrollResultDto): void {
        void this.router.navigate(['/student/courses', r.courseId]);
    }
}