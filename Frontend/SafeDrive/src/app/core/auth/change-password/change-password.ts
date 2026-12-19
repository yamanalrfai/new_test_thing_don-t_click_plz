import { Component, inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';

import {
  FormBuilder,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';

import { Router } from '@angular/router';
import { finalize } from 'rxjs';

import {
  AuthService
} from '../../../core/auth/auth.service';

@Component({
  selector: 'app-change-password',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './change-password.html',
  styleUrl: './change-password.css'
})
export class ChangePassword {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);

  readonly auth = inject(AuthService);

  loading = false;
  message = '';

  form = this.fb.nonNullable.group({
    currentPassword: ['', Validators.required],

    newPassword: ['', [
      Validators.required,
      Validators.minLength(8)
    ]],

    confirmPassword: ['', Validators.required]
  });

  submit(): void {
    this.message = '';

    if (this.loading) return;

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const data = this.form.getRawValue();

    if (data.newPassword !== data.confirmPassword) {
      this.message =
        'New password and confirmation do not match.';
      return;
    }

    this.loading = true;

    this.auth.changePassword(data)
      .pipe(
        finalize(() => this.loading = false)
      )
      .subscribe({
        next: () => {
          void this.router.navigateByUrl(
            this.auth.homeUrl()
          );
        },

        error: (error: HttpErrorResponse) => {
          this.message = error.status === 0
            ? 'Cannot reach SafeDrive API.'
            : error.error?.detail ??
              'Could not change your password.';
        }
      });
  }

  logout(): void {
    this.auth.logout();
  }
}