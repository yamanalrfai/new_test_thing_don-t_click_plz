import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectorRef, Component, OnDestroy, OnInit, inject } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Subscription, finalize } from 'rxjs';

import { ToastService } from '../../../../Core/Services/toast-service';
import { UserService } from '../../../../Core/Services/user-service';
import { SafeDriveRole } from '../../../../Models/auth.models';
import { CreateUserRequest, extractApiError } from '../../../../Models/user.models';

function notBlankValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const val = String(control.value ?? '');
    if (!val) return null;
    return val.trim().length === 0 ? { blank: true } : null;
  };
}

function notFutureDateValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const raw = String(control.value ?? '').trim();
    if (!raw) return null;
    const selected = new Date(`${raw}T00:00:00Z`);
    const todayEnd = new Date();
    todayEnd.setUTCHours(23, 59, 59, 999);
    return selected.getTime() > todayEnd.getTime() ? { futureDate: true } : null;
  };
}

@Component({
  selector: 'app-user-create',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './user-create.html',
  styleUrl: './user-create.css'
})
export class UserCreate implements OnInit, OnDestroy {
  private readonly fb = inject(FormBuilder);
  private readonly userService = inject(UserService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly cdr = inject(ChangeDetectorRef);

  saving = false;
  submitted = false;
  showPassword = false;
  apiError = '';
  serverFieldErrors: Record<string, string> = {};

  private roleSub?: Subscription;

  readonly todayIso = new Date().toISOString().slice(0, 10);

  readonly form = this.fb.nonNullable.group({
    fullName: [
      '',
      [Validators.required, notBlankValidator(), Validators.maxLength(100)]
    ],
    email: [
      '',
      [Validators.required, Validators.email, Validators.maxLength(254)]
    ],
    phoneNumber: [
      '',
      [Validators.required, Validators.pattern(/^\+?[0-9]{8,15}$/)]
    ],
    role: ['Driver' as SafeDriveRole, [Validators.required]],
    licenceNumber: [
      '',
      [Validators.required, notBlankValidator(), Validators.maxLength(50)]
    ],
    temporaryPassword: [
      '',
      [
        Validators.required,
        notBlankValidator(),
        Validators.minLength(8),
        Validators.maxLength(100)
      ]
    ],
    joinedAt: [this.todayIso, [notFutureDateValidator()]]
  });

  ngOnInit(): void {
    this.syncLicenceValidation(this.form.controls.role.value);
    this.roleSub = this.form.controls.role.valueChanges.subscribe(role => {
      this.syncLicenceValidation(role);
    });
  }

  ngOnDestroy(): void {
    this.roleSub?.unsubscribe();
  }

  get isDriverSelected(): boolean {
    return this.form.controls.role.value === 'Driver';
  }

  private syncLicenceValidation(role: SafeDriveRole): void {
    const licenceCtrl = this.form.controls.licenceNumber;
    if (role === 'Driver') {
      licenceCtrl.setValidators([
        Validators.required,
        notBlankValidator(),
        Validators.maxLength(50)
      ]);
    } else {
      licenceCtrl.setValidators([Validators.maxLength(50)]);
    }
    licenceCtrl.updateValueAndValidity();
  }

  hasError(controlName: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[controlName];
    return (
      Boolean(this.serverFieldErrors[controlName]) ||
      (control.invalid && (control.touched || this.submitted))
    );
  }

  generateTemporaryPassword(): void {
    const upper = 'ABCDEFGHJKLMNPQRSTUVWXYZ';
    const lower = 'abcdefghijkmnopqrstuvwxyz';
    const digits = '23456789';
    const symbols = '!@#$%';
    const all = upper + lower + digits + symbols;

    const pick = (chars: string) => chars[Math.floor(Math.random() * chars.length)];
    const generated = [
      pick(upper),
      pick(lower),
      pick(digits),
      pick(symbols),
      ...Array.from({ length: 8 }, () => pick(all))
    ].join('');

    this.form.controls.temporaryPassword.setValue(generated);
    this.form.controls.temporaryPassword.markAsTouched();
    this.showPassword = true;
  }

  onSubmit(): void {
    if (this.saving) return;

    this.submitted = true;
    this.apiError = '';
    this.serverFieldErrors = {};

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.cdr.markForCheck();
      return;
    }

    const raw = this.form.getRawValue();
    const joinedIso = raw.joinedAt
      ? new Date(`${raw.joinedAt}T00:00:00Z`).toISOString()
      : null;

    const payload: CreateUserRequest = {
      fullName: raw.fullName.trim(),
      email: raw.email.trim().toLowerCase(),
      phoneNumber: raw.phoneNumber.trim(),
      role: raw.role,
      password: raw.temporaryPassword,
      licenceNumber:
        raw.role === 'Driver' ? raw.licenceNumber.trim() : null,
      joinedAt: joinedIso
    };

    this.saving = true;

    this.userService
      .createUser(payload)
      .pipe(
        finalize(() => {
          this.saving = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: created => {
          this.toast.success(
            `Account created for ${created.fullName}. They will be prompted to change their temporary password on first login.`
          );
          void this.router.navigate(['/admin/users', created.id]);
        },
        error: (error: HttpErrorResponse) => {
          this.captureBackendValidationErrors(error);
          this.apiError = extractApiError(
            error,
            'Unable to create user account. Please verify the entered fields.'
          );
          this.cdr.markForCheck();
        }
      });
  }

  private captureBackendValidationErrors(error: HttpErrorResponse): void {
    const errorsObj = error.error?.errors;
    if (!errorsObj || typeof errorsObj !== 'object') return;

    const fieldMap: Record<string, string> = {
      fullname: 'fullName',
      email: 'email',
      phonenumber: 'phoneNumber',
      role: 'role',
      password: 'temporaryPassword',
      licencenumber: 'licenceNumber',
      joinedat: 'joinedAt'
    };

    for (const [key, messages] of Object.entries(errorsObj as Record<string, string[] | string>)) {
      const normalized = key.toLowerCase();
      const targetField = fieldMap[normalized];
      const msg = Array.isArray(messages) ? messages.join(' ') : String(messages);
      if (targetField && msg) {
        this.serverFieldErrors[targetField] = msg;
      }
    }
  }
}
