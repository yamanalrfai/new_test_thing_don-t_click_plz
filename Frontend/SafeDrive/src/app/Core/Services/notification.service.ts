
import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';

import { environment } from '../../../environments/environment';
import { NotificationItem } from '../../Models/notification.model';

@Injectable({ providedIn: 'root' })
export class NotificationService {

  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/notifications`;

  unreadCount = signal(0);

  getMine(unreadOnly = false): Observable<NotificationItem[]> {
    const params = new HttpParams()
      .set('unreadOnly', unreadOnly);

    return this.http.get<NotificationItem[]>(
      this.baseUrl,
      { params }
    );
  }

  refreshUnreadCount(): void {
    this.http.get<{ count: number }>(
      `${this.baseUrl}/unread-count`
    ).subscribe({
      next: response => {
        this.unreadCount.set(response.count);
      },
      error: error => {
        console.error('Failed to load unread count:', error);
      }
    });
  }

  markAsRead(id: number): Observable<unknown> {
    return this.http.put(
      `${this.baseUrl}/${id}/read`,
      {}
    ).pipe(
      tap(() => this.refreshUnreadCount())
    );
  }

  markAllAsRead(): Observable<unknown> {
    return this.http.post(
      `${this.baseUrl}/read-all`,
      {}
    ).pipe(
      tap(() => this.unreadCount.set(0))
    );
  }
}
