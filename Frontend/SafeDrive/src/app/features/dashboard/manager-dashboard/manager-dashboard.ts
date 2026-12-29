import {
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal
} from '@angular/core';

import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';

import { BaseChartDirective } from 'ng2-charts';
import type { ChartConfiguration } from 'chart.js';

import { DashboardService } from '../../../Core/Services/dashboard.service';
import type { DashboardKpis } from '../../../Models/dashboard.model';
import { EVENT_TYPE_LABEL } from '../../../Core/enums';

interface WeeklyScorePoint {
  label: string;
  value: number;
}

interface EventBreakdownPoint {
  label: string;
  count: number;
  color: string;
}

@Component({
  selector: 'app-manager-dashboard',
  standalone: true,
  imports: [
    BaseChartDirective,
    DatePipe,
    RouterLink
  ],
  templateUrl: './manager-dashboard.html',
  styleUrl: './manager-dashboard.css'
})
export class ManagerDashboard implements OnInit {

  private readonly dashboardService = inject(DashboardService);
  private readonly destroyRef = inject(DestroyRef);

  // =====================================
  // KPI STATE
  // =====================================

  readonly kpis = signal<DashboardKpis | null>(null);
  readonly kpiError = signal<string | null>(null);
  readonly loadingKpis = signal(false);

  // =====================================
  // CHART STATES
  // =====================================

  readonly historyError = signal<string | null>(null);
  readonly eventsError = signal<string | null>(null);

  readonly loadingHistory = signal(false);
  readonly loadingEvents = signal(false);

  readonly historyLoaded = signal(false);
  readonly eventsLoaded = signal(false);

  readonly weeklyScores = signal<WeeklyScorePoint[]>([]);
  readonly eventBreakdown = signal<EventBreakdownPoint[]>([]);

  readonly lastUpdated = signal<Date | null>(null);

  readonly isRefreshing = computed(() =>
    this.loadingKpis() ||
    this.loadingHistory() ||
    this.loadingEvents()
  );

  // =====================================
  // DERIVED INSIGHTS
  // =====================================

  readonly totalEvents = computed(() =>
    this.eventBreakdown().reduce(
      (total, event) => total + event.count,
      0
    )
  );

  readonly topEvent = computed(() => {
    const events = this.eventBreakdown()
      .filter(event => event.count > 0);

    if (!events.length) {
      return null;
    }

    return [...events].sort(
      (a, b) => b.count - a.count
    )[0];
  });

  readonly fleetTrend = computed(() => {
    const scores = this.weeklyScores();

    if (scores.length < 2) {
      return null;
    }

    const latest = scores[scores.length - 1].value;
    const previous = scores[scores.length - 2].value;

    const difference = latest - previous;

    return {
      value: difference,
      label: `${difference > 0 ? '+' : ''}${difference.toFixed(1)}`
    };
  });

  // =====================================
  // CHART DATA
  // =====================================

  lineData: ChartConfiguration<'line'>['data'] = {
    labels: [],
    datasets: []
  };

  barData: ChartConfiguration<'bar'>['data'] = {
    labels: [],
    datasets: []
  };

  // =====================================
  // LINE CHART OPTIONS
  // =====================================

  readonly lineOptions: ChartConfiguration<'line'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,

    interaction: {
      mode: 'index',
      intersect: false
    },

    plugins: {
      legend: {
        display: false
      },
      tooltip: {
        backgroundColor: '#1d3551',
        titleColor: '#f1f6ff',
        bodyColor: '#b8cde5',
        borderColor: '#385674',
        borderWidth: 1,
        padding: 12,
        displayColors: false,
        callbacks: {
          label: context =>
            `Average score: ${context.parsed.y?.toFixed(1) ?? '—'} / 100`
        }
      }
    },

    scales: {
      x: {
        grid: {
          display: false
        },
        border: {
          display: false
        },
        ticks: {
          color: '#8ea9c7',
          font: {
            size: 10
          },
          maxRotation: 0,
          autoSkip: true
        }
      },
      y: {
        min: 0,
        max: 100,
        border: {
          display: false
        },
        ticks: {
          color: '#8ea9c7',
          stepSize: 25,
          font: {
            size: 10
          }
        },
        grid: {
          color: 'rgba(142, 169, 199, 0.10)'
        }
      }
    }
  };

  // =====================================
  // BAR CHART OPTIONS
  // =====================================

  readonly barOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,

    plugins: {
      legend: {
        display: false
      },
      tooltip: {
        backgroundColor: '#1d3551',
        titleColor: '#f1f6ff',
        bodyColor: '#b8cde5',
        borderColor: '#385674',
        borderWidth: 1,
        padding: 12,
        displayColors: false,
        callbacks: {
          label: context =>
            `Events: ${context.parsed.y}`
        }
      }
    },

    scales: {
      x: {
        grid: {
          display: false
        },
        border: {
          display: false
        },
        ticks: {
          color: '#8ea9c7',
          font: {
            size: 10
          },
          maxRotation: 0
        }
      },
      y: {
        beginAtZero: true,
        border: {
          display: false
        },
        ticks: {
          color: '#8ea9c7',
          precision: 0,
          font: {
            size: 10
          }
        },
        grid: {
          color: 'rgba(142, 169, 199, 0.10)'
        }
      }
    }
  };

  // =====================================
  // INITIALIZATION
  // =====================================

  ngOnInit(): void {
    this.refreshAll();
  }

  refreshAll(): void {
    if (this.isRefreshing()) {
      return;
    }

    this.loadKpis();
    this.loadHistory();
    this.loadEvents();
  }

  // =====================================
  // KPI REQUEST
  // =====================================

  loadKpis(): void {
    if (this.loadingKpis()) {
      return;
    }

    this.loadingKpis.set(true);
    this.kpiError.set(null);

    this.dashboardService
      .getKpis('SafetyManager')
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loadingKpis.set(false))
      )
      .subscribe({
        next: data => {
          this.kpis.set(data);
          this.lastUpdated.set(new Date());
        },
        error: error => {
          console.error('Dashboard KPI error:', error);
          this.kpiError.set(
            'Unable to load fleet KPIs. Please try again.'
          );
        }
      });
  }

  // =====================================
  // FLEET SCORE HISTORY
  // =====================================

  loadHistory(): void {
    if (this.loadingHistory()) {
      return;
    }

    this.loadingHistory.set(true);
    this.historyError.set(null);

    this.dashboardService
      .getFleetScoreHistory(8)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loadingHistory.set(false))
      )
      .subscribe({
        next: points => {
          const sorted = [...points].sort(
            (a, b) =>
              new Date(a.weekStart).getTime() -
              new Date(b.weekStart).getTime()
          );

          const scores: WeeklyScorePoint[] = sorted
            .map(point => ({
              label: this.formatDate(point.weekStart),
              value: Number(point.averageScore)
            }))
            .filter(point => Number.isFinite(point.value));

          this.weeklyScores.set(scores);

          this.lineData = {
            labels: scores.map(point => point.label),
            datasets: [
              {
                label: 'Fleet Average Score',
                data: scores.map(point => point.value),
                borderColor: '#38d6c0',
                backgroundColor: 'rgba(56,214,192,0.12)',
                pointBackgroundColor: '#38d6c0',
                pointBorderColor: '#12243d',
                pointBorderWidth: 2,
                pointRadius: 4,
                pointHoverRadius: 6,
                borderWidth: 3,
                tension: 0.35,
                fill: true
              }
            ]
          };

          this.historyLoaded.set(true);
          this.lastUpdated.set(new Date());
        },
        error: error => {
          console.error('Fleet history error:', error);
          this.historyError.set(
            'Unable to load fleet score history.'
          );
        }
      });
  }

  // =====================================
  // EVENTS BY TYPE
  // =====================================

  loadEvents(): void {
    if (this.loadingEvents()) {
      return;
    }

    this.loadingEvents.set(true);
    this.eventsError.set(null);

    this.dashboardService
      .getEventsByType(30)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loadingEvents.set(false))
      )
      .subscribe({
        next: points => {
          const events: EventBreakdownPoint[] = points.map(
            point => {
              const label = this.getEventTypeLabel(
                point.eventType
              );

              return {
                label,
                count: Number(point.count) || 0,
                color: this.getEventColor(label)
              };
            }
          );

          this.eventBreakdown.set(events);

          this.barData = {
            labels: events.map(event => event.label),
            datasets: [
              {
                label: 'Driving Events',
                data: events.map(event => event.count),
                backgroundColor: events.map(
                  event => event.color
                ),
                borderRadius: 7,
                maxBarThickness: 44
              }
            ]
          };

          this.eventsLoaded.set(true);
          this.lastUpdated.set(new Date());
        },
        error: error => {
          console.error('Events by type error:', error);
          this.eventsError.set(
            'Unable to load driving events.'
          );
        }
      });
  }

  // =====================================
  // FORMATTING HELPERS
  // =====================================

  formatScore(value: number | null | undefined): string {
    if (value === null || value === undefined) {
      return '—';
    }

    const score = Number(value);

    return Number.isFinite(score)
      ? score.toFixed(1)
      : '—';
  }

  getPercentage(count: number): number {
    const total = this.totalEvents();

    if (total === 0) {
      return 0;
    }

    return Math.round((count / total) * 100);
  }

  private formatDate(value: string): string {
    const date = new Date(value);

    if (Number.isNaN(date.getTime())) {
      return value;
    }

    return date.toLocaleDateString('en-US', {
      month: 'short',
      day: 'numeric'
    });
  }

  private getEventTypeLabel(value: unknown): string {
    const numeric = Number(value);

    if (
      value !== null &&
      value !== undefined &&
      String(value).trim() !== '' &&
      Number.isFinite(numeric) &&
      EVENT_TYPE_LABEL[numeric] !== undefined
    ) {
      return EVENT_TYPE_LABEL[numeric];
    }

    return String(value ?? 'Unknown')
      .replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  private getEventColor(eventType: string): string {
    const type = eventType.toLowerCase();

    if (type.includes('speed')) {
      return '#4eabf4';
    }

    if (type.includes('brak')) {
      return '#ff9f68';
    }

    if (type.includes('accel')) {
      return '#38d6c0';
    }

    if (type.includes('turn')) {
      return '#b09aff';
    }

    if (type.includes('phone')) {
      return '#f3ce73';
    }

    return '#83a6cf';
  }
}