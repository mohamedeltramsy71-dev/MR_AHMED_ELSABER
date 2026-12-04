import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';
import { homeFor } from '../auth/roles';

/** مسجّل دخول فقط */
export const authGuard: CanActivateFn = () => {
    const auth = inject(AuthService);
    const router = inject(Router);
    return auth.isAuthenticated() ? true : router.createUrlTree(['/login']);
};

/** صفحة الدخول للزائر فقط: لو مسجّل نوديه صفحته */
export const guestGuard: CanActivateFn = () => {
    const auth = inject(AuthService);
    const router = inject(Router);
    const user = auth.user();
    if (!user) return true;
    return router.createUrlTree([user.mustChangePassword ? '/change-password' : homeFor(user.role)]);
};