import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const token = auth.token();
  const snack = inject(MatSnackBar);

  const authReq =
    token && req.url.startsWith('/api/')
      ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
      : req;

  return next(authReq).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status === 403 && err.error?.readOnly) {
        snack.open(err.error.error, 'Fechar', { duration: 6000 });
      }
      if (err.status === 401 && !req.url.includes('/api/auth/login') && !req.url.includes('/api/auth/mfa')) {
        auth.logout();
      }
      return throwError(() => err);
    }),
  );
};
