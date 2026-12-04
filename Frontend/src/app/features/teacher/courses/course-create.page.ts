import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { CourseDetailsDto, CreateCourseRequest, LevelDto } from '../../../core/api/models';
import { ToastService } from '../../../core/services/toast.service';
import { toApiError } from '../../../core/utils/error-mapper';
import { applyServerErrors } from '../../../core/utils/form-errors';

type Field = 'title' | 'levelId' | 'shortDescription';

/** الطول بعد التقليم: من 3 إلى 200 */
const titleRules = (c: AbstractControl): ValidationErrors | null => {
    const v = String(c.value ?? '').trim();
    if (!v) return { required: true };
    if (v.length < 3) return { minlength: true };
    if (v.length > 200) return { maxlength: true };
    return null;
};

@Component({
    selector: 'app-course-create-page',
    imports: [ReactiveFormsModule, RouterLink],
    changeDetection: ChangeDetectionStrategy.OnPush,
    templateUrl: './course-create.page.html',
    styleUrl: './course-create.page.scss',
})
export class CourseCreatePage {
    private readonly http = inject(HttpClient);
    private readonly fb = inject(FormBuilder);
    private readonly router = inject(Router);
    private readonly toast = inject(ToastService);

    protected readonly loading = signal(true);
    protected readonly failed = signal(false);
    protected readonly saving = signal(false);
    protected readonly formError = signal<string | null>(null);
    protected readonly levels = signal<LevelDto[]>([]);

    protected readonly form = this.fb.nonNullable.group({
        title: ['', [titleRules]],
        levelId: [null as number | null, [Validators.required]],
        shortDescription: ['', [Validators.maxLength(500)]],
        description: [''],
        certificateEnabled: [true],
    });

    // أي تغيير في النموذج (حتى setErrors) يعيد رسم رسائل الأخطاء
    private readonly formEvents = toSignal(this.form.events, { initialValue: null });
    private readonly shortValue = toSignal(this.form.controls.shortDescription.valueChanges, { initialValue: '' });
    protected readonly shortLength = computed(() => this.shortValue().length);

    constructor() {
        this.loadLevels();
    }

    protected loadLevels(): void {
        this.loading.set(true);
        this.failed.set(false);
        this.http.get<LevelDto[]>('/api/levels').subscribe({
            next: (l) => {
                this.levels.set(l ?? []);
                this.loading.set(false);
            },
            error: () => {
                this.failed.set(true);
                this.loading.set(false);
            },
        });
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
        if (this.form.invalid || this.saving()) return;

        const v = this.form.getRawValue();
        const body: CreateCourseRequest = {
            title: v.title.trim(),
            levelId: v.levelId!,
            shortDescription: v.shortDescription.trim() || null,
            description: v.description.trim() || null,
            certificateEnabled: v.certificateEnabled,
        };

        this.saving.set(true);
        this.http
            .post<CourseDetailsDto>('/api/courses', body)
            .pipe(finalize(() => this.saving.set(false)))
            .subscribe({
                next: (c) => {
                    this.toast.success('تم إنشاء الكورس');
                    void this.router.navigateByUrl(c.id ? `/teacher/courses/${c.id}` : '/teacher/courses');
                },
                error: (err) => {
                    const e = toApiError(err);
                    const rest = applyServerErrors(this.form, e.errors);
                    if (e.errors && rest.length === 0) return;
                    this.formError.set(rest[0] ?? e.message);
                },
            });
    }
}