export type NormalizedCoachingStatus = 'Scheduled' | 'Completed' | 'Missed';
export type NormalizedSeverity = 'Low' | 'Medium' | 'High';

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages?: number;
}

export interface CoachingSessionItem {
  id: number;
  driverId: number;
  managerId: number;
  scheduledAt: string;
  topic: string;
  status: number | string;
  notes?: string | null;
  drivingEventIds: number[];
}

export interface ScheduleCoachingRequest {
  driverId: number;
  scheduledAt: string;
  topic: string;
  drivingEventIds: number[];
}

export interface RescheduleCoachingRequest {
  scheduledAt: string;
}

export interface CompleteCoachingRequest {
  notes: string;
}

export interface DriverOptionItem {
  id: number;
  fullName: string;
  email: string;
  phoneNumber: string;
  imageURL?: string | null;
  licenceNumber?: string | null;
  joinedAt?: string | null;
  currentScore?: number | null;
  riskLevel: number | string;
  isActive: boolean;
}

export interface CoachingDrivingEventItem {
  id: number;
  tripId: number;
  driverId?: number;
  driverName?: string;
  type: number | string;
  severity: number | string;
  isHighSeverity?: boolean;
  speedKmh: number;
  latitude: number;
  longitude: number;
  occurredAt: string;
  reviewStatus: number | string;
}

export interface DriverTripSummaryItem {
  id: number;
  driverId: number;
  driverName: string;
  vehicleId: number;
  vehiclePlate: string;
  vehicleModel: string;
  startedAt: string;
  endedAt?: string | null;
  distanceKm: number;
  score: number;
  status: number | string;
}

export function normalizeCoachingStatus(
  status: number | string | null | undefined
): NormalizedCoachingStatus {
  if (status === 2 || String(status).trim().toLowerCase() === 'completed') {
    return 'Completed';
  }
  if (status === 3 || String(status).trim().toLowerCase() === 'missed') {
    return 'Missed';
  }
  return 'Scheduled';
}

export function coachingStatusPillClass(
  status: number | string | null | undefined
): string {
  const normalized = normalizeCoachingStatus(status);
  if (normalized === 'Completed') return 'sd-pill sd-pill-completed';
  if (normalized === 'Missed') return 'sd-pill sd-pill-missed';
  return 'sd-pill sd-pill-scheduled';
}

export function formatEventTypeLabel(type: number | string | null | undefined): string {
  if (type === null || type === undefined) return 'Driving Event';
  const key = String(type).trim().toLowerCase();
  switch (key) {
    case '0':
    case 'speeding':
      return 'Speeding';
    case '1':
    case 'harshbraking':
      return 'Harsh Braking';
    case '2':
    case 'harshacceleration':
      return 'Harsh Acceleration';
    case '3':
    case 'sharpturn':
      return 'Sharp Turn';
    case '4':
    case 'phoneuse':
      return 'Phone Use';
    default:
      return String(type);
  }
}

export function normalizeSeverity(
  severity: number | string | null | undefined
): NormalizedSeverity {
  const key = String(severity ?? '').trim().toLowerCase();
  if (severity === 3 || key === 'high') return 'High';
  if (severity === 2 || key === 'medium') return 'Medium';
  return 'Low';
}

export function severityPillClass(
  severity: number | string | null | undefined
): string {
  const norm = normalizeSeverity(severity);
  if (norm === 'High') return 'sd-pill sd-pill-critical';
  if (norm === 'Medium') return 'sd-pill sd-pill-warning';
  return 'sd-pill sd-pill-info';
}

export function formatEventCode(id: number): string {
  return `EV-${String(id).padStart(4, '0')}`;
}

export function formatSessionCode(id: number): string {
  return `CS-${String(id).padStart(4, '0')}`;
}

export function isSessionTimePassed(scheduledAt: string | null | undefined): boolean {
  if (!scheduledAt) return false;
  const parsed = Date.parse(scheduledAt);
  return Number.isFinite(parsed) && parsed <= Date.now();
}

export function toLocalDateTimeInputValue(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, '0');
  return (
    `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}` +
    `T${pad(date.getHours())}:${pad(date.getMinutes())}`
  );
}
