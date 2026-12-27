export interface LeaderboardEntry {
  rank: number;
  driverId: number;
  driverName: string;
  score: number;
  riskLevel?: number;
}

export interface MyRanking {
  rank: number;
  score?: number;
  totalDrivers?: number;
}