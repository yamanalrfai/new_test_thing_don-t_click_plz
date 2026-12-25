import { DatePipe, DecimalPipe } from '@angular/common';
import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  FormsModule,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators
} from '@angular/forms';
import { finalize } from 'rxjs';

import { DisputeService } from '../../../Core/Services/dispute-service';
import { ToastService } from '../../../Core/Services/toast-service';
import {
  DISPUTE_WINDOW_MS,
  DriverEventWithTrip,
  formatDriverDisputeOutcome,
  formatEventCode,
  formatEventTypeLabel,
  isDisputableStatus,
  isEligibleForDispute,
  isSubmittedDisputeStatus,
  isWithinDisputeWindow,
  normalizeReviewStatus,
  normalizeSeverity,
  reviewStatusPillClass,
  severityPillClass
} from '../../../Models/dispute.models';
import { extractApiError } from '../../../Models/user.models';

function trimmedLengthValidator(min: number, max: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const trimmed = String(control.value ?? '').trim();
    if (trimmed.length === 0) {
      return { required: true };
    }
    if (trimmed.length < min) {
      return { minTrimmed: { requiredLength: min, actualLength: trimmed.length } };
    }
    if (trimmed.length > max) {
      return { maxTrimmed: { requiredLength: max, actualLength: trimmed.length } };
    }
    return null;
  };
}

type DriverDisputeTab = 'eligible' | 'submitted' | 'expired';

@Component({
  selector: 'app-driver-disputes',
  standalone: true,
  imports: [FormsModule, ReactiveFormsModule, DatePipe, DecimalPipe],
  templateUrl: './driver-disputes.html',
  styleUrl: './driver-disputes.css'
})
export class DriverDisputes implements OnInit {
  private readonly disputeService = inject(DisputeService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly cdr = inject(ChangeDetectorRef);

  allEvents: DriverEventWithTrip[] = [];
  loading = true;
  loadError = '';

  activeTab: DriverDisputeTab = 'eligible';
  searchTerm = '';
  submittedStatusFilter: 'All' | 'Disputed' | 'Accepted' | 'Dismissed' = 'All';

  // Submit Dispute Modal
  modalTarget: DriverEventWithTrip | null = null;
  modalSubmitted = false;
  submitting = false;
  submitError = '';

  readonly disputeForm = this.fb.nonNullable.group({
    reason: ['', [Validators.required, trimmedLengthValidator(5, 500)]]
  });

  // Preserve locally submitted reasons across refreshes within the SPA session
  private readonly localReasons = new Map<number, string>();

  readonly formatEventCode = formatEventCode;
  readonly formatEventTypeLabel = formatEventTypeLabel;
  readonly normalizeSeverity = normalizeSeverity;
  readonly severityPillClass = severityPillClass;
  readonly normalizeReviewStatus = normalizeReviewStatus;
  readonly reviewStatusPillClass = reviewStatusPillClass;
  readonly formatDriverDisputeOutcome = formatDriverDisputeOutcome;

  ngOnInit(): void {
    this.loadEvents();
  }

  get eligibleEvents(): DriverEventWithTrip[] {
    const now = Date.now();
    return this.allEvents.filter(ev => isEligibleForDispute(ev, now));
  }

  get submittedDisputes(): DriverEventWithTrip[] {
    return this.allEvents.filter(ev =>
      isSubmittedDisputeStatus(ev.reviewStatus)
    );
  }

  get expiredWindowEvents(): DriverEventWithTrip[] {
    const now = Date.now();
    return this.allEvents.filter(
      ev =>
        isDisputableStatus(ev.reviewStatus) &&
        !isWithinDisputeWindow(ev.occurredAt, now)
    );
  }

  get pendingReviewCount(): number {
    return this.submittedDisputes.filter(
      ev => normalizeReviewStatus(ev.reviewStatus) === 'Disputed'
    ).length;
  }

  get resolvedDisputesCount(): number {
    return this.submittedDisputes.filter(ev => {
      const s = normalizeReviewStatus(ev.reviewStatus);
      return s === 'Accepted' || s === 'Dismissed';
    }).length;
  }

  get filteredTabEvents(): DriverEventWithTrip[] {
    const source =
      this.activeTab === 'eligible'
        ? this.eligibleEvents
        : this.activeTab === 'submitted'
          ? this.submittedDisputes
          : this.expiredWindowEvents;

    const term = this.searchTerm.trim().toLowerCase();

    return source.filter(ev => {
      if (
        this.activeTab === 'submitted' &&
        this.submittedStatusFilter !== 'All' &&
        normalizeReviewStatus(ev.reviewStatus) !== this.submittedStatusFilter
      ) {
        return false;
      }

      if (!term) return true;

      const code = formatEventCode(ev.id).toLowerCase();
      const typeLabel = formatEventTypeLabel(ev.type).toLowerCase();
      const tripLabel = `trip #${ev.tripId}`;
      const vehicle = `${ev.vehicleModel ?? ''} ${ev.vehiclePlate ?? ''}`.toLowerCase();
      const reason = (ev.submittedReason ?? '').toLowerCase();

      return (
        code.includes(term) ||
        typeLabel.includes(term) ||
        tripLabel.includes(term) ||
        vehicle.includes(term) ||
        reason.includes(term)
      );
    });
  }

  get trimmedReasonLength(): number {
    return this.disputeForm.controls.reason.value.trim().length;
  }

  get hasReasonError(): boolean {
    const ctrl = this.disputeForm.controls.reason;
    return ctrl.invalid && (ctrl.touched || this.modalSubmitted);
  }

  loadEvents(): void {
    this.loading = true;
    this.loadError = '';
    this.cdr.markForCheck();

    this.disputeService
      .loadDriverEventsAcrossTrips(50)
      .pipe(
        finalize(() => {
          this.loading = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: events => {
          this.allEvents = (events ?? []).map(ev => ({
            ...ev,
            submittedReason:
              this.localReasons.get(ev.id) ?? ev.submittedReason ?? null
          }));
          this.cdr.markForCheck();
        },
        error: error => {
          this.loadError = extractApiError(
            error,
            'Unable to load your driving events.'
          );
          this.cdr.markForCheck();
        }
      });
  }

  selectTab(tab: DriverDisputeTab): void {
    this.activeTab = tab;
    this.cdr.markForCheck();
  }

  clearFilters(): void {
    this.searchTerm = '';
    this.submittedStatusFilter = 'All';
    this.cdr.markForCheck();
  }

  windowRemainingText(occurredAt: string): string {
    const expiresAt = Date.parse(occurredAt) + DISPUTE_WINDOW_MS;
    const diffMs = expiresAt - Date.now();
    if (diffMs <= 0) return 'Window expired';
    const days = Math.floor(diffMs / (24 * 60 * 60 * 1000));
    const hours = Math.floor(
      (diffMs % (24 * 60 * 60 * 1000)) / (60 * 60 * 1000)
    );
    if (days >= 1) {
      return `${days}d ${hours}h left to dispute`;
    }
    return `${Math.max(1, hours)}h left to dispute`;
  }

  openDisputeModal(eventItem: DriverEventWithTrip): void {
    if (!isEligibleForDispute(eventItem)) return;

    this.modalTarget = eventItem;
    this.modalSubmitted = false;
    this.submitError = '';
    this.disputeForm.reset({ reason: '' });
    this.cdr.markForCheck();
  }

  closeDisputeModal(): void {
    if (this.submitting) return;
    this.modalTarget = null;
    this.submitError = '';
    this.cdr.markForCheck();
  }

  submitDispute(): void {
    if (!this.modalTarget || this.submitting) return;

    this.modalSubmitted = true;
    this.submitError = '';

    if (this.disputeForm.invalid) {
      this.disputeForm.markAllAsTouched();
      this.cdr.markForCheck();
      return;
    }

    const target = this.modalTarget;
    const trimmedReason = this.disputeForm.controls.reason.value.trim();

    this.submitting = true;
    this.cdr.markForCheck();

    this.disputeService
      .submitDispute(target.id, { reason: trimmedReason })
      .pipe(
        finalize(() => {
          this.submitting = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: updated => {
          this.localReasons.set(target.id, trimmedReason);
          this.allEvents = this.allEvents.map(ev =>
            ev.id === target.id
              ? {
                  ...ev,
                  ...updated,
                  vehiclePlate: ev.vehiclePlate,
                  vehicleModel: ev.vehicleModel,
                  submittedReason: trimmedReason
                }
              : ev
          );

          this.modalTarget = null;
          this.activeTab = 'submitted';
          this.toast.success(
            `Dispute submitted for ${formatEventCode(target.id)}. A Safety Manager will review it.`
          );
          this.cdr.markForCheck();
        },
        error: error => {
          this.submitError = extractApiError(
            error,
            'Unable to submit dispute for this event.'
          );
          this.cdr.markForCheck();
        }
      });
  }
}
