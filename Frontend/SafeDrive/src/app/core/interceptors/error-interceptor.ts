
import {
  HttpErrorResponse,
  HttpInterceptorFn
} from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';

import { environment } from '../../../environments/environment';
import { AuthService } from '../auth/auth.service';
import { ToastService } from '../services/toast-service';

const FIRST_LOGIN_FORBIDDEN =
  'Change your temporary password before using SafeDrive.';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  if (!req.url.startsWith(environment.apiUrl + '/')) {
    return next(req);
  }

  const toast = inject(ToastService);
  const authService = inject(AuthService);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      const loginRequest =
        req.url === `${environment.apiUrl}/auth/login`;

      const changePasswordRequest =
        req.url === `${environment.apiUrl}/auth/changepassword`;

      const temporaryPasswordRequired =
        error.status === 403 &&
        error.error?.detail === FIRST_LOGIN_FORBIDDEN;

      if (error.status === 0) {
        toast.error('Cannot reach the server.');
      }
      else if (
        error.status === 401 &&
        !loginRequest &&
        !changePasswordRequest
      ) {
        toast.warning(
          'Your session has expired. Please log in again.'
        );

        authService.logout();
      }
      else if (
        error.status === 403 &&
        !temporaryPasswordRequired
      ) {
        toast.error(
          'You do not have permission to do this.'
        );
      }
      else if (error.status >= 500) {
        toast.error(
          'Something went wrong on the server. Please try again.'
        );
      }

      return throwError(() => error);
    })
  );
};
