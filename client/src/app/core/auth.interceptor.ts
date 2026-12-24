import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, switchMap, throwError } from 'rxjs';
import { Session } from './session';
import { TokenRefresh } from './token-refresh';

const ANONYMOUS = ['/api/User/Login', '/api/User/Register', '/api/User/RefreshToken'];

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  if (!req.url.startsWith('/')) return next(req);

  if (ANONYMOUS.some(path => req.url.includes(path))) return next(req);

  const session = inject(Session);
  const refresher = inject(TokenRefresh);
  const router = inject(Router);

  const token = session.token();

  const authorized = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;

  return next(authorized).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401) {
        return throwError(() => error);
      }

      if (!token || !session.refreshToken()) {
        session.clear();
        void router.navigate(['/sign-in']);
        return throwError(() => error);
      }

      return refresher.refresh().pipe(
        switchMap(tokens =>
          next(req.clone({ setHeaders: { Authorization: `Bearer ${tokens.accessToken}` } }))
        ),
        catchError(refreshError => {
          session.clear();
          void router.navigate(['/sign-in']);
          return throwError(() => refreshError);
        })
      );
    })
  );
};