import { HttpErrorResponse } from '@angular/common/http';
import { SafeDriveRole } from './auth.models';

export interface UserItem {
  id: number;
  fullName: string;
  email: string;
  phoneNumber: string;
  imageURL?: string | null;
  role: SafeDriveRole | string;
  status: string;
  licenceNumber?: string | null;
  joinedAt?: string | null;
  mustChangePassword?: boolean;
}

export interface UserListQuery {
  search?: string;
  roleId?: number | null;
  isActive?: boolean | null;
  sortBy?: 'id' | 'fullName' | 'email' | 'joinedAt';
  descending?: boolean;
  page?: number;
  pageSize?: number;
}

export interface CreateUserRequest {
  fullName: string;
  email: string;
  password: string;
  phoneNumber: string;
  role: SafeDriveRole;
  licenceNumber?: string | null;
  imageURL?: string | null;
  joinedAt?: string | null;
}

export interface EditOwnProfileRequest {
  fullName: string;
  email: string;
  phoneNumber: string;
  imageURL?: string | null;
}

export interface ChangeUserRoleRequest {
  userId: number;
  role: SafeDriveRole;
}

export const ROLE_FILTER_IDS: Record<SafeDriveRole, number> = {
  Admin: 1,
  SafetyManager: 2,
  Driver: 3
};

export function isUserActive(user: Pick<UserItem, 'status'> | null | undefined): boolean {
  if (!user?.status) return false;
  return user.status.trim().toLowerCase() === 'active';
}

export function formatUserStatus(status: string | null | undefined): 'Active' | 'Inactive' {
  return status?.trim().toLowerCase() === 'active' ? 'Active' : 'Inactive';
}

export function formatRoleLabel(role: string | null | undefined): string {
  switch (role) {
    case 'SafetyManager':
      return 'Safety Manager';
    case 'Admin':
      return 'Admin';
    case 'Driver':
      return 'Driver';
    default:
      return role || 'Unknown';
  }
}

export function formatSafeDriveId(id: number): string {
  return `SD-${String(id).padStart(4, '0')}`;
}

export function getUserInitials(fullName: string | null | undefined): string {
  if (!fullName?.trim()) return 'U';
  return fullName
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map(part => part[0]?.toUpperCase() ?? '')
    .join('');
}

export function extractApiError(
  error: unknown,
  fallback = 'Unable to complete the request. Please try again.'
): string {
  if (!(error instanceof HttpErrorResponse)) {
    return fallback;
  }

  if (error.status === 0) {
    return 'Cannot connect to the SafeDrive server.';
  }

  const payload = error.error;

  if (typeof payload === 'string' && payload.trim()) {
    return payload.trim();
  }

  if (payload?.errors && typeof payload.errors === 'object') {
    const messages = Object.values(payload.errors as Record<string, string[] | string>)
      .flatMap(entry => (Array.isArray(entry) ? entry : [entry]))
      .filter(Boolean);
    if (messages.length > 0) {
      return messages.join(' ');
    }
  }

  if (typeof payload?.detail === 'string' && payload.detail.trim()) {
    // Clean up FluentValidation's multi-line prefix if present.
    const detail = payload.detail.trim();
    if (detail.startsWith('Validation failed:')) {
      const cleaned = detail
        .split('\n')
        .slice(1)
        .map((line: string) => line.replace(/^\s*--\s*[^:]+:\s*/, '').replace(/\s*Severity:\s*\w+\s*$/, '').trim())
        .filter(Boolean)
        .join(' ');
      if (cleaned) return cleaned;
    }
    return detail;
  }

  if (typeof payload?.message === 'string' && payload.message.trim()) {
    return payload.message.trim();
  }

  if (typeof payload?.title === 'string' && payload.title.trim()) {
    return payload.title.trim();
  }

  return fallback;
}
