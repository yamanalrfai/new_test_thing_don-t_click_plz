import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { environment } from '../../../environments/environment';
import {
  formatEventCode,
  formatEventTypeLabel,
  normalizeCoachingStatus,
  normalizeSeverity
} from '../../Models/coaching.models';
import { CoachingService } from './coaching-service';

describe('CoachingService', () => {
  let service: CoachingService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });

    service = TestBed.inject(CoachingService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('schedules a coaching session via POST /api/coaching with UTC timestamp and linked event IDs', () => {
    const payload = {
      driverId: 4,
      scheduledAt: '2027-01-15T10:00:00.000Z',
      topic: 'Safe braking distance',
      drivingEventIds: [12, 15]
    };

    service.scheduleSession(payload).subscribe(created => {
      expect(created.id).toBe(9);
      expect(created.drivingEventIds).toEqual([12, 15]);
    });

    const req = httpMock.expectOne(`${environment.apiUrl}/coaching`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    req.flush({
      id: 9,
      driverId: 4,
      managerId: 2,
      scheduledAt: payload.scheduledAt,
      topic: payload.topic,
      status: 1,
      notes: null,
      drivingEventIds: [12, 15]
    });
  });

  it('calls reschedule, complete, and missed PATCH endpoints accurately', () => {
    service
      .rescheduleSession(5, { scheduledAt: '2027-02-01T14:00:00.000Z' })
      .subscribe();
    const reschedReq = httpMock.expectOne(
      `${environment.apiUrl}/coaching/5/reschedule`
    );
    expect(reschedReq.request.method).toBe('PATCH');
    expect(reschedReq.request.body).toEqual({
      scheduledAt: '2027-02-01T14:00:00.000Z'
    });
    reschedReq.flush({
      id: 5,
      driverId: 4,
      managerId: 2,
      scheduledAt: '2027-02-01T14:00:00.000Z',
      topic: 'Speed control',
      status: 1,
      notes: null,
      drivingEventIds: [11]
    });

    service.completeSession(5, { notes: 'Reviewed braking telemetry.' }).subscribe();
    const completeReq = httpMock.expectOne(
      `${environment.apiUrl}/coaching/5/complete`
    );
    expect(completeReq.request.method).toBe('PATCH');
    expect(completeReq.request.body).toEqual({
      notes: 'Reviewed braking telemetry.'
    });
    completeReq.flush({
      id: 5,
      driverId: 4,
      managerId: 2,
      scheduledAt: '2026-12-01T14:00:00.000Z',
      topic: 'Speed control',
      status: 2,
      notes: 'Reviewed braking telemetry.',
      drivingEventIds: [11]
    });

    service.markMissed(6).subscribe();
    const missedReq = httpMock.expectOne(`${environment.apiUrl}/coaching/6/missed`);
    expect(missedReq.request.method).toBe('PATCH');
    missedReq.flush({
      id: 6,
      driverId: 4,
      managerId: 2,
      scheduledAt: '2026-12-01T14:00:00.000Z',
      topic: 'Lane discipline',
      status: 3,
      notes: null,
      drivingEventIds: [14]
    });
  });

  it('gracefully survives failed per-trip event lookups in loadMyEventsLookupMap', () => {
    let resolvedMap: Record<number, unknown> | undefined;

    service.loadMyEventsLookupMap([101, 202]).subscribe(result => {
      resolvedMap = result;
    });

    const tripsReq = httpMock.expectOne(
      r => r.url === `${environment.apiUrl}/Trips/my-trips`
    );
    tripsReq.flush({
      items: [
        { id: 1, driverId: 4, driverName: 'Driver 1', vehicleId: 1, vehiclePlate: 'SD-001', vehicleModel: 'Transit', startedAt: '2026-12-20T08:00:00Z', distanceKm: 20, score: 88, status: 2 },
        { id: 2, driverId: 4, driverName: 'Driver 1', vehicleId: 1, vehiclePlate: 'SD-001', vehicleModel: 'Transit', startedAt: '2026-12-21T08:00:00Z', distanceKm: 30, score: 92, status: 2 }
      ],
      totalCount: 2,
      pageNumber: 1,
      pageSize: 50
    });

    const trip1EventsReq = httpMock.expectOne(
      `${environment.apiUrl}/driving-events/trip/1`
    );
    trip1EventsReq.flush('Server Error', {
      status: 500,
      statusText: 'Internal Server Error'
    });

    const trip2EventsReq = httpMock.expectOne(
      `${environment.apiUrl}/driving-events/trip/2`
    );
    trip2EventsReq.flush([
      {
        id: 202,
        tripId: 2,
        type: 1,
        severity: 3,
        speedKmh: 72,
        latitude: 31.95,
        longitude: 35.91,
        occurredAt: '2026-12-21T08:15:00Z',
        reviewStatus: 0
      }
    ]);

    expect(resolvedMap).toBeDefined();
    expect(Object.keys(resolvedMap!)).toEqual(['202']);
  });

  it('normalizes numeric and string CoachingStatus, EventType, and SeverityLevel enums', () => {
    expect(normalizeCoachingStatus(1)).toBe('Scheduled');
    expect(normalizeCoachingStatus('Completed')).toBe('Completed');
    expect(normalizeCoachingStatus(3)).toBe('Missed');
    expect(formatEventTypeLabel(1)).toBe('Harsh Braking');
    expect(formatEventTypeLabel('PhoneUse')).toBe('Phone Use');
    expect(normalizeSeverity(3)).toBe('High');
    expect(normalizeSeverity('Medium')).toBe('Medium');
    expect(formatEventCode(42)).toBe('EV-0042');
  });
});
