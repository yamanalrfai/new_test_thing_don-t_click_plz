import { Component, inject } from '@angular/core';

import {
  HttpErrorResponse
} from '@angular/common/http';

import {
  FormBuilder,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';

import {
  Router,
  RouterLink
} from '@angular/router';

import { finalize } from 'rxjs';

import {
  AuthService
} from '../../../core/auth/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink
  ],
  templateUrl: './login.html',
  styleUrl: './login.css'
})
export class Login {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  showPassword = false;
  loading = false;
  message = '';

  loginForm = this.fb.nonNullable.group({
    email: ['', [
      Validators.required,
      Validators.email
    ]],
    password: ['', [
      Validators.required
    ]]
  });

  get email() {
    return this.loginForm.controls.email;
  }

  get password() {
    return this.loginForm.controls.password;
  }

  togglePassword(): void {
    this.showPassword = !this.showPassword;
  }

  onSubmit(): void {
    this.message = '';

    if (this.loading) return;

    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    this.loading = true;

    this.auth.login(this.loginForm.getRawValue())
      .pipe(
        finalize(() => this.loading = false)
      )
      .subscribe({
        next: status => {
          const route = status === 'change-password'
            ? '/change-password'
            : this.auth.homeUrl();

          void this.router.navigateByUrl(route);
        },

        error: (error: HttpErrorResponse | Error) => {
          if (error instanceof HttpErrorResponse) {
            this.message = error.status === 0
              ? 'Cannot reach SafeDrive API. Check the API server.'
              : error.status === 401
                ? 'Incorrect email or password.'
                : error.error?.detail ||
                  'Sign in failed. Please try again.';
          } else {
            this.message =
              error.message || 'Sign in failed.';
          }
        }
      });
  }
}