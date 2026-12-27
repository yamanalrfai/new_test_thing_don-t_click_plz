import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { NotificationItem } from '../../../Models/notification.model';
import { NotificationService } from '../../../Core/Services/notification.service';

@Component({
  selector: 'app-notification-list',
  imports: [DatePipe],
  templateUrl: './notification-list.html',
  styleUrl: './notification-list.css',
})
export class NotificationList implements OnInit {
  private service = inject(NotificationService);

items = signal<NotificationItem[]>([]) ;
 unreadOnly = signal(false);

  ngOnInit(): void {
    this.load();
this.service.refreshUnreadCount();  }

  load(): void {
    this.service.getMine(this.unreadOnly()).subscribe(list => this.items.set(list));
  }

  toggleUnreadOnly(): void {
    this.unreadOnly.update(v => !v);
    this.load();
  }

  markAsRead(n: NotificationItem): void {
    if (n.isRead) return;
    this.service.markAsRead(n.id).subscribe(() => this.load());
  }

  markAllAsRead(): void {
    this.service.markAllAsRead().subscribe(() => this.load());
  }
}