import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';

import { AuthService } from '../../../Core/Services/auth';
import { DriverService } from '../../../Core/Services/driver-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { apiErrorMessage } from '../../../Core/Services/trip-service';
import {
  DRIVERS_ROUTE_BY_ROLE,
  DriverScoreHistoryDto,
  DriverScoreResponseDto,
  RISK_LEVEL_CLASSES,
  RISK_LEVEL_LABELS
} from '../../../Models/driver.models';
import { TRIPS_ROUTE_BY_ROLE } from '../../../Models/trip.models';

// Admin and Safety Manager: one driver's score, risk level and score history.
// Uses /api/scores/drivers/{id} because /api/users/{id} is Admin-only.
@Component({
  selector: 'app-driver-details',
  standalone: true,
  imports: [DatePipe, DecimalPipe, RouterLink],
  templateUrl: './driver-details.html',
  styleUrl: './driver-details.css'
})
export class DriverDetails implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly driverService = inject(DriverService);
  private readonly toast = inject(ToastService);
  private readonly auth = inject(AuthService);

  readonly driverId = Number(this.route.snapshot.paramMap.get('id'));

  readonly score = signal<DriverScoreResponseDto | null>(null);
  readonly loading = signal(true);
  readonly errorMessage = signal('');

  readonly history = signal<DriverScoreHistoryDto[]>([]);
  readonly historyLoading = signal(true);
  readonly historyError = signal('');

  readonly riskLabels = RISK_LEVEL_LABELS;
  readonly riskClasses = RISK_LEVEL_CLASSES;

  ngOnInit(): void {
    if (!Number.isInteger(this.driverId) || this.driverId <= 0) {
      this.loading.set(false);
      this.historyLoading.set(false);
      this.errorMessage.set('Invalid driver id.');
      return;
    }

    // Two independent requests: if the history fails, the score is still shown.
    this.driverService.getDriverScore(this.driverId).subscribe({
      next: score => {
        this.score.set(score);
        this.loading.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.loading.set(false);
        this.errorMessage.set(this.handleError(error, 'Unable to load this driver.'));
      }
    });

    this.driverService.getDriverHistory(this.driverId).subscribe({
      next: history => {
        this.history.set(history);
        this.historyLoading.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.historyLoading.set(false);
        this.historyError.set(apiErrorMessage(error, 'Unable to load the score history.'));
      }
    });
  }

  get backUrl(): string {
    const role = this.auth.role();
    return (role && DRIVERS_ROUTE_BY_ROLE[role]) || '/login';
  }

  // Trips Management filtered to this driver (/admin/trips?driverId=5).
  get tripsUrl(): string {
    const role = this.auth.role();
    return role ? TRIPS_ROUTE_BY_ROLE[role] : '/login';
  }

  private handleError(error: HttpErrorResponse, fallback: string): string {
    const message = apiErrorMessage(error, fallback);

    // 401, 403 and 5xx already show a toast from the error interceptor.
    if ([400, 404, 409].includes(error.status)) {
      this.toast.error(message);
    }

    return message;
  }
}
