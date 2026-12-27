import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
 import { DrivingEvent } from '../../Models/event-review.model';
import { API_URL } from '../api.config';

@Injectable({ providedIn: 'root' })
export class EventReviewService {
  private http = inject(HttpClient);

  getDisputes(): Observable<DrivingEvent[]> {
    return this.http.get<DrivingEvent[]>(`${API_URL}/driving-events/disputes`);
  }

  markReviewed(id: number): Observable<DrivingEvent> {
    return this.http.post<DrivingEvent>(`${API_URL}/DrivingEventReview/${id}/mark-reviewed`, {});
  }

  accept(id: number): Observable<DrivingEvent> {
    return this.http.post<DrivingEvent>(`${API_URL}/DrivingEventReview/${id}/accept`, {});
  }

  dismiss(id: number, note: string): Observable<DrivingEvent> {
    return this.http.post<DrivingEvent>(`${API_URL}/DrivingEventReview/${id}/dismiss`, { note });
  }
}