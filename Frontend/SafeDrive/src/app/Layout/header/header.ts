
import { isPlatformBrowser } from '@angular/common';
import {
  Component,
  DestroyRef,
  ElementRef,
  EventEmitter,
  HostListener,
  Input,
  OnInit,
  Output,
  PLATFORM_ID,
  inject,
  signal,
  viewChild
} from '@angular/core';

import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NotificationBell } from '../../features/notifications/notification-bell/notification-bell';
import type { SafeDriveRole } from '../sidebar/sidebar';
import { NotificationService } from '../../Core/Services/notification.service';
import { NotificationItem } from '../../Models/notification.model';

interface NotificationView {
  id: number;
  title: string;
  message: string;
  isRead: boolean;
}

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [RouterLink, NotificationBell],
  templateUrl: './header.html',
  styleUrl: './header.css'
})
export class Header implements OnInit {

  private readonly notificationService = inject(NotificationService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly platformId = inject(PLATFORM_ID);

  private readonly notificationWrapper =
    viewChild<ElementRef<HTMLElement>>('notificationWrapper');

  @Input() role: SafeDriveRole = 'Driver';
  @Input() userName = 'Admin';

  @Input() section = 'Dashboard';
  @Input() pageTitle = 'Admin Overview';
  @Input() notificationCount = 0;

  @Output() menuToggle = new EventEmitter<void>();
  @Output() search = new EventEmitter<string>();
  @Output() notificationsClick = new EventEmitter<void>();
  @Output() profileClick = new EventEmitter<void>();
  @Output() logout = new EventEmitter<void>();

  dropdownOpen = false;

  readonly notificationsOpen = signal(false);
  readonly notificationsLoading = signal(false);
  readonly notificationsSaving = signal(false);
  readonly notificationsError = signal('');

  readonly notifications = signal<NotificationView[]>([]);

  readonly unreadCount = this.notificationService.unreadCount;

  ngOnInit(): void {
    if (isPlatformBrowser(this.platformId)) {
      this.notificationService.refreshUnreadCount();
    }
  }

  toggleNotifications(): void {
    const open = !this.notificationsOpen();

    this.notificationsOpen.set(open);
    this.dropdownOpen = false;

    if (open) {
      this.loadNotifications();
    }
  }

  loadNotifications(): void {
    this.notificationsLoading.set(true);
    this.notificationsError.set('');

    this.notificationService.getMine()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: items => {
          this.notifications.set(
            items.map(item => this.toNotificationView(item))
          );
          this.notificationsLoading.set(false);
        },
        error: () => {
          this.notificationsError.set(
            'Unable to load notifications.'
          );
          this.notificationsLoading.set(false);
        }
      });
  }

  markAsRead(item: NotificationView): void {
    if (item.isRead || this.notificationsSaving()) return;
    if (!Number.isFinite(item.id)) return;

    this.notificationsSaving.set(true);
    this.notificationsError.set('');

    this.notificationService.markAsRead(item.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.notifications.update(items =>
            items.map(n =>
              n.id === item.id ? { ...n, isRead: true } : n
            )
          );
          this.notificationsSaving.set(false);
        },
        error: () => {
          this.notificationsError.set(
            'Could not mark notification as read.'
          );
          this.notificationsSaving.set(false);
        }
      });
  }

  markAllAsRead(): void {
    if (this.notificationsSaving()) return;

    this.notificationsSaving.set(true);
    this.notificationsError.set('');

    this.notificationService.markAllAsRead()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.notifications.update(items =>
            items.map(item => ({ ...item, isRead: true }))
          );
          this.notificationsSaving.set(false);
        },
        error: () => {
          this.notificationsError.set(
            'Could not update notifications.'
          );
          this.notificationsSaving.set(false);
        }
      });
  }

  private toNotificationView(item: NotificationItem): NotificationView {
    const data = item as unknown as Record<string, unknown>;

    const title = data['title'] ?? data['subject'];
    const message =
      data['message'] ?? data['body'] ?? data['content'] ?? data['text'];

    return {
      id: Number(data['id'] ?? data['notificationId']),
      title: typeof title === 'string' ? title : 'Notification',
      message: typeof message === 'string' ? message : '',
      isRead:
        data['isRead'] === true ||
        data['read'] === true ||
        data['readAt'] != null
    };
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    const wrapper = this.notificationWrapper()?.nativeElement;

    if (
      this.notificationsOpen() &&
      wrapper &&
      !wrapper.contains(event.target as Node)
    ) {
      this.notificationsOpen.set(false);
    }
  }

  @HostListener('document:keydown.escape')
  closeNotifications(): void {
    this.notificationsOpen.set(false);
  }

  get roleLabel(): string {
    switch (this.role) {
      case 'Admin':
        return 'Director';
      case 'SafetyManager':
        return 'Safety Manager';
      case 'Driver':
        return 'Driver';
    }
  }

  get initials(): string {
    return this.userName
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map(word => word[0]?.toUpperCase() ?? '')
      .join('');
  }

  openProfile(): void {
    this.dropdownOpen = false;
    this.notificationsOpen.set(false);
    this.profileClick.emit();
  }

  signOut(): void {
    this.dropdownOpen = false;
    this.notificationsOpen.set(false);
    this.logout.emit();
  }
}
