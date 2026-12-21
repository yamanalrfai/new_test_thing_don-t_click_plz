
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
  of,
  switchMap,
  tap,
  throwError
} from 'rxjs';

import { environment } from '../../../environments/environment';
import {
  AccessStatus,
  ChangePasswordRequest,
  CurrentUser,
  LoginRequest,
  LoginResponse,
  SafeDriveRole
} from '../../Models/auth.models';

const SESSION_KEY = 'session';
const PASSWORD_KEY = 'pilot.must-change-password';

const FIRST_LOGIN_FORBIDDEN =
  'Change your temporary password before using SafeDrive.';

@Service()
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);
  private platformId = inject(PLATFORM_ID);

  private readonly baseUrl = `${environment.apiUrl}/auth`;

  private session = signal<LoginResponse | null>(
    this.readSession()
  );

  readonly currentSession = this.session.asReadonly();

  private currentUser = signal<CurrentUser | null>(null);
  readonly user = this.currentUser.asReadonly();

  private passwordRequired = signal(
    isPlatformBrowser(this.platformId) &&
    localStorage.getItem(PASSWORD_KEY) === 'true'
  );

  readonly requiresPasswordChange =
    this.passwordRequired.asReadonly();

  // Same computed JWT pattern as Dalil Academy.
  readonly payload = computed(() => {
    const token = this.session()?.token;

    if (!token || !this.isLoggedIn()) {
      return null;
    }

    try {
      return jwtDecode<Record<string, unknown>>(token);
    } catch {
      return null;
    }
  });

  readonly role = computed<SafeDriveRole | null>(() => {
    const claims = this.payload();

    const value =
      claims?.['role'] ??
      claims?.[
        'http://schemas.microsoft.com/ws/2008/06/identity/claims/role'
      ];

    const role = Array.isArray(value) ? value[0] : value;

    if (
      role === 'Admin' ||
      role === 'SafetyManager' ||
      role === 'Driver'
    ) {
      return role;
    }

    return this.user()?.role ?? null;
  });

  readonly isAdmin = computed(() => this.role() === 'Admin');

  readonly isSafetyManager = computed(
    () => this.role() === 'SafetyManager'
  );

  readonly isDriver = computed(() => this.role() === 'Driver');

  login(body: LoginRequest) {
    this.clearSession();

    return this.http
      .post<LoginResponse>(`${this.baseUrl}/login`, body)
      .pipe(
        tap(response => {
          if (
            !response.token ||
            !response.expireAt ||
            Date.parse(response.expireAt) <= Date.now()
          ) {
            throw new Error('Invalid login response.');
          }

          this.session.set(response);

          if (isPlatformBrowser(this.platformId)) {
            localStorage.setItem(
              SESSION_KEY,
              JSON.stringify(response)
            );
          }
        }),

        // SafeDrive requires /me for account verification.
        switchMap(() => this.ensureAccess()),

        catchError(error => {
          if (!this.passwordRequired()) {
            this.clearSession();
          }

          return throwError(() => error);
        })
      );
  }

  isLoggedIn(): boolean {
    const value = this.session();

    return !!value &&
      !!value.token &&
      Number.isFinite(Date.parse(value.expireAt)) &&
      Date.parse(value.expireAt) > Date.now();
  }

  getToken(): string | null {
    return this.isLoggedIn()
      ? this.session()!.token
      : null;
  }

  loadCurrentUser() {
    return this.http
      .get<CurrentUser>(`${this.baseUrl}/me`)
      .pipe(
        tap(user => this.currentUser.set(user))
      );
  }

  ensureAccess() {
    if (!this.isLoggedIn()) {
      return throwError(
        () => new Error('Unauthenticated')
      );
    }

    if (this.passwordRequired()) {
      return of('change-password' as AccessStatus);
    }

    return this.loadCurrentUser().pipe(
      map(() => 'ready' as AccessStatus),

      catchError((error: HttpErrorResponse) => {
        if (
          error.status === 403 &&
          error.error?.detail === FIRST_LOGIN_FORBIDDEN
        ) {
          this.passwordRequired.set(true);

          if (isPlatformBrowser(this.platformId)) {
            localStorage.setItem(PASSWORD_KEY, 'true');
          }

          return of('change-password' as AccessStatus);
        }

        if (error.status === 401) {
          this.clearSession();
        }

        return throwError(() => error);
      })
    );
  }

  changePassword(body: ChangePasswordRequest) {
    return this.http
      .post<void>(`${this.baseUrl}/changepassword`, body)
      .pipe(
        tap(() => {
          this.passwordRequired.set(false);

          if (isPlatformBrowser(this.platformId)) {
            localStorage.removeItem(PASSWORD_KEY);
          }
        }),

        switchMap(() => this.loadCurrentUser())
      );
  }

  homeUrl(): string {
    const role = this.user()?.role ?? this.role();

    if (role === 'Admin') {
      return '/admin/dashboard';
    }

    if (role === 'SafetyManager') {
      return '/safety/dashboard';
    }

    if (role === 'Driver') {
      return '/driver/dashboard';
    }

    return '/login';
  }

  logout(): void {
    this.clearSession();

    if (isPlatformBrowser(this.platformId)) {
      void this.router.navigate(['/login']);
    }
  }

  clearSession(): void {
    this.session.set(null);
    this.currentUser.set(null);
    this.passwordRequired.set(false);

    if (isPlatformBrowser(this.platformId)) {
      localStorage.removeItem(SESSION_KEY);
      localStorage.removeItem(PASSWORD_KEY);

      // Old SafeDrive Auth storage.
      sessionStorage.removeItem('pilot.session');
      sessionStorage.removeItem('pilot.token');
      sessionStorage.removeItem('pilot.expiry');
      sessionStorage.removeItem(PASSWORD_KEY);
    }
  }

  private readSession(): LoginResponse | null {
    if (!isPlatformBrowser(this.platformId)) {
      return null;
    }

    try {
      const stored = localStorage.getItem(SESSION_KEY);

      if (!stored) return null;

      const session = JSON.parse(stored) as LoginResponse;

      if (
        session.token &&
        Number.isFinite(Date.parse(session.expireAt)) &&
        Date.parse(session.expireAt) > Date.now()
      ) {
        return session;
      }
    } catch {
      return null;
    }

    return null;
  }
}
