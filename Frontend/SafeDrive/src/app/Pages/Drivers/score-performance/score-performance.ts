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

import { DriverService } from '../../../Core/Services/driver-service';
import { extractApiError } from '../../../Models/user.models';
import {
  DriverScoreHistoryDto,
  DriverScoreResponseDto,
  RISK_LEVEL_CLASSES,
  RISK_LEVEL_LABELS
} from '../../../Models/driver.models';

interface ChartInstance {
  render(): Promise<void>;
  destroy(): void;
}

interface ChartConstructor {
  new (element: HTMLElement, options: Record<string, unknown>): ChartInstance;
}

@Component({
  selector: 'app-score-performance',
  standalone: true,
  imports: [DatePipe, DecimalPipe],
  templateUrl: './score-performance.html',
  styleUrl: './score-performance.css'
})
export class ScorePerformance implements OnDestroy {
  private readonly driverService = inject(DriverService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly historyChartHost = viewChild<ElementRef<HTMLDivElement>>('historyChart');
  private historyChart?: ChartInstance;

  readonly score = signal<DriverScoreResponseDto | null>(null);
  readonly scoreLoading = signal(true);
  readonly scoreError = signal('');
  readonly history = signal<DriverScoreHistoryDto[]>([]);
  readonly historyLoading = signal(true);
  readonly historyError = signal('');
  readonly chartError = signal('');
  readonly riskLabels = RISK_LEVEL_LABELS;
  readonly riskClasses = RISK_LEVEL_CLASSES;

  constructor() {
    afterNextRender(() => this.loadPerformance());
  }

  loadPerformance(): void {
    this.destroyChart();
    this.scoreLoading.set(true);
    this.scoreError.set('');
    this.historyLoading.set(true);
    this.historyError.set('');
    this.chartError.set('');

    this.driverService.getMyScore()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: score => {
          this.score.set(score);
          this.scoreLoading.set(false);
        },
        error: error => {
          this.scoreLoading.set(false);
          this.scoreError.set(extractApiError(error, 'Unable to load your driving statistics.'));
        }
      });

    this.driverService.getMyHistory()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: history => {
          this.history.set(history);
          this.historyLoading.set(false);
          void this.renderHistoryChart(history);
        },
        error: error => {
          this.historyLoading.set(false);
          this.historyError.set(extractApiError(error, 'Unable to load your score history.'));
        }
      });
  }

  formatHistoryDate(value: string): string {
    return new Intl.DateTimeFormat('en-US', {
      month: 'short',
      day: 'numeric',
      timeZone: 'UTC'
    }).format(new Date(value));
  }

  private async renderHistoryChart(history: DriverScoreHistoryDto[]): Promise<void> {
    if (history.length === 0) return;

    let ApexCharts: ChartConstructor;
    try {
      const module = await import('apexcharts');
      ApexCharts = (module as unknown as { default: ChartConstructor }).default;
    } catch (error) {
      console.error('Failed to load ApexCharts:', error);
      if (!this.destroyRef.destroyed) {
        this.chartError.set('The score history chart could not be loaded.');
      }
      return;
    }

    await new Promise<void>(resolve => requestAnimationFrame(() => resolve()));
    if (this.destroyRef.destroyed) return;

    const element = this.historyChartHost()?.nativeElement;
    if (!element) return;

    this.historyChart = new ApexCharts(element, {
      chart: {
        type: 'area',
        height: 300,
        toolbar: { show: false },
        background: 'transparent',
        foreColor: '#9eb7d0'
      },
      series: [{
        name: 'Driving score',
        data: history.map(entry => entry.score)
      }],
      xaxis: {
        categories: history.map(entry => this.formatHistoryDate(entry.date))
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
    void this.historyChart.render();
  }

  private destroyChart(): void {
    this.historyChart?.destroy();
    this.historyChart = undefined;
  }

  ngOnDestroy(): void {
    this.destroyChart();
  }
}
