
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { PasswordRecoveryService } from
  '../../../Core/Services/password-recovery';

import { ToastService } from
  '../../../Core/Services/toast-service';

@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './forgot-password.html',
  styleUrl: './forgot-password.css'
})
export class ForgotPassword {
  private readonly fb = inject(FormBuilder);
  private readonly recovery = inject(PasswordRecoveryService);
  private readonly toast = inject(ToastService);

  readonly loading = signal(false);
  readonly sent = signal(false);
  readonly errorMessage = signal('');

  readonly form = this.fb.nonNullable.group({
    email: ['', [
      Validators.required,
      Validators.email,
      Validators.maxLength(255)
    ]]
  });

  submit(): void {
    if (this.loading() || this.sent()) return;

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.errorMessage.set('');

    this.recovery.forgotPassword({
      email: this.form.controls.email.value.trim()
    })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: () => {
          this.sent.set(true);
          this.toast.success(
            'If an eligible account exists, a reset link will be sent.',
            'Request received'
          );
        },

        error: (error: HttpErrorResponse) => {
          if (error.status === 429) {
            this.errorMessage.set(
              'Too many requests. Please try again later.'
            );
          } else if (error.status === 503) {
            this.errorMessage.set(
              'Password recovery is temporarily unavailable.'
            );
          } else {
            this.errorMessage.set(
              'Unable to process your request. Please try again.'
            );
          }
        }
      });
  }
}
