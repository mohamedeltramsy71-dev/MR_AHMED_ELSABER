import { DecimalPipe } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal, viewChild } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MenuItem } from 'primeng/api';
import { Menu } from 'primeng/menu';
import { StudentDetailsDto } from '../../../core/api/models';
import { cairoDate, timeAgo } from '../../../core/utils/date.utils';
import { toApiError } from '../../../core/utils/error-mapper';
import { ActionStudent, StudentActionsComponent } from './student-actions.component';

type Tab = 'courses' | 'quizzes' | 'certs';

@Component({
    selector: 'app-student-details-page',
    imports: [RouterLink, DecimalPipe, Menu, StudentActionsComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './student-details.page.html',
    styleUrl: './student-details.page.scss',
})
export class StudentDetailsPage {
    private readonly http = inject(HttpClient);
    private readonly router = inject(Router);
    private readonly id = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

    protected readonly s = signal<StudentDetailsDto | null>(null);
    protected readonly loading = signal(true);
    protected readonly error = signal<{ message: string; notFound: boolean } | null>(null);
    protected readonly tab = signal<Tab>('courses');
    protected readonly menuItems = signal<MenuItem[]>([]);

    private readonly menu = viewChild.required<Menu>('menu');
    private readonly actions = viewChild.required(StudentActionsComponent);

    protected readonly actionStudent = computed<ActionStudent>(() => {
        const x = this.s();
        return {
            id: x?.id ?? this.id,
            fullName: x?.fullName ?? '',
            levelId: x?.levelId ?? null,
            isActive: x?.isActive ?? false,
        };
    });

    protected readonly courses = computed(() => this.s()?.courses ?? []);
    protected readonly quizzes = computed(() => this.s()?.quizResults ?? []);
    protected readonly certs = computed(() => this.s()?.certificates ?? []);

    protected readonly summary = computed(() => {
        const quizzes = this.quizzes();
        const submitted = quizzes.filter((q) => q.submittedAt);
        return {
            courses: this.courses().length,
            completed: this.courses().filter((c) => c.completedAt).length,
            attempts: submitted.length,
            passed: submitted.filter((q) => q.isPassed === true).length,
            claimed: this.certs().filter((c) => c.status === 'Claimed').length,
            available: this.certs().filter((c) => c.status === 'Available').length,
        };
    });

    protected readonly initial = computed(() => (this.s()?.fullName ?? '').trim().charAt(0) || '؟');

    constructor() {
        this.load();
    }

    protected load(): void {
        this.loading.set(true);
        this.error.set(null);
        this.http.get<StudentDetailsDto>(`/api/students/${this.id}`).subscribe({
            next: (d) => {
                this.s.set(d);
                this.loading.set(false);
            },
            error: (err: unknown) => {
                this.error.set({
                    message: toApiError(err).message,
                    notFound: err instanceof HttpErrorResponse && err.status === 404,
                });
                this.loading.set(false);
            },
        });
    }

    // ===== تنسيق =====
    protected date(iso: string | null | undefined): string { return cairoDate(iso); }
    protected ago(iso: string | null | undefined): string { return timeAgo(iso); }

    protected percent(n: number | null | undefined): string {
        return n == null ? '—' : `${Math.round(n)}%`;
    }

    // ===== القائمة والإجراءات =====
    protected openMenu(event: Event): void {
        const a = this.actions();
        const active = this.s()?.isActive;
        this.menuItems.set([
            { label: 'تغيير المستوى', icon: 'pi pi-arrow-right-arrow-left', command: () => a.openLevel() },
            { label: 'إعادة تعيين كلمة المرور', icon: 'pi pi-key', command: () => a.openPassword() },
            { separator: true },
            active
                ? { label: 'تعطيل الحساب', icon: 'pi pi-ban', styleClass: 'menu-warning', command: () => a.askDisable() }
                : { label: 'تفعيل الحساب', icon: 'pi pi-check-circle', command: () => a.enable() },
            { separator: true },
            { label: 'حذف الطالب', icon: 'pi pi-trash', styleClass: 'menu-danger', command: () => a.askDelete() },
        ]);
        this.menu().toggle(event);
    }

    protected onLevel(e: { levelId: number; levelName: string | null }): void {
        this.s.update((x) => (x ? { ...x, levelId: e.levelId, levelName: e.levelName } : x));
    }

    protected onStatus(isActive: boolean): void {
        this.s.update((x) => (x ? { ...x, isActive } : x));
    }

    protected onDeleted(): void {
        void this.router.navigateByUrl('/teacher/students');
    }
}