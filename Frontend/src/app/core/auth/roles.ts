export type Role = 'Teacher' | 'Student';

export function homeFor(role: string | null | undefined): string {
    if (role === 'Teacher') return '/teacher/dashboard';
    if (role === 'Student') return '/student/home';
    return '/login';
}