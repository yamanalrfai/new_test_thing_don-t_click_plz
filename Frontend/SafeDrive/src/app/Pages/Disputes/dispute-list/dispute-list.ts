import { DatePipe, DecimalPipe } from '@angular/common';
import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthService } from '../../../Core/Services/auth';
import { DisputeService } from '../../../Core/Services/dispute-service';
import {
  DisputedEventDetailsItem,
  NormalizedEventType,
  NormalizedSeverity,
  formatEventCode,
  formatEventTypeLabel,
  normalizeReviewStatus,
  normalizeSeverity,
  reviewStatusPillClass,
  severityPillClass
} from '../../../Models/dispute.models';
import {
  extractApiError,
  formatSafeDriveId,
  getUserInitials
} from '../../../Models/user.models';

@Component({
  selector: 'app-dispute-list',
  standalone: true,
  imports: [FormsModule, RouterLink, DatePipe, DecimalPipe],
  templateUrl: './dispute-list.html',
  styleUrl: './dispute-list.css'
})
export class DisputeList implements OnInit {
  private readonly disputeService = inject(DisputeService);
  private readonly cdr = inject(ChangeDetectorRef);
  readonly auth = inject(AuthService);

  disputes: DisputedEventDetailsItem[] = [];
  loading = true;
  loadError = '';

  searchTerm = '';
  severityFilter: 'All' | NormalizedSeverity = 'All';
  eventTypeFilter: 'All' | NormalizedEventType = 'All';

  readonly formatEventCode = formatEventCode;
  readonly formatEventTypeLabel = formatEventTypeLabel;
  readonly normalizeSeverity = normalizeSeverity;
  readonly severityPillClass = severityPillClass;
  readonly normalizeReviewStatus = normalizeReviewStatus;
  readonly reviewStatusPillClass = reviewStatusPillClass;
  readonly formatSafeDriveId = formatSafeDriveId;
  readonly getUserInitials = getUserInitials;

  ngOnInit(): void {
    this.loadDisputes();
  }

  /**
   * Navigates directly to Doha's Event Review route for the active role.
   */
  get eventReviewRoute(): string {
    return this.auth.isAdmin() ? '/admin/events' : '/safety/event-review';
  }

  get highSeverityCount(): number {
    return this.disputes.filter(d => normalizeSeverity(d.severity) === 'High').length;
  }

  get filteredDisputes(): DisputedEventDetailsItem[] {
    const term = this.searchTerm.trim().toLowerCase();

    return [...this.disputes]
      .sort((a, b) => Date.parse(b.occurredAt) - Date.parse(a.occurredAt))
      .filter(item => {
        if (
          this.severityFilter !== 'All' &&
          normalizeSeverity(item.severity) !== this.severityFilter
        ) {
          return false;
        }

        if (
          this.eventTypeFilter !== 'All' &&
          formatEventTypeLabel(item.type) !== this.eventTypeFilter
        ) {
          return false;
        }

        if (!term) return true;

        const code = formatEventCode(item.id).toLowerCase();
        const driverName = (item.driverName ?? '').toLowerCase();
        const driverCode = formatSafeDriveId(item.driverId).toLowerCase();
        const trip = `trip #${item.tripId}`;
        const eventType = formatEventTypeLabel(item.type).toLowerCase();
        const reason = (item.disputeReason ?? '').toLowerCase();

        return (
          code.includes(term) ||
          driverName.includes(term) ||
          driverCode.includes(term) ||
          trip.includes(term) ||
          eventType.includes(term) ||
          reason.includes(term)
        );
      });
  }

  get hasActiveFilters(): boolean {
    return Boolean(
      this.searchTerm.trim() ||
        this.severityFilter !== 'All' ||
        this.eventTypeFilter !== 'All'
    );
  }

  loadDisputes(): void {
    this.loading = true;
    this.loadError = '';
    this.cdr.markForCheck();

    this.disputeService
      .getDisputedEvents()
      .pipe(
        finalize(() => {
          this.loading = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: items => {
          this.disputes = items ?? [];
          this.cdr.markForCheck();
        },
        error: error => {
          this.loadError = extractApiError(
            error,
            'Failed to load disputed driving events.'
          );
          this.cdr.markForCheck();
        }
      });
  }

  clearFilters(): void {
    this.searchTerm = '';
    this.severityFilter = 'All';
    this.eventTypeFilter = 'All';
    this.cdr.markForCheck();
  }
}
