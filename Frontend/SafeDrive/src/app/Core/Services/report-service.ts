import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import {
  DriverScorecardReportDto,
  ReportFormat,
  ScorecardFilter
} from '../../Models/report.models';

@Service()
export class ReportService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/reports/drivers`;

  getScorecard(filter: ScorecardFilter): Observable<DriverScorecardReportDto> {
    return this.http.get<DriverScorecardReportDto>(
      `${this.baseUrl}/${filter.driverId}/scorecard`,
      { params: this.toParams(filter) }
    );
  }

  exportScorecard(filter: ScorecardFilter, format: ReportFormat): Observable<Blob> {
    return this.http.get(
      `${this.baseUrl}/${filter.driverId}/scorecard/${format}`,
      { params: this.toParams(filter), responseType: 'blob' }
    );
  }

  // The backend needs UTC dates. Midnight on the last day includes that whole day.
  private toParams(filter: ScorecardFilter): HttpParams {
    return new HttpParams()
      .set('fromDate', `${filter.fromDate}T00:00:00Z`)
      .set('toDate', `${filter.toDate}T00:00:00Z`);
  }
}
