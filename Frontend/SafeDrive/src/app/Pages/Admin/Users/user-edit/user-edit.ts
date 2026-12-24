import { DatePipe } from '@angular/common';
import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators
} from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable, concatMap, finalize, map, of } from 'rxjs';

import { AuthService } from '../../../../Core/Services/auth';
import { ToastService } from '../../../../Core/Services/toast-service';
import { UserService } from '../../../../Core/Services/user-service';
import { SafeDriveRole } from '../../../../Models/auth.models';
import {
  extractApiError,
  formatRoleLabel,
  formatSafeDriveId,
  formatUserStatus,
  getUserInitials,
  isUserActive,
  UserItem
} from '../../../../Models/user.models';

function notBlankValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const val = String(control.value ?? '');
    if (!val) return null;
    return val.trim().length === 0 ? { blank: true } : null;
  };
}

@Component({
  selector: 'app-user-edit',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, DatePipe],
  templateUrl: './user-edit.html',
  styleUrl: './user-edit.css'
})
export class UserEdit implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly userService = inject(UserService);
  private readonly toast = inject(ToastService);
  private readonly cdr = inject(ChangeDetectorRef);
  readonly auth = inject(AuthService);

  user: UserItem | null = null;
  loading = true;
  loadError = '';
  saving = false;
  submitted = false;
  apiError = '';
  confirmDeactivateOpen = false;
  avatarFailed = false;

  readonly formatRoleLabel = formatRoleLabel;
  readonly formatSafeDriveId = formatSafeDriveId;
  readonly formatUserStatus = formatUserStatus;
  readonly getUserInitials = getUserInitials;
  readonly isUserActive = isUserActive;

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
    isActive: [true]
  });

  ngOnInit(): void {
    const idParam = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isInteger(idParam) || idParam <= 0) {
      this.loading = false;
      this.loadError = 'Invalid user ID.';
      return;
    }

    this.loadUser(idParam);
  }

  get isSelf(): boolean {
    return Boolean(this.user && this.auth.user()?.id === this.user.id);
  }

  get avatarUrl(): string | null {
    if (!this.user || this.avatarFailed) return null;
    return this.userService.resolveImageUrl(this.user.imageURL);
  }

  loadUser(id: number): void {
    this.loading = true;
    this.loadError = '';

    this.userService
      .getUserById(id)
      .pipe(
        finalize(() => {
          this.loading = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: loaded => {
          this.user = loaded;
          this.populateForm(loaded);
          this.cdr.markForCheck();
        },
        error: error => {
          this.loadError =
            error?.status === 404
              ? 'User account was not found.'
              : extractApiError(error, 'Failed to load user details.');
          this.cdr.markForCheck();
        }
      });
  }

  private populateForm(user: UserItem): void {
    const normalizedRole: SafeDriveRole =
      user.role === 'Admin' || user.role === 'SafetyManager' || user.role === 'Driver'
        ? user.role
        : 'Driver';

    this.form.reset({
      fullName: user.fullName,
      email: user.email,
      phoneNumber: user.phoneNumber ?? '',
      role: normalizedRole,
      isActive: isUserActive(user)
    });

    if (this.auth.user()?.id === user.id) {
      this.form.controls.fullName.enable();
      this.form.controls.email.enable();
      this.form.controls.phoneNumber.enable();
      this.form.controls.isActive.disable();
    } else {
      this.form.controls.fullName.disable();
      this.form.controls.email.disable();
      this.form.controls.phoneNumber.disable();
      this.form.controls.isActive.enable();
    }
  }

  hasError(controlName: 'fullName' | 'email' | 'phoneNumber' | 'role'): boolean {
    const ctrl = this.form.controls[controlName];
    return ctrl.enabled && ctrl.invalid && (ctrl.touched || this.submitted);
  }

  setStatusToggle(active: boolean): void {
    if (this.isSelf || this.saving) return;
    this.form.controls.isActive.setValue(active);
    this.form.controls.isActive.markAsDirty();
  }

  onSubmit(): void {
    if (!this.user || this.saving) return;

    this.submitted = true;
    this.apiError = '';

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.cdr.markForCheck();
      return;
    }

    const wasActive = isUserActive(this.user);
    const nextActive = this.isSelf ? wasActive : this.form.controls.isActive.value;

    // Require explicit confirmation when transitioning an active user to inactive.
    if (wasActive && !nextActive && !this.confirmDeactivateOpen) {
      this.confirmDeactivateOpen = true;
      return;
    }

    this.executeSave();
  }

  cancelDeactivateConfirm(): void {
    if (this.saving) return;
    this.confirmDeactivateOpen = false;
  }

  confirmAndSave(): void {
    this.executeSave();
  }

  private executeSave(): void {
    if (!this.user || this.saving) return;

    const target = this.user;
    const raw = this.form.getRawValue();
    const wasActive = isUserActive(target);
    const nextActive = this.isSelf ? wasActive : raw.isActive;

    const profileChanged =
      this.isSelf &&
      (raw.fullName.trim() !== target.fullName ||
        raw.email.trim().toLowerCase() !== target.email.toLowerCase() ||
        raw.phoneNumber.trim() !== (target.phoneNumber ?? ''));

    const roleChanged = raw.role !== target.role;
    const statusChanged = !this.isSelf && nextActive !== wasActive;

    if (!profileChanged && !roleChanged && !statusChanged) {
      this.confirmDeactivateOpen = false;
      this.toast.info('No changes were made.');
      void this.router.navigate(['/admin/users', target.id]);
      return;
    }

    this.saving = true;
    this.apiError = '';

    let chain$: Observable<unknown> = of(null);

    if (profileChanged) {
      chain$ = chain$.pipe(
        concatMap(() =>
          this.userService.updateOwnProfile({
            fullName: raw.fullName.trim(),
            email: raw.email.trim().toLowerCase(),
            phoneNumber: raw.phoneNumber.trim(),
            imageURL: target.imageURL ?? null
          })
        ),
        concatMap(() => this.auth.loadCurrentUser().pipe(map(() => null)))
      );
    }

    if (roleChanged) {
      chain$ = chain$.pipe(
        concatMap(() => this.userService.changeRole(target.id, raw.role))
      );
    }

    if (statusChanged) {
      chain$ = chain$.pipe(
        concatMap(() =>
          nextActive
            ? this.userService.activateUser(target.id)
            : this.userService.deactivateUser(target.id)
        )
      );
    }

    chain$
      .pipe(
        finalize(() => {
          this.saving = false;
          this.confirmDeactivateOpen = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: () => {
          this.toast.success(`Updated user settings for ${raw.fullName.trim() || target.fullName}.`);
          void this.router.navigate(['/admin/users', target.id]);
        },
        error: error => {
          this.apiError = extractApiError(error, 'Failed to save user changes.');
          this.cdr.markForCheck();
        }
      });
  }
}
