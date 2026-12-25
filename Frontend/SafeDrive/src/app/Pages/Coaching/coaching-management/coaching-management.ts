import { DatePipe } from '@angular/common';
import {
  ChangeDetectorRef,
  Component,
  OnDestroy,
  OnInit,
  inject
} from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  FormsModule,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators
} from '@angular/forms';
import { Subscription, catchError, finalize, forkJoin, of } from 'rxjs';

import { AuthService } from '../../../Core/Services/auth';
import { CoachingService } from '../../../Core/Services/coaching-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { UserService } from '../../../Core/Services/user-service';
import {
  CoachingDrivingEventItem,
  CoachingSessionItem,
  DriverOptionItem,
  NormalizedCoachingStatus,
  coachingStatusPillClass,
  formatEventCode,
  formatEventTypeLabel,
  formatSessionCode,
  isSessionTimePassed,
  normalizeCoachingStatus,
  normalizeSeverity,
  severityPillClass,
  toLocalDateTimeInputValue
} from '../../../Models/coaching.models';
import {
  extractApiError,
  formatSafeDriveId,
  getUserInitials
} from '../../../Models/user.models';

function notBlankValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = String(control.value ?? '');
    if (!value) return null;
    return value.trim().length === 0 ? { blank: true } : null;
  };
}

function futureDateTimeValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const raw = String(control.value ?? '').trim();
    if (!raw) return null;
    const timestamp = new Date(raw).getTime();
    if (!Number.isFinite(timestamp)) {
      return { invalidDate: true };
    }
    return timestamp > Date.now() + 15_000 ? null : { notFuture: true };
  };
}

@Component({
  selector: 'app-coaching-management',
  standalone: true,
  imports: [FormsModule, ReactiveFormsModule, DatePipe],
  templateUrl: './coaching-management.html',
  styleUrl: './coaching-management.css'
})
export class CoachingManagement implements OnInit, OnDestroy {
  private readonly coachingService = inject(CoachingService);
  private readonly userService = inject(UserService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly cdr = inject(ChangeDetectorRef);
  readonly auth = inject(AuthService);

  sessions: CoachingSessionItem[] = [];
  drivers: DriverOptionItem[] = [];
  driverMap: Record<number, DriverOptionItem> = {};
  userNameMap: Record<number, string> = {};
  eventLookup: Record<number, CoachingDrivingEventItem> = {};

  loading = true;
  loadError = '';

  // Filters
  searchTerm = '';
  statusFilter: 'All' | NormalizedCoachingStatus = 'All';

  // View details modal
  detailsSession: CoachingSessionItem | null = null;

  // Schedule modal state
  scheduleModalOpen = false;
  scheduleSubmitted = false;
  scheduleSaving = false;
  scheduleError = '';
  driverEventsLoading = false;
  driverEventsError = '';
  availableDriverEvents: CoachingDrivingEventItem[] = [];
  selectedEventIds = new Set<number>();

  readonly scheduleForm = this.fb.nonNullable.group({
    driverId: [0, [Validators.required, Validators.min(1)]],
    scheduledLocal: ['', [Validators.required, futureDateTimeValidator()]],
    topic: [
      '',
      [Validators.required, notBlankValidator(), Validators.maxLength(200)]
    ]
  });

  // Reschedule modal state
  rescheduleTarget: CoachingSessionItem | null = null;
  rescheduleSubmitted = false;
  rescheduleSaving = false;
  rescheduleError = '';
  readonly rescheduleForm = this.fb.nonNullable.group({
    scheduledLocal: ['', [Validators.required, futureDateTimeValidator()]]
  });

  // Complete modal state
  completeTarget: CoachingSessionItem | null = null;
  completeSubmitted = false;
  completeSaving = false;
  completeError = '';
  readonly completeForm = this.fb.nonNullable.group({
    notes: [
      '',
      [Validators.required, notBlankValidator(), Validators.maxLength(2000)]
    ]
  });

  // Mark missed confirmation modal state
  missedTarget: CoachingSessionItem | null = null;
  missedSaving = false;
  missedError = '';

  private driverChangeSub?: Subscription;

  readonly normalizeCoachingStatus = normalizeCoachingStatus;
  readonly coachingStatusPillClass = coachingStatusPillClass;
  readonly formatEventTypeLabel = formatEventTypeLabel;
  readonly normalizeSeverity = normalizeSeverity;
  readonly severityPillClass = severityPillClass;
  readonly formatEventCode = formatEventCode;
  readonly formatSessionCode = formatSessionCode;
  readonly formatSafeDriveId = formatSafeDriveId;
  readonly getUserInitials = getUserInitials;
  readonly isSessionTimePassed = isSessionTimePassed;

  ngOnInit(): void {
    this.driverChangeSub = this.scheduleForm.controls.driverId.valueChanges.subscribe(
      driverId => {
        this.onScheduleDriverSelected(Number(driverId));
      }
    );

    this.loadData();
  }

  ngOnDestroy(): void {
    this.driverChangeSub?.unsubscribe();
  }

  get activeDrivers(): DriverOptionItem[] {
    return this.drivers.filter(d => d.isActive);
  }

  get minFutureLocalInput(): string {
    return toLocalDateTimeInputValue(new Date(Date.now() + 5 * 60_000));
  }

  get totalCount(): number {
    return this.sessions.length;
  }

  countByStatus(status: NormalizedCoachingStatus): number {
    return this.sessions.filter(
      s => normalizeCoachingStatus(s.status) === status
    ).length;
  }

  get filteredSessions(): CoachingSessionItem[] {
    const term = this.searchTerm.trim().toLowerCase();

    return [...this.sessions]
      .sort((a, b) => Date.parse(b.scheduledAt) - Date.parse(a.scheduledAt))
      .filter(session => {
        const normStatus = normalizeCoachingStatus(session.status);
        if (this.statusFilter !== 'All' && normStatus !== this.statusFilter) {
          return false;
        }

        if (!term) return true;

        const driverName = this.driverDisplayName(session.driverId).toLowerCase();
        const coachName = this.coachDisplayName(session.managerId).toLowerCase();
        const code = formatSessionCode(session.id).toLowerCase();
        const driverCode = formatSafeDriveId(session.driverId).toLowerCase();
        const topic = (session.topic ?? '').toLowerCase();
        const notes = (session.notes ?? '').toLowerCase();

        return (
          driverName.includes(term) ||
          coachName.includes(term) ||
          code.includes(term) ||
          driverCode.includes(term) ||
          topic.includes(term) ||
          notes.includes(term)
        );
      });
  }

  loadData(): void {
    this.loading = true;
    this.loadError = '';
    this.cdr.markForCheck();

    const adminUsers$ = this.auth.isAdmin()
      ? this.userService.getUsers({ page: 1, pageSize: 100 }).pipe(catchError(() => of([])))
      : of([]);

    forkJoin({
      sessions: this.coachingService.getAllSessions(),
      driversPage: this.coachingService
        .getDrivers(100)
        .pipe(catchError(() => of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 100 }))),
      recentEvents: this.coachingService.getRecentFleetEvents(100),
      adminUsers: adminUsers$
    })
      .pipe(
        finalize(() => {
          this.loading = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: ({ sessions, driversPage, recentEvents, adminUsers }) => {
          this.sessions = sessions ?? [];
          this.drivers = driversPage?.items ?? [];

          this.driverMap = {};
          this.userNameMap = {};

          const me = this.auth.user();
          if (me) {
            this.userNameMap[me.id] = me.fullName;
          }

          for (const d of this.drivers) {
            this.driverMap[d.id] = d;
            this.userNameMap[d.id] = d.fullName;
          }

          for (const u of adminUsers) {
            this.userNameMap[u.id] = u.fullName;
          }

          this.eventLookup = {};
          for (const ev of recentEvents) {
            this.eventLookup[ev.id] = ev;
          }

          this.cdr.markForCheck();
        },
        error: error => {
          this.loadError = extractApiError(
            error,
            'Failed to load coaching sessions.'
          );
          this.cdr.markForCheck();
        }
      });
  }

  driverDisplayName(driverId: number): string {
    return (
      this.driverMap[driverId]?.fullName ??
      this.userNameMap[driverId] ??
      `Driver ${formatSafeDriveId(driverId)}`
    );
  }

  coachDisplayName(managerId: number): string {
    const me = this.auth.user();
    if (me && me.id === managerId) {
      return `${me.fullName} (You)`;
    }
    return this.userNameMap[managerId] ?? `Coach ${formatSafeDriveId(managerId)}`;
  }

  eventBadgeSummary(eventId: number): string {
    const ev = this.eventLookup[eventId];
    if (!ev) return formatEventCode(eventId);
    return `${formatEventCode(eventId)} · ${formatEventTypeLabel(ev.type)}`;
  }

  isScheduled(session: CoachingSessionItem): boolean {
    return normalizeCoachingStatus(session.status) === 'Scheduled';
  }

  canFinalize(session: CoachingSessionItem): boolean {
    return this.isScheduled(session) && isSessionTimePassed(session.scheduledAt);
  }

  finalizeDisabledReason(session: CoachingSessionItem): string {
    if (!this.isScheduled(session)) {
      return `Session is already ${normalizeCoachingStatus(session.status).toLowerCase()}.`;
    }
    if (!isSessionTimePassed(session.scheduledAt)) {
      return 'Complete and Mark Missed become available after the scheduled session time has passed.';
    }
    return '';
  }

  setStatusFilter(filter: 'All' | NormalizedCoachingStatus): void {
    this.statusFilter = filter;
    this.cdr.markForCheck();
  }

  clearFilters(): void {
    this.searchTerm = '';
    this.statusFilter = 'All';
    this.cdr.markForCheck();
  }

  openDetailsModal(session: CoachingSessionItem): void {
    this.detailsSession = session;
    // Lazy-enrich driver events if any linked event isn't in lookup yet
    const missing = session.drivingEventIds.some(id => !this.eventLookup[id]);
    if (missing) {
      this.coachingService
        .getDriverEvents(session.driverId, 100)
        .pipe(catchError(() => of([])))
        .subscribe(events => {
          for (const ev of events) {
            this.eventLookup[ev.id] = ev;
          }
          this.cdr.markForCheck();
        });
    }
    this.cdr.markForCheck();
  }

  closeDetailsModal(): void {
    this.detailsSession = null;
    this.cdr.markForCheck();
  }

  // --- Schedule Modal ---
  openScheduleModal(): void {
    this.scheduleSubmitted = false;
    this.scheduleError = '';
    this.driverEventsError = '';
    this.availableDriverEvents = [];
    this.selectedEventIds.clear();

    const defaultFuture = new Date(Date.now() + 24 * 60 * 60_000);
    defaultFuture.setMinutes(0, 0, 0);

    const firstDriverId = this.activeDrivers[0]?.id ?? 0;

    this.scheduleForm.reset(
      {
        driverId: firstDriverId,
        scheduledLocal: toLocalDateTimeInputValue(defaultFuture),
        topic: ''
      },
      { emitEvent: false }
    );

    this.scheduleModalOpen = true;
    this.cdr.markForCheck();

    if (firstDriverId > 0) {
      this.onScheduleDriverSelected(firstDriverId);
    }
  }

  closeScheduleModal(): void {
    if (this.scheduleSaving) return;
    this.scheduleModalOpen = false;
    this.cdr.markForCheck();
  }

  private onScheduleDriverSelected(driverId: number): void {
    this.selectedEventIds.clear();
    this.availableDriverEvents = [];
    this.driverEventsError = '';

    if (!driverId || driverId <= 0) {
      this.cdr.markForCheck();
      return;
    }

    this.driverEventsLoading = true;
    this.cdr.markForCheck();

    this.coachingService
      .getDriverEvents(driverId, 100)
      .pipe(
        finalize(() => {
          this.driverEventsLoading = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: events => {
          this.availableDriverEvents = events ?? [];
          for (const ev of this.availableDriverEvents) {
            this.eventLookup[ev.id] = ev;
          }
          this.cdr.markForCheck();
        },
        error: error => {
          this.driverEventsError = extractApiError(
            error,
            'Could not load driving events for the selected driver.'
          );
          this.cdr.markForCheck();
        }
      });
  }

  toggleEventSelection(eventId: number): void {
    if (this.selectedEventIds.has(eventId)) {
      this.selectedEventIds.delete(eventId);
    } else {
      this.selectedEventIds.add(eventId);
    }
    this.cdr.markForCheck();
  }

  isEventSelected(eventId: number): boolean {
    return this.selectedEventIds.has(eventId);
  }

  hasScheduleFieldError(
    field: 'driverId' | 'scheduledLocal' | 'topic'
  ): boolean {
    const ctrl = this.scheduleForm.controls[field];
    return ctrl.invalid && (ctrl.touched || this.scheduleSubmitted);
  }

  submitSchedule(): void {
    if (this.scheduleSaving) return;

    this.scheduleSubmitted = true;
    this.scheduleError = '';
    this.scheduleForm.controls.scheduledLocal.updateValueAndValidity();

    if (this.scheduleForm.invalid || this.selectedEventIds.size === 0) {
      this.scheduleForm.markAllAsTouched();
      this.cdr.markForCheck();
      return;
    }

    const raw = this.scheduleForm.getRawValue();
    const scheduledUtc = new Date(raw.scheduledLocal).toISOString();

    this.scheduleSaving = true;
    this.cdr.markForCheck();

    this.coachingService
      .scheduleSession({
        driverId: Number(raw.driverId),
        scheduledAt: scheduledUtc,
        topic: raw.topic.trim(),
        drivingEventIds: Array.from(this.selectedEventIds)
      })
      .pipe(
        finalize(() => {
          this.scheduleSaving = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: created => {
          this.sessions = [created, ...this.sessions];
          this.scheduleModalOpen = false;
          this.toast.success(
            `Coaching session ${formatSessionCode(created.id)} scheduled for ${this.driverDisplayName(created.driverId)}.`
          );
          this.cdr.markForCheck();
        },
        error: error => {
          this.scheduleError = extractApiError(
            error,
            'Unable to schedule coaching session.'
          );
          this.cdr.markForCheck();
        }
      });
  }

  // --- Reschedule Modal ---
  openRescheduleModal(session: CoachingSessionItem): void {
    if (!this.isScheduled(session)) return;

    this.rescheduleTarget = session;
    this.rescheduleSubmitted = false;
    this.rescheduleError = '';

    const currentDate = new Date(session.scheduledAt);
    const initialDate =
      currentDate.getTime() > Date.now() + 10 * 60_000
        ? currentDate
        : new Date(Date.now() + 24 * 60 * 60_000);

    this.rescheduleForm.reset({
      scheduledLocal: toLocalDateTimeInputValue(initialDate)
    });
    this.cdr.markForCheck();
  }

  closeRescheduleModal(): void {
    if (this.rescheduleSaving) return;
    this.rescheduleTarget = null;
    this.cdr.markForCheck();
  }

  submitReschedule(): void {
    if (!this.rescheduleTarget || this.rescheduleSaving) return;

    this.rescheduleSubmitted = true;
    this.rescheduleError = '';
    this.rescheduleForm.controls.scheduledLocal.updateValueAndValidity();

    if (this.rescheduleForm.invalid) {
      this.rescheduleForm.markAllAsTouched();
      this.cdr.markForCheck();
      return;
    }

    const target = this.rescheduleTarget;
    const scheduledUtc = new Date(
      this.rescheduleForm.controls.scheduledLocal.value
    ).toISOString();

    this.rescheduleSaving = true;
    this.cdr.markForCheck();

    this.coachingService
      .rescheduleSession(target.id, { scheduledAt: scheduledUtc })
      .pipe(
        finalize(() => {
          this.rescheduleSaving = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: updated => {
          this.replaceSession(updated);
          this.rescheduleTarget = null;
          this.toast.success(
            `Session ${formatSessionCode(updated.id)} has been rescheduled.`
          );
          this.cdr.markForCheck();
        },
        error: error => {
          this.rescheduleError = extractApiError(
            error,
            'Failed to reschedule session.'
          );
          this.cdr.markForCheck();
        }
      });
  }

  // --- Complete Modal ---
  openCompleteModal(session: CoachingSessionItem): void {
    if (!this.canFinalize(session)) return;

    this.completeTarget = session;
    this.completeSubmitted = false;
    this.completeError = '';
    this.completeForm.reset({ notes: session.notes ?? '' });
    this.cdr.markForCheck();
  }

  closeCompleteModal(): void {
    if (this.completeSaving) return;
    this.completeTarget = null;
    this.cdr.markForCheck();
  }

  submitComplete(): void {
    if (!this.completeTarget || this.completeSaving) return;

    this.completeSubmitted = true;
    this.completeError = '';

    if (this.completeForm.invalid) {
      this.completeForm.markAllAsTouched();
      this.cdr.markForCheck();
      return;
    }

    const target = this.completeTarget;
    const notes = this.completeForm.controls.notes.value.trim();

    this.completeSaving = true;
    this.cdr.markForCheck();

    this.coachingService
      .completeSession(target.id, { notes })
      .pipe(
        finalize(() => {
          this.completeSaving = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: updated => {
          this.replaceSession(updated);
          this.completeTarget = null;
          this.toast.success(
            `Session ${formatSessionCode(updated.id)} marked as completed.`
          );
          this.cdr.markForCheck();
        },
        error: error => {
          this.completeError = extractApiError(
            error,
            'Unable to complete coaching session.'
          );
          this.cdr.markForCheck();
        }
      });
  }

  // --- Mark Missed Modal ---
  openMissedModal(session: CoachingSessionItem): void {
    if (!this.canFinalize(session)) return;

    this.missedTarget = session;
    this.missedError = '';
    this.cdr.markForCheck();
  }

  closeMissedModal(): void {
    if (this.missedSaving) return;
    this.missedTarget = null;
    this.cdr.markForCheck();
  }

  confirmMarkMissed(): void {
    if (!this.missedTarget || this.missedSaving) return;

    const target = this.missedTarget;
    this.missedSaving = true;
    this.missedError = '';
    this.cdr.markForCheck();

    this.coachingService
      .markMissed(target.id)
      .pipe(
        finalize(() => {
          this.missedSaving = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: updated => {
          this.replaceSession(updated);
          this.missedTarget = null;
          this.toast.warning(
            `Session ${formatSessionCode(updated.id)} marked as missed.`
          );
          this.cdr.markForCheck();
        },
        error: error => {
          this.missedError = extractApiError(
            error,
            'Unable to mark coaching session as missed.'
          );
          this.cdr.markForCheck();
        }
      });
  }

  private replaceSession(updated: CoachingSessionItem): void {
    this.sessions = this.sessions.map(s => (s.id === updated.id ? updated : s));
    if (this.detailsSession?.id === updated.id) {
      this.detailsSession = updated;
    }
  }
}
