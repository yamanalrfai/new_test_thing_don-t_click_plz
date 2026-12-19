import {
  Component,
  inject
} from '@angular/core';

import {
  Router,
  RouterOutlet
} from '@angular/router';

import {
  AuthService
} from '../../core/auth/auth.service';

import {
  SafeDriveRole
} from '../../core/auth/auth.models';

import { Sidebar } from '../sidebar/sidebar';
import { Header } from '../header/header';
import { Footer } from '../footer/footer';

@Component({
  selector: 'app-dashboard-layout',
  standalone: true,
  imports: [
    RouterOutlet,
    Sidebar,
    Header,
    Footer
  ],
  templateUrl: './dashboard-layout.html',
  styleUrl: './dashboard-layout.css'
})
export class DashboardLayout {
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  sidebarOpen = false;

  get role(): SafeDriveRole {
    return this.auth.user()?.role ?? 'Driver';
  }

  get userName(): string {
    return this.auth.user()?.fullName ?? 'User';
  }

  get section(): string {
    return this.role === 'Admin'
      ? 'Admin'
      : this.role === 'SafetyManager'
        ? 'Safety'
        : 'Driver';
  }

  goToProfile(): void {
    void this.router.navigateByUrl('/profile');
  }

  logout(): void {
    this.auth.logout();
  }
}