import { RiskLevel } from './driver.models';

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

export interface DriverWeeklyScoreDto {
  date: string;
  score: number;
  riskLevel: RiskLevel;
}

export interface DriverScorecardDto {
  driverId: number;
  driverName: string;
  currentScore: number | null;
  riskLevel: RiskLevel;
  weeklyScores: DriverWeeklyScoreDto[];
  eventsByType: EventsByTypeDto[];
}