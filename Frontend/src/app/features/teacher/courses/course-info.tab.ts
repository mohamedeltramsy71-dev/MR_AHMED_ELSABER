import { HttpClient } from '@angular/common/http';
import {
    ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { CourseDetailsDto, LevelDto, UpdateCourseRequest } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { toApiError } from '../../../core/utils/error-mapper';
import { applyServerErrors } from '../../../core/utils/form-errors';

type Field = 'title' | 'levelId' | 'shortDescription';

const MAX_COVER = 2 * 1024 * 1024;
const COVER_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

/** الطول بعد التقليم: من 3 إلى 200 */
const titleRules = (c: AbstractControl): ValidationErrors | null => {
    const v = String(c.value ?? '').trim();
    if (!v) return { required: true };
    if (v.length < 3) return { minlength: true };
    if (v.length > 200) return { maxlength: true };
    return null;
};

@Component({
    selector: 'app-course-info-tab',
    imports: [ReactiveFormsModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './course-info.tab.html',
    styleUrl: './course-info.tab.scss',
})
export class CourseInfoTab implements OnInit {
    private readonly http = inject(HttpClient);
    private readonly fb = inject(FormBuilder);
    private readonly toast = inject(ToastService);

    readonly course = input.required<CourseDetailsDto>();
    readonly studentsCount = input<number | null>(null);
    readonly sections = input(0);
    readonly lessons = input(0);
    readonly quizzes = input(0);

    readonly saved = output<CourseDetailsDto>();
    readonly refresh = output<void>();

    protected readonly saving = signal(false);
    protected readonly formError = signal<string | null>(null);
    protected readonly levels = signal<LevelDto[]>([]);

    // الغلاف
    protected readonly uploading = signal(false);
    protected readonly coverBroken = signal(false);
    private readonly coverVersion = signal(0);

    protected readonly form = this.fb.nonNullable.group({
        title: ['', [titleRules]],
        levelId: [null as number | null, [Validators.required]],
        shortDescription: ['', [Validators.maxLength(500)]],
        description: [''],
    });

    // أي تغيير في النموذج (حتى setErrors) يعيد رسم رسائل الأخطاء
    private readonly formEvents = toSignal(this.form.events, { initialValue: null });
    private readonly shortValue = toSignal(this.form.controls.shortDescription.valueChanges, { initialValue: '' });
    protected readonly shortLength = computed(() => this.shortValue().length);

    protected readonly coverSrc = computed(() => {
        const url = this.course().thumbnailUrl;
        if (!url) return null;
        const v = this.coverVersion();
        return v ? `${url}${url.includes('?') ? '&' : '?'}v=${v}` : url;
    });

    /** المستويات النشطة، ومعاها مستوى الكورس الحالي لو اتعطّل */
    protected readonly levelOptions = computed(() => {
        const list = this.levels().map((l) => ({ id: l.id!, name: l.name ?? '—' }));
        const c = this.course();
        if (c.levelId != null && !list.some((l) => l.id === c.levelId)) {
            list.unshift({ id: c.levelId, name: `${c.levelName ?? '—'} (معطّل)` });
        }
        return list;
    });

    ngOnInit(): void {
        this.resetForm();
        this.http.get<LevelDto[]>('/api/levels').subscribe({
            next: (l) => this.levels.set(l ?? []),
            error: () => this.toast.error('تعذّر تحميل المستويات'),
        });
    }

    private resetForm(): void {
        const c = this.course();
        this.form.reset({
            title: c.title ?? '',
            levelId: c.levelId ?? null,
            shortDescription: c.shortDescription ?? '',
            description: c.description ?? '',
        });
    }

    protected discard(): void {
        this.formError.set(null);
        this.resetForm();
    }

    protected errorOf(name: Field): string | null {
        this.formEvents(); // تبعية للـ OnPush
        const c = this.form.controls[name];
        if (!c.errors) return null;
        if (c.errors['server']) return c.errors['server'];
        if (!c.touched) return null;

        switch (name) {
            case 'title':
                return c.errors['required'] ? 'عنوان الكورس مطلوب'
                    : c.errors['minlength'] ? 'العنوان قصير جدًا (3 أحرف على الأقل)' : 'الحد الأقصى 200 حرف';
            case 'levelId':
                return 'اختر المستوى الدراسي';
            case 'shortDescription':
                return 'الحد الأقصى 500 حرف';
        }
    }

    protected save(): void {
        this.formError.set(null);
        this.form.markAllAsTouched();
        if (this.form.invalid || this.saving() || !this.form.dirty) return;

        const v = this.form.getRawValue();
        const body: UpdateCourseRequest = {
            title: v.title.trim(),
            levelId: v.levelId!,
            shortDescription: v.shortDescription.trim() || null,
            description: v.description.trim() || null,
        };

        this.saving.set(true);
        this.http
            .put<CourseDetailsDto>(`/api/courses/${this.course().id}`, body)
            .pipe(finalize(() => this.saving.set(false)))
            .subscribe({
                next: (res) => {
                    this.form.reset({
                        title: res.title ?? body.title ?? '',
                        levelId: res.levelId ?? body.levelId ?? null,
                        shortDescription: res.shortDescription ?? '',
                        description: res.description ?? '',
                    });
                    this.saved.emit(res);
                    this.toast.success('تم حفظ التعديلات');
                },
                error: (err) => {
                    const e = toApiError(err);
                    const rest = applyServerErrors(this.form, e.errors);
                    if (e.errors && rest.length === 0) return;
                    this.formError.set(rest[0] ?? e.message);
                },
            });
    }

    // ===== الغلاف =====
    protected onCoverPicked(event: Event): void {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        input.value = ''; // عشان نفس الملف يقدر يتختار تاني
        if (!file || this.uploading()) return;

        if (!COVER_TYPES.includes(file.type)) {
            this.toast.error('نوع الملف غير مسموح، اختر صورة jpg أو png أو webp');
            return;
        }
        if (file.size > MAX_COVER) {
            this.toast.error('حجم الصورة أكبر من 2 ميجا');
            return;
        }

        const body = new FormData();
        body.append('file', file);

        this.uploading.set(true);
        this.http
            .post<unknown>(`/api/courses/${this.course().id}/thumbnail`, body)
            .pipe(finalize(() => this.uploading.set(false)))
            .subscribe({
                next: () => {
                    this.coverVersion.set(Date.now());
                    this.coverBroken.set(false);
                    this.toast.success('تم تغيير صورة الغلاف');
                    this.refresh.emit();
                },
                error: (err) => this.toast.error(toApiError(err).message),
            });
    }
}