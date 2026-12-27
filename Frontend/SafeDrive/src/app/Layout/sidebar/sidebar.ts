
import { Component, EventEmitter, Input, Output } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

export type SafeDriveRole = 'Admin' | 'SafetyManager' | 'Driver';

interface SidebarItem {
  label: string;
  route: string;
  icon: string;
}

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './sidebar.html',
  styleUrl: './sidebar.css'
})
export class Sidebar {

  @Input() role: SafeDriveRole = 'SafetyManager';
  @Input() userName = 'Safety Manager';
  @Input() mobileOpen = false;

  @Output() closeMobile = new EventEmitter<void>();

  readonly icons: Record<string, string> = {
    dashboard: 'M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z',
    users: 'M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2 M9 11a4 4 0 1 0 0-8a4 4 0 0 0 0 8 M17 11a4 4 0 0 0-1-7.87 M22 21v-2a4 4 0 0 0-3-3.87',
    car: 'M5 17h14l1-6-3-5H7l-3 5 1 6z M5 17v2 M19 17v2 M5 12h14 M8 14h1 M15 14h1',
    trip: 'M4 6a2 2 0 1 0 0 4a2 2 0 0 0 0-4 M20 14a2 2 0 1 0 0 4a2 2 0 0 0 0-4 M6 8h8a5 5 0 0 1 5 5v1 M4 10v8',
    events: 'M12 3l10 18H2L12 3z M12 9v5 M12 17h.01',
    rules: 'M5 4h14v16H5z M9 8h6 M9 12h6 M9 16h3',
    live: 'M2 12h3l3-6 4 12 3-6h7',
    reports: 'M4 20V10 M10 20V4 M16 20v-8 M22 20V7',
    audit: 'M12 3a9 9 0 1 0 9 9 M12 7v5l4 2 M12 2v3',
    mission: 'M4 13l5-5 4 4 7-7 M16 5h4v4 M4 20l4-5',
    map: 'M3 6l6-3 6 3 6-3v15l-6 3-6-3-6 3z M9 3v15 M15 6v15',
    review: 'M4 4h16v16H4z M8 11l3 3 5-5',
    dispute: 'M4 5h16v12H9l-5 4V5z M8 9h8 M8 13h5',
    coaching: 'M4 20v-3a4 4 0 0 1 4-4h8a4 4 0 0 1 4 4v3 M12 10a4 4 0 1 0 0-8a4 4 0 0 0 0 8',
    trophy: 'M8 3h8v7a4 4 0 0 1-8 0V3z M8 5H4v3a4 4 0 0 0 4 4 M16 5h4v3a4 4 0 0 1-4 4 M12 14v4 M8 21h8 M10 18h4v3',
    badge: 'M12 2l3 6 7 1-5 5 1 8-6-4-6 4 1-8-5-5 7-1z',
    settings: 'M12 8a4 4 0 1 0 0 8a4 4 0 0 0 0-8 M12 2v3 M12 19v3 M2 12h3 M19 12h3 M5 5l2 2 M17 17l2 2 M19 5l-2 2 M7 17l-2 2',
    logout: 'M10 17l5-5-5-5 M15 12H3 M12 3h7a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2h-7'
  };

  readonly menu: Record<SafeDriveRole, SidebarItem[]> = {
    Admin: [
      { label: 'Admin Dashboard', route: '/admin/dashboard', icon: 'dashboard' },
      { label: 'Users', route: '/admin/users', icon: 'users' },
      { label: 'Drivers Monitoring', route: '/admin/drivers', icon: 'users' },
      { label: 'Vehicles', route: '/admin/vehicles', icon: 'car' },
      { label: 'Trips', route: '/admin/trips', icon: 'trip' },
      { label: 'Events', route: '/admin/events', icon: 'events' },
      { label: 'Disputes', route: '/admin/disputes', icon: 'dispute' },
      { label: 'Coaching', route: '/admin/coaching', icon: 'coaching' },
      { label: 'Score Rules', route: '/admin/score-rules', icon: 'rules' },
      { label: 'Live Monitoring', route: '/admin/live-monitoring', icon: 'live' },
      { label: 'Reports', route: '/admin/reports', icon: 'reports' },
      { label: 'Audit Log', route: '/admin/audit-log', icon: 'audit' },
      { label: 'My Settings', route: '/profile', icon: 'settings' }
    ],

    SafetyManager: [
      { label: 'Safety Manager Dashboard', route: '/safety/dashboard', icon: 'dashboard' },
      { label: 'Live Map', route: '/safety/live-monitoring', icon: 'map' },
      { label: 'Event Review', route: '/safety/event-review', icon: 'review' },
      { label: 'Disputes', route: '/safety/disputes', icon: 'dispute' },
      { label: 'Drivers Monitoring', route: '/safety/drivers', icon: 'users' },
      { label: 'Trips', route: '/safety/trips', icon: 'trip' },
      { label: 'Coaching', route: '/safety/coaching', icon: 'coaching' },
      { label: 'Reports', route: '/safety/reports', icon: 'reports' },
      { label: 'Leaderboard', route: '/safety/leaderboard', icon: 'trophy' },
      { label: 'My Settings', route: '/profile', icon: 'settings' }
    ],

    Driver: [
      { label: 'Driver Dashboard', route: '/driver/dashboard', icon: 'dashboard' },
      { label: 'My Trips', route: '/driver/trips', icon: 'trip' },
      { label: 'Start / End Trip', route: '/driver/start-trip', icon: 'car' },
      { label: 'Driving Events', route: '/driver/events', icon: 'events' },
      { label: 'Disputes', route: '/driver/disputes', icon: 'dispute' },
      { label: 'Score & Performance', route: '/driver/score', icon: 'reports' },
      { label: 'Coaching', route: '/driver/coaching', icon: 'coaching' },
      { label: 'My Badges', route: '/driver/my-badges', icon: 'badge' },
      { label: 'Leaderboard', route: '/driver/leaderboard', icon: 'trophy' },
      { label: 'My Settings', route: '/profile', icon: 'settings' }
    ]
  };

  isDashboardRoute(route: string): boolean {
    return route.endsWith('/dashboard');
  }

  get items(): SidebarItem[] {
    return this.menu[this.role];
  }

  get roleLabel(): string {
    return this.role === 'SafetyManager'
      ? 'Safety Manager'
      : this.role === 'Admin'
        ? 'Director'
        : 'Driver';
  }

  get initials(): string {
    return this.userName
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map(word => word[0]?.toUpperCase() ?? '')
      .join('');
  }
}
