import { DatePipe } from '@angular/common';

import {
  Component,
  computed,
  input,
  output,
  signal
} from '@angular/core';

import {
  DrivingEventResponseDto
} from '../../../Models/driving-event.models';

@Component({
  selector: 'app-live-events-feed',
  standalone: true,
  imports: [DatePipe],
  templateUrl: './live-events-feed.html',
  styleUrl: './live-events-feed.css'
})
export class LiveEventsFeed {

  readonly events = input<readonly DrivingEventResponseDto[]>([]);

  readonly locateEvent = output<DrivingEventResponseDto>();

  readonly selectedEventId = signal<number | null>(null);

  readonly recentEvents = computed(() =>
    this.events().slice(0, 30)
  );

  eventName(type: number): string {
    const names = [
      'Speeding',
      'Harsh Braking',
      'Harsh Acceleration',
      'Sharp Turn',
      'Phone Use'
    ];

    return names[type] ?? `Event ${type}`;
  }

  eventIcon(type: number): string {
    const icons = ['S', 'B', 'A', 'T', 'P'];
    return icons[type] ?? '!';
  }

  severityName(severity: number): string {
    switch (severity) {
      case 1: return 'Low';
      case 2: return 'Medium';
      case 3: return 'High';
      default: return 'Unknown';
    }
  }

  severityClass(severity: number): string {
    switch (severity) {
      case 1: return 'low';
      case 2: return 'medium';
      case 3: return 'high';
      default: return 'unknown';
    }
  }

  hasGps(event: DrivingEventResponseDto): boolean {
    return (
      Number.isFinite(event.latitude) &&
      Number.isFinite(event.longitude) &&
      event.latitude >= -90 &&
      event.latitude <= 90 &&
      event.longitude >= -180 &&
      event.longitude <= 180 &&
      !(event.latitude === 0 && event.longitude === 0)
    );
  }

  locate(event: DrivingEventResponseDto): void {
    if (!this.hasGps(event)) {
      return;
    }

    this.selectedEventId.set(event.id);
    this.locateEvent.emit(event);
  }
}