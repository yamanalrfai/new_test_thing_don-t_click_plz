export interface DashboardKpis {
  activeDrivers: number;
  fleetAverageScore: number;
  highRiskDrivers: number;
  eventsThisWeek: number;
}

export interface FleetScorePoint {
  weekStart: string;
  averageScore: number;
}

export interface EventsByTypePoint {
  type: number | string;
  count: number;
}