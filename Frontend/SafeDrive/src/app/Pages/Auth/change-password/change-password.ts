
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthService } from '../../../Core/Services/auth';
import { ToastService } from '../../../Core/Services/toast-service';

@Component({
  selector: 'app-change-password',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './change-password.html',
  styleUrl: './change-password.css'
})
export class ChangePassword {
  private fb = inject(FormBuilder);
  readonly auth = inject(AuthService);
  private router = inject(Router);
  private toast = inject(ToastService);

  loading = false;
  message = '';

  form = this.fb.nonNullable.group({
  currentPassword: ['', Validators.required],

  newPassword: [
    '',
    [
      Validators.required,
      Validators.minLength(8),
      Validators.maxLength(100)
    ]
  ],

  confirmPassword: ['', Validators.required]
});

  submit(): void {
    if (this.loading) return;

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const body = this.form.getRawValue();

    if (body.newPassword !== body.confirmPassword) {
      this.message = 'Passwords do not match.';
      return;
    }

    this.message = '';
    this.loading = true;

    this.auth.changePassword(body)
      .pipe(finalize(() => this.loading = false))
      .subscribe({
        next: () => {
          this.toast.success(
            'Password changed successfully.'
          );

          void this.router.navigateByUrl(
            this.auth.homeUrl()
          );
        },

        error: (error: HttpErrorResponse) => {
          if (error.status === 400 || error.status === 401) {
            this.message =
              error.error?.detail ??
              'Please check your password information.';
          }
        }
      });
  }

  logout(): void {
    this.auth.logout();
  }
}
