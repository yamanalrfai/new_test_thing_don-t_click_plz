import { DatePipe } from '@angular/common';
import { ChangeDetectorRef, Component, OnDestroy, OnInit, inject } from '@angular/core';
import {
  FormBuilder,
  FormsModule,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Subject, debounceTime, distinctUntilChanged, finalize, Subscription } from 'rxjs';

import { AuthService } from '../../../../Core/Services/auth';
import { ToastService } from '../../../../Core/Services/toast-service';
import { UserService } from '../../../../Core/Services/user-service';
import { TableFooter } from '../../../../Shared/Components/table-footer/table-footer';
import { SafeDriveRole } from '../../../../Models/auth.models';
import {
  extractApiError,
  formatRoleLabel,
  formatSafeDriveId,
  formatUserStatus,
  getUserInitials,
  isUserActive,
  ROLE_FILTER_IDS,
  UserItem
} from '../../../../Models/user.models';

type SortOption = 'id-asc' | 'id-desc' | 'name-asc' | 'name-desc' | 'email-asc' | 'joined-desc';

@Component({
  selector: 'app-users-list',
  standalone: true,
  imports: [RouterLink, FormsModule, ReactiveFormsModule, DatePipe, TableFooter],
  templateUrl: './users-list.html',
  styleUrl: './users-list.css'
})
export class UsersList implements OnInit, OnDestroy {
  private readonly userService = inject(UserService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly cdr = inject(ChangeDetectorRef);
  readonly auth = inject(AuthService);

  users: UserItem[] = [];
  loading = false;
  loadError = '';

  // Filters & pagination
  searchTerm = '';
  selectedRole: '' | SafeDriveRole = '';
  selectedStatus: '' | 'active' | 'inactive' = '';
  selectedSort: SortOption = 'id-desc';
  page = 1;
  pageSize = 10;
  reachedEnd = false;

  // Row menu & quick drawer
  openMenuUserId: number | null = null;
  drawerUser: UserItem | null = null;

  // Role modal
  roleModalUser: UserItem | null = null;
  roleSaving = false;
  roleError = '';
  roleForm = this.fb.nonNullable.group({
    role: ['Driver' as SafeDriveRole, Validators.required]
  });

  // Activate/Deactivate confirmation modal
  statusModalUser: UserItem | null = null;
  statusSaving = false;
  statusError = '';

  private readonly searchInput$ = new Subject<string>();
  private searchSub?: Subscription;
  private failedImageIds = new Set<number>();

  readonly formatRoleLabel = formatRoleLabel;
  readonly formatSafeDriveId = formatSafeDriveId;
  readonly formatUserStatus = formatUserStatus;
  readonly getUserInitials = getUserInitials;
  readonly isUserActive = isUserActive;

  ngOnInit(): void {
    this.searchSub = this.searchInput$
      .pipe(debounceTime(320), distinctUntilChanged())
      .subscribe(value => {
        this.searchTerm = value;
        this.resetAndLoad();
      });

    this.fetchPage(1);
  }

  ngOnDestroy(): void {
    this.searchSub?.unsubscribe();
  }

  get currentAdminId(): number | null {
    return this.auth.user()?.id ?? null;
  }

  get hasActiveFilters(): boolean {
    return Boolean(this.searchTerm.trim() || this.selectedRole || this.selectedStatus);
  }

  get hasNextPage(): boolean {
    return !this.reachedEnd && this.users.length === this.pageSize;
  }

  get rangeStart(): number {
    if (this.users.length === 0) return 0;
    return (this.page - 1) * this.pageSize + 1;
  }

  get rangeEnd(): number {
    if (this.users.length === 0) return 0;
    return (this.page - 1) * this.pageSize + this.users.length;
  }

  onSearchInput(value: string): void {
    this.searchInput$.next(value);
  }

  onFilterChange(): void {
    this.resetAndLoad();
  }

  clearFilters(): void {
    this.searchTerm = '';
    this.selectedRole = '';
    this.selectedStatus = '';
    this.selectedSort = 'id-desc';
    this.resetAndLoad();
  }

  goToPage(page: number): void {
    if (this.loading || page < 1) return;
    this.fetchPage(page, page > this.page);
  }

  changePageSize(pageSize: number): void {
    this.pageSize = pageSize;
    this.resetAndLoad();
  }

  reloadCurrentPage(): void {
    this.fetchPage(this.page);
  }

  private resetAndLoad(): void {
    this.reachedEnd = false;
    this.fetchPage(1);
  }

  private parseSort(): { sortBy: 'id' | 'fullName' | 'email' | 'joinedAt'; descending: boolean } {
    switch (this.selectedSort) {
      case 'id-asc':
        return { sortBy: 'id', descending: false };
      case 'name-asc':
        return { sortBy: 'fullName', descending: false };
      case 'name-desc':
        return { sortBy: 'fullName', descending: true };
      case 'email-asc':
        return { sortBy: 'email', descending: false };
      case 'joined-desc':
        return { sortBy: 'joinedAt', descending: true };
      case 'id-desc':
      default:
        return { sortBy: 'id', descending: true };
    }
  }

  private fetchPage(targetPage: number, isAdvancingPage = false): void {
    this.loading = true;
    this.loadError = '';
    this.openMenuUserId = null;
    this.cdr.markForCheck();

    const trimmedSearch = this.searchTerm.trim();
    const sdIdMatch = /^SD-?0*(\d+)$/i.exec(trimmedSearch);

    if (sdIdMatch) {
      const targetId = Number(sdIdMatch[1]);
      this.userService
        .getUserById(targetId)
        .pipe(
          finalize(() => {
            this.loading = false;
            this.cdr.markForCheck();
          })
        )
        .subscribe({
          next: user => {
            const roleMatches = !this.selectedRole || user.role === this.selectedRole;
            const active = isUserActive(user);
            const statusMatches =
              !this.selectedStatus ||
              (this.selectedStatus === 'active' && active) ||
              (this.selectedStatus === 'inactive' && !active);

            this.page = 1;
            this.users = roleMatches && statusMatches ? [user] : [];
            this.reachedEnd = true;
            this.cdr.markForCheck();
          },
          error: error => {
            if (error?.status === 404) {
              this.page = 1;
              this.users = [];
              this.reachedEnd = true;
              this.cdr.markForCheck();
              return;
            }
            this.loadError = extractApiError(error, 'Failed to load users.');
            this.cdr.markForCheck();
          }
        });
      return;
    }

    const { sortBy, descending } = this.parseSort();
    const roleId = this.selectedRole ? ROLE_FILTER_IDS[this.selectedRole] : null;
    const isActive =
      this.selectedStatus === 'active'
        ? true
        : this.selectedStatus === 'inactive'
          ? false
          : null;

    this.userService
      .getUsers({
        search: trimmedSearch || undefined,
        roleId,
        isActive,
        sortBy,
        descending,
        page: targetPage,
        pageSize: this.pageSize
      })
      .pipe(
        finalize(() => {
          this.loading = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: items => {
          // Gracefully handle empty next page when previous page had exact pageSize items.
          if (isAdvancingPage && targetPage > 1 && items.length === 0) {
            this.reachedEnd = true;
            this.toast.info(`You have reached the last page (Page ${this.page}).`);
            this.cdr.markForCheck();
            return;
          }

          this.page = targetPage;
          this.users = items;
          this.reachedEnd = items.length < this.pageSize;
          this.cdr.markForCheck();
        },
        error: error => {
          this.loadError = extractApiError(error, 'Failed to load users.');
          this.cdr.markForCheck();
        }
      });
  }

  avatarUrl(user: UserItem): string | null {
    if (this.failedImageIds.has(user.id)) {
      return null;
    }
    return this.userService.resolveImageUrl(user.imageURL);
  }

  onAvatarError(userId: number): void {
    this.failedImageIds.add(userId);
  }

  rolePillClass(role: string): string {
    if (role === 'Admin') return 'sd-pill sd-pill-admin';
    if (role === 'SafetyManager') return 'sd-pill sd-pill-safety';
    return 'sd-pill sd-pill-driver';
  }

  statusPillClass(user: UserItem): string {
    return isUserActive(user) ? 'sd-pill sd-pill-active' : 'sd-pill sd-pill-inactive';
  }

  toggleRowMenu(userId: number, event: Event): void {
    event.stopPropagation();
    this.openMenuUserId = this.openMenuUserId === userId ? null : userId;
  }

  closeRowMenu(): void {
    this.openMenuUserId = null;
  }

  openDetailsDrawer(user: UserItem): void {
    this.openMenuUserId = null;
    this.drawerUser = user;
  }

  closeDetailsDrawer(): void {
    this.drawerUser = null;
  }

  openRoleModal(user: UserItem): void {
    this.openMenuUserId = null;
    this.roleError = '';
    this.roleModalUser = user;
    const initialRole: SafeDriveRole =
      user.role === 'Admin' || user.role === 'SafetyManager' || user.role === 'Driver'
        ? user.role
        : 'Driver';
    this.roleForm.reset({ role: initialRole });
  }

  closeRoleModal(): void {
    if (this.roleSaving) return;
    this.roleModalUser = null;
    this.roleError = '';
  }

  submitRoleChange(): void {
    if (!this.roleModalUser || this.roleSaving) return;

    if (this.roleForm.invalid) {
      this.roleForm.markAllAsTouched();
      return;
    }

    const target = this.roleModalUser;
    const nextRole = this.roleForm.controls.role.value;

    if (nextRole === target.role) {
      this.roleModalUser = null;
      return;
    }

    this.roleSaving = true;
    this.roleError = '';

    this.userService
      .changeRole(target.id, nextRole)
      .pipe(
        finalize(() => {
          this.roleSaving = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: updated => {
          this.replaceUserInState(updated);
          this.toast.success(
            `${updated.fullName}'s role updated to ${formatRoleLabel(updated.role)}.`
          );
          this.roleModalUser = null;
          this.cdr.markForCheck();
        },
        error: error => {
          this.roleError = extractApiError(error, 'Failed to change user role.');
          this.cdr.markForCheck();
        }
      });
  }

  openStatusModal(user: UserItem): void {
    this.openMenuUserId = null;
    if (isUserActive(user) && user.id === this.currentAdminId) {
      this.toast.warning('You cannot deactivate your own account.');
      return;
    }
    this.statusError = '';
    this.statusModalUser = user;
  }

  closeStatusModal(): void {
    if (this.statusSaving) return;
    this.statusModalUser = null;
    this.statusError = '';
  }

  confirmStatusToggle(): void {
    if (!this.statusModalUser || this.statusSaving) return;

    const target = this.statusModalUser;
    const currentlyActive = isUserActive(target);

    if (currentlyActive && target.id === this.currentAdminId) {
      this.statusError = 'You cannot deactivate your own account.';
      return;
    }

    this.statusSaving = true;
    this.statusError = '';

    const request$ = currentlyActive
      ? this.userService.deactivateUser(target.id)
      : this.userService.activateUser(target.id);

    request$
      .pipe(
        finalize(() => {
          this.statusSaving = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: updated => {
          this.replaceUserInState(updated);
          this.toast.success(
            currentlyActive
              ? `${updated.fullName}'s account has been deactivated.`
              : `${updated.fullName}'s account has been activated.`
          );
          this.statusModalUser = null;
          this.cdr.markForCheck();
        },
        error: error => {
          this.statusError = extractApiError(error, 'Failed to update account status.');
          this.cdr.markForCheck();
        }
      });
  }

  private replaceUserInState(updated: UserItem): void {
    this.users = this.users.map(u => (u.id === updated.id ? updated : u));
    if (this.drawerUser?.id === updated.id) {
      this.drawerUser = updated;
    }
  }
}
