import { DatePipe, DecimalPipe, DOCUMENT } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { finalize } from 'rxjs';

import { ReportService } from '../../../Core/Services/report-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { TripService } from '../../../Core/Services/trip-service';
import {
  coachingStatusPillClass,
  formatEventTypeLabel,
  normalizeCoachingStatus
} from '../../../Models/coaching.models';
import {
  RISK_LEVEL_CLASSES,
  RISK_LEVEL_LABELS,
  RiskLevel
} from '../../../Models/driver.models';
import {
  DriverScorecardReportDto,
  MAX_REPORT_DAYS,
  ReportFormat,
  ScorecardFilter
} from '../../../Models/report.models';
import { DriverOption } from '../../../Models/trip.models';
import { extractApiError } from '../../../Models/user.models';

const DAY_MS = 24 * 60 * 60 * 1000;

// "2026-12-24" in UTC, because the backend reports on UTC days.
function utcDay(time: number): string {
  return new Date(time).toISOString().slice(0, 10);
}

// Admin and Safety Manager: one driver's scorecard for a date range.
@Component({
  selector: 'app-driver-reports',
  standalone: true,
  imports: [DatePipe, DecimalPipe, ReactiveFormsModule],
  templateUrl: './driver-reports.html',
  styleUrl: './driver-reports.css'
})
export class DriverReports implements OnInit {
  private readonly reports = inject(ReportService);
  private readonly tripService = inject(TripService);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);
  private readonly fb = inject(FormBuilder);

  readonly drivers = signal<DriverOption[]>([]);
  readonly driversLoading = signal(false);
  readonly driversError = signal('');

  readonly report = signal<DriverScorecardReportDto | null>(null);
  readonly loading = signal(false);
  readonly errorMessage = signal('');
  readonly exporting = signal<ReportFormat | null>(null);

  // The filter of the report on screen, so an export always matches it.
  private shownFilter: ScorecardFilter | null = null;

  readonly eventLabel = formatEventTypeLabel;
  readonly coachingStatus = normalizeCoachingStatus;
  readonly coachingClass = coachingStatusPillClass;

  // Starts with the last 30 days, including today.
  readonly form = this.fb.group({
    driverId: this.fb.control<number | null>(null),
    fromDate: this.fb.nonNullable.control(utcDay(Date.now() - 29 * DAY_MS)),
    toDate: this.fb.nonNullable.control(utcDay(Date.now()))
  });

  ngOnInit(): void {
    this.loadDrivers();
  }

  loadDrivers(): void {
    this.driversLoading.set(true);
    this.driversError.set('');

    this.tripService.getDriverOptions()
      .pipe(finalize(() => this.driversLoading.set(false)))
      .subscribe({
        next: drivers => this.drivers.set(drivers),
        error: error => this.driversError.set(
          extractApiError(error, 'Unable to load the drivers.')
        )
      });
  }

  generate(): void {
    if (this.loading()) return;

    const filter = this.readFilter();
    if (!filter) return;

    this.loading.set(true);
    this.report.set(null);

    this.reports.getScorecard(filter)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: report => {
          this.shownFilter = filter;
          this.report.set(report);
        },
        error: error => this.errorMessage.set(
          extractApiError(error, 'Unable to load the scorecard.')
        )
      });
  }

  export(format: ReportFormat): void {
    const filter = this.shownFilter;
    if (!filter || this.exporting()) return;

    this.exporting.set(format);
    this.errorMessage.set('');

    this.reports.exportScorecard(filter, format)
      .pipe(finalize(() => this.exporting.set(null)))
      .subscribe({
        next: file => {
          this.download(file, this.fileName(filter, format));
          this.toast.success('The scorecard was downloaded.');
        },
        error: error => this.errorMessage.set(
          extractApiError(error, 'Unable to export the scorecard.')
        )
      });
  }

  riskLabel(name: string): string {
    return RISK_LEVEL_LABELS[this.toRiskLevel(name)] ?? name;
  }

  riskClass(name: string): string {
    return RISK_LEVEL_CLASSES[this.toRiskLevel(name)] ?? '';
  }

  // The report sends the enum name ("High"), not its number.
  private toRiskLevel(name: string): RiskLevel {
    return RiskLevel[name as keyof typeof RiskLevel];
  }

  // Same rules as the backend. Returns null and shows a message if a rule fails.
  private readFilter(): ScorecardFilter | null {
    const { driverId, fromDate, toDate } = this.form.getRawValue();
    let message = '';

    if (!driverId) {
      message = 'Choose a driver.';
    } else if (!fromDate || !toDate) {
      message = 'Choose both dates.';
    } else if (fromDate > toDate) {
      message = 'The From date cannot be after the To date.';
    } else if (Date.parse(toDate) - Date.parse(fromDate) > MAX_REPORT_DAYS * DAY_MS) {
      message = `The date range cannot exceed ${MAX_REPORT_DAYS} days.`;
    }

    this.errorMessage.set(message);
    return message ? null : { driverId: driverId!, fromDate, toDate };
  }

  private fileName(filter: ScorecardFilter, format: ReportFormat): string {
    const extension = format === 'pdf' ? 'pdf' : 'xlsx';
    return `driver-${filter.driverId}-scorecard-${filter.fromDate}-to-${filter.toDate}.${extension}`;
  }

  // The API needs the JWT, so a plain link cannot download the file.
  private download(file: Blob, name: string): void {
    const url = URL.createObjectURL(file);
    const link = this.document.createElement('a');
    link.href = url;
    link.download = name;
    link.click();
    setTimeout(() => URL.revokeObjectURL(url));
  }
}
