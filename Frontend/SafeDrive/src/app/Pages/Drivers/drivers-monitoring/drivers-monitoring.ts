import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize, Subscription } from 'rxjs';

import { AuthService } from '../../../Core/Services/auth';
import { DriverService } from '../../../Core/Services/driver-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { apiErrorMessage } from '../../../Core/Services/trip-service';
import {
  DEFAULT_DRIVER_FILTER,
  DRIVERS_ROUTE_BY_ROLE,
  DriverFilterDto,
  DriverResponseDto,
  DriverSortField,
  RISK_LEVEL_CLASSES,
  RISK_LEVEL_LABELS,
  RiskLevel
} from '../../../Models/driver.models';
import { PAGE_SIZE_OPTIONS } from '../../../Models/trip.models';

// Admin and Safety Manager: drivers with their score and risk level
// (GET /api/users/drivers). Score and risk level come from the API only.
@Component({
  selector: 'app-drivers-monitoring',
  standalone: true,
  imports: [DecimalPipe, ReactiveFormsModule, RouterLink],
  templateUrl: './drivers-monitoring.html',
  styleUrl: './drivers-monitoring.css'
})
export class DriversMonitoring implements OnInit, OnDestroy {
  private readonly driverService = inject(DriverService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);

  // The query sent to the server. Search, filter, sort and paging happen there.
  readonly filter = signal<DriverFilterDto>({ ...DEFAULT_DRIVER_FILTER });

  readonly drivers = signal<DriverResponseDto[]>([]);
  readonly totalCount = signal(0);
  readonly totalPages = signal(0);
  readonly loading = signal(false);
  readonly errorMessage = signal('');

  readonly riskLevels = [RiskLevel.Low, RiskLevel.Medium, RiskLevel.High, RiskLevel.NoData];
  readonly riskLabels = RISK_LEVEL_LABELS;
  readonly riskClasses = RISK_LEVEL_CLASSES;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;

  readonly form = this.fb.group({
    searchTerm: [''],
    riskLevel: [null as RiskLevel | null]
  });

  private request?: Subscription;

  ngOnInit(): void {
    this.loadDrivers();
  }

  ngOnDestroy(): void {
    this.request?.unsubscribe();
  }

  // /admin/drivers or /safety/drivers, used for the "View" links.
  get baseUrl(): string {
    const role = this.auth.role();
    return (role && DRIVERS_ROUTE_BY_ROLE[role]) || '/login';
  }

  onSearch(): void {
    const { searchTerm, riskLevel } = this.form.getRawValue();

    this.filter.update(f => ({
      ...f,
      searchTerm: searchTerm?.trim() || undefined,
      riskLevel: riskLevel ?? undefined,
      pageNumber: 1
    }));
    this.loadDrivers();
  }

  onReset(): void {
    this.form.reset({ searchTerm: '', riskLevel: null });
    this.filter.update(f => ({ ...DEFAULT_DRIVER_FILTER, pageSize: f.pageSize }));
    this.loadDrivers();
  }

  // Clicking the active column flips the direction.
  // A new column starts A→Z for names and highest first for scores.
  onSort(field: DriverSortField): void {
    const current = this.filter();
    const direction =
      field === current.sortBy
        ? (current.sortDirection === 'asc' ? 'desc' : 'asc')
        : (field === 'FullName' ? 'asc' : 'desc');

    this.filter.set({ ...current, sortBy: field, sortDirection: direction, pageNumber: 1 });
    this.loadDrivers();
  }

  sortIcon(field: DriverSortField): string {
    const { sortBy, sortDirection } = this.filter();
    if (field !== sortBy) return '↕';
    return sortDirection === 'asc' ? '↑' : '↓';
  }

  goToPage(pageNumber: number): void {
    if (pageNumber < 1 || pageNumber > this.totalPages()) return;

    this.filter.update(f => ({ ...f, pageNumber }));
    this.loadDrivers();
  }

  onPageSize(value: string): void {
    this.filter.update(f => ({ ...f, pageSize: Number(value), pageNumber: 1 }));
    this.loadDrivers();
  }

  private loadDrivers(): void {
    // Cancel the previous request so an old response cannot replace a newer one.
    this.request?.unsubscribe();
    this.loading.set(true);
    this.errorMessage.set('');

    this.request = this.driverService.getDrivers(this.filter())
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: result => {
          this.drivers.set(result.items);
          this.totalCount.set(result.totalCount);
          this.totalPages.set(result.totalPages);
        },
        error: (error: HttpErrorResponse) => {
          this.drivers.set([]);
          this.totalCount.set(0);
          this.totalPages.set(0);

          const message = apiErrorMessage(error, 'Unable to load drivers.');
          this.errorMessage.set(message);

          // 401, 403 and 5xx already show a toast from the error interceptor.
          if ([400, 404, 409].includes(error.status)) {
            this.toast.error(message);
          }
        }
      });
  }
}
