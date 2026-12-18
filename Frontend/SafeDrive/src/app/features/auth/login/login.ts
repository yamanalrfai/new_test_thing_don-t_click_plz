import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './login.html',
  styleUrl: './login.css'
})
export class Login {
  private readonly fb = inject(FormBuilder);

  showPassword = false;
  message = '';

  loginForm = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
  });

  get email() { return this.loginForm.controls.email; }
  get password() { return this.loginForm.controls.password; }
  togglePassword(): void { this.showPassword = !this.showPassword; }

  onSubmit(): void {
    this.message = '';
    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }
    // Keep UI separate from real Auth API integration until the current
    // application's AuthService and token handling are reviewed.
    this.message = 'Form is valid. Login API is not connected yet.';
  }
}
