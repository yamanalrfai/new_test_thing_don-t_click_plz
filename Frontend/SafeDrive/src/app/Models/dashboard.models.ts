export interface DashboardKpisDto {
  activeDrivers: number;
  fleetAverageScore: number;
  highRiskDrivers: number;
  eventsThisWeek: number;
}

export interface FleetScoreHistoryDto {
  weekStart: string;
  averageScore: number;
}

export interface EventsByTypeDto {
  eventType: number | string;
  count: number;
}