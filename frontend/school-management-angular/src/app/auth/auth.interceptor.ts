import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { API_BASE_URL } from '../core/api/api-url';
import { AuthenticationService } from './authentication.service';

const apiBase = new URL(API_BASE_URL);

function isProtectedApiRequest(url: string): boolean {
  try {
    const requestUrl = new URL(url, apiBase.origin);
    if (requestUrl.origin !== apiBase.origin || !requestUrl.pathname.startsWith(`${apiBase.pathname}/`)) {
      return false;
    }

    const endpoint = requestUrl.pathname.slice(apiBase.pathname.length).replace(/\/+$/, '').toLowerCase();
    return endpoint !== '/auth/login' && endpoint !== '/auth/register';
  } catch {
    return false;
  }
}

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const authentication = inject(AuthenticationService);
  const protectedApiRequest = isProtectedApiRequest(request.url);
  const token = protectedApiRequest ? authentication.getAccessToken() : null;
  const outgoingRequest = token
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(outgoingRequest).pipe(
    catchError((error: unknown) => {
      if (protectedApiRequest && error instanceof HttpErrorResponse && error.status === 401) {
        authentication.logout();
      }
      return throwError(() => error);
    }),
  );
};
