import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';

import { AuthService } from '../../../Core/Services/auth';
import { apiErrorMessage, TripService } from '../../../Core/Services/trip-service';
import { ToastService } from '../../../Core/Services/toast-service';
import {
  EVENT_TYPE_LABELS,
  REVIEW_STATUS_LABELS,
  SCORE_BAND_GOOD,
  SCORE_BAND_WARN,
  SEVERITY_LABELS,
  SeverityLevel,
  TRIP_STATUS_LABELS,
  TRIPS_ROUTE_BY_ROLE,
  TripDetailsDto,
  TripStatus,
  tripDuration
} from '../../../Models/trip.models';
import { EventMapPoint, EventsMap } from '../../../Shared/Components/events-map/events-map';

// All roles: one trip with its events (GET /api/Trips/{id}).
// The backend returns 403 when a driver opens someone else's trip.
@Component({
  selector: 'app-trip-details',
  standalone: true,
  imports: [DatePipe, DecimalPipe, RouterLink, EventsMap],
  templateUrl: './trip-details.html',
  styleUrl: './trip-details.css'
})
export class TripDetails implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly tripService = inject(TripService);
  private readonly toast = inject(ToastService);
  readonly auth = inject(AuthService);

  readonly trip = signal<TripDetailsDto | null>(null);
  readonly loading = signal(true);
  readonly errorMessage = signal('');

  // Events in the shape the map needs. computed() keeps the same array until the
  // trip changes, so the map does not redraw on every change detection.
  readonly mapPoints = computed<EventMapPoint[]>(() =>
    (this.trip()?.events ?? []).map(event => ({
      lat: event.latitude,
      lng: event.longitude,
      type: event.type,
      severity: event.severity,
      speedKmh: event.speedKmh,
      occurredAt: event.occurredAt
    }))
  );

  readonly statusLabels = TRIP_STATUS_LABELS;
  readonly typeLabels = EVENT_TYPE_LABELS;
  readonly severityLabels = SEVERITY_LABELS;
  readonly reviewLabels = REVIEW_STATUS_LABELS;
  readonly InProgress = TripStatus.InProgress;

  ngOnInit(): void {
    const tripId = Number(this.route.snapshot.paramMap.get('id'));

    if (!Number.isInteger(tripId) || tripId <= 0) {
      this.loading.set(false);
      this.errorMessage.set('Invalid trip id.');
      return;
    }

    this.tripService.getTripById(tripId).subscribe({
      next: trip => {
        this.trip.set(trip);
        this.loading.set(false);
      },
      error: (error: HttpErrorResponse) => {
        const message = apiErrorMessage(error, 'Unable to load this trip.');
        this.errorMessage.set(message);
        this.loading.set(false);

        // 401, 403 and 5xx already show a toast from the error interceptor.
        if ([400, 404, 409].includes(error.status)) {
          this.toast.error(message);
        }
      }
    });
  }

  // Back link to this role's trips list.
  get backUrl(): string {
    const role = this.auth.role();
    return role ? TRIPS_ROUTE_BY_ROLE[role] : '/login';
  }

  duration(trip: TripDetailsDto): string {
    return tripDuration(trip.startedAt, trip.endedAt);
  }

  // Badge color for a score the backend already calculated.
  scoreClass(score: number): string {
    if (score >= SCORE_BAND_GOOD) return 'sd-tone-good';
    if (score >= SCORE_BAND_WARN) return 'sd-tone-warn';
    return 'sd-tone-bad';
  }

  severityClass(severity: SeverityLevel): string {
    if (severity === SeverityLevel.High) return 'sd-tone-bad';
    if (severity === SeverityLevel.Medium) return 'sd-tone-warn';
    return 'sd-tone-info';
  }
}
