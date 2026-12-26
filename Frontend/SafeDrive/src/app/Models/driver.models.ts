// Types that mirror the backend driver DTOs:
// SafeDrive.Core/DTOs/User/DriverDtos.cs and DTOs/Scoring/DriverScore*.cs.
// The API sends enums as numbers, so the numeric values must match the C# enums.

import { SafeDriveRole } from './auth.models';

export enum RiskLevel {
  Low = 0,
  Medium = 1,
  High = 2,
  NoData = 3
}

export const RISK_LEVEL_LABELS: Record<RiskLevel, string> = {
  [RiskLevel.Low]: 'Low',
  [RiskLevel.Medium]: 'Medium',
  [RiskLevel.High]: 'High',
  [RiskLevel.NoData]: 'No Data'
};

// Badge color for the risk level the backend returned (display only, no scoring).
export const RISK_LEVEL_CLASSES: Record<RiskLevel, string> = {
  [RiskLevel.Low]: 'sd-risk-low',
  [RiskLevel.Medium]: 'sd-risk-medium',
  [RiskLevel.High]: 'sd-risk-high',
  [RiskLevel.NoData]: 'sd-risk-none'
};

// One row of GET /api/users/drivers.
export interface DriverResponseDto {
  id: number;
  fullName: string;
  email: string;
  phoneNumber: string;
  imageURL: string | null;
  licenceNumber: string | null;
  joinedAt: string | null;
  currentScore: number | null;
  riskLevel: RiskLevel;
  isActive: boolean;
}

// Sort fields accepted by DriverFilterDtoValidator.
export type DriverSortField = 'FullName' | 'CurrentScore';

// The query sent to GET /api/users/drivers.
export interface DriverFilterDto {
  searchTerm?: string; // the backend searches the driver's full name
  riskLevel?: RiskLevel;
  sortBy: DriverSortField;
  sortDirection: 'asc' | 'desc';
  pageNumber: number;
  pageSize: number; // 1 to 100 (backend rule)
}

export const DEFAULT_DRIVER_FILTER: DriverFilterDto = {
  sortBy: 'FullName',
  sortDirection: 'asc',
  pageNumber: 1,
  pageSize: 10
};

// GET /api/scores/drivers/{id}. Trips and distance cover the last 30 days.
export interface DriverScoreResponseDto {
  driverId: number;
  driverName: string;
  score: number | null;
  riskLevel: RiskLevel;
  tripsCount: number;
  totalDistanceKm: number;
}

// One row of GET /api/scores/drivers/{id}/history (last 30 days, oldest first).
export interface DriverScoreHistoryDto {
  date: string;
  score: number;
  riskLevel: RiskLevel;
}

// Drivers Monitoring is only for Admin and Safety Manager.
export const DRIVERS_ROUTE_BY_ROLE: Partial<Record<SafeDriveRole, string>> = {
  Admin: '/admin/drivers',
  SafetyManager: '/safety/drivers'
};
