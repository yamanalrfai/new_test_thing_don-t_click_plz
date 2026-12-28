import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  DestroyRef,
  inject,
  OnInit,
  signal
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Subscription } from 'rxjs';

import { DrivingEventsService } from
  '../../../Core/Services/driving-events';
  import { TripService } from '../../../Core/Services/trip-service';
import { DriverOption } from '../../../Models/trip.models';

import {
  DrivingEventFilterDto,
  DrivingEventResponseDto,
  EVENT_TYPES,
  EVENT_SEVERITIES,
  EVENT_REVIEW_STATUSES
} from '../../../Models/driving-event.models';
import { TableFooter } from '../../../Shared/Components/table-footer/table-footer';

@Component({
  selector: 'app-driving-events',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, TableFooter],
  templateUrl: './driving-events.html',
  styleUrl: './driving-events.css'
})
export class DrivingEvents implements OnInit {
  private readonly service = inject(DrivingEventsService);
  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
private readonly tripService = inject(TripService);

readonly drivers = signal<DriverOption[]>([]);
  private request?: Subscription;

  readonly types = EVENT_TYPES;
  readonly severities = EVENT_SEVERITIES;
  readonly statuses = EVENT_REVIEW_STATUSES;

  readonly events = signal<DrivingEventResponseDto[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly totalCount = signal(0);
  readonly totalPages = signal(0);
  readonly page = signal(1);
  readonly pageSize = signal(10);
  readonly reviewingId = signal<number | null>(null);

  readonly filters = this.fb.nonNullable.group({
    tripId: '',
    driverId: '',
    type: '',
    severity: '',
    reviewStatus: '',
    from: '',
    to: ''
  });

  private activeFilter: DrivingEventFilterDto = {
    pageNumber: 1,
    pageSize: 10
  };

  ngOnInit(): void {
    this.load();
    this.loadDrivers();
  }

  applyFilters(): void {
    const value = this.filters.getRawValue();

    this.page.set(1);

    this.activeFilter = {
      pageNumber: 1,
      pageSize: this.pageSize(),
      tripId: value.tripId ? Number(value.tripId) : undefined,
      driverId: value.driverId ? Number(value.driverId) : undefined,
      type: value.type !== '' ? Number(value.type) : undefined,
      severity: value.severity !== ''
        ? Number(value.severity)
        : undefined,
      reviewStatus: value.reviewStatus !== ''
        ? Number(value.reviewStatus)
        : undefined,
      from: value.from
        ? new Date(`${value.from}T00:00:00`).toISOString()
        : undefined,
      to: value.to
        ? new Date(`${value.to}T23:59:59`).toISOString()
        : undefined
    };

    this.load();
  }

  resetFilters(): void {
    this.filters.reset();
    this.page.set(1);

    this.activeFilter = {
      pageNumber: 1,
      pageSize: this.pageSize()
    };

    this.load();
  }

  changePage(pageNumber: number): void {
    if (
      pageNumber < 1 ||
      pageNumber > this.totalPages() ||
      pageNumber === this.page()
    ) {
      return;
    }

    this.page.set(pageNumber);
    this.activeFilter.pageNumber = pageNumber;
    this.load();
  }

  changePageSize(size: number): void {
    this.pageSize.set(size);
    this.page.set(1);

    this.activeFilter = {
      ...this.activeFilter,
      pageNumber: 1,
      pageSize: size
    };

    this.load();
  }

  load(): void {
    this.request?.unsubscribe();

    this.loading.set(true);
    this.error.set('');

    this.request = this.service.getEvents(this.activeFilter)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: response => {
          this.events.set(response.items);
          this.totalCount.set(response.totalCount);
          this.totalPages.set(response.totalPages);
          this.page.set(response.pageNumber);
          this.loading.set(false);
        },
        error: (err: HttpErrorResponse) => {
          this.loading.set(false);
          this.error.set(
            err.error?.detail ||
            err.error?.message ||
            'Unable to load driving events.'
          );
        }
      });
  }
  loadDrivers(): void {
  this.tripService.getDriverOptions().subscribe({
    next: drivers => {
      this.drivers.set(drivers);
    },
    error: error => {
      console.error('Unable to load drivers:', error);
    }
  });
}

  markReviewed(event: DrivingEventResponseDto): void {
    if (this.reviewingId() !== null) return;

    this.reviewingId.set(event.id);

    this.service.markReviewed(event.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.reviewingId.set(null);
          this.load();
        },
        error: (err: HttpErrorResponse) => {
          this.reviewingId.set(null);
          this.error.set(
            err.error?.detail ||
            'Unable to review this event.'
          );
        }
      });
  }

  typeLabel(value: number | string): string {
    return this.types.find(
      item => item.value === Number(value)
    )?.label ?? String(value);
  }

  severityLabel(value: number | string): string {
    return this.severities.find(
      item => item.value === Number(value)
    )?.label ?? String(value);
  }

  statusLabel(value: number | string): string {
    return this.statuses.find(
      item => item.value === Number(value)
    )?.label ?? String(value);
  }

  locationUrl(event: DrivingEventResponseDto): string {
    return `https://www.openstreetmap.org/?mlat=${event.latitude}&mlon=${event.longitude}#map=15/${event.latitude}/${event.longitude}`;
  }
}