import {
    HttpContextToken, HttpErrorResponse, HttpInterceptorFn, HttpRequest,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from '../auth/auth.service';

const RETRIED = new HttpContextToken<boolean>(() => false);

const isApi = (url: string) => url.startsWith('/api/');
const isAnonymous = (url: string) =>
    url.startsWith('/api/auth/login') ||
    url.startsWith('/api/auth/refresh') ||
    url.startsWith('/api/certificates/verify/');

export const authInterceptor: HttpInterceptorFn = (req, next) => {
    if (!isApi(req.url) || isAnonymous(req.url)) return next(req);

    const auth = inject(AuthService);

    const withToken = (r: HttpRequest<unknown>) => {
        const token = auth.accessToken;
        return token ? r.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : r;
    };

    // تجديد استباقي لو التوكن على وشك الانتهاء
    const first$ = auth.needsRefresh()
        ? auth.refresh().pipe(switchMap(() => next(withToken(req))))
        : next(withToken(req));

    return first$.pipe(
        catchError((err: unknown) => {
            const canRetry =
                err instanceof HttpErrorResponse &&
                err.status === 401 &&
                !req.context.get(RETRIED) &&
                auth.hasSession();

            if (!canRetry) return throwError(() => err);

            // تجديد ثم إعادة الطلب مرة واحدة فقط
            return auth.refresh().pipe(
                switchMap(() =>
                    next(withToken(req.clone({ context: req.context.set(RETRIED, true) }))),
                ),
            );
        }),
    );
};