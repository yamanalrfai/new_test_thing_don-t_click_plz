import {
  Component,
  inject,
  OnDestroy,
  OnInit,
  viewChild
} from '@angular/core';

import {
  LiveMonitoringService
} from '../../../Core/Services/live-monitoring';

import {
  DrivingEventResponseDto
} from '../../../Models/driving-event.models';

import {
  LiveMap
} from '../live-map/live-map';

import {
  LiveEventsFeed
} from '../live-events-feed/live-events-feed';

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

  private readonly liveMap = viewChild(LiveMap);

  ngOnInit(): void {
    void this.liveMonitoring.connect();
  }

  reconnect(): void {
    void this.liveMonitoring.connect();
  }

  showOnMap(event: DrivingEventResponseDto): void {
    this.liveMap()?.focusOnEvent(event);
  }

  ngOnDestroy(): void {
    void this.liveMonitoring.disconnect();
  }
}