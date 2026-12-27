import {
  afterNextRender,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  signal,
  ViewEncapsulation,
  viewChild
} from '@angular/core';
import type {
  LayerGroup,
  Map as LeafletMapInstance,
  Marker,
  Polyline
} from 'leaflet';
import {
  DrivingEventResponseDto,
  TripLocationUpdate
} from '../../../Models/driving-event.models';

@Component({
  selector: 'app-live-map',
  standalone: true,
  templateUrl: './live-map.html',
  styleUrl: './live-map.css',
  encapsulation: ViewEncapsulation.None
})
export class LiveMap {

  private readonly destroyRef = inject(DestroyRef);

  readonly events = input<readonly DrivingEventResponseDto[]>([]);
  readonly tripTracks =
  input<Readonly<Record<number, TripLocationUpdate[]>>>({});

readonly trackedTripCount = computed(() =>
  Object.values(this.tripTracks())
    .filter(locations => locations.length > 0)
    .length
);

  readonly mapError = signal<string | null>(null);
  readonly mapReady = signal(false);

  readonly selectedSeverity = signal('all');
  readonly selectedType = signal('all');

  readonly filteredEvents = computed(() =>
    this.events().filter(event => {
      const severityMatches =
        this.selectedSeverity() === 'all' ||
        event.severity === Number(this.selectedSeverity());

      const typeMatches =
        this.selectedType() === 'all' ||
        event.type === Number(this.selectedType());

      return severityMatches && typeMatches;
    })
  );

  readonly validGpsCount = computed(() =>
    this.filteredEvents().filter(event =>
      this.hasValidCoordinates(event)
    ).length
  );

  private readonly mapContainer =
    viewChild<ElementRef<HTMLDivElement>>('mapContainer');

  private leaflet: typeof import('leaflet') | null = null;
  private map: LeafletMapInstance | null = null;
  private markersLayer: LayerGroup | null = null;
private readonly tripPaths = new Map<number, Polyline>();
private readonly carMarkers = new Map<number, Marker>();
private readonly focusedTrips = new Set<number>();
  private lastFocusedEventId: number | null = null;

  constructor() {

    // Initialize browser-only libraries after rendering.
    afterNextRender(() => {
      void this.initializeMap();
    });

    // Update markers whenever SignalR events or filters change.
    effect(() => {
      const events = this.filteredEvents();
      this.renderMarkers(events);
    });
    effect(() => {
  const tracks = this.tripTracks();
  this.renderTripTracks(tracks);
});

    // Release map resources when leaving the page.
    this.destroyRef.onDestroy(() => {
      this.map?.remove();

      this.map = null;
      this.markersLayer = null;
      this.leaflet = null;
      this.tripPaths.clear();
this.carMarkers.clear();
this.focusedTrips.clear();
    });
  }

  setSeverity(value: string): void {
    this.selectedSeverity.set(value);
  }

  setEventType(value: string): void {
    this.selectedType.set(value);
  }

  focusOnEvent(event: DrivingEventResponseDto): void {

  if (
    !this.map ||
    !this.hasValidCoordinates(event)
  ) {
    return;
  }

  // Prevent automatic focusing on another older event
  // when the filters are reset.
  const latestGpsEvent = this.events().find(item =>
    this.hasValidCoordinates(item)
  );

  if (latestGpsEvent) {
    this.lastFocusedEventId = latestGpsEvent.id;
  }

  // Make sure the selected marker is not hidden by filters.
  this.selectedSeverity.set('all');
  this.selectedType.set('all');

  // Center the map on the selected incident.
  this.map.flyTo(
    [event.latitude, event.longitude],
    Math.max(this.map.getZoom(), 14),
    {
      animate: true,
      duration: 0.8
    }
  );
}

  private async initializeMap(): Promise<void> {

    try {
      this.mapError.set(null);
      this.mapReady.set(false);

      // Load mapping libraries only in the browser.
      const [L, maplibre, adapter] = await Promise.all([
        import('leaflet'),
        import('maplibre-gl'),
        import('@maplibre/maplibre-gl-leaflet')
      ]);

      if (this.destroyRef.destroyed) {
        return;
      }

      const element = this.mapContainer()?.nativeElement;

      if (!element) {
        throw new Error('Map container was not found.');
      }

      // IMPORTANT:
      // MapLibre GL 6 requires a separately hosted worker.
      // Both worker and shared files are copied by angular.json.
     const workerUrl = new URL(
  '/assets/maplibre/maplibre-gl-worker.mjs',
  window.location.origin
).toString();

maplibre.setWorkerUrl(workerUrl);

      // Leaflet handles map interactions and markers.
      this.leaflet = L;

      this.map = L.map(element, {
        zoomControl: false,
        preferCanvas: true,
        minZoom: 2,
        maxZoom: 19
      }).setView(
        [31.9539, 35.9106],
        11
      );

      L.control.zoom({
        position: 'bottomright'
      }).addTo(this.map);

      // Native Fiord dark-blue vector basemap.
      // No invert, grayscale or brightness filters.
      const vectorLayer = adapter.maplibreGL({
        style: 'https://tiles.openfreemap.org/styles/fiord'
      }).addTo(this.map);

      const vectorMap = vectorLayer.getMaplibreMap();

      // Report actual map rendering problems.
    vectorMap.on('error', event => {
  console.error(
    'MapLibre actual error:',
    event.error ?? event
  );

  if (
    !this.destroyRef.destroyed &&
    !this.mapReady()
  ) {
    this.mapError.set(
      'The map could not load. Check the browser console and map requests.'
    );
  }
});

     vectorMap.on('load', () => {
  if (this.destroyRef.destroyed) {
    return;
  }

  // PILOT custom navy map palette
  const palette = [
    // Base map
    ['background', 'background-color', '#142536'],
    ['landuse_residential', 'fill-color', '#1e3446'],

    // Water
    ['water', 'fill-color', '#102639'],
    ['waterway', 'line-color', '#29485a'],

    // Parks and natural areas
    ['park', 'fill-color', '#365447'],
    ['park_outline', 'line-color', '#365447'],
    ['landcover_wood', 'fill-color', '#233b39'],

    // Buildings
    ['building', 'fill-color', '#50445C'],

    // Small roads
    ['highway_path', 'line-color', '#3b5365'],
    ['highway_minor', 'line-color', '#455d70'],

    // Main roads
    ['highway_major_casing', 'line-color', '#304759'],
    ['highway_major_inner', 'line-color', '#688092'],
    ['highway_major_subtle', 'line-color', '#526c80'],

    // Highways
    ['highway_motorway_casing', 'line-color', '#7a9cd4'],
    ['highway_motorway_inner', 'line-color', '#484168'],

    // Tunnels
    ['tunnel_motorway_casing', 'line-color', '#2b4054'],
    ['tunnel_motorway_inner', 'line-color', '#5f93bd']

  ] as const;

  for (const [layerId, property, color] of palette) {
    if (vectorMap.getLayer(layerId)) {
      vectorMap.setPaintProperty(
        layerId,
        property,
        color
      );
    }
  }

  this.mapReady.set(true);
  this.mapError.set(null);

  this.map?.invalidateSize();
});

      // GPS markers remain Leaflet layers.
      this.markersLayer =
        L.layerGroup().addTo(this.map);

      // Render events that arrived before initialization.
      this.renderMarkers(this.filteredEvents());
      this.renderTripTracks(this.tripTracks());

      requestAnimationFrame(() => {
        if (!this.destroyRef.destroyed) {
          this.map?.invalidateSize();
        }
      });

    } catch (error) {

      console.error('Live GPS map initialization failed:', error);

      if (!this.destroyRef.destroyed) {
        this.mapError.set(
          'Unable to initialize the GPS map. Check the browser console.'
        );
      }
    }
  }

  private renderMarkers(
    events: readonly DrivingEventResponseDto[]
  ): void {

    if (
      !this.map ||
      !this.leaflet ||
      !this.markersLayer
    ) {
      return;
    }

    const L = this.leaflet;

    this.markersLayer.clearLayers();

    const validEvents = events.filter(event =>
      this.hasValidCoordinates(event)
    );

    for (const event of validEvents) {

      const markerContent = document.createElement('div');

      markerContent.className =
        `sd-map-marker sd-map-marker--${this.severityClass(event.severity)}`;

      const markerIcon = document.createElement('span');
      markerIcon.className = 'sd-map-marker-icon';
      markerIcon.textContent =
        event.severity === 3 ? '!' : '●';

      const markerLabel = document.createElement('span');
      markerLabel.className = 'sd-map-marker-label';
      markerLabel.textContent = this.eventName(event.type);

      markerContent.append(markerIcon, markerLabel);

      const icon = L.divIcon({
        html: markerContent,
        className: 'sd-map-marker-container',
        iconSize: [180, 38],
        iconAnchor: [17, 37]
      });

      const marker = L.marker(
        [event.latitude, event.longitude],
        { icon }
      );

      // Build popup using safe text content.
      const popup = document.createElement('div');
      popup.className = 'sd-event-popup';

      const title = document.createElement('strong');
      title.textContent =
        `${this.eventName(event.type)} · ` +
        this.severityName(event.severity);

      const driver = document.createElement('div');
      driver.textContent =
        `Driver: ${event.driverName || `#${event.driverId}`}`;

      const trip = document.createElement('div');
      trip.textContent = `Trip: #${event.tripId}`;

      const speed = document.createElement('div');
      speed.textContent =
        `Speed: ${event.speedKmh} km/h`;

      const time = document.createElement('div');
      const date = new Date(event.occurredAt);

      time.textContent =
        `Time: ${
          Number.isNaN(date.getTime())
            ? 'Unknown'
            : date.toLocaleString()
        }`;

      popup.append(
        title,
        driver,
        trip,
        speed,
        time
      );

      marker.bindPopup(popup);
      marker.addTo(this.markersLayer);
    }

    // Focus on the newest valid GPS event.
    const newest = validEvents[0];

    if (
      newest &&
      newest.id !== this.lastFocusedEventId
    ) {
      this.lastFocusedEventId = newest.id;

      this.map.flyTo(
        [newest.latitude, newest.longitude],
        Math.max(this.map.getZoom(), 12),
        {
          animate: true,
          duration: 0.8
        }
      );
    }
  }

private renderTripTracks(
  tracks: Readonly<Record<number, TripLocationUpdate[]>>
): void {
  const L = this.leaflet;
  const map = this.map;

  if (!L || !map) return;

  const visibleTripIds = new Set<number>();

  for (const [key, locations] of Object.entries(tracks)) {
    const tripId = Number(key);

    if (!Number.isInteger(tripId)) continue;

    const validLocations = locations.filter(location =>
      Number.isFinite(location.latitude) &&
      Number.isFinite(location.longitude) &&
      location.latitude >= -90 &&
      location.latitude <= 90 &&
      location.longitude >= -180 &&
      location.longitude <= 180 &&
      !(location.latitude === 0 && location.longitude === 0)
    );

    if (validLocations.length === 0) continue;

    visibleTripIds.add(tripId);

    const points: [number, number][] =
      validLocations.map(location => [
        location.latitude,
        location.longitude
      ]);

    // Draw or update the route without recreating
    // the line on every GPS update.
    const existingPath = this.tripPaths.get(tripId);

    if (existingPath) {
      existingPath.setLatLngs(points);
    } else {
      const path = L.polyline(points, {
        color: '#75c6bd',
        weight: 4,
        opacity: 0.9,
        lineCap: 'round',
        lineJoin: 'round'
      }).addTo(map);

      this.tripPaths.set(tripId, path);
    }

    // Latest GPS position represents the car.
    const latestPosition = points[points.length - 1];
    const existingCar = this.carMarkers.get(tripId);

    if (existingCar) {
      existingCar.setLatLng(latestPosition);
    } else {
      const carIcon = L.divIcon({
        html: '<span class="sd-moving-car-icon">🚗</span>',
        className: 'sd-moving-car-marker',
        iconSize: [38, 38],
        iconAnchor: [19, 19]
      });

      const marker = L.marker(latestPosition, {
        icon: carIcon,
        zIndexOffset: 1000
      }).addTo(map);

      marker.bindTooltip(`Trip #${tripId}`, {
        direction: 'top'
      });

      this.carMarkers.set(tripId, marker);
    }

    // Focus once when a new trip appears.
    // Later updates move the marker without
    // constantly interrupting map navigation.
    if (!this.focusedTrips.has(tripId)) {
      this.focusedTrips.add(tripId);

      map.flyTo(latestPosition, 14, {
        animate: true,
        duration: 0.8
      });
    }
  }

  // Remove paths and cars for tracks that were cleared.
  for (const [tripId, path] of this.tripPaths) {
    if (!visibleTripIds.has(tripId)) {
      map.removeLayer(path);
      this.tripPaths.delete(tripId);
      this.focusedTrips.delete(tripId);
    }
  }

  for (const [tripId, marker] of this.carMarkers) {
    if (!visibleTripIds.has(tripId)) {
      map.removeLayer(marker);
      this.carMarkers.delete(tripId);
    }
  }
}

  private hasValidCoordinates(
    event: DrivingEventResponseDto
  ): boolean {

    const lat = event.latitude;
    const lng = event.longitude;

    return (
      Number.isFinite(lat) &&
      Number.isFinite(lng) &&
      lat >= -90 &&
      lat <= 90 &&
      lng >= -180 &&
      lng <= 180 &&
      !(lat === 0 && lng === 0)
    );
  }

  private severityClass(severity: number): string {
    switch (severity) {
      case 1:
        return 'low';
      case 2:
        return 'medium';
      case 3:
        return 'high';
      default:
        return 'unknown';
    }
  }

  private severityName(severity: number): string {
    switch (severity) {
      case 1:
        return 'Low';
      case 2:
        return 'Medium';
      case 3:
        return 'High';
      default:
        return 'Unknown';
    }
  }

  private eventName(type: number): string {
    const names = [
      'Speeding',
      'Harsh Braking',
      'Harsh Acceleration',
      'Sharp Turn',
      'Phone Use'
    ];

    return names[type] ?? `Event ${type}`;
  }
}