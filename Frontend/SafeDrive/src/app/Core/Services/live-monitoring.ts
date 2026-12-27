
import { isPlatformBrowser } from '@angular/common';
import {
  inject,
  Service,
  PLATFORM_ID,
  signal
} from '@angular/core';

import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel
} from '@microsoft/signalr';

import { environment } from '../../../environments/environment';

import {
  DrivingEventResponseDto,
  TripLocationUpdate
} from '../../Models/driving-event.models';

import { AuthService } from './auth';

export type LiveConnectionStatus =
  | 'disconnected'
  | 'connecting'
  | 'connected'
  | 'reconnecting'
  | 'error';

@Service()
export class LiveMonitoringService {

  private readonly auth = inject(AuthService);
  private readonly platformId = inject(PLATFORM_ID);

  private connection: HubConnection | null = null;
  private startPromise: Promise<void> | null = null;

  // Connection state
  private readonly statusState =
    signal<LiveConnectionStatus>('disconnected');

  private readonly errorState =
    signal<string | null>(null);

  // Driving Events
  private readonly eventsState =
    signal<DrivingEventResponseDto[]>([]);

  // GPS locations grouped by Trip ID
  private readonly tripTracksState =
    signal<Record<number, TripLocationUpdate[]>>({});

  readonly status = this.statusState.asReadonly();
  readonly error = this.errorState.asReadonly();
  readonly events = this.eventsState.asReadonly();
  readonly tripTracks = this.tripTracksState.asReadonly();

  async connect(): Promise<void> {

    if (!isPlatformBrowser(this.platformId)) {
      return;
    }

    const role = this.auth.role();

    if (
      !this.auth.isLoggedIn() ||
      this.auth.requiresPasswordChange() ||
      (role !== 'Admin' && role !== 'SafetyManager')
    ) {
      this.statusState.set('error');
      this.errorState.set(
        'You are not authorized to access Live Monitoring.'
      );
      return;
    }

    if (this.startPromise) {
      return this.startPromise;
    }

    if (
      this.connection &&
      this.connection.state !== HubConnectionState.Disconnected
    ) {
      return;
    }

    if (!this.connection) {
      this.connection = this.createConnection();
    }

    this.statusState.set('connecting');
    this.errorState.set(null);

    const connection = this.connection;

    this.startPromise = connection.start()
      .then(() => {
        this.statusState.set('connected');
      })
      .catch(error => {

        console.error('SignalR connection failed:', error);

        this.statusState.set('error');
        this.errorState.set(
          'Unable to connect to the Live Monitoring server.'
        );
      })
      .finally(() => {
        this.startPromise = null;
      });

    return this.startPromise;
  }

  private createConnection(): HubConnection {

    const apiOrigin = environment.apiUrl.replace(
      /\/api\/?$/i,
      ''
    );

    const connection = new HubConnectionBuilder()
      .withUrl(`${apiOrigin}/hubs/safety`, {
        accessTokenFactory: () =>
          this.auth.getToken() ?? '',
        withCredentials: false
      })
      .withAutomaticReconnect([
        0,
        2000,
        10000,
        30000
      ])
      .configureLogging(LogLevel.Warning)
      .build();

    // ================================
    // Live Driving Events
    // ================================

    connection.on(
      'DrivingEventReceived',
      (event: DrivingEventResponseDto) => {

        this.eventsState.update(events => [
          event,
          ...events.filter(item => item.id !== event.id)
        ].slice(0, 100));

      }
    );

    // ================================
    // Live GPS Tracking
    // ================================

    connection.on(
      'TripLocationReceived',
      (location: TripLocationUpdate) => {

        this.tripTracksState.update(tracks => {

          const current = tracks[location.tripId] ?? [];

          return {
            ...tracks,
            [location.tripId]: [
              ...current,
              location
            ].slice(-1000)
          };

        });

      }
    );

    // ================================
    // Reconnection handlers
    // ================================

    connection.onreconnecting(() => {
      this.statusState.set('reconnecting');
    });

    connection.onreconnected(() => {
      this.errorState.set(null);
      this.statusState.set('connected');
    });

    connection.onclose(error => {

      this.statusState.set('disconnected');

      if (error) {
        this.errorState.set(
          'The connection was lost. Please reconnect.'
        );
      }

    });

    return connection;
  }

  async disconnect(): Promise<void> {

    if (this.startPromise) {
      await this.startPromise;
    }

    if (this.connection) {
      await this.connection.stop();
    }

    this.statusState.set('disconnected');
  }

  clearEvents(): void {
    this.eventsState.set([]);
  }

  clearTracks(): void {
    this.tripTracksState.set({});
  }
}
