import {
  Component,
  inject,
  OnDestroy,
  OnInit
} from '@angular/core';

import {
  LiveMonitoringService
} from '../../../Core/Services/live-monitoring';

@Component({
  selector: 'app-live-monitoring',
  standalone: true,
  templateUrl: './live-monitoring.html',
  styleUrl: './live-monitoring.css'
})
export class LiveMonitoring implements OnInit, OnDestroy {
  readonly liveMonitoring = inject(LiveMonitoringService);

  ngOnInit(): void {
    void this.liveMonitoring.connect();
  }

  reconnect(): void {
    void this.liveMonitoring.connect();
  }

  ngOnDestroy(): void {
    void this.liveMonitoring.disconnect();
  }
}