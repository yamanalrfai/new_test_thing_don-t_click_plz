import {
  afterNextRender,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  OnDestroy,
  signal,
  viewChild
} from '@angular/core';

import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { forkJoin } from 'rxjs';

import { DashboardService } from
  '../../../Core/Services/dashboard-service';

import {
  DashboardKpisDto,
  FleetScoreHistoryDto,
  EventsByTypeDto
} from '../../../Models/dashboard.models';

interface ChartInstance {
  render(): Promise<void>;
  destroy(): void;
}

interface ChartConstructor {
  new (
    element: HTMLElement,
    options: Record<string, unknown>
  ): ChartInstance;
}

declare global {
  interface Window {
    ApexCharts?: ChartConstructor;
  }
}

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  templateUrl: './admin-dashboard.html',
  styleUrl: './admin-dashboard.css'
})
export class AdminDashboard implements OnDestroy {

  private readonly dashboardService = inject(DashboardService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly fleetChartHost =
    viewChild<ElementRef<HTMLDivElement>>('fleetChart');

  private readonly eventsChartHost =
    viewChild<ElementRef<HTMLDivElement>>('eventsChart');

  private fleetChart?: ChartInstance;
  private eventsChart?: ChartInstance;

  readonly loading = signal(true);
  readonly errorMessage = signal('');

  readonly kpis = signal<DashboardKpisDto | null>(null);
  readonly fleetHistory = signal<FleetScoreHistoryDto[]>([]);
  readonly eventsByType = signal<EventsByTypeDto[]>([]);

  readonly hasEvents = computed(() =>
    this.eventsByType().some(item => item.count > 0)
  );

  readonly cards = computed(() => {
    const data = this.kpis();

    return [
      {
        label: 'Active Drivers',
        value: data ? String(data.activeDrivers) : '—',
        detail: 'At least one trip in 30 days',
        icon: 'users',
        color: 'blue'
      },
      {
        label: 'Fleet Average Score',
        value: data ? data.fleetAverageScore.toFixed(1) : '—',
        detail: 'Safety score out of 100',
        icon: 'chart',
        color: 'cyan'
      },
      {
        label: 'High-Risk Drivers',
        value: data ? String(data.highRiskDrivers) : '—',
        detail: 'Drivers requiring attention',
        icon: 'alert',
        color: 'orange'
      },
      {
        label: 'Events This Week',
        value: data ? String(data.eventsThisWeek) : '—',
        detail: 'Since Sunday, excluding dismissed',
        icon: 'activity',
        color: 'purple'
      }
    ];
  });

  constructor() {
    // Avoid API/chart initialization during SSR.
    afterNextRender(() => this.loadDashboard());
  }

  loadDashboard(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    forkJoin({
      kpis: this.dashboardService.getAdminKpis(),
      history: this.dashboardService.getFleetScoreHistory(8),
      events: this.dashboardService.getEventsByType(30)
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: result => {
          this.kpis.set(result.kpis);
          this.fleetHistory.set(result.history);
          this.eventsByType.set(result.events);

          this.loading.set(false);
          this.renderCharts();
        },
        error: () => {
          this.loading.set(false);
          this.errorMessage.set(
            'Unable to load dashboard data. Please try again.'
          );
        }
      });
  }

  private renderCharts(): void {
    this.destroyCharts();

    const ApexCharts = window.ApexCharts;

    if (!ApexCharts) {
      this.errorMessage.set(
        'Chart library could not be loaded.'
      );
      return;
    }

    const history = this.fleetHistory();
    const events = this.eventsByType();

    const fleetElement = this.fleetChartHost()?.nativeElement;
    const eventsElement = this.eventsChartHost()?.nativeElement;

    if (fleetElement && history.length > 0) {
      this.fleetChart = new ApexCharts(fleetElement, {
        chart: {
          type: 'area',
          height: 245,
          toolbar: { show: false },
          background: 'transparent',
          foreColor: '#9eb7d0'
        },
        series: [{
          name: 'Fleet Average Score',
          data: history.map(item => item.averageScore)
        }],
        xaxis: {
          categories: history.map(item =>
            this.formatWeek(item.weekStart)
          )
        },
        yaxis: {
          min: 0,
          max: 100
        },
        colors: ['#45a6f5'],
        stroke: {
          curve: 'smooth',
          width: 3
        },
        fill: {
          type: 'gradient',
          gradient: {
            opacityFrom: 0.35,
            opacityTo: 0.03
          }
        },
        dataLabels: { enabled: false },
        grid: { borderColor: '#29415d' },
        tooltip: { theme: 'dark' }
      });

      void this.fleetChart.render();
    }

    if (eventsElement && this.hasEvents()) {
      this.eventsChart = new ApexCharts(eventsElement, {
        chart: {
          type: 'bar',
          height: 245,
          toolbar: { show: false },
          foreColor: '#9eb7d0',
          background: 'transparent'
        },
        series: [{
          name: 'Events',
          data: events.map(item => item.count)
        }],
        xaxis: {
          categories: events.map(item =>
            this.eventTypeLabel(item.eventType)
          )
        },
        plotOptions: {
          bar: {
            horizontal: true,
            borderRadius: 3,
            distributed: true,
            barHeight: '45%'
          }
        },
        colors: [
            '#4F7393', 
            '#6B658C', 
            '#437C78', 
            '#987756', 
            '#825E70' 
        ],
        dataLabels: { enabled: false },
        legend: { show: false },
        grid: { borderColor: '#29415d' },
        tooltip: { theme: 'dark' }
      });

      void this.eventsChart.render();
    }
  }

  private formatWeek(value: string): string {
    return new Intl.DateTimeFormat('en-US', {
      month: 'short',
      day: 'numeric',
      timeZone: 'UTC'
    }).format(new Date(value));
  }

  private eventTypeLabel(type: number | string): string {
    const names = [
      'Speeding',
      'Harsh Braking',
      'Harsh Acceleration',
      'Sharp Turn',
      'Phone Use'
    ];

    const index = Number(type);

    if (
      Number.isInteger(index) &&
      index >= 0 &&
      index < names.length
    ) {
      return names[index];
    }

    return String(type).replace(
      /([a-z])([A-Z])/g,
      '$1 $2'
    );
  }

  private destroyCharts(): void {
    this.fleetChart?.destroy();
    this.eventsChart?.destroy();

    this.fleetChart = undefined;
    this.eventsChart = undefined;
  }

  ngOnDestroy(): void {
    this.destroyCharts();
  }
}