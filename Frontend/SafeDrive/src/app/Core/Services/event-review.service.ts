
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { DrivingEvent } from '../../Models/event-review.model';

@Injectable({ providedIn: 'root' })
export class EventReviewService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiUrl;

  getDisputes(): Observable<DrivingEvent[]> {
    return this.http.get<DrivingEvent[]>(
      `${this.baseUrl}/driving-events/disputes`
    );
  }

  markReviewed(id: number): Observable<DrivingEvent> {
    return this.http.post<DrivingEvent>(
      `${this.baseUrl}/DrivingEventReview/${id}/mark-reviewed`,
      {}
    );
  }

  accept(id: number): Observable<DrivingEvent> {
    return this.http.post<DrivingEvent>(
      `${this.baseUrl}/DrivingEventReview/${id}/accept`,
      {}
    );
  }

  dismiss(id: number, note: string): Observable<DrivingEvent> {
    return this.http.post<DrivingEvent>(
      `${this.baseUrl}/DrivingEventReview/${id}/dismiss`,
      { note }
    );
  }
}
