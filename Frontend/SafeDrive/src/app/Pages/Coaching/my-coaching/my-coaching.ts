import { DatePipe } from '@angular/common';
import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { finalize } from 'rxjs';

import { CoachingService } from '../../../Core/Services/coaching-service';
import {
  CoachingDrivingEventItem,
  CoachingSessionItem,
  coachingStatusPillClass,
  formatEventCode,
  formatEventTypeLabel,
  formatSessionCode,
  isSessionTimePassed,
  normalizeCoachingStatus,
  normalizeSeverity,
  severityPillClass
} from '../../../Models/coaching.models';
import { extractApiError, formatSafeDriveId } from '../../../Models/user.models';

@Component({
  selector: 'app-my-coaching',
  standalone: true,
  imports: [DatePipe],
  templateUrl: './my-coaching.html',
  styleUrl: './my-coaching.css'
})
export class MyCoaching implements OnInit {
  private readonly coachingService = inject(CoachingService);
  private readonly cdr = inject(ChangeDetectorRef);

  sessions: CoachingSessionItem[] = [];
  eventLookup: Record<number, CoachingDrivingEventItem> = {};

  loading = true;
  eventsEnriching = false;
  loadError = '';

  readonly normalizeCoachingStatus = normalizeCoachingStatus;
  readonly coachingStatusPillClass = coachingStatusPillClass;
  readonly formatEventTypeLabel = formatEventTypeLabel;
  readonly normalizeSeverity = normalizeSeverity;
  readonly severityPillClass = severityPillClass;
  readonly formatEventCode = formatEventCode;
  readonly formatSessionCode = formatSessionCode;
  readonly formatSafeDriveId = formatSafeDriveId;
  readonly isSessionTimePassed = isSessionTimePassed;

  ngOnInit(): void {
    this.loadMyCoaching();
  }

  get upcomingSessions(): CoachingSessionItem[] {
    return this.sessions
      .filter(s => normalizeCoachingStatus(s.status) === 'Scheduled')
      .sort((a, b) => Date.parse(a.scheduledAt) - Date.parse(b.scheduledAt));
  }

  get previousSessions(): CoachingSessionItem[] {
    return this.sessions
      .filter(s => {
        const status = normalizeCoachingStatus(s.status);
        return status === 'Completed' || status === 'Missed';
      })
      .sort((a, b) => Date.parse(b.scheduledAt) - Date.parse(a.scheduledAt));
  }

  get completedCount(): number {
    return this.sessions.filter(
      s => normalizeCoachingStatus(s.status) === 'Completed'
    ).length;
  }

  get missedCount(): number {
    return this.sessions.filter(
      s => normalizeCoachingStatus(s.status) === 'Missed'
    ).length;
  }

  get nextUpcomingSession(): CoachingSessionItem | null {
    const future = this.upcomingSessions.find(
      s => !isSessionTimePassed(s.scheduledAt)
    );
    return future ?? this.upcomingSessions[0] ?? null;
  }

  loadMyCoaching(): void {
    this.loading = true;
    this.loadError = '';
    this.cdr.markForCheck();

    this.coachingService
      .getMySessions()
      .pipe(
        finalize(() => {
          this.loading = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: items => {
          this.sessions = items ?? [];
          this.cdr.markForCheck();

          const allEventIds = Array.from(
            new Set(this.sessions.flatMap(s => s.drivingEventIds ?? []))
          );

          if (allEventIds.length > 0) {
            this.enrichLinkedEvents(allEventIds);
          }
        },
        error: error => {
          this.loadError = extractApiError(
            error,
            'Unable to load your coaching sessions.'
          );
          this.cdr.markForCheck();
        }
      });
  }

  private enrichLinkedEvents(eventIds: number[]): void {
    this.eventsEnriching = true;
    this.cdr.markForCheck();

    this.coachingService
      .loadMyEventsLookupMap(eventIds)
      .pipe(
        finalize(() => {
          this.eventsEnriching = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe(lookup => {
        this.eventLookup = lookup ?? {};
        this.cdr.markForCheck();
      });
  }
}
