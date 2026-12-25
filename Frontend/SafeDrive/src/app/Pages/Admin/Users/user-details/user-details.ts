import { DatePipe } from '@angular/common';
import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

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

@Component({
  selector: 'app-user-details',
  standalone: true,
  imports: [RouterLink, ReactiveFormsModule, DatePipe],
  templateUrl: './user-details.html',
  styleUrl: './user-details.css'
})
export class UserDetails implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly userService = inject(UserService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly cdr = inject(ChangeDetectorRef);
  readonly auth = inject(AuthService);

  user: UserItem | null = null;
  loading = true;
  loadError = '';
  avatarFailed = false;

  roleModalOpen = false;
  roleSaving = false;
  roleError = '';
  roleForm = this.fb.nonNullable.group({
    role: ['Driver' as SafeDriveRole, Validators.required]
  });

  statusModalOpen = false;
  statusSaving = false;
  statusError = '';

  readonly formatRoleLabel = formatRoleLabel;
  readonly formatSafeDriveId = formatSafeDriveId;
  readonly formatUserStatus = formatUserStatus;
  readonly getUserInitials = getUserInitials;
  readonly isUserActive = isUserActive;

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

  rolePillClass(role: string): string {
    if (role === 'Admin') return 'sd-pill sd-pill-admin';
    if (role === 'SafetyManager') return 'sd-pill sd-pill-safety';
    return 'sd-pill sd-pill-driver';
  }

  statusPillClass(user: UserItem): string {
    return isUserActive(user) ? 'sd-pill sd-pill-active' : 'sd-pill sd-pill-inactive';
  }

  roleSummary(role: string): string {
    switch (role) {
      case 'Admin':
        return 'Full system administration: users, vehicles, score rules, trips, events, coaching, disputes, and audit logs.';
      case 'SafetyManager':
        return 'Fleet safety operations: live monitoring, event review, driver disputes, coaching sessions, and safety reports.';
      default:
        return 'Driver portal access: personal scorecard, trips, driving events, disputes, coaching sessions, and earned badges.';
    }
  }

  openRoleModal(): void {
    if (!this.user) return;
    const currentRole: SafeDriveRole =
      this.user.role === 'Admin' ||
      this.user.role === 'SafetyManager' ||
      this.user.role === 'Driver'
        ? this.user.role
        : 'Driver';
    this.roleForm.reset({ role: currentRole });
    this.roleError = '';
    this.roleModalOpen = true;
  }

  closeRoleModal(): void {
    if (this.roleSaving) return;
    this.roleModalOpen = false;
    this.roleError = '';
  }

  submitRoleChange(): void {
    if (!this.user || this.roleSaving) return;

    const nextRole = this.roleForm.controls.role.value;
    if (nextRole === this.user.role) {
      this.roleModalOpen = false;
      return;
    }

    this.roleSaving = true;
    this.roleError = '';

    this.userService
      .changeRole(this.user.id, nextRole)
      .pipe(
        finalize(() => {
          this.roleSaving = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: updated => {
          this.user = updated;
          this.roleModalOpen = false;
          this.toast.success(`Role updated to ${formatRoleLabel(updated.role)}.`);
          this.cdr.markForCheck();
        },
        error: error => {
          this.roleError = extractApiError(error, 'Failed to change user role.');
          this.cdr.markForCheck();
        }
      });
  }

  openStatusModal(): void {
    if (!this.user) return;
    if (this.isSelf && isUserActive(this.user)) {
      this.toast.warning('You cannot deactivate your own account.');
      return;
    }
    this.statusError = '';
    this.statusModalOpen = true;
  }

  closeStatusModal(): void {
    if (this.statusSaving) return;
    this.statusModalOpen = false;
    this.statusError = '';
  }

  confirmStatusToggle(): void {
    if (!this.user || this.statusSaving) return;

    const currentlyActive = isUserActive(this.user);
    if (this.isSelf && currentlyActive) {
      this.statusError = 'You cannot deactivate your own account.';
      return;
    }

    this.statusSaving = true;
    this.statusError = '';

    const request$ = currentlyActive
      ? this.userService.deactivateUser(this.user.id)
      : this.userService.activateUser(this.user.id);

    request$
      .pipe(
        finalize(() => {
          this.statusSaving = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: updated => {
          this.user = updated;
          this.statusModalOpen = false;
          this.toast.success(
            currentlyActive
              ? `${updated.fullName}'s account has been deactivated.`
              : `${updated.fullName}'s account has been activated.`
          );
          this.cdr.markForCheck();
        },
        error: error => {
          this.statusError = extractApiError(error, 'Failed to update account status.');
          this.cdr.markForCheck();
        }
      });
  }
}
