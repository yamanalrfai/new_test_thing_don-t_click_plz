import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { DashboardKpis, EventsByTypePoint, FleetScorePoint } from '../../Models/dashboard.model';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private http = inject(HttpClient);
  private base = `${environment.apiUrl}/dashboard`;

  getKpis(role: 'Admin' | 'SafetyManager'): Observable<DashboardKpis> {
    const path = role === 'Admin' ? 'admin' : 'safety-manager';
    return this.http.get<DashboardKpis>(`${this.base}/${path}/kpis`);
  }

  getFleetScoreHistory(weeks = 8): Observable<FleetScorePoint[]> {
    const params = new HttpParams().set('weeks', weeks);
    return this.http.get<FleetScorePoint[]>(`${this.base}/fleet-score-history`, { params });
  }

  getEventsByType(days = 30): Observable<EventsByTypePoint[]> {
    const params = new HttpParams().set('days', days).set('includeDismissed', false);
    return this.http.get<EventsByTypePoint[]>(`${this.base}/events-by-type`, { params });
  }
}