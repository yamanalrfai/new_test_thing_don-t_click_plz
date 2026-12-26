// Types that mirror the backend Trip DTOs (SafeDrive.Core/DTOs/Trips/TripDtos.cs).
// The API sends enums as numbers, so the numeric values must match the C# enums.

import { SafeDriveRole } from './auth.models';

export enum TripStatus {
  InProgress = 0,
  Completed = 1
}

export const TRIP_STATUS_LABELS: Record<TripStatus, string> = {
  [TripStatus.InProgress]: 'In Progress',
  [TripStatus.Completed]: 'Completed'
};

export interface TripResponseDto {
  id: number;
  driverId: number;
  driverName: string;
  vehicleId: number;
  vehiclePlate: string;
  vehicleModel: string;
  startedAt: string;
  endedAt: string | null;
  distanceKm: number;
  score: number;
  status: TripStatus;
}

// Same shape as PagedResultDto<T> in SafeDrive.Core/DTOs/Common.
export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
}

// Sort fields accepted by TripFilterDtoValidator.
export type TripSortField = 'startedAt' | 'score' | 'distanceKm';
export type SortDirection = 'asc' | 'desc';

// The filter part of TripFilterDto (what the filter form produces).
// Dates are ISO strings in UTC.
export interface TripFilterValues {
  driverId?: number;
  vehicleId?: number;
  fromDate?: string;
  toDate?: string;
  minScore?: number;
  maxScore?: number;
  status?: TripStatus;
}

// The full query sent to GET /api/Trips and /api/Trips/my-trips.
export interface TripFilterDto extends TripFilterValues {
  sortBy: TripSortField;
  sortDirection: SortDirection;
  pageNumber: number;
  pageSize: number; // 1 to 100 (backend rule)
}

export const DEFAULT_TRIP_FILTER: TripFilterDto = {
  sortBy: 'startedAt',
  sortDirection: 'desc',
  pageNumber: 1,
  pageSize: 10
};

export const PAGE_SIZE_OPTIONS = [10, 25, 50, 100];

// Display only. Mirrors the backend risk bands (FR-17); no scoring logic.
export const SCORE_BAND_GOOD = 80;
export const SCORE_BAND_WARN = 60;

// Time between start and end, e.g. "1h 25m". Display only, not a score calculation.
export function tripDuration(startedAt: string, endedAt: string | null): string {
  if (!endedAt) return '-';

  const minutes = Math.round((Date.parse(endedAt) - Date.parse(startedAt)) / 60000);
  return `${Math.floor(minutes / 60)}h ${minutes % 60}m`;
}

// Bodies for POST /api/Trips/start and POST /api/Trips/{id}/end.
export interface StartTripDto {
  vehicleId: number;
}

export interface EndTripDto {
  distanceKm: number;
}

// Backend rule (EndTripDtoValidator): DistanceKm > 0 and <= 5000.
export const MAX_TRIP_DISTANCE_KM = 5000;

// ---- Trip details and events (GET /api/Trips/{id}) ----

// Numeric values match SafeDrive.Core/Enums.
export enum EventType {
  Speeding = 0,
  HarshBraking = 1,
  HarshAcceleration = 2,
  SharpTurn = 3,
  PhoneUse = 4
}

export const EVENT_TYPE_LABELS: Record<EventType, string> = {
  [EventType.Speeding]: 'Speeding',
  [EventType.HarshBraking]: 'Harsh Braking',
  [EventType.HarshAcceleration]: 'Harsh Acceleration',
  [EventType.SharpTurn]: 'Sharp Turn',
  [EventType.PhoneUse]: 'Phone Use'
};

export enum SeverityLevel {
  Low = 1,
  Medium = 2,
  High = 3
}

export const SEVERITY_LABELS: Record<SeverityLevel, string> = {
  [SeverityLevel.Low]: 'Low',
  [SeverityLevel.Medium]: 'Medium',
  [SeverityLevel.High]: 'High'
};

export enum EventReviewStatus {
  New = 0,
  Reviewed = 1,
  Disputed = 2,
  Accepted = 3,
  Dismissed = 4
}

export const REVIEW_STATUS_LABELS: Record<EventReviewStatus, string> = {
  [EventReviewStatus.New]: 'New',
  [EventReviewStatus.Reviewed]: 'Reviewed',
  [EventReviewStatus.Disputed]: 'Disputed',
  [EventReviewStatus.Accepted]: 'Accepted',
  [EventReviewStatus.Dismissed]: 'Dismissed'
};

export interface TripEventItemDto {
  id: number;
  type: EventType;
  severity: SeverityLevel;
  speedKmh: number;
  latitude: number;
  longitude: number;
  occurredAt: string;
  reviewStatus: EventReviewStatus;
}

// TripDetailsDto has the same fields as TripResponseDto plus the events.
export interface TripDetailsDto extends TripResponseDto {
  events: TripEventItemDto[];
}

// Where each role's trip pages live (list at /x/trips, details at /x/trips/:id).
export const TRIPS_ROUTE_BY_ROLE: Record<SafeDriveRole, string> = {
  Admin: '/admin/trips',
  SafetyManager: '/safety/trips',
  Driver: '/driver/trips'
};

// Small lists used to fill the driver and vehicle dropdowns.
export interface DriverOption {
  id: number;
  fullName: string;
}

export interface VehicleOption {
  id: number;
  plateNumber: string;
  model: string;
}
