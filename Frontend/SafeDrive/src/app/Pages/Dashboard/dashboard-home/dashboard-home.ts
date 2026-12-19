import { Component, inject } from '@angular/core';

import {
  AuthService
} from '../../../Core/Services/auth';

@Component({
  selector: 'app-dashboard-home',
  standalone: true,
  templateUrl: './dashboard-home.html',
  styleUrl: './dashboard-home.css'
})
export class DashboardHome {
  readonly auth = inject(AuthService);
}