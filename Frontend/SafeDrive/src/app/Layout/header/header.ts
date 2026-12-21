
import {
  Component,
  EventEmitter,
  Input,
  Output
} from '@angular/core';

import type { SafeDriveRole } from '../sidebar/sidebar';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './header.html',
  styleUrl: './header.css'
})
export class Header {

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
    this.profileClick.emit();
  }

  signOut(): void {
    this.dropdownOpen = false;
    this.logout.emit();
  }
}
