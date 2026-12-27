export interface BadgeDto {
  id: number;
  name: string;
  description: string;
  icon: string;
}

export interface DriverBadgeDto {
  id: number;
  driverId: number;
  driverName: string;
  badgeId: number;
  badgeName: string;
  badgeDescription: string;
  badgeIcon: string;
  awardPeriod: string;
  earnedAt: string;
}