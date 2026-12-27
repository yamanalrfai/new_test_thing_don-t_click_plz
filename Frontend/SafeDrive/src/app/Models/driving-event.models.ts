
export interface DrivingEventResponseDto {
  id: number;
  tripId: number;
  driverId: number;
  driverName: string;
  type: number;
  severity: number;
  isHighSeverity: boolean;
  speedKmh: number;
  latitude: number;
  longitude: number;
  occurredAt: string;
  reviewStatus: number;
}

export interface DrivingEventFilterDto {
  tripId?: number;
  driverId?: number;
  type?: number;
  severity?: number;
  reviewStatus?: number;
  from?: string;
  to?: string;
  pageNumber: number;
  pageSize: number;
}
export interface TripLocationUpdate {
  tripId: number;
  driverId: number;
  latitude: number;
  longitude: number;
  occurredAt: string;
}

export const EVENT_TYPES = [
  { value: 0, label: 'Speeding' },
  { value: 1, label: 'Harsh Braking' },
  { value: 2, label: 'Harsh Acceleration' },
  { value: 3, label: 'Sharp Turn' },
  { value: 4, label: 'Phone Use' }
];

export const EVENT_SEVERITIES = [
  { value: 1, label: 'Low' },
  { value: 2, label: 'Medium' },
  { value: 3, label: 'High' }
];

export const EVENT_REVIEW_STATUSES = [
  { value: 0, label: 'New' },
  { value: 1, label: 'Reviewed' },
  { value: 2, label: 'Disputed' },
  { value: 3, label: 'Accepted' },
  { value: 4, label: 'Dismissed' }
];
