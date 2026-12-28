import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import {
  DriverFilterDto,
  DriverResponseDto,
  DriverScoreHistoryDto,
  DriverScoreResponseDto
} from '../../Models/driver.models';
import { PagedResult } from '../../Models/trip.models';

// Drivers Monitoring (Admin and Safety Manager only on the backend).
@Service()
export class DriverService {
  private http = inject(HttpClient);

  // Built from environment.apiUrl so the auth interceptor attaches the JWT.
  private readonly apiUrl = environment.apiUrl;

  // Search, risk filter, sorting and paging all happen on the server.
  getDrivers(filter: DriverFilterDto): Observable<PagedResult<DriverResponseDto>> {
    return this.http.get<PagedResult<DriverResponseDto>>(`${this.apiUrl}/users/drivers`, {
      params: this.toParams(filter)
    });
  }

  // Current score and risk level. /api/users/{id} is Admin-only, so we use this one.
  getDriverScore(driverId: number): Observable<DriverScoreResponseDto> {
    return this.http.get<DriverScoreResponseDto>(`${this.apiUrl}/scores/drivers/${driverId}`);
  }

  // Score history of the last 30 days.
  getDriverHistory(driverId: number): Observable<DriverScoreHistoryDto[]> {
    return this.http.get<DriverScoreHistoryDto[]>(`${this.apiUrl}/scores/drivers/${driverId}/history`);
  }

  // Driver: current score, risk level, trip count, and distance for the last 30 days.
  getMyScore(): Observable<DriverScoreResponseDto> {
    return this.http.get<DriverScoreResponseDto>(`${this.apiUrl}/scores/my-score`);
  }

  // Driver: own daily score and risk history for the last 30 days.
  getMyHistory(): Observable<DriverScoreHistoryDto[]> {
    return this.http.get<DriverScoreHistoryDto[]>(`${this.apiUrl}/scores/my-history`);
  }

  // Sends only the values that are set, so empty filters are not applied.
  private toParams(filter: DriverFilterDto): HttpParams {
    let params = new HttpParams();

    for (const [key, value] of Object.entries(filter)) {
      if (value !== undefined && value !== null && value !== '') {
        params = params.set(key, String(value));
      }
    }

    return params;
  }
}
