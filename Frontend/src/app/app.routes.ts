import { Route, Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/guards/auth.guard';
import { mustChangePasswordGuard } from './core/guards/must-change-password.guard';
import { roleGuard } from './core/guards/role.guard';

const chat = () => import('./features/chat/chat.page').then((m) => m.ChatPage);
const home = () => import('./features/home/home.page').then((m) => m.HomePage);
const publicReviews = () => import('./features/home/reviews.page').then((m) => m.ReviewsPage);

const page = (path: string, heading: string, load: Route['loadComponent']): Route => ({
    path,
    title: heading,
    data: { heading },
    loadComponent: load,
});

export const routes: Routes = [
    // ===== عام =====
    { path: '', pathMatch: 'full', title: 'البشمبرمج', canActivate: [guestGuard], loadComponent: home },
    { path: 'reviews', title: 'آراء الطلاب', canActivate: [guestGuard], loadComponent: publicReviews },
    {
        path: 'login',
        title: 'تسجيل الدخول',
        canActivate: [guestGuard],
        loadComponent: () => import('./features/auth/login.page').then((m) => m.LoginPage),
    },
    {
        path: 'change-password',
        title: 'تغيير كلمة المرور',
        canActivate: [authGuard],
        loadComponent: () => import('./features/auth/change-password.page').then((m) => m.ChangePasswordPage),
    },

    // ===== المدرس =====
    {
        path: 'teacher',
        canActivate: [authGuard, mustChangePasswordGuard, roleGuard('Teacher')],
        loadComponent: () => import('./layout/teacher-layout').then((m) => m.TeacherLayout),
        children: [
            page('dashboard', 'لوحة التحكم', () =>
                import('./features/teacher/dashboard/dashboard.page').then((m) => m.DashboardPage),
            ),
            page('students', 'الطلاب', () =>
                import('./features/teacher/students/students-list.page').then((m) => m.StudentsListPage),
            ),
            page('students/new', 'إضافة طالب', () =>
                import('./features/teacher/students/student-form.page').then((m) => m.StudentFormPage),
            ),
            page('students/:id', 'تفاصيل الطالب', () =>
                import('./features/teacher/students/student-details.page').then((m) => m.StudentDetailsPage),
            ),
            page('students/:id/edit', 'تعديل بيانات الطالب', () =>
                import('./features/teacher/students/student-form.page').then((m) => m.StudentFormPage),
            ),
            page('levels', 'المستويات', () =>
                import('./features/teacher/levels/levels.page').then((m) => m.LevelsPage),
            ),
            page('courses', 'الكورسات', () =>
                import('./features/teacher/courses/courses-list.page').then((m) => m.CoursesListPage),
            ),
            page('courses/new', 'كورس جديد', () =>
                import('./features/teacher/courses/course-create.page').then((m) => m.CourseCreatePage),
            ),
            page('courses/:id', 'إدارة الكورس', () =>
                import('./features/teacher/courses/course-manage.page').then((m) => m.CourseManagePage),
            ),
            page('quizzes/:id', 'محرر الاختبار', () =>
                import('./features/teacher/quizzes/quiz-editor.page').then((m) => m.QuizEditorPage),
            ),
            page('quizzes/:id/results', 'نتائج الاختبار', () =>
                import('./features/teacher/quizzes/quiz-results.page').then((m) => m.QuizResultsPage),
            ),
            page('chat', 'الرسائل', chat),
            page('notes', 'المذكرات', () =>
                import('./features/teacher/notes/notes-requests.page').then((m) => m.NotesRequestsPage),
            ),
            page('certificates', 'الشهادات', () =>
                import('./features/teacher/certificates/teacher-certificates.page').then((m) => m.TeacherCertificatesPage),
            ),
            page('reviews', 'التقييمات', () =>
                import('./features/teacher/reviews/reviews.page').then((m) => m.TeacherReviewsPage),
            ),
            page('notifications', 'الإشعارات', () =>
                import('./features/notifications/notifications.page').then((m) => m.NotificationsPage),
            ),
            page('profile', 'الملف الشخصي', () =>
                import('./features/profile/profile.page').then((m) => m.ProfilePage),
            ),
            { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
        ],
    },

    // ===== الطالب =====
    {
        path: 'student',
        canActivate: [authGuard, mustChangePasswordGuard, roleGuard('Student')],
        loadComponent: () => import('./layout/student-layout').then((m) => m.StudentLayout),
        children: [
            page('home', 'الرئيسية', () =>
                import('./features/student/home/home.page').then((m) => m.HomePage),
            ),
            page('explore', 'استكشاف الكورسات', () =>
                import('./features/student/explore/explore.page').then((m) => m.ExplorePage),
            ),
            page('my-courses', 'كورساتي', () =>
                import('./features/student/my-courses/my-courses.page').then((m) => m.MyCoursesPage),
            ),
            page('courses/:id', 'تفاصيل الكورس', () =>
                import('./features/student/course-details/course-details.page').then((m) => m.CourseDetailsPage),
            ),
            page('courses/:id/review', 'تقييم الكورس', () =>
                import('./features/student/review/course-review.page').then((m) => m.CourseReviewPage),
            ),
            page('learn/:courseId', 'مشغّل الكورس', () =>
                import('./features/student/learn/learn.page').then((m) => m.LearnPage),
            ),
            page('quizzes/:id', 'الاختبار', () =>
                import('./features/student/quiz/quiz-take.page').then((m) => m.QuizTakePage),
            ),
            page('attempts/:id', 'نتيجة الاختبار', () =>
                import('./features/student/quiz/quiz-result.page').then((m) => m.QuizResultPage),
            ),
            page('notes', 'المذكرات', () =>
                import('./features/student/notes/student-notes.page').then((m) => m.StudentNotesPage),
            ),
            page('certificates', 'الشهادات', () =>
                import('./features/student/certificates/student-certificates.page').then((m) => m.StudentCertificatesPage),
            ),
            page('chat', 'الرسائل', chat),
            page('notifications', 'الإشعارات', () =>
                import('./features/notifications/notifications.page').then((m) => m.NotificationsPage),
            ),
            page('profile', 'الملف الشخصي', () =>
                import('./features/profile/profile.page').then((m) => m.ProfilePage),
            ),
            { path: '', pathMatch: 'full', redirectTo: 'home' },
        ],
    },
    {
        path: 'verify',
        title: 'التحقق من الشهادة',
        loadComponent: () => import('./features/auth/verify-certificate.page').then((m) => m.VerifyCertificatePage),
    },
    {
        path: 'verify/:number',
        title: 'التحقق من الشهادة',
        loadComponent: () => import('./features/auth/verify-certificate.page').then((m) => m.VerifyCertificatePage),
    },

    { path: '**', redirectTo: '' },
];