import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';

import {
  DashboardKpisDto,
  DriverScorecardDto,
  FleetScoreHistoryDto,
  EventsByTypeDto
} from '../../Models/dashboard.models';

@Injectable({
  providedIn: 'root'
})
export class DashboardService {
  private readonly http = inject(HttpClient);

  private readonly baseUrl =
    `${environment.apiUrl}/dashboard`;

  getAdminKpis(): Observable<DashboardKpisDto> {
    return this.http.get<DashboardKpisDto>(
      `${this.baseUrl}/admin/kpis`
    );
  }

  getDriverDashboard(): Observable<DriverScorecardDto> {
    return this.http.get<DriverScorecardDto>(
      `${this.baseUrl}/driver`
    );
  }

  getFleetScoreHistory(
    weeks = 8
  ): Observable<FleetScoreHistoryDto[]> {
    return this.http.get<FleetScoreHistoryDto[]>(
      `${this.baseUrl}/fleet-score-history`,
      { params: { weeks } }
    );
  }

  getEventsByType(
    days = 30
  ): Observable<EventsByTypeDto[]> {
    return this.http.get<EventsByTypeDto[]>(
      `${this.baseUrl}/events-by-type`,
      { params: { days } }
    );
  }
}