import {
  HttpErrorResponse,
  HttpInterceptorFn
} from '@angular/common/http';

import { inject } from '@angular/core';

import { catchError, throwError } from 'rxjs';

import { API_BASE_URL } from '../config/api.config';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (
  request,
  next
) => {
  if (!request.url.startsWith(`${API_BASE_URL}/`)) {
    return next(request);
  }

  const auth = inject(AuthService);
  const token = auth.token;

  const loginRequest =
    request.url === `${API_BASE_URL}/api/auth/login`;

  const changePasswordRequest =
    request.url === `${API_BASE_URL}/api/auth/changepassword`;

  const authorizedRequest = token && !loginRequest
    ? request.clone({
        setHeaders: {
          Authorization: `Bearer ${token}`
        }
      })
    : request;

  return next(authorizedRequest).pipe(
    catchError((error: HttpErrorResponse) => {
      if (
        error.status === 401 &&
        !loginRequest &&
        !changePasswordRequest
      ) {
        auth.logout();
      }

      return throwError(() => error);
    })
  );
};