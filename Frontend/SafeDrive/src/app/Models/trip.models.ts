// Types that mirror the backend Trip DTOs (SafeDrive.Core/DTOs/Trips/TripDtos.cs).
// The API sends enums as numbers, so the numeric values must match the C# enums.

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

// Bodies for POST /api/Trips/start and POST /api/Trips/{id}/end.
export interface StartTripDto {
  vehicleId: number;
}

export interface EndTripDto {
  distanceKm: number;
}

// Backend rule (EndTripDtoValidator): DistanceKm > 0 and <= 5000.
export const MAX_TRIP_DISTANCE_KM = 5000;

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
