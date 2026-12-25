import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable, catchError, forkJoin, map, of, switchMap } from 'rxjs';

import { environment } from '../../../environments/environment';
import {
  CoachingDrivingEventItem,
  CoachingSessionItem,
  CompleteCoachingRequest,
  DriverOptionItem,
  DriverTripSummaryItem,
  PagedResult,
  RescheduleCoachingRequest,
  ScheduleCoachingRequest
} from '../../Models/coaching.models';

@Service()
export class CoachingService {
  private readonly http = inject(HttpClient);
  private readonly coachingUrl = `${environment.apiUrl}/coaching`;
  private readonly usersUrl = `${environment.apiUrl}/users`;
  private readonly eventsUrl = `${environment.apiUrl}/driving-events`;
  private readonly tripsUrl = `${environment.apiUrl}/Trips`;

  getAllSessions(): Observable<CoachingSessionItem[]> {
    return this.http.get<CoachingSessionItem[]>(this.coachingUrl);
  }

  getSessionById(id: number): Observable<CoachingSessionItem> {
    return this.http.get<CoachingSessionItem>(`${this.coachingUrl}/${id}`);
  }

  getMySessions(): Observable<CoachingSessionItem[]> {
    return this.http.get<CoachingSessionItem[]>(`${this.coachingUrl}/my-sessions`);
  }

  scheduleSession(body: ScheduleCoachingRequest): Observable<CoachingSessionItem> {
    return this.http.post<CoachingSessionItem>(this.coachingUrl, body);
  }

  rescheduleSession(
    id: number,
    body: RescheduleCoachingRequest
  ): Observable<CoachingSessionItem> {
    return this.http.patch<CoachingSessionItem>(
      `${this.coachingUrl}/${id}/reschedule`,
      body
    );
  }

  completeSession(
    id: number,
    body: CompleteCoachingRequest
  ): Observable<CoachingSessionItem> {
    return this.http.patch<CoachingSessionItem>(
      `${this.coachingUrl}/${id}/complete`,
      body
    );
  }

  markMissed(id: number): Observable<CoachingSessionItem> {
    return this.http.patch<CoachingSessionItem>(
      `${this.coachingUrl}/${id}/missed`,
      {}
    );
  }

  getDrivers(pageSize = 100): Observable<PagedResult<DriverOptionItem>> {
    const params = new HttpParams()
      .set('pageNumber', '1')
      .set('pageSize', String(Math.min(Math.max(pageSize, 1), 100)))
      .set('sortBy', 'FullName')
      .set('sortDirection', 'asc');

    return this.http.get<PagedResult<DriverOptionItem>>(
      `${this.usersUrl}/drivers`,
      { params }
    );
  }

  getDriverEvents(
    driverId: number,
    pageSize = 100
  ): Observable<CoachingDrivingEventItem[]> {
    const params = new HttpParams()
      .set('driverId', String(driverId))
      .set('pageNumber', '1')
      .set('pageSize', String(Math.min(Math.max(pageSize, 1), 100)));

    return this.http
      .get<PagedResult<CoachingDrivingEventItem>>(this.eventsUrl, { params })
      .pipe(map(page => page?.items ?? []));
  }

  getRecentFleetEvents(pageSize = 100): Observable<CoachingDrivingEventItem[]> {
    const params = new HttpParams()
      .set('pageNumber', '1')
      .set('pageSize', String(Math.min(Math.max(pageSize, 1), 100)));

    return this.http
      .get<PagedResult<CoachingDrivingEventItem>>(this.eventsUrl, { params })
      .pipe(
        map(page => page?.items ?? []),
        catchError(() => of([]))
      );
  }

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
      .pipe(
        map(page => page?.items ?? []),
        catchError(() => of([]))
      );
  }

  getTripEventsSafe(tripId: number): Observable<CoachingDrivingEventItem[]> {
    return this.http
      .get<CoachingDrivingEventItem[]>(`${this.eventsUrl}/trip/${tripId}`)
      .pipe(
        map(items =>
          (items ?? []).map(item => ({
            ...item,
            tripId: item.tripId ?? tripId
          }))
        ),
        catchError(() => of([]))
      );
  }

  /**
   * Loads the logged-in driver's recent trip events safely.
   * Empty trips or individual failed trip-event lookups resolve gracefully without throwing.
   */
  loadMyEventsLookupMap(
    neededEventIds: number[]
  ): Observable<Record<number, CoachingDrivingEventItem>> {
    if (!neededEventIds || neededEventIds.length === 0) {
      return of({});
    }

    const wanted = new Set(neededEventIds);

    return this.getMyTrips(50).pipe(
      switchMap(trips => {
        if (!trips || trips.length === 0) {
          return of([] as CoachingDrivingEventItem[][]);
        }

        const perTripCalls = trips.map(trip => this.getTripEventsSafe(trip.id));
        return forkJoin(perTripCalls);
      }),
      map(nested => {
        const lookup: Record<number, CoachingDrivingEventItem> = {};
        for (const list of nested) {
          for (const ev of list) {
            if (wanted.has(ev.id)) {
              lookup[ev.id] = ev;
            }
          }
        }
        return lookup;
      }),
      catchError(() => of({}))
    );
  }
}
