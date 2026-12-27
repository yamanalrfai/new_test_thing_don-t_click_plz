export interface DrivingEvent {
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
  disputeReason?: string | null;
  reviewNote?: string | null;
}