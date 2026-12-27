import { DatePipe } from "@angular/common";
import { Component, ElementRef, HostListener, inject, OnDestroy, OnInit, signal } from "@angular/core";
import { NotificationService } from "../../../Core/Services/notification.service";
import { NotificationItem } from "../../../Models/notification.model";
import { Router, RouterLink } from '@angular/router';

@Component({
  selector: 'app-notification-bell',
  standalone: true,
  imports: [DatePipe, RouterLink],
  templateUrl: './notification-bell.html',
  styleUrl: './notification-bell.css',
})
export class NotificationBell implements OnInit, OnDestroy {

  service = inject(NotificationService);
  private router = inject(Router);
  private host = inject(ElementRef);

  open = signal(false);
  latest = signal<NotificationItem[]>([]);

  private timer?: ReturnType<typeof setInterval>;

  ngOnInit(): void {
    this.service.refreshUnreadCount();

    this.timer = setInterval(() => {
      this.service.refreshUnreadCount();
    }, 60_000);
  }

  ngOnDestroy(): void {
    if (this.timer) {
      clearInterval(this.timer);
    }
  }

  toggle(event: Event): void {
    event.preventDefault();

    this.open.update(v => !v);

    if (this.open()) {
      this.loadLatest();
    }
  }

  private loadLatest(): void {
    this.service.getMine().subscribe(list => {
      this.latest.set(list.slice(0, 6));
    });
  }

  onItemClick(n: NotificationItem): void {
    const go = () => {
      this.open.set(false);

      if (typeof n.link === 'string' && n.link.trim() !== '') {
        this.router.navigateByUrl(n.link);
}
    };

    if (n.isRead) {
      go();
    } else {
      this.service.markAsRead(n.id).subscribe(go);
    }
  }

  markAll(event: Event): void {
    event.preventDefault();

    this.service.markAllAsRead().subscribe(() => {
      this.loadLatest();
    });
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(e: MouseEvent): void {
    if (!this.host.nativeElement.contains(e.target)) {
      this.open.set(false);
    }
  }
}
