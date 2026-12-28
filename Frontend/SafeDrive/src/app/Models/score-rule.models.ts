import { EventType } from './trip.models';

export interface ScoreRule {
  id: number;
  eventType: EventType;
  penaltyPoints: number;
  isActive: boolean;
}

export interface UpdateScoreRuleRequest {
  penaltyPoints: number;
  isActive: boolean;
}
