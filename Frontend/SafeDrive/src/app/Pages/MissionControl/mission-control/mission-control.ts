import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  computed,
  DestroyRef,
  inject,
  OnDestroy,
  OnInit,
  signal
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { Subscription, switchMap, timer } from 'rxjs';

import { MissionControlService } from
  '../../../Core/Services/mission-control';

import {
  SimulationStatus,
  SimulationStatusResponse
} from '../../../Models/simulation.models';

@Component({
  selector: 'app-mission-control',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './mission-control.html',
  styleUrl: './mission-control.css'
})
export class MissionControl implements OnInit, OnDestroy {
  private readonly service = inject(MissionControlService);
  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);

  private polling?: Subscription;

  readonly scenarios = signal<string[]>([]);
  readonly simulation = signal<SimulationStatusResponse | null>(null);
  readonly loadingScenarios = signal(true);
  readonly starting = signal(false);
  readonly cancelling = signal(false);
  readonly error = signal('');

  readonly isActive = computed(() => {
    const status = this.simulation()?.status;

    return status === 'Queued' ||
      status === 'Running' ||
      status === 'Cancelling';
  });

  readonly form = this.fb.nonNullable.group({
    scenario: ['', Validators.required],
    vehicleId: [1, [
      Validators.required,
      Validators.min(1)
    ]]
  });

  ngOnInit(): void {
    this.service.getScenarios()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: scenarios => {
          this.scenarios.set(scenarios);
          this.loadingScenarios.set(false);

          if (scenarios.length > 0) {
            this.form.controls.scenario.setValue(scenarios[0]);
          }
        },
        error: () => {
          this.loadingScenarios.set(false);
          this.error.set('Unable to load simulator scenarios.');
        }
      });
  }

  selectScenario(scenario: string): void {
    if (!this.isActive()) {
      this.form.controls.scenario.setValue(scenario);
    }
  }

  start(): void {
    if (
      this.form.invalid ||
      this.starting() ||
      this.isActive()
    ) {
      this.form.markAllAsTouched();
      return;
    }

    this.starting.set(true);
    this.error.set('');

    this.service.startSimulation(this.form.getRawValue())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: simulation => {
          this.starting.set(false);
          this.simulation.set(simulation);
          this.startPolling(simulation.id);
        },
        error: (err: HttpErrorResponse) => {
          this.starting.set(false);
          this.error.set(this.errorMessage(err));
        }
      });
  }

  cancel(): void {
    const simulation = this.simulation();

    if (!simulation || !this.isActive() || this.cancelling()) {
      return;
    }

    this.cancelling.set(true);
    this.error.set('');

    this.service.cancelSimulation(simulation.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: updated => {
          this.cancelling.set(false);
          this.simulation.set(updated);
        },
        error: (err: HttpErrorResponse) => {
          this.cancelling.set(false);
          this.error.set(this.errorMessage(err));
        }
      });
  }

  private startPolling(id: string): void {
    this.polling?.unsubscribe();

    this.polling = timer(0, 2000)
      .pipe(
        switchMap(() => this.service.getSimulation(id)),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: simulation => {
          this.simulation.set(simulation);

          if (this.isFinished(simulation.status)) {
            this.polling?.unsubscribe();
          }
        },
        error: (err: HttpErrorResponse) => {
          this.polling?.unsubscribe();
          this.error.set(this.errorMessage(err));
        }
      });
  }

  private isFinished(status: SimulationStatus): boolean {
    return status === 'Completed' ||
      status === 'Cancelled' ||
      status === 'Failed';
  }

  scenarioLabel(value: string): string {
    return value.replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  private errorMessage(err: HttpErrorResponse): string {
    return err.error?.detail ||
      err.error?.message ||
      'Mission Control request failed.';
  }

  ngOnDestroy(): void {
    this.polling?.unsubscribe();
  }

  detailRows(
  data: Record<string, unknown> | null
): { label: string; value: string }[] {
  if (!data) return [];

  const rows: { label: string; value: string }[] = [];

  const walk = (label: string, value: unknown): void => {
    if (Array.isArray(value)) {
      if (value.length === 0) {
        rows.push({ label, value: 'None' });
        return;
      }

      value.forEach((item, index) =>
        walk(`${label} ${index + 1}`, item)
      );
      return;
    }

    if (value !== null && typeof value === 'object') {
      Object.entries(value).forEach(([key, nested]) =>
        walk(`${label} ${key}`.trim(), nested)
      );
      return;
    }

    rows.push({
      label: label
        .replace(/([a-z0-9])([A-Z])/g, '$1 $2')
        .replace(/_/g, ' ')
        .trim(),
      value: value == null
        ? '—'
        : typeof value === 'boolean'
          ? (value ? 'Yes' : 'No')
          : String(value)
    });
  };

  Object.entries(data).forEach(([key, value]) =>
    walk(key, value)
  );

  return rows;
}
}