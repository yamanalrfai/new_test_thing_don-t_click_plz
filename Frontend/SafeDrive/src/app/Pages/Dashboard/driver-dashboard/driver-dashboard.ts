import { DatePipe, DecimalPipe } from '@angular/common';
import {
  afterNextRender,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  OnDestroy,
  signal,
  viewChild
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import { DashboardService } from '../../../Core/Services/dashboard-service';
import { extractApiError } from '../../../Models/user.models';
import {
  DriverScorecardDto,
  DriverWeeklyScoreDto,
  EventsByTypeDto
} from '../../../Models/dashboard.models';
import {
  RISK_LEVEL_CLASSES,
  RISK_LEVEL_LABELS
} from '../../../Models/driver.models';
import { EVENT_TYPE_LABELS, EventType } from '../../../Models/trip.models';

interface ChartInstance {
  render(): Promise<void>;
  destroy(): void;
}

interface ChartConstructor {
  new (element: HTMLElement, options: Record<string, unknown>): ChartInstance;
}

@Component({
  selector: 'app-driver-dashboard',
  standalone: true,
  imports: [DatePipe, DecimalPipe],
  templateUrl: './driver-dashboard.html',
  styleUrl: './driver-dashboard.css'
})
export class DriverDashboard implements OnDestroy {
  private readonly dashboardService = inject(DashboardService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly weeklyChartHost = viewChild<ElementRef<HTMLDivElement>>('weeklyChart');
  private readonly eventsChartHost = viewChild<ElementRef<HTMLDivElement>>('eventsChart');
  private weeklyChart?: ChartInstance;
  private eventsChart?: ChartInstance;

  readonly loading = signal(true);
  readonly errorMessage = signal('');
  readonly chartError = signal('');
  readonly scorecard = signal<DriverScorecardDto | null>(null);
  readonly riskLabels = RISK_LEVEL_LABELS;
  readonly riskClasses = RISK_LEVEL_CLASSES;
  readonly hasEvents = signal(false);

  constructor() {
    afterNextRender(() => this.loadDashboard());
  }

  loadDashboard(): void {
    this.destroyCharts();
    this.loading.set(true);
    this.errorMessage.set('');
    this.chartError.set('');
    this.scorecard.set(null);

    this.dashboardService.getDriverDashboard()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: scorecard => {
          this.scorecard.set(scorecard);
          this.hasEvents.set(scorecard.eventsByType.some(event => event.count > 0));
          this.loading.set(false);
          void this.renderCharts(scorecard);
        },
        error: error => {
          this.loading.set(false);
          this.errorMessage.set(extractApiError(error, 'Unable to load your dashboard.'));
        }
      });
  }

  eventTypeLabel(value: number | string): string {
    return EVENT_TYPE_LABELS[Number(value) as EventType] ?? String(value);
  }

  formatWeek(value: string): string {
    return new Intl.DateTimeFormat('en-US', {
      month: 'short',
      day: 'numeric',
      timeZone: 'UTC'
    }).format(new Date(value));
  }

  private async renderCharts(scorecard: DriverScorecardDto): Promise<void> {
    const weeklyScores = scorecard.weeklyScores;
    const events = scorecard.eventsByType;
    if (weeklyScores.length === 0 && !events.some(event => event.count > 0)) return;

    let ApexCharts: ChartConstructor;
    try {
      const module = await import('apexcharts');
      ApexCharts = (module as unknown as { default: ChartConstructor }).default;
    } catch (error) {
      console.error('Failed to load ApexCharts:', error);
      if (!this.destroyRef.destroyed) {
        this.chartError.set('Charts could not be loaded.');
      }
      return;
    }

    await new Promise<void>(resolve => requestAnimationFrame(() => resolve()));
    if (this.destroyRef.destroyed) return;

    const weeklyElement = this.weeklyChartHost()?.nativeElement;
    const eventsElement = this.eventsChartHost()?.nativeElement;

    if (weeklyElement && weeklyScores.length > 0) {
      this.weeklyChart = new ApexCharts(weeklyElement, {
        chart: {
          type: 'area',
          height: 280,
          toolbar: { show: false },
          background: 'transparent',
          foreColor: '#9eb7d0'
        },
        series: [{
          name: 'Weekly score',
          data: weeklyScores.map((entry: DriverWeeklyScoreDto) => entry.score)
        }],
        xaxis: {
          categories: weeklyScores.map(entry => this.formatWeek(entry.date))
        },
        yaxis: { min: 0, max: 100 },
        colors: ['#45a6f5'],
        stroke: { curve: 'smooth', width: 3 },
        fill: {
          type: 'gradient',
          gradient: { opacityFrom: 0.35, opacityTo: 0.03 }
        },
        dataLabels: { enabled: false },
        grid: { borderColor: '#29415d' },
        tooltip: { theme: 'dark' }
      });
      void this.weeklyChart.render();
    }

    if (eventsElement && events.some(event => event.count > 0)) {
      this.eventsChart = new ApexCharts(eventsElement, {
        chart: {
          type: 'bar',
          height: 280,
          toolbar: { show: false },
          foreColor: '#9eb7d0',
          background: 'transparent'
        },
        series: [{
          name: 'Driving events',
          data: events.map((event: EventsByTypeDto) => event.count)
        }],
        xaxis: {
          categories: events.map(event => this.eventTypeLabel(event.eventType)),
          min: 0
        },
        plotOptions: {
          bar: { horizontal: true, borderRadius: 3, distributed: true, barHeight: '48%' }
        },
        colors: ['#336590', '#43397b', '#195450', '#7b5026', '#782850'],
        dataLabels: { enabled: false },
        legend: { show: false },
        grid: { borderColor: '#29415d' },
        tooltip: { theme: 'dark' }
      });
      void this.eventsChart.render();
    }
  }

  private destroyCharts(): void {
    this.weeklyChart?.destroy();
    this.eventsChart?.destroy();
    this.weeklyChart = undefined;
    this.eventsChart = undefined;
  }

  ngOnDestroy(): void {
    this.destroyCharts();
  }
}
