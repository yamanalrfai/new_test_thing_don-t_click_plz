import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators
} from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { apiErrorMessage, TripService } from '../../../Core/Services/trip-service';
import { ToastService } from '../../../Core/Services/toast-service';
import {
  MAX_TRIP_DISTANCE_KM,
  TripResponseDto,
  VehicleOption
} from '../../../Models/trip.models';
import { DriverSimulationService } from
  '../../../Core/Services/driver-simulation';

// Backend rule: DistanceKm must be greater than 0 (Validators.min allows 0).
function greaterThanZero(control: AbstractControl): ValidationErrors | null {
  const value = control.value;
  return value !== null && value !== '' && value <= 0 ? { greaterThanZero: true } : null;
}

// Driver page with three states:
//  1. no active trip -> pick a vehicle and start a trip
//  2. active trip    -> enter the distance and end it
//  3. trip finished  -> show the result returned by the API
@Component({
  selector: 'app-start-end-trip',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, DatePipe, DecimalPipe],
  templateUrl: './start-end-trip.html',
  styleUrl: './start-end-trip.css'
})
export class StartEndTrip implements OnInit {
  private readonly driverSimulation =
  inject(DriverSimulationService);

readonly scenarios = signal<string[]>([]);
readonly selectedScenario = signal('');
readonly scenariosLoading = signal(false);
  private readonly fb = inject(FormBuilder);
  private readonly tripService = inject(TripService);
  private readonly toast = inject(ToastService);

  readonly maxDistance = MAX_TRIP_DISTANCE_KM;

  readonly loading = signal(true);        // checking for an active trip
  readonly submitting = signal(false);    // start/end request running
  readonly errorMessage = signal('');

  readonly activeTrip = signal<TripResponseDto | null>(null);
  readonly finishedTrip = signal<TripResponseDto | null>(null);
  readonly vehicles = signal<VehicleOption[]>([]);

  startForm = this.fb.group({
    vehicleId: [null as number | null, Validators.required]
  });

  endForm = this.fb.group({
    distanceKm: [null as number | null, [
      Validators.required,
      greaterThanZero,
      Validators.max(MAX_TRIP_DISTANCE_KM)
    ]]
  });
  loadScenarios(): void {
  this.scenariosLoading.set(true);

  this.driverSimulation.getScenarios().subscribe({
    next: scenarios => {
      this.scenarios.set(scenarios);
      this.scenariosLoading.set(false);
    },
    error: (error: HttpErrorResponse) => {
      this.scenariosLoading.set(false);
      this.scenarios.set([]);
      console.error('Unable to load driving scenarios:', error);
    }
  });
}

  get distance() {
    return this.endForm.controls.distanceKm;
  }

  ngOnInit(): void {
    this.checkActiveTrip();
    this.loadScenarios();
  }

  // Shows the active trip if there is one, otherwise loads the vehicles.
  checkActiveTrip(): void {
    this.loading.set(true);

    this.tripService.getActiveTrip()
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: trip => {
          this.activeTrip.set(trip);
          if (!trip) this.loadVehicles();
        },
        error: (error: HttpErrorResponse) =>
          this.errorMessage.set(apiErrorMessage(error, 'Unable to check your current trip.'))
      });
  }

  
startTrip(): void {
  if (this.submitting()) return;

  if (this.startForm.invalid) {
    this.startForm.markAllAsTouched();
    return;
  }

  const vehicleId = this.startForm.getRawValue().vehicleId!;
  const scenario = this.selectedScenario() || undefined;

  this.submitting.set(true);
  this.errorMessage.set('');

  this.tripService.startTrip(vehicleId, scenario)
    .pipe(finalize(() => this.submitting.set(false)))
    .subscribe({
      next: trip => {
        this.activeTrip.set(trip);

        this.startForm.reset();
        this.selectedScenario.set('');

        this.toast.success(
          scenario
            ? 'Trip started! Driving simulation is running.'
            : 'Your trip has started. Drive safely!'
        );
      },
      error: (error: HttpErrorResponse) => {
        this.showError(error, 'Unable to start the trip.');

        if (error.status === 409) {
          this.checkActiveTrip();
        }
      }
    });
}


  endTrip(): void {
    const trip = this.activeTrip();
    if (!trip || this.submitting()) return; // prevents double submit

    if (this.endForm.invalid) {
      this.endForm.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set('');

    this.tripService.endTrip(trip.id, this.distance.value!)
      .pipe(finalize(() => this.submitting.set(false)))
      .subscribe({
        next: result => {
          // The score shown comes from this API response, not from Angular.
          this.finishedTrip.set(result);
          this.activeTrip.set(null);
          this.endForm.reset();
          this.toast.success('Your trip has ended.');
        },
        error: (error: HttpErrorResponse) => {
          this.showError(error, 'Unable to end the trip.');

          // 409: the trip is no longer in progress, so reload the real state.
          if (error.status === 409) this.checkActiveTrip();
        }
      });
  }

  startAnotherTrip(): void {
    this.finishedTrip.set(null);
    this.errorMessage.set('');
    this.loadVehicles();
  }

  private loadVehicles(): void {
    this.tripService.getAvailableVehicles().subscribe({
      next: vehicles => this.vehicles.set(vehicles),
      error: (error: HttpErrorResponse) =>
        this.errorMessage.set(apiErrorMessage(error, 'Unable to load vehicles.'))
    });
  }

  // Shows the backend ProblemDetails message on the page.
  // 401, 403 and 5xx also get a toast from the error interceptor.
  private showError(error: HttpErrorResponse, fallback: string): void {
    const message = apiErrorMessage(error, fallback);
    this.errorMessage.set(message);

    if ([400, 404, 409].includes(error.status)) {
      this.toast.error(message);
    }
  }
}
