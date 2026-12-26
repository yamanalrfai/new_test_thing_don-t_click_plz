import { Component, EventEmitter, inject, Input, Output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import {
  DriverOption,
  TRIP_STATUS_LABELS,
  TripFilterValues,
  TripStatus,
  VehicleOption
} from '../../../Models/trip.models';

@Component({
  selector: 'app-trip-filters',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './trip-filters.html',
  styleUrl: './trip-filters.css'
})
export class TripFilters {
  private readonly fb = inject(FormBuilder);

  @Input() showDriver = false;
  @Input() showVehicle = false;
  @Input() drivers: DriverOption[] = [];
  @Input() vehicles: VehicleOption[] = [];

  // Pre-selects a driver, e.g. when opened from Driver Details (?driverId=5).
  @Input() set initialDriverId(driverId: number | undefined) {
    if (driverId) this.form.patchValue({ driverId });
  }

  @Output() apply = new EventEmitter<TripFilterValues>();

  readonly formError = signal('');

  readonly statuses = [TripStatus.InProgress, TripStatus.Completed];
  readonly statusLabels = TRIP_STATUS_LABELS;

  form = this.fb.group({
    driverId: [null as number | null],
    vehicleId: [null as number | null],
    fromDate: [''],
    toDate: [''],
    minScore: [null as number | null, [Validators.min(0), Validators.max(100)]],
    maxScore: [null as number | null, [Validators.min(0), Validators.max(100)]],
    status: [null as TripStatus | null]
  });

  onApply(): void {
    this.formError.set('');
    const v = this.form.getRawValue();

    // Same rules as TripFilterDtoValidator, checked here to avoid a 400.
    if (this.form.invalid) {
      this.formError.set('Scores must be between 0 and 100.');
      return;
    }

    if (v.minScore != null && v.maxScore != null && v.minScore > v.maxScore) {
      this.formError.set('Min score cannot be greater than max score.');
      return;
    }

    if (v.fromDate && v.toDate && v.fromDate > v.toDate) {
      this.formError.set('From date cannot be after To date.');
      return;
    }

    this.apply.emit({
      driverId: v.driverId ?? undefined,
      vehicleId: v.vehicleId ?? undefined,
      fromDate: v.fromDate ? startOfDayUtc(v.fromDate) : undefined,
      toDate: v.toDate ? endOfDayUtc(v.toDate) : undefined,
      minScore: v.minScore ?? undefined,
      maxScore: v.maxScore ?? undefined,
      status: v.status ?? undefined
    });
  }

  onReset(): void {
    this.form.reset();
    this.formError.set('');
    this.apply.emit({});
  }
}

// "2026-12-24" -> start of that day in the user's time zone, sent as UTC.
function startOfDayUtc(date: string): string {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(year, month - 1, day, 0, 0, 0, 0).toISOString();
}

// The backend filters with StartedAt <= ToDate, so we send the END of the
// selected day. Otherwise trips on the last day would be excluded.
function endOfDayUtc(date: string): string {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(year, month - 1, day, 23, 59, 59, 999).toISOString();
}
