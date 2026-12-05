import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { AuthService } from './auth.service';

/** Auth endpoints that must not trigger a refresh-and-retry when they answer 401. */
const sessionEndpoints = ['/v1/Auth/Login', '/v1/Auth/Refresh', '/v1/Auth/Logout'];

/**
 * Adds the access token and the "web" client marker to API calls. When the token has expired
 * (401), refreshes it once and retries; if that fails, sends the user to the sign-in page.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/v1/')) {
    return next(request);
  }

  const auth = inject(AuthService);
  const router = inject(Router);

  return next(withCredentials(request, auth.token())).pipe(
    catchError((error: unknown) => {
      if (!isExpiredToken(error, request)) {
        return throwError(() => error);
      }

      return from(auth.refresh()).pipe(
        switchMap((refreshed) => {
          if (!refreshed) {
            router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
            return throwError(() => error);
          }
          return next(withCredentials(request, auth.token()));
        })
      );
    })
  );
};

function withCredentials(request: HttpRequest<unknown>, token: string | null): HttpRequest<unknown> {
  const headers: Record<string, string> = { 'X-Client': 'web' };
  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
  }
  return request.clone({ setHeaders: headers });
}

function isExpiredToken(error: unknown, request: HttpRequest<unknown>): boolean {
  return error instanceof HttpErrorResponse && error.status === 401 && !sessionEndpoints.includes(request.url);
}
