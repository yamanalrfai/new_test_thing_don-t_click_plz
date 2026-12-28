
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthService } from '../../../Core/Services/auth';
import { ToastService } from '../../../Core/Services/toast-service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './login.html',
  styleUrl: './login.css'
})
export class Login {
  private fb = inject(FormBuilder);
  private authService = inject(AuthService);
  private router = inject(Router);
  private toast = inject(ToastService);

  showPassword = false;
  loading = false;
  message = signal('');

  loginForm = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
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
    if (this.loading) return;

    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    this.message.set('');
    this.loading = true;

    const body = this.loginForm.getRawValue();

    this.authService.login(body)
      .pipe(finalize(() => this.loading = false))
      .subscribe({
        next: status => {
          if (status === 'change-password') {
            this.toast.warning(
              'Please change your temporary password.'
            );

            void this.router.navigate(['/change-password']);
            return;
          }

          this.toast.success('Welcome back!', 'Logged in');

          void this.router.navigateByUrl(
            this.authService.homeUrl()
          );
        },

        error: (error: HttpErrorResponse | Error) => {
          if (error instanceof HttpErrorResponse) {
            if (error.status === 401) {
              this.message.set('Invalid email or password.');
            }
            else if (error.status === 400) {
              this.message.set('Please check your login details.');
            }

            // Network/server errors are handled
            // globally by errorInterceptor.
          }
          else {
            this.message.set('Sign in failed. Please try again.');
          }
        }
      });
  }
}
