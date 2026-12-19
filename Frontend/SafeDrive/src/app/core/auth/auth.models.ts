export type SafeDriveRole =
  | 'Admin'
  | 'SafetyManager'
  | 'Driver';

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  expireAt: string;
}

export interface CurrentUser {
  id: number;
  fullName: string;
  email: string;
  phoneNumber: string;
  role: SafeDriveRole;
  status: string;
  imageURL?: string | null;
  licenceNumber?: string | null;
  joinedAt?: string | null;
  mustChangePassword?: boolean;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
  confirmPassword: string;
}

export type AccessStatus = 'ready' | 'change-password';