import { Component } from '@angular/core';

export interface NotificationItem {
  id: number;
  userId: number;
  title: string;
  message: string;
  link: string | null;
  isRead: boolean;
  createdAt: string;
}

@Component({
  selector: 'app-notifications',
  imports: [],
  styleUrl: './notifications.css',
  templateUrl: './notifications.html'
})
export class Notifications {}