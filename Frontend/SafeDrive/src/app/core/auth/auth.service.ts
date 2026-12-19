
import { isPlatformBrowser } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import {
  computed,
  inject,
  PLATFORM_ID,
  Service,
  signal
} from '@angular/core';
import { Router } from '@angular/router';
import { jwtDecode } from 'jwt-decode';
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

const SESSION_KEY = 'pilot.session';
const PASSWORD_KEY = 'pilot.must-change-password';

const FIRST_LOGIN_FORBIDDEN =
  'Change your temporary password before using SafeDrive.';

@Service()
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly browser = isPlatformBrowser(
    inject(PLATFORM_ID)
  );

  private readonly baseUrl = `${API_BASE_URL}/api/auth`;

  // Same session-based Signal pattern used in Dalil.
  private readonly session = signal<LoginResponse | null>(
    this.restoreSession()
  );

  readonly currentSession = this.session.asReadonly();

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

  // Decode the token reactively.
  readonly payload = computed<Record<string, unknown> | null>(
    () => {
      const session = this.session();

      if (!this.isValidSession(session)) {
        return null;
      }

      try {
        return jwtDecode<Record<string, unknown>>(
          session.token
        );
      } catch {
        return null;
      }
    }
  );

  // Support both short and Microsoft claim names.
  readonly role = computed<SafeDriveRole | null>(() => {
    const claims = this.payload();

    const claimRole =
      claims?.['role'] ??
      claims?.[
        'http://schemas.microsoft.com/ws/2008/06/identity/claims/role'
      ];

    return this.toRole(claimRole)
      ?? this.user()?.role
      ?? null;
  });

  readonly isAdmin = computed(
    () => this.role() === 'Admin'
  );

  readonly isSafetyManager = computed(
    () => this.role() === 'SafetyManager'
  );

  readonly isDriver = computed(
    () => this.role() === 'Driver'
  );

  get token(): string | null {
    const current = this.session();

    return this.isValidSession(current)
      ? current.token
      : null;
  }

  get isLoggedIn(): boolean {
    return this.token !== null;
  }

  login(credentials: LoginRequest): Observable<AccessStatus> {
    this.clearSession();

    return this.http
      .post<LoginResponse>(`${this.baseUrl}/login`, credentials)
      .pipe(
        tap(response => {
          if (!this.isValidSession(response)) {
            throw new Error(
              'Invalid login response or expired token.'
            );
          }

          this.saveSession(response);
        }),

        switchMap(() => this.ensureAccess()),

        catchError(error => {
          // Keep the token when a temporary password
          // must be changed before accessing the app.
          if (!this.passwordRequiredState()) {
            this.clearSession();
          }

          return throwError(() => error);
        })
      );
  }

  loadCurrentUser(): Observable<CurrentUser> {
    return this.http
      .get<CurrentUser>(`${this.baseUrl}/me`)
      .pipe(
        tap(user => this.currentUserState.set(user))
      );
  }

  ensureAccess(): Observable<AccessStatus> {
    if (!this.isLoggedIn) {
      return throwError(
        () => new Error('Unauthenticated')
      );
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
    return this.http
      .post<void>(`${this.baseUrl}/changepassword`, data)
      .pipe(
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
    const role = this.user()?.role ?? this.role();

    const paths: Record<SafeDriveRole, string> = {
      Admin: '/admin/dashboard',
      SafetyManager: '/safety/dashboard',
      Driver: '/driver/dashboard'
    };

    return role ? paths[role] : '/login';
  }

  logout(): void {
    this.clearSession();
    void this.router.navigateByUrl('/login');
  }

  clearSession(): void {
    this.session.set(null);
    this.currentUserState.set(null);
    this.passwordRequiredState.set(false);

    if (!this.browser) return;

    sessionStorage.removeItem(SESSION_KEY);
    sessionStorage.removeItem(PASSWORD_KEY);

    // Remove old keys used by yesterday's AuthService.
    sessionStorage.removeItem('pilot.token');
    sessionStorage.removeItem('pilot.expiry');
  }

  private saveSession(response: LoginResponse): void {
    this.session.set(response);

    if (!this.browser) return;

    sessionStorage.setItem(
      SESSION_KEY,
      JSON.stringify(response)
    );

    sessionStorage.removeItem('pilot.token');
    sessionStorage.removeItem('pilot.expiry');
  }

  private restoreSession(): LoginResponse | null {
    if (!this.browser) return null;

    let stored: LoginResponse | null = null;

    try {
      const raw = sessionStorage.getItem(SESSION_KEY);

      if (raw) {
        stored = JSON.parse(raw) as LoginResponse;
      }
    } catch {
      stored = null;
    }

    // Migrate a valid session from yesterday's format.
    if (!stored) {
      const token = sessionStorage.getItem('pilot.token');
      const expireAt = sessionStorage.getItem('pilot.expiry');

      if (token && expireAt) {
        stored = { token, expireAt };
      }
    }

    if (!this.isValidSession(stored)) {
      return null;
    }

    sessionStorage.setItem(
      SESSION_KEY,
      JSON.stringify(stored)
    );

    return stored;
  }

  private isValidSession(
    value: LoginResponse | null
  ): value is LoginResponse {
    return !!value &&
      typeof value.token === 'string' &&
      value.token.length > 0 &&
      typeof value.expireAt === 'string' &&
      Number.isFinite(Date.parse(value.expireAt)) &&
      Date.parse(value.expireAt) > Date.now();
  }

  private toRole(value: unknown): SafeDriveRole | null {
    const role = Array.isArray(value) ? value[0] : value;

    if (
      role === 'Admin' ||
      role === 'SafetyManager' ||
      role === 'Driver'
    ) {
      return role;
    }

    return null;
  }

  private isFirstLoginForbidden(
    error: HttpErrorResponse
  ): boolean {
    return error.status === 403 &&
      error.error?.detail === FIRST_LOGIN_FORBIDDEN;
  }
}
