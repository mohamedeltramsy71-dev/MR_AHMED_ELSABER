import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { toApiError } from '../utils/error-mapper';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
    const router = inject(Router);

    return next(req).pipe(
        catchError((err: unknown) => {
            if (
                err instanceof HttpErrorResponse &&
                err.status === 403 &&
                toApiError(err).code === 'PASSWORD_CHANGE_REQUIRED' &&
                !router.url.startsWith('/change-password')
            ) {
                void router.navigate(['/change-password']);
            }
            return throwError(() => err);
        }),
    );
};