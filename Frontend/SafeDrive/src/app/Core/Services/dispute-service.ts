import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable, catchError, forkJoin, map, of, switchMap } from 'rxjs';

import { environment } from '../../../environments/environment';
import {
  DisputedEventDetailsItem,
  DriverEventWithTrip,
  DriverTripSummaryItem,
  DrivingEventItem,
  PagedResult,
  SubmitDisputeRequest
} from '../../Models/dispute.models';

@Service()
export class DisputeService {
  private readonly http = inject(HttpClient);
  private readonly eventsUrl = `${environment.apiUrl}/driving-events`;
  private readonly tripsUrl = `${environment.apiUrl}/Trips`;

  /**
   * Admin & Safety Manager: Fetches all currently disputed driving events (with disputeReason).
   */
  getDisputedEvents(): Observable<DisputedEventDetailsItem[]> {
    return this.http.get<DisputedEventDetailsItem[]>(`${this.eventsUrl}/disputes`);
  }

  /**
   * Driver: Submits a dispute reason (5–500 chars) for an eligible driving event.
   */
  submitDispute(
    eventId: number,
    body: SubmitDisputeRequest
  ): Observable<DrivingEventItem> {
    return this.http.post<DrivingEventItem>(
      `${this.eventsUrl}/${eventId}/dispute`,
      body
    );
  }

  /**
   * Driver: Fetches the driver's recent trips (1..100).
   */
  getMyTrips(pageSize = 50): Observable<DriverTripSummaryItem[]> {
    const params = new HttpParams()
      .set('pageNumber', '1')
      .set('pageSize', String(Math.min(Math.max(pageSize, 1), 100)))
      .set('sortBy', 'StartedAt')
      .set('sortDirection', 'desc');

    return this.http
      .get<PagedResult<DriverTripSummaryItem>>(`${this.tripsUrl}/my-trips`, {
        params
      })
      .pipe(map(page => page?.items ?? []));
  }

  /**
   * Driver: Fetches driving events for a single trip, isolating individual trip errors.
   */
  getEventsByTripSafe(tripId: number): Observable<DrivingEventItem[]> {
    return this.http
      .get<DrivingEventItem[]>(`${this.eventsUrl}/trip/${tripId}`)
      .pipe(
        map(items =>
          (items ?? []).map(ev => ({
            ...ev,
            tripId: ev.tripId ?? tripId
          }))
        ),
        catchError(() => of([]))
      );
  }

  /**
   * Driver: Loads all driving events across the driver's trips, enriched with vehicle info.
   * Gracefully handles empty trip lists and individual per-trip fetch errors without crashing.
   */
  loadDriverEventsAcrossTrips(pageSize = 50): Observable<DriverEventWithTrip[]> {
    return this.getMyTrips(pageSize).pipe(
      switchMap(trips => {
        if (!trips || trips.length === 0) {
          return of([] as DriverEventWithTrip[]);
        }

        const tripMap = new Map<number, DriverTripSummaryItem>(
          trips.map(t => [t.id, t])
        );

        const perTrip$ = trips.map(trip =>
          this.getEventsByTripSafe(trip.id).pipe(
            map(events =>
              events.map<DriverEventWithTrip>(ev => ({
                ...ev,
                tripId: ev.tripId ?? trip.id,
                vehiclePlate: tripMap.get(trip.id)?.vehiclePlate,
                vehicleModel: tripMap.get(trip.id)?.vehicleModel
              }))
            )
          )
        );

        return forkJoin(perTrip$).pipe(
          map(nested =>
            nested
              .flat()
              .sort(
                (a, b) => Date.parse(b.occurredAt) - Date.parse(a.occurredAt)
              )
          )
        );
      })
    );
  }
}
