import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  DEFAULT_TRIP_FILTER,
  DriverOption,
  EndTripDto,
  PagedResult,
  StartTripDto,
  TripDetailsDto,
  TripFilterDto,
  TripResponseDto,
  TripStatus,
  VehicleOption
} from '../../Models/trip.models';

@Service()
export class TripService {
  private http = inject(HttpClient);

  // Built from environment.apiUrl so the auth interceptor attaches the JWT.
  private readonly baseUrl = `${environment.apiUrl}/Trips`;

  // Admin and Safety Manager: all trips.
  getTrips(filter: TripFilterDto): Observable<PagedResult<TripResponseDto>> {
    return this.http.get<PagedResult<TripResponseDto>>(this.baseUrl, {
      params: this.toParams(filter)
    });
  }

  // Driver: the backend limits the result to the logged-in driver.
  getMyTrips(filter: TripFilterDto): Observable<PagedResult<TripResponseDto>> {
    return this.http.get<PagedResult<TripResponseDto>>(`${this.baseUrl}/my-trips`, {
      params: this.toParams(filter)
    });
  }

  // Driver dropdown (Admin and Safety Manager). 100 is the backend's max page size.
  getDriverOptions(): Observable<DriverOption[]> {
    const params = new HttpParams()
      .set('sortBy', 'FullName')
      .set('pageSize', 100);

    return this.http
      .get<PagedResult<DriverOption>>(`${environment.apiUrl}/users/drivers`, { params })
      .pipe(map(result => result.items));
  }

  // Vehicle dropdown. /api/vehicles is Admin-only on the backend.
  getVehicleOptions(): Observable<VehicleOption[]> {
    const params = new HttpParams()
      .set('sortBy', 'PlateNumber')
      .set('pageSize', 100);

    return this.http
      .get<PagedResult<VehicleOption>>(`${environment.apiUrl}/vehicles`, { params })
      .pipe(map(result => result.items));
  }

  // Driver: the trip that is still In Progress, or null if there is none.
  // The backend allows only one active trip per driver.
  getActiveTrip(): Observable<TripResponseDto | null> {
    const filter: TripFilterDto = {
      ...DEFAULT_TRIP_FILTER,
      status: TripStatus.InProgress,
      pageSize: 1
    };

    return this.getMyTrips(filter).pipe(
      map(result => result.items[0] ?? null)
    );
  }

  // Driver: active vehicles that can be used for a new trip.
  getAvailableVehicles(): Observable<VehicleOption[]> {
    const params = new HttpParams().set('pageSize', 100);

    return this.http
      .get<PagedResult<VehicleOption>>(`${environment.apiUrl}/vehicles/available`, { params })
      .pipe(map(result => result.items));
  }

  // Driver: starts a trip. Returns 409 if the driver already has an active trip.
 startTrip(
  vehicleId: number,
  scenario?: string
): Observable<TripResponseDto> {
  const body: StartTripDto = {
    vehicleId,
    ...(scenario ? { scenario } : {})
  };

  return this.http.post<TripResponseDto>(
    `${this.baseUrl}/start`,
    body
  );
}

  // Driver: ends the trip. The response contains the score calculated by the backend.
  endTrip(tripId: number, distanceKm: number): Observable<TripResponseDto> {
    const body: EndTripDto = { distanceKm };
    return this.http.post<TripResponseDto>(`${this.baseUrl}/${tripId}/end`, body);
  }

  // All roles: one trip with its events. A driver gets 403 for someone else's trip.
  getTripById(tripId: number): Observable<TripDetailsDto> {
    return this.http.get<TripDetailsDto>(`${this.baseUrl}/${tripId}`);
  }

  // Sends only the values that are set, so empty filters are not applied.
  private toParams(filter: TripFilterDto): HttpParams {
    let params = new HttpParams();

    for (const [key, value] of Object.entries(filter)) {
      if (value !== undefined && value !== null && value !== '') {
        params = params.set(key, String(value));
      }
    }

    return params;
  }
}

// Reads the message the backend puts in ProblemDetails.detail.
export function apiErrorMessage(error: HttpErrorResponse, fallback: string): string {
  return error.error?.detail || fallback;
}
