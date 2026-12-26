import { formatDate } from '@angular/common';
import {
  afterNextRender,
  Component,
  ElementRef,
  inject,
  Input,
  LOCALE_ID,
  OnChanges,
  OnDestroy,
  signal,
  ViewChild
} from '@angular/core';
// Type-only import: it is removed at build time, so Leaflet is not loaded on the server.
import type { LayerGroup, Map as LeafletMap } from 'leaflet';

import {
  EVENT_TYPE_LABELS,
  EventType,
  SEVERITY_LABELS,
  SeverityLevel
} from '../../../Models/trip.models';

// One marker on the map. Any page can map its own event DTO to this shape.
export interface EventMapPoint {
  lat: number;
  lng: number;
  type: EventType;
  severity: SeverityLevel;
  speedKmh: number;
  occurredAt: string;
}

// Marker colors by severity (same tones as the severity badges).
const SEVERITY_COLORS: Record<SeverityLevel, string> = {
  [SeverityLevel.Low]: '#4dabf7',
  [SeverityLevel.Medium]: '#f59f00',
  [SeverityLevel.High]: '#e03131'
};

// Shown when there are no events (Amman, where the seed data is).
const DEFAULT_CENTER: [number, number] = [31.95, 35.91];

@Component({
  selector: 'app-events-map',
  standalone: true,
  templateUrl: './events-map.html',
  styleUrl: './events-map.css'
})
export class EventsMap implements OnChanges, OnDestroy {
  @Input() events: EventMapPoint[] = [];

  @ViewChild('mapContainer', { static: true })
  private container!: ElementRef<HTMLDivElement>;

  private readonly locale = inject(LOCALE_ID);

  private leaflet: typeof import('leaflet') | null = null;
  private map: LeafletMap | null = null;
  private markers: LayerGroup | null = null;
  private destroyed = false;

  readonly mapError = signal('');

  constructor() {
    // afterNextRender only runs in the browser, never during SSR.
    afterNextRender(() => this.createMap());
  }

  // Redraw when the parent passes a new events list.
  ngOnChanges(): void {
    this.drawMarkers();
  }

  ngOnDestroy(): void {
    this.destroyed = true;
    this.map?.remove();
  }

  private async createMap(): Promise<void> {
    try {
      // Loaded on demand, in the browser only.
      const L = await import('leaflet');

      // The user may have left the page while Leaflet was loading.
      if (this.destroyed) return;

      this.leaflet = L;
      this.map = L.map(this.container.nativeElement);

      L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19,
        attribution: '&copy; OpenStreetMap contributors'
      }).addTo(this.map);

      this.markers = L.layerGroup().addTo(this.map);
      this.drawMarkers();
    } catch {
      this.mapError.set('The map could not be loaded.');
    }
  }

  private drawMarkers(): void {
    const L = this.leaflet;
    if (!L || !this.map || !this.markers) return;

    this.markers.clearLayers();

    for (const event of this.events) {
      L.circleMarker([event.lat, event.lng], {
        radius: 8,
        weight: 2,
        color: '#ffffff',
        fillColor: SEVERITY_COLORS[event.severity],
        fillOpacity: 0.9
      })
        .bindPopup(this.popupHtml(event))
        .addTo(this.markers);
    }

    // Zoom so every marker is visible.
    if (this.events.length === 0) {
      this.map.setView(DEFAULT_CENTER, 12);
    } else if (this.events.length === 1) {
      this.map.setView([this.events[0].lat, this.events[0].lng], 15);
    } else {
      const bounds = L.latLngBounds(this.events.map(e => [e.lat, e.lng] as [number, number]));
      this.map.fitBounds(bounds, { padding: [30, 30] });
    }
  }

  // Only labels, numbers and a formatted date go into the popup (no user text).
  private popupHtml(event: EventMapPoint): string {
    const time = formatDate(event.occurredAt, 'MMM d, y · HH:mm:ss', this.locale);

    return `
      <strong>${EVENT_TYPE_LABELS[event.type]}</strong><br>
      Severity: ${SEVERITY_LABELS[event.severity]}<br>
      Speed: ${Math.round(event.speedKmh)} km/h<br>
      ${time}
    `;
  }
}
