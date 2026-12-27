export interface NotificationItem {
  id: number;
  userId: number;
  title: string;
  message: string;
  link: string | null;
  isRead: boolean;
  createdAt: string;
}