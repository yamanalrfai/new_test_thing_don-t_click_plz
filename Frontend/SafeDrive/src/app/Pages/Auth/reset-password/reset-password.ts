
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { PasswordRecoveryService } from
  '../../../Core/Services/password-recovery';

import { ToastService } from
  '../../../Core/Services/toast-service';

@Component({
  selector: 'app-reset-password',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './reset-password.html',
  styleUrls: [
    '../forgot-password/forgot-password.css',
    './reset-password.css'
  ]
})
export class ResetPassword implements OnInit {

  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly recovery = inject(PasswordRecoveryService);
  private readonly toast = inject(ToastService);

  readonly loading = signal(false);
  readonly success = signal(false);
  readonly invalidLink = signal(false);
  readonly errorMessage = signal('');

  readonly email = signal('');
  private readonly token = signal('');

  readonly form = this.fb.nonNullable.group({
    newPassword: ['', [
      Validators.required,
      Validators.minLength(8),
      Validators.maxLength(100)
    ]],
    confirmPassword: ['', Validators.required]
  });

  ngOnInit(): void {
    // Supports links containing:
    // #email=...&token=...
    // and query parameters for compatibility.

    const fragment = new URLSearchParams(
      this.route.snapshot.fragment ?? ''
    );

    const query = this.route.snapshot.queryParamMap;

    const email = (
      fragment.get('email') ??
      query.get('email') ??
      ''
    ).trim();

    const token = (
      fragment.get('token') ??
      query.get('token') ??
      ''
    ).trim();

    const validEmail =
      /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email);

    if (!validEmail || !token) {
      this.invalidLink.set(true);
      return;
    }

    this.email.set(email);
    this.token.set(token);
  }

  submit(): void {
    if (
      this.loading() ||
      this.success() ||
      this.invalidLink()
    ) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { newPassword, confirmPassword } =
      this.form.getRawValue();

    if (newPassword !== confirmPassword) {
      this.form.controls.confirmPassword
        .setErrors({ mismatch: true });

      this.form.controls.confirmPassword.markAsTouched();

      this.errorMessage.set(
        'Passwords do not match.'
      );
      return;
    }

    this.loading.set(true);
    this.errorMessage.set('');

    this.recovery.resetPassword({
      email: this.email(),
      token: this.token(),
      newPassword,
      confirmPassword
    })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: () => {
          this.success.set(true);
          this.token.set('');
          this.form.reset();

          this.toast.success(
            'Your password has been reset successfully.'
          );
        },

        error: (error: HttpErrorResponse) => {
          if (error.status === 400 || error.status === 404) {
            this.errorMessage.set(
              'Invalid or expired reset link. Please request a new one.'
            );
          } else if (error.status === 429) {
            this.errorMessage.set(
              'Too many attempts. Please try again later.'
            );
          } else {
            this.errorMessage.set(
              'Unable to reset password. Please try again.'
            );
          }
        }
      });
  }
}
