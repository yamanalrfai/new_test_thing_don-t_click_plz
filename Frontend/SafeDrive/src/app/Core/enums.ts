
export enum EventReviewStatus {
  New = 0,
  Reviewed = 1,
  Disputed = 2,
  Accepted = 3,
  Dismissed = 4
}

export const EVENT_TYPE_LABEL: Record<number, string> = {
  0: 'Speeding',
  1: 'Harsh Braking',
  2: 'Harsh Acceleration',
  3: 'Sharp Turn',
  4: 'Phone Use'
};

export const SEVERITY_LABEL: Record<number, string> = {
  1: 'Low',
  2: 'Medium',
  3: 'High'
};

export const STATUS_LABEL: Record<number, string> = {
  0: 'New',
  1: 'Reviewed',
  2: 'Disputed',
  3: 'Accepted',
  4: 'Dismissed'
};

export const RISK_LABEL: Record<number, string> = {
  0: 'Low',
  1: 'Medium',
  2: 'High',
  3: 'No Data'
};
