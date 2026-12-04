import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';
import { Role, homeFor } from '../auth/roles';

/** الحماية للتجربة فقط، السيرفر هو الحَكَم */
export const roleGuard =
    (role: Role): CanActivateFn =>
        () => {
            const auth = inject(AuthService);
            const router = inject(Router);
            // لاحقًا نحوّل لصفحة 403 بعد ما تتعمل
            return auth.role() === role ? true : router.createUrlTree([homeFor(auth.role())]);
        };