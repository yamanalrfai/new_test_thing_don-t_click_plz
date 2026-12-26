import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { finalize, Subscription } from 'rxjs';

import { AuthService } from '../../../Core/Services/auth';
import { apiErrorMessage, TripService } from '../../../Core/Services/trip-service';
import { ToastService } from '../../../Core/Services/toast-service';
import {
  DEFAULT_TRIP_FILTER,
  DriverOption,
  TripFilterDto,
  TripFilterValues,
  TripResponseDto,
  VehicleOption,
  TRIPS_ROUTE_BY_ROLE
} from '../../../Models/trip.models';
import { TripFilters } from '../../../Shared/Components/trip-filters/trip-filters';
import { TripSortChange, TripsTable } from '../../../Shared/Components/trips-table/trips-table';

// Admin and Safety Manager: every trip in the fleet (GET /api/Trips).
@Component({
  selector: 'app-trips-management',
  standalone: true,
  imports: [TripFilters, TripsTable],
  templateUrl: './trips-management.html',
  styleUrl: './trips-management.css'
})
export class TripsManagement implements OnInit, OnDestroy {
  private readonly tripService = inject(TripService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  readonly auth = inject(AuthService);

  // Set when the page is opened from Driver Details (/admin/trips?driverId=5).
  readonly initialDriverId = Number(this.route.snapshot.queryParamMap.get('driverId')) || undefined;

  readonly tripsRoutes = TRIPS_ROUTE_BY_ROLE;

  // The query sent to the server. Filtering, sorting and paging all happen there.
  readonly filter = signal<TripFilterDto>({ ...DEFAULT_TRIP_FILTER });

  readonly trips = signal<TripResponseDto[]>([]);
  readonly totalCount = signal(0);
  readonly totalPages = signal(0);
  readonly loading = signal(false);
  readonly errorMessage = signal('');

  readonly drivers = signal<DriverOption[]>([]);
  readonly vehicles = signal<VehicleOption[]>([]);

  private request?: Subscription;

  ngOnInit(): void {
    if (this.initialDriverId) {
      this.filter.update(f => ({ ...f, driverId: this.initialDriverId }));
    }

    this.loadDropdowns();
    this.loadTrips();
  }

  ngOnDestroy(): void {
    this.request?.unsubscribe();
  }

  onFiltersApplied(values: TripFilterValues): void {
    // Keep sorting and page size, replace the filters, go back to page 1.
    const { sortBy, sortDirection, pageSize } = this.filter();
    this.filter.set({ ...values, sortBy, sortDirection, pageSize, pageNumber: 1 });
    this.loadTrips();
  }

  onSortChange(sort: TripSortChange): void {
    this.filter.update(f => ({ ...f, ...sort, pageNumber: 1 }));
    this.loadTrips();
  }

  onPageChange(pageNumber: number): void {
    this.filter.update(f => ({ ...f, pageNumber }));
    this.loadTrips();
  }

  onPageSizeChange(pageSize: number): void {
    this.filter.update(f => ({ ...f, pageSize, pageNumber: 1 }));
    this.loadTrips();
  }

  private loadTrips(): void {
    // Cancel the previous request so an old response cannot replace a newer one.
    this.request?.unsubscribe();
    this.loading.set(true);
    this.errorMessage.set('');

    this.request = this.tripService.getTrips(this.filter())
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: result => {
          this.trips.set(result.items);
          this.totalCount.set(result.totalCount);
          this.totalPages.set(result.totalPages);
        },
        error: (error: HttpErrorResponse) => {
          this.trips.set([]);
          this.totalCount.set(0);
          this.totalPages.set(0);

          const message = apiErrorMessage(error, 'Unable to load trips.');
          this.errorMessage.set(message);

          // 401, 403 and 5xx already show a toast from the error interceptor.
          if ([400, 404, 409].includes(error.status)) {
            this.toast.error(message);
          }
        }
      });
  }

  private loadDropdowns(): void {
    this.tripService.getDriverOptions()
      .subscribe(drivers => this.drivers.set(drivers));

    // /api/vehicles is Admin-only, so Safety Managers do not get a vehicle filter.
    if (this.auth.isAdmin()) {
      this.tripService.getVehicleOptions()
        .subscribe(vehicles => this.vehicles.set(vehicles));
    }
  }
}
