import { Component } from '@angular/core';

@Component({
  imports: [],
  selector: 'app-event-review-list',
  styleUrl: './event-review-list.css',
  templateUrl: './event-review-list.html',
})
export class EventReviewList {}
// import { HttpClient } from '@angular/common/http';
// import { Injectable, inject } from '@angular/core';
// import { Observable } from 'rxjs';
// import { environment } from '../../../environments/environment';

// @Injectable({ providedIn: 'root' })
// export class EventReviewService {
//   private http = inject(HttpClient);
//   private apiUrl = environment.apiUrl;

//   getDisputes(): Observable<DrivingEvent[]> {
//     return this.http.get<DrivingEvent[]>(`${this.apiUrl}/driving-events/disputes`);
//   }

//   markReviewed(id: number): Observable<DrivingEvent> {
//     return this.http.post<DrivingEvent>(`${this.apiUrl}/DrivingEventReview/${id}/mark-reviewed`, {});
//   }

//   accept(id: number): Observable<DrivingEvent> {
//     return this.http.post<DrivingEvent>(`${this.apiUrl}/DrivingEventReview/${id}/accept`, {});
//   }

//   dismiss(id: number, note: string): Observable<DrivingEvent> {
//     return this.http.post<DrivingEvent>(`${this.apiUrl}/DrivingEventReview/${id}/dismiss`, { note });
//   }
// }