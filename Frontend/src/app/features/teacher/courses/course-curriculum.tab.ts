import { CdkDrag, CdkDragDrop, CdkDragHandle, CdkDropList } from '@angular/cdk/drag-drop';
import { DOCUMENT } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import {
    ChangeDetectionStrategy, Component, inject, input, linkedSignal, output, signal, computed,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { Dialog } from 'primeng/dialog';
import { finalize } from 'rxjs';
import { CourseDetailsDto, LessonDto, QuizSummaryDto, SectionDto } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { formatDuration, lessonsText, quizzesText } from '../../../core/utils/ar-format';
import { toApiError } from '../../../core/utils/error-mapper';
import { LessonDialogComponent } from './lesson-dialog.component';

const bySort = (a: { sortOrder?: number }, b: { sortOrder?: number }) =>
    (a.sortOrder ?? 0) - (b.sortOrder ?? 0);

function move<T>(list: readonly T[], from: number, to: number): T[] {
    const copy = [...list];
    const [item] = copy.splice(from, 1);
    copy.splice(to, 0, item);
    return copy;
}

@Component({
    selector: 'app-course-curriculum-tab',
    imports: [RouterLink, Dialog, CdkDropList, CdkDrag, CdkDragHandle, LessonDialogComponent],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './course-curriculum.tab.html',
    styleUrl: './course-curriculum.tab.scss',
})
export class CourseCurriculumTab {
    private readonly http = inject(HttpClient);
    private readonly toast = inject(ToastService);
    private readonly win = inject(DOCUMENT).defaultView;

    readonly course = input.required<CourseDetailsDto>();
    readonly refresh = output<void>();

    protected readonly lessonsText = lessonsText;
    protected readonly quizzesText = quizzesText;
    protected readonly duration = formatDuration;

    /** نسخة محلية مرتّبة، وبتتصفّر لما الكورس يتجاب من جديد */
    protected readonly sections = linkedSignal<SectionDto[]>(() =>
        [...(this.course().sections ?? [])].sort(bySort).map((s) => ({
            ...s,
            lessons: [...(s.lessons ?? [])].sort(bySort),
            quizzes: [...(s.quizzes ?? [])].sort(bySort),
        })),
    );

    protected readonly generalQuizzes = computed<QuizSummaryDto[]>(() =>
        [...(this.course().generalQuizzes ?? [])].sort(bySort),
    );

    protected readonly reorderMode = signal(false);
    protected readonly reorderBusy = signal(false);

    // ===== نافذة القسم =====
    protected readonly secTarget = signal<{ id: number | null } | null>(null);
    protected readonly secTitle = signal('');
    protected readonly secSubmitted = signal(false);
    protected readonly secServer = signal<string | null>(null);
    protected readonly secSaving = signal(false);
    protected readonly secError = computed(() => {
        if (this.secServer()) return this.secServer();
        if (!this.secSubmitted()) return null;
        const t = this.secTitle().trim();
        return !t ? 'عنوان القسم مطلوب' : t.length > 200 ? 'الحد الأقصى 200 حرف' : null;
    });

    // ===== نافذة الدرس والحذف =====
    protected readonly lessonDlg = signal<{ sectionId: number; lesson: LessonDto | null } | null>(null);
    protected readonly delSection = signal<SectionDto | null>(null);
    protected readonly delLesson = signal<{ sectionId: number; lesson: LessonDto } | null>(null);
    protected readonly delBusy = signal(false);

    // ===== ترتيب =====
    protected dropSection(e: CdkDragDrop<unknown>): void {
        if (e.previousIndex === e.currentIndex) return;
        this.reorderSections(e.previousIndex, e.currentIndex);
    }

    protected dropLesson(sectionId: number, e: CdkDragDrop<unknown>): void {
        if (e.previousIndex === e.currentIndex) return;
        this.reorderLessons(sectionId, e.previousIndex, e.currentIndex);
    }

    protected moveSection(index: number, delta: number): void {
        this.reorderSections(index, index + delta);
    }

    protected moveLesson(sectionId: number, index: number, delta: number): void {
        this.reorderLessons(sectionId, index, index + delta);
    }

    private reorderSections(from: number, to: number): void {
        if (this.reorderBusy() || to < 0 || to >= this.sections().length) return;
        const list = move(this.sections(), from, to);
        this.sections.set(list);
        this.persist(`/api/courses/${this.course().id}/sections/reorder`, list.map((s) => s.id!));
    }

    private reorderLessons(sectionId: number, from: number, to: number): void {
        const section = this.sections().find((s) => s.id === sectionId);
        if (!section || this.reorderBusy() || to < 0 || to >= (section.lessons?.length ?? 0)) return;
        const lessons = move(section.lessons ?? [], from, to);
        this.sections.update((all) => all.map((s) => (s.id === sectionId ? { ...s, lessons } : s)));
        this.persist(`/api/sections/${sectionId}/lessons/reorder`, lessons.map((l) => l.id!));
    }

    private persist(url: string, ids: number[]): void {
        this.reorderBusy.set(true);
        this.http
            .put<void>(url, ids.map((id, i) => ({ id, sortOrder: i + 1 })))
            .pipe(finalize(() => this.reorderBusy.set(false)))
            .subscribe({
                error: (err) => {
                    this.toast.error(toApiError(err).message);
                    this.refresh.emit(); // نرجّع آخر ترتيب محفوظ
                },
            });
    }

    // ===== الأقسام =====
    protected openSection(s: SectionDto | null): void {
        this.secTarget.set({ id: s?.id ?? null });
        this.secTitle.set(s?.title ?? '');
        this.secSubmitted.set(false);
        this.secServer.set(null);
    }

    protected saveSection(): void {
        const target = this.secTarget();
        if (!target || this.secSaving()) return;
        this.secSubmitted.set(true);
        if (this.secError()) return;

        const body = { title: this.secTitle().trim() };
        const isNew = target.id === null;
        const req$ = isNew
            ? this.http.post<SectionDto>(`/api/courses/${this.course().id}/sections`, body)
            : this.http.put<SectionDto>(`/api/sections/${target.id}`, body);

        this.secSaving.set(true);
        req$.pipe(finalize(() => this.secSaving.set(false))).subscribe({
            next: (res) => {
                if (isNew) {
                    this.sections.update((l) => [...l, { ...res, lessons: res.lessons ?? [], quizzes: res.quizzes ?? [] }]);
                } else {
                    this.sections.update((l) => l.map((s) => (s.id === target.id ? { ...s, title: body.title } : s)));
                }
                this.secTarget.set(null);
                this.toast.success(isNew ? 'تمت إضافة القسم' : 'تم تعديل القسم');
                this.refresh.emit();
            },
            error: (err) => {
                const e = toApiError(err);
                this.secServer.set(e.errors?.['title']?.[0] ?? e.message);
            },
        });
    }

    protected confirmDeleteSection(): void {
        const s = this.delSection();
        if (!s || this.delBusy()) return;
        this.delBusy.set(true);
        this.http
            .delete<void>(`/api/sections/${s.id}`)
            .pipe(finalize(() => this.delBusy.set(false)))
            .subscribe({
                next: () => {
                    this.sections.update((l) => l.filter((x) => x.id !== s.id));
                    this.delSection.set(null);
                    this.toast.success('تم حذف القسم');
                    this.refresh.emit();
                },
                error: (err) => {
                    this.delSection.set(null);
                    this.toast.error(toApiError(err).message);
                },
            });
    }

    // ===== الدروس =====
    protected openLesson(sectionId: number, lesson: LessonDto | null): void {
        this.lessonDlg.set({ sectionId, lesson });
    }

    protected confirmDeleteLesson(): void {
        const d = this.delLesson();
        if (!d || this.delBusy()) return;
        this.delBusy.set(true);
        this.http
            .delete<void>(`/api/lessons/${d.lesson.id}`)
            .pipe(finalize(() => this.delBusy.set(false)))
            .subscribe({
                next: () => {
                    this.sections.update((all) =>
                        all.map((s) =>
                            s.id === d.sectionId ? { ...s, lessons: (s.lessons ?? []).filter((l) => l.id !== d.lesson.id) } : s,
                        ),
                    );
                    this.delLesson.set(null);
                    this.toast.success('تم حذف الدرس');
                    this.refresh.emit();
                },
                error: (err) => {
                    this.delLesson.set(null);
                    this.toast.error(toApiError(err).message);
                },
            });
    }

    /** معاينة ملف الـ PDF للمدرس: النافذة تتفتح الأول عشان المتصفح ما يمنعهاش */
    protected preview(l: LessonDto): void {
        const w = this.win?.open('', '_blank');
        if (!w) {
            this.toast.error('المتصفح منع فتح النافذة، اسمح بالنوافذ المنبثقة');
            return;
        }
        this.http.get(`/api/lessons/${l.id}/file`, { responseType: 'blob' }).subscribe({
            next: (blob) => {
                const url = URL.createObjectURL(new Blob([blob], { type: 'application/pdf' }));
                w.location.href = url;
                setTimeout(() => URL.revokeObjectURL(url), 60_000);
            },
            error: (err) => {
                w.close();
                this.toast.error(toApiError(err).message);
            },
        });
    }

    protected typeIcon(t: string | undefined): string {
        return t === 'Pdf' ? 'file-pdf' : t === 'Text' ? 'align-left' : 'video';
    }

    protected typeLabel(t: string | undefined): string {
        return t === 'Pdf' ? 'ملف PDF' : t === 'Text' ? 'نص' : 'فيديو';
    }
}