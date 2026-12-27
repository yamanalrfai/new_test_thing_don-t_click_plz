export interface StartSimulationRequest {
  scenario: string;
  vehicleId: number;
}

export type SimulationStatus =
  | 'Queued'
  | 'Running'
  | 'Cancelling'
  | 'Completed'
  | 'Cancelled'
  | 'Failed';

export interface SimulationStatusResponse {
  id: string;
  scenario: string;
  vehicleId: number;
  status: SimulationStatus;
  progressPercent: number;
  progress: Record<string, unknown> | null;
  result: Record<string, unknown> | null;
  error: string | null;
  queuedAtUtc: string;
  startedAtUtc: string | null;
  finishedAtUtc: string | null;
}