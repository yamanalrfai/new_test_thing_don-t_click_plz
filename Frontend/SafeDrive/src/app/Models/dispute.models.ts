import {
  DriverTripSummaryItem,
  NormalizedSeverity,
  PagedResult,
  formatEventCode,
  formatEventTypeLabel,
  normalizeSeverity,
  severityPillClass
} from './coaching.models';

export {
  formatEventCode,
  formatEventTypeLabel,
  normalizeSeverity,
  severityPillClass
};
export type { DriverTripSummaryItem, NormalizedSeverity, PagedResult };

export type NormalizedReviewStatus =
  | 'New'
  | 'Reviewed'
  | 'Disputed'
  | 'Accepted'
  | 'Dismissed';

export type NormalizedEventType =
  | 'Speeding'
  | 'Harsh Braking'
  | 'Harsh Acceleration'
  | 'Sharp Turn'
  | 'Phone Use';

export interface DrivingEventItem {
  id: number;
  tripId: number;
  driverId: number;
  driverName: string;
  type: number | string;
  severity: number | string;
  isHighSeverity?: boolean;
  speedKmh: number;
  latitude: number;
  longitude: number;
  occurredAt: string;
  reviewStatus: number | string;
}

export interface DisputedEventDetailsItem {
  id: number;
  tripId: number;
  driverId: number;
  driverName: string;
  type: number | string;
  severity: number | string;
  speedKmh: number;
  latitude: number;
  longitude: number;
  occurredAt: string;
  reviewStatus: number | string;
  disputeReason?: string | null;
  reviewNote?: string | null;
  reviewedById?: number | null;
  reviewedByName?: string | null;
  reviewedAt?: string | null;
}

export interface DriverEventWithTrip extends DrivingEventItem {
  vehiclePlate?: string;
  vehicleModel?: string;
  submittedReason?: string | null;
}

export interface SubmitDisputeRequest {
  reason: string;
}

export const DISPUTE_WINDOW_MS = 7 * 24 * 60 * 60 * 1000;

export function normalizeReviewStatus(
  status: number | string | null | undefined
): NormalizedReviewStatus {
  const key = String(status ?? '').trim().toLowerCase();
  switch (key) {
    case '0':
    case 'new':
      return 'New';
    case '1':
    case 'reviewed':
      return 'Reviewed';
    case '2':
    case 'disputed':
      return 'Disputed';
    case '3':
    case 'accepted':
      return 'Accepted';
    case '4':
    case 'dismissed':
      return 'Dismissed';
    default:
      return 'New';
  }
}

export function reviewStatusPillClass(
  status: number | string | null | undefined
): string {
  switch (normalizeReviewStatus(status)) {
    case 'Disputed':
      return 'sd-pill sd-pill-disputed';
    case 'Dismissed':
      return 'sd-pill sd-pill-dismissed';
    case 'Accepted':
      return 'sd-pill sd-pill-danger';
    case 'Reviewed':
      return 'sd-pill sd-pill-info';
    case 'New':
    default:
      return 'sd-pill sd-pill-muted';
  }
}

export function formatDriverDisputeOutcome(
  status: number | string | null | undefined
): string {
  switch (normalizeReviewStatus(status)) {
    case 'Disputed':
      return 'Pending Safety Manager review';
    case 'Dismissed':
      return 'Event dismissed — removed from your safety score';
    case 'Accepted':
      return 'Event upheld — stays in your safety score';
    default:
      return '';
  }
}

export function isDisputableStatus(
  status: number | string | null | undefined
): boolean {
  const norm = normalizeReviewStatus(status);
  return norm === 'New' || norm === 'Reviewed';
}

export function isSubmittedDisputeStatus(
  status: number | string | null | undefined
): boolean {
  const norm = normalizeReviewStatus(status);
  return norm === 'Disputed' || norm === 'Accepted' || norm === 'Dismissed';
}

export function isWithinDisputeWindow(
  occurredAt: string | null | undefined,
  referenceNowMs = Date.now()
): boolean {
  if (!occurredAt) return false;
  const occurredMs = Date.parse(occurredAt);
  if (!Number.isFinite(occurredMs)) return false;
  return occurredMs <= referenceNowMs && occurredMs >= referenceNowMs - DISPUTE_WINDOW_MS;
}

export function isEligibleForDispute(
  event: Pick<DrivingEventItem, 'reviewStatus' | 'occurredAt'>,
  referenceNowMs = Date.now()
): boolean {
  return (
    isDisputableStatus(event.reviewStatus) &&
    isWithinDisputeWindow(event.occurredAt, referenceNowMs)
  );
}
