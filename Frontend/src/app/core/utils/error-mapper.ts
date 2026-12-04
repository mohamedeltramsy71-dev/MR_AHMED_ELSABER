import { HttpErrorResponse } from '@angular/common/http';

export interface ApiError {
    status: number;
    code: string | null;
    message: string;
    errors: Record<string, string[]> | null;
    retryAfterSeconds: number | null;
    attemptsLeft: number | null;
}

const MESSAGES: Record<string, string> = {
    VALIDATION_ERROR: 'برجاء مراجعة البيانات المدخلة',
    INVALID_CREDENTIALS: 'اسم المستخدم أو كلمة المرور غير صحيحة',
    ACCOUNT_DISABLED: 'هذا الحساب معطّل، تواصل مع المدرس',
    ACCOUNT_LOCKED: 'تم إيقاف الدخول مؤقتًا بسبب محاولات فاشلة كثيرة',
    PASSWORD_CHANGE_REQUIRED: 'يجب تغيير كلمة المرور أولًا',
    FORBIDDEN: 'ليست لديك صلاحية لهذا الإجراء',
    LEVEL_MISMATCH: 'هذا الكورس ليس من مستواك الدراسي',
    COURSE_NOT_PUBLISHED: 'هذا الكورس غير منشور',
    NOT_ENROLLED: 'أنت غير مسجَّل في هذا الكورس',
    USERNAME_TAKEN: 'اسم المستخدم مستخدم بالفعل',
    LEVEL_IN_USE: 'لا يمكن حذف مستوى مرتبط بطلاب أو كورسات',
    ATTEMPTS_EXCEEDED: 'لقد استنفدت عدد المحاولات المسموحة',
    ATTEMPT_ALREADY_SUBMITTED: 'تم تسليم هذه المحاولة من قبل',
    ATTEMPT_NOT_SUBMITTED: 'هذه المحاولة لم تُسلَّم بعد',
    QUIZ_HAS_ATTEMPTS: 'لا يمكن تعديل اختبار عليه محاولات',
    NOTE_ALREADY_PENDING: 'لديك طلب مذكرة معلّق لهذا الكورس',
    NOTE_NOT_PENDING: 'تمت معالجة هذا الطلب من قبل',
    CERT_NOT_AVAILABLE: 'الشهادة غير متاحة',
    COURSE_INCOMPLETE: 'لم تُستوفَ شروط إنهاء الكورس بعد',
    INVALID_ACCESS_CODE: 'كود الدخول غير صحيح',
    ACCESS_CODE_LOCKED: 'تم إيقاف إدخال الكود مؤقتًا بسبب محاولات خاطئة كثيرة',
    REVIEW_NOT_ALLOWED: 'يمكنك التقييم بعد إنهاء الكورس فقط',
    REVIEW_ALREADY_EXISTS: 'لقد قيّمت هذا الكورس من قبل',
    REVIEW_REQUIRED: 'قدّم تقييمك للكورس أولًا لاستلام الشهادة',
    NOT_FOUND: 'العنصر المطلوب غير موجود',
    FILE_TOO_LARGE: 'حجم الملف أكبر من المسموح',
    FILE_TYPE_NOT_ALLOWED: 'نوع الملف غير مسموح',
    RATE_LIMITED: 'محاولات كثيرة، حاول بعد قليل',
};

function fallbackMessage(status: number): string {
    if (status === 0) return 'تعذّر الاتصال بالخادم، تأكد من الإنترنت';
    if (status === 401) return 'انتهت الجلسة، سجّل دخولك مرة أخرى';
    if (status === 403) return 'ليست لديك صلاحية لهذا الإجراء';
    if (status === 404) return 'العنصر المطلوب غير موجود';
    if (status === 413) return 'حجم الملف أكبر من المسموح';
    if (status === 415) return 'نوع الملف غير مسموح';
    if (status === 429) return 'محاولات كثيرة، حاول بعد قليل';
    if (status >= 500) return 'حدث خطأ في الخادم، حاول مرة أخرى';
    return 'حدث خطأ غير متوقع';
}

/** يحوّل أي خطأ HTTP إلى شكل موحّد (الرد قد يكون بدون body) */
export function toApiError(err: unknown): ApiError {
    if (!(err instanceof HttpErrorResponse)) {
        return {
            status: 0, code: null, message: fallbackMessage(0),
            errors: null, retryAfterSeconds: null, attemptsLeft: null,
        };
    }

    const body = err.error && typeof err.error === 'object' ? err.error : {};
    const code: string | null = typeof body.code === 'string' ? body.code : null;
    const header = Number(err.headers?.get('Retry-After'));
    const retry = Number(body.retryAfterSeconds ?? header);

    return {
        status: err.status,
        code,
        message: (code && MESSAGES[code]) || fallbackMessage(err.status),
        errors: body.errors && typeof body.errors === 'object' ? body.errors : null,
        retryAfterSeconds: Number.isFinite(retry) && retry > 0 ? retry : null,
        attemptsLeft: typeof body.attemptsLeft === 'number' ? body.attemptsLeft : null,
    };
}