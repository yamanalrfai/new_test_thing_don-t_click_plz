// import { HttpClient, HttpParams } from '@angular/common/http';
// import { Injectable, inject, signal } from '@angular/core';
// import { Observable, tap } from 'rxjs';
// import { NotificationItem } from './notification.model';
// import { environment } from '../../environments/environment.development';

// @Injectable({ providedIn: 'root' })
// export class NotificationService {
//   private http = inject(HttpClient);
//   private baseUrl = `${environment.apiUrl}/notifications`;

//   unreadCount = signal(0);

//   getMine(unreadOnly = false): Observable<NotificationItem[]> {
//     const params = new HttpParams().set('unreadOnly', unreadOnly);
//     return this.http.get<NotificationItem[]>(`${this.baseUrl}/me`, { params });
//   }

//   refreshUnreadCount(): void {
//     this.http
//       .get<{ count: number }>(`${this.baseUrl}/unread-count`)
//       .subscribe(r => this.unreadCount.set(r.count));
//   }

//   markAsRead(id: number): Observable<unknown> {
//     return this.http
//       .put(`${this.baseUrl}/${id}/read`, {})
//       .pipe(tap(() => this.refreshUnreadCount()));
//   }

//   markAllAsRead(): Observable<unknown> {
//     return this.http
//       .put(`${this.baseUrl}/read-all`, {})
//       .pipe(tap(() => this.unreadCount.set(0)));
//   }
// }