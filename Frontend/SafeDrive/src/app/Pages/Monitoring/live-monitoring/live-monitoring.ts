
import {
  Component,
  effect,
  inject,
  OnDestroy,
  OnInit,
  untracked,
  viewChild
} from '@angular/core';

import { LiveMonitoringService } from
  '../../../Core/Services/live-monitoring';

import { ToastService } from
  '../../../Core/Services/toast-service';

import { DrivingEventResponseDto } from
  '../../../Models/driving-event.models';

import { LiveMap } from '../live-map/live-map';

import { LiveEventsFeed } from
  '../live-events-feed/live-events-feed';

@Component({
  selector: 'app-live-monitoring',
  standalone: true,
  imports: [
    LiveMap,
    LiveEventsFeed
  ],
  templateUrl: './live-monitoring.html',
  styleUrl: './live-monitoring.css'
})
export class LiveMonitoring implements OnInit, OnDestroy {

  readonly liveMonitoring = inject(LiveMonitoringService);

  private readonly toastService = inject(ToastService);

  private readonly liveMap = viewChild(LiveMap);

  private readonly notifiedEventIds = new Set<number>();

  private notificationsInitialized = false;

  constructor() {

    effect(() => {

      const events = this.liveMonitoring.events();

      // Ignore events already present when this page opens.
      if (!this.notificationsInitialized) {

        for (const event of events) {
          this.notifiedEventIds.add(event.id);
        }

        this.notificationsInitialized = true;
        return;
      }

      // Detect only newly received events.
      const newEvents = events.filter(
        event => !this.notifiedEventIds.has(event.id)
      );

      // Show notifications in chronological order.
      for (const event of [...newEvents].reverse()) {

        this.notifiedEventIds.add(event.id);

        untracked(() => {
          this.notifyNewEvent(event);
        });
      }

    });
  }

  ngOnInit(): void {
    void this.liveMonitoring.connect();
  }

  ngOnDestroy(): void {
    void this.liveMonitoring.disconnect();
  }

 showOnMap(event: DrivingEventResponseDto): void {
  this.liveMap()?.focusOnEvent(event);
}

reconnect(): void {
  void this.liveMonitoring.connect();
}

  private notifyNewEvent(
    event: DrivingEventResponseDto
  ): void {

    const driver = event.driverName?.trim() ||
      `Driver #${event.driverId}`;

    const eventType = this.eventTypeLabel(event.type);

    const speed = Number.isFinite(event.speedKmh)
      ? ` | ${Math.round(event.speedKmh)} km/h`
      : '';

    const message = `${driver} - ${eventType}${speed}`;

    // High-severity events need stronger attention.
    if (event.isHighSeverity) {

      this.toastService.warning(
        message,
        'High-Severity Driving Event'
      );

      return;
    }

    // Normal and medium events.
    this.toastService.info(
      message,
      'New Driving Event'
    );
  }

  private eventTypeLabel(
    type: number | string
  ): string {

    const eventTypes = [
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
      index < eventTypes.length
    ) {
      return eventTypes[index];
    }

    return String(type).replace(
      /([a-z])([A-Z])/g,
      '$1 $2'
    );
  }
}
