import { Component, inject } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { finalize } from 'rxjs';
import { environment } from '../../../../environments/environment';

interface ContactResponse {
  message: string;
}

@Component({
  selector: 'app-contact-us',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './contact-us.html',
  styleUrl: './contact-us.css'
})
export class ContactUs {
  private readonly fb = inject(FormBuilder);
  private readonly http = inject(HttpClient);

  loading = false;
  successMessage = '';
  errorMessage = '';

  contactForm = this.fb.nonNullable.group({
    subject: ['', [
      Validators.required,
      Validators.minLength(3),
      Validators.maxLength(120)
    ]],
    message: ['', [
      Validators.required,
      Validators.minLength(10),
      Validators.maxLength(2000)
    ]]
  });

  get subject() {
    return this.contactForm.controls.subject;
  }

  get message() {
    return this.contactForm.controls.message;
  }

  onSubmit(): void {
    if (this.loading) return;

    this.successMessage = '';
    this.errorMessage = '';

    if (this.contactForm.invalid) {
      this.contactForm.markAllAsTouched();
      return;
    }

    this.loading = true;

    const body = {
      subject: this.subject.value.trim(),
      message: this.message.value.trim()
    };

    this.http.post<ContactResponse>(
     `${environment.apiUrl}/contact`,
      body
    ).pipe(
      finalize(() => this.loading = false)
    ).subscribe({
      next: response => {
        this.successMessage = response.message;
        this.contactForm.reset();
      },
      error: (error: HttpErrorResponse) => {
        this.errorMessage = error.status === 0
          ? 'Cannot connect to the server.'
          : error.error?.detail ||
            'Unable to send your message. Please try again.';
      }
    });
  }
}