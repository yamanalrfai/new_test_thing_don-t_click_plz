// Types that mirror the backend report DTOs (SafeDrive.Core/DTOs/Reports).

export interface ReportTripDto {
  tripId: number;
  startedAt: string;
  endedAt: string | null;
  distanceKm: number;
  score: number;
}

export interface ReportEventSummaryDto {
  eventType: string; // enum name, e.g. "HarshBraking"
  count: number;
}

export interface ReportCoachingSessionDto {
  id: number;
  scheduledAt: string;
  topic: string;
  status: number;
  notes: string | null;
}

export interface DriverScorecardReportDto {
  driverId: number;
  driverName: string;
  fromDate: string;
  toDate: string;
  score: number | null; // the driver's current score, not a score for the date range
  riskLevel: string; // enum name, e.g. "NoData"
  totalDistanceKm: number;
  trips: ReportTripDto[];
  eventsByType: ReportEventSummaryDto[];
  coachingSessions: ReportCoachingSessionDto[];
}

// Dates are calendar days: "2026-12-24".
export interface ScorecardFilter {
  driverId: number;
  fromDate: string;
  toDate: string;
}

export type ReportFormat = 'pdf' | 'excel';

// Backend rule (DriverScorecardFilterDtoValidator).
export const MAX_REPORT_DAYS = 366;
