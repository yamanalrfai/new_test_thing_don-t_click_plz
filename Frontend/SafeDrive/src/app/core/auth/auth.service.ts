import { isPlatformBrowser } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import {
  inject,
  Injectable,
  PLATFORM_ID,
  signal
} from '@angular/core';

import { Router } from '@angular/router';

import {
  catchError,
  map,
  Observable,
  of,
  switchMap,
  tap,
  throwError
} from 'rxjs';

import { API_BASE_URL } from '../config/api.config';

import {
  AccessStatus,
  ChangePasswordRequest,
  CurrentUser,
  LoginRequest,
  LoginResponse,
  SafeDriveRole
} from './auth.models';

const TOKEN_KEY = 'pilot.token';
const EXPIRY_KEY = 'pilot.expiry';
const PASSWORD_KEY = 'pilot.must-change-password';

const FIRST_LOGIN_FORBIDDEN =
  'Change your temporary password before using SafeDrive.';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));

  private readonly currentUserState =
    signal<CurrentUser | null>(null);

  readonly user = this.currentUserState.asReadonly();

  private readonly passwordRequiredState = signal(false);

  readonly requiresPasswordChange =
    this.passwordRequiredState.asReadonly();

  constructor() {
    if (this.browser) {
      this.passwordRequiredState.set(
        sessionStorage.getItem(PASSWORD_KEY) === 'true'
      );
    }
  }

  get token(): string | null {
    if (!this.browser) return null;

    const token = sessionStorage.getItem(TOKEN_KEY);
    const expiry = sessionStorage.getItem(EXPIRY_KEY);

    if (
      !token ||
      !expiry ||
      !Number.isFinite(Date.parse(expiry)) ||
      Date.parse(expiry) <= Date.now()
    ) {
      this.clearSession();
      return null;
    }

    return token;
  }

  get isLoggedIn(): boolean {
    return Boolean(this.token);
  }

  login(credentials: LoginRequest): Observable<AccessStatus> {
    this.clearSession();

    return this.http.post<LoginResponse>(
      `${API_BASE_URL}/api/auth/login`,
      credentials
    ).pipe(
      tap(response => {
        if (!response.token || !response.expireAt) {
          throw new Error(
            'Login response is missing the token or expiration.'
          );
        }

        this.saveSession(response);
      }),

      switchMap(() => this.ensureAccess()),

      catchError(error => {
        if (!this.passwordRequiredState()) {
          this.clearSession();
        }

        return throwError(() => error);
      })
    );
  }

  loadCurrentUser(): Observable<CurrentUser> {
    return this.http.get<CurrentUser>(
      `${API_BASE_URL}/api/auth/me`
    ).pipe(
      tap(user => this.currentUserState.set(user))
    );
  }

  ensureAccess(): Observable<AccessStatus> {
    if (!this.token) {
      return throwError(() => new Error('Unauthenticated'));
    }

    if (this.passwordRequiredState()) {
      return of('change-password');
    }

    return this.loadCurrentUser().pipe(
      map(() => 'ready' as const),

      catchError((error: HttpErrorResponse) => {
        if (this.isFirstLoginForbidden(error)) {
          this.passwordRequiredState.set(true);

          if (this.browser) {
            sessionStorage.setItem(PASSWORD_KEY, 'true');
          }

          return of('change-password' as const);
        }

        if (error.status === 401) {
          this.clearSession();
        }

        return throwError(() => error);
      })
    );
  }

  changePassword(
    data: ChangePasswordRequest
  ): Observable<CurrentUser> {
    return this.http.post<void>(
      `${API_BASE_URL}/api/auth/changepassword`,
      data
    ).pipe(
      tap(() => {
        this.passwordRequiredState.set(false);

        if (this.browser) {
          sessionStorage.removeItem(PASSWORD_KEY);
        }
      }),

      switchMap(() => this.loadCurrentUser())
    );
  }

  homeUrl(): string {
    const role = this.user()?.role;

    const paths: Record<SafeDriveRole, string> = {
      Admin: '/admin/dashboard',
      SafetyManager: '/safety/dashboard',
      Driver: '/driver/dashboard'
    };

    return role && paths[role] ? paths[role] : '/login';
  }

  logout(): void {
    this.clearSession();
    void this.router.navigateByUrl('/login');
  }

  clearSession(): void {
    this.currentUserState.set(null);
    this.passwordRequiredState.set(false);

    if (!this.browser) return;

    sessionStorage.removeItem(TOKEN_KEY);
    sessionStorage.removeItem(EXPIRY_KEY);
    sessionStorage.removeItem(PASSWORD_KEY);
  }

  private saveSession(response: LoginResponse): void {
    if (!this.browser) return;

    sessionStorage.setItem(TOKEN_KEY, response.token);
    sessionStorage.setItem(EXPIRY_KEY, response.expireAt);
  }

  private isFirstLoginForbidden(
    error: HttpErrorResponse
  ): boolean {
    return error.status === 403 &&
      error.error?.detail === FIRST_LOGIN_FORBIDDEN;
  }
}