
import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuditFilter, AuditLogEntry } from '../../Models/audit-log.model';
import { PagedResult } from '../../Models/coaching.models';

@Injectable({ providedIn: 'root' })
export class AuditLogService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/audit-logs`;

  getLogs(f: AuditFilter): Observable<PagedResult<AuditLogEntry>> {
    let params = new HttpParams()
      .set('pageNumber', f.pageNumber)
      .set('pageSize', f.pageSize);

    if (f.userId) params = params.set('userId', f.userId);
    if (f.action) params = params.set('action', f.action);
    if (f.fromDate) params = params.set('fromDate', f.fromDate);
    if (f.toDate) params = params.set('toDate', f.toDate);

    return this.http.get<PagedResult<AuditLogEntry>>(
      this.url,
      { params }
    );
  }
}
