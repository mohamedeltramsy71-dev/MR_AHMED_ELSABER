import { DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TeacherDashboardDto } from '../../../core/api/models';
import { cairoToday, timeAgo } from '../../../core/utils/date.utils';

type Tone = 'primary' | 'sky' | 'success' | 'warning' | 'navy';

const DAYS = 30;
const W = 600;
const H = 200;
const PAD_TOP = 12;
const PAD_BOTTOM = 6;
const LABEL_INDEXES = [0, 7, 15, 22, 29];
const LEVEL_COLORS = [
    'var(--primary-700)', 'var(--primary-900)', 'var(--primary-400)',
    'var(--primary-600)', 'var(--primary-200)', 'var(--primary-800)',
];

const dayFmt = new Intl.DateTimeFormat('ar-EG', { timeZone: 'UTC', day: 'numeric', month: 'long' });

@Component({
    selector: 'app-dashboard-page',
    imports: [RouterLink, DecimalPipe],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './dashboard.page.html',
    styleUrl: './dashboard.page.scss',
})
export class DashboardPage {
    private readonly http = inject(HttpClient);

    protected readonly today = cairoToday();
    protected readonly loading = signal(true);
    protected readonly failed = signal(false);
    protected readonly data = signal<TeacherDashboardDto | null>(null);
    protected readonly hoverIndex = signal<number | null>(null);

    protected readonly skeletons = Array.from({ length: 8 });
    protected readonly starIndexes = [1, 2, 3, 4, 5];

    constructor() {
        this.load();
    }

    protected load(): void {
        this.loading.set(true);
        this.failed.set(false);
        this.http.get<TeacherDashboardDto>('/api/teacher/dashboard').subscribe({
            next: (d) => {
                this.data.set(d);
                this.loading.set(false);
            },
            error: () => {
                this.failed.set(true);
                this.loading.set(false);
            },
        });
    }

    // ===== الكروت =====
    protected readonly stats = computed(() => {
        const t = this.data()?.totals;
        if (!t) return [];
        const rating = t.averageRating;
        return [
            { label: 'الطلاب', value: t.students ?? 0, icon: 'users', tone: 'primary' as Tone, link: '/teacher/students' },
            { label: 'الكورسات', value: t.courses ?? 0, icon: 'book', tone: 'navy' as Tone, link: '/teacher/courses' },
            { label: 'الكورسات المنشورة', value: t.publishedCourses ?? 0, icon: 'check-circle', tone: 'success' as Tone, link: '/teacher/courses' },
            { label: 'التسجيلات', value: t.enrollments ?? 0, icon: 'user-plus', tone: 'sky' as Tone, link: '/teacher/courses' },
            { label: 'الشهادات المستلمة', value: t.certificatesClaimed ?? 0, icon: 'verified', tone: 'primary' as Tone, link: '/teacher/certificates' },
            { label: 'مذكرات معلّقة', value: t.pendingNotes ?? 0, icon: 'file-edit', tone: 'warning' as Tone, link: '/teacher/notes', alert: (t.pendingNotes ?? 0) > 0 },
            { label: 'رسائل غير مقروءة', value: t.unreadMessages ?? 0, icon: 'comments', tone: 'navy' as Tone, link: '/teacher/chat' },
            {
                label: 'متوسط التقييم',
                value: rating == null ? '—' : rating.toFixed(1),
                icon: 'star-fill', tone: 'warning' as Tone, link: '/teacher/reviews',
            },
        ];
    });

    // ===== الرسم الخطي (آخر 30 يوم) =====
    protected readonly chart = computed(() => {
        const d = this.data();
        if (!d) return null;

        // الباك بيرجّع أيام يوم UTC بصيغة yyyy-MM-dd، والأيام الفاضية بنكمّلها بصفر
        const byDay = new Map<string, number>();
        for (const x of d.enrollmentsLast30Days ?? []) {
            if (x.date) byDay.set(x.date.slice(0, 10), x.count ?? 0);
        }

        const now = new Date();
        const base = Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), now.getUTCDate());
        const days = Array.from({ length: DAYS }, (_, k) => {
            const ms = base - (DAYS - 1 - k) * 86_400_000; // k=0 الأقدم
            return { ms, count: byDay.get(new Date(ms).toISOString().slice(0, 10)) ?? 0 };
        });

        const max = Math.max(...days.map((x) => x.count), 1);
        const n = days.length;
        const points = days.map((x, k) => ({
            k,
            count: x.count,
            label: k === n - 1 ? 'اليوم' : dayFmt.format(new Date(x.ms)),
            x: W - (k / (n - 1)) * W, // الأقدم يمين (RTL)
            y: PAD_TOP + (1 - x.count / max) * (H - PAD_TOP - PAD_BOTTOM),
        }));

        let line = `M ${points[0].x.toFixed(2)} ${points[0].y.toFixed(2)}`;
        for (let i = 1; i < n; i++) {
            const a = points[i - 1];
            const b = points[i];
            const mx = ((a.x + b.x) / 2).toFixed(2);
            line += ` C ${mx} ${a.y.toFixed(2)}, ${mx} ${b.y.toFixed(2)}, ${b.x.toFixed(2)} ${b.y.toFixed(2)}`;
        }
        const area = `${line} L ${points[n - 1].x.toFixed(2)} ${H} L ${points[0].x.toFixed(2)} ${H} Z`;

        const total = days.reduce((s, x) => s + x.count, 0);
        const peak = points.reduce((best, p) => (p.count > best.count ? p : best), points[0]);

        return {
            points, line, area, total, peak,
            labels: LABEL_INDEXES.map((i) => points[i].label),
        };
    });

    protected readonly hovered = computed(() => {
        const i = this.hoverIndex();
        const c = this.chart();
        return i !== null && c ? c.points[i] : null;
    });

    protected onChartMove(e: PointerEvent): void {
        const c = this.chart();
        if (!c) return;
        const r = (e.currentTarget as HTMLElement).getBoundingClientRect();
        const ratio = Math.min(1, Math.max(0, (r.right - e.clientX) / r.width));
        this.hoverIndex.set(Math.round(ratio * (c.points.length - 1)));
    }

    protected onChartLeave(): void {
        this.hoverIndex.set(null);
    }

    // ===== الدونات (الطلاب حسب المستوى) =====
    protected readonly donut = computed(() => {
        const levels = (this.data()?.studentsPerLevel ?? []).filter((l) => (l.count ?? 0) > 0);
        const total = levels.reduce((s, l) => s + (l.count ?? 0), 0);
        if (!total) return null;

        let cumulative = 0;
        const segments = levels.map((l, i) => {
            const count = l.count ?? 0;
            const pct = (count / total) * 100;
            const seg = {
                name: l.levelName ?? '—',
                count,
                percent: Math.round(pct),
                color: LEVEL_COLORS[i % LEVEL_COLORS.length],
                dash: `${pct.toFixed(3)} ${(100 - pct).toFixed(3)}`,
                offset: (-cumulative).toFixed(3),
            };
            cumulative += pct;
            return seg;
        });
        return { total, segments };
    });

    // ===== أكثر الكورسات تسجيلًا =====
    protected readonly topCourses = computed(() => {
        const list = (this.data()?.topCourses ?? []).slice(0, 5);
        const max = Math.max(...list.map((c) => c.enrollments ?? 0), 1);
        return list.map((c) => ({
            id: c.courseId,
            title: c.title ?? '—',
            count: c.enrollments ?? 0,
            width: Math.max(4, ((c.enrollments ?? 0) / max) * 100),
        }));
    });

    // ===== القوائم الأخيرة =====
    protected readonly latestEnrollments = computed(() =>
        (this.data()?.latestEnrollments ?? []).map((x) => ({
            name: x.studentName ?? '—',
            course: x.courseTitle ?? '',
            time: timeAgo(x.at),
        })),
    );

    protected readonly latestCertificates = computed(() =>
        (this.data()?.latestCertificates ?? []).map((x) => ({
            name: x.studentName ?? '—',
            course: x.courseTitle ?? '',
            time: timeAgo(x.claimedAt),
        })),
    );

    protected readonly latestReviews = computed(() =>
        (this.data()?.latestReviews ?? []).map((x) => ({
            id: x.id,
            name: x.studentName ?? 'طالب مجهول',
            anonymous: x.studentName == null,
            course: x.courseTitle ?? '',
            rating: x.rating ?? 0,
            isNew: x.isSeen === false,
            time: timeAgo(x.createdAt),
        })),
    );

    protected initial(name: string): string {
        return name.trim().charAt(0) || '؟';
    }
}