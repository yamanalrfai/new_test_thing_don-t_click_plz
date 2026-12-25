import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { environment } from '../../../environments/environment';
import {
  isEligibleForDispute,
  isSubmittedDisputeStatus,
  normalizeReviewStatus
} from '../../Models/dispute.models';
import { DisputeService } from './dispute-service';

describe('DisputeService', () => {
  let service: DisputeService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });

    service = TestBed.inject(DisputeService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('fetches disputed events for Admin & Safety Manager via GET /api/driving-events/disputes', () => {
    service.getDisputedEvents().subscribe(items => {
      expect(items.length).toBe(1);
      expect(items[0].disputeReason).toContain('Emergency braking');
    });

    const req = httpMock.expectOne(
      `${environment.apiUrl}/driving-events/disputes`
    );
    expect(req.request.method).toBe('GET');
    req.flush([
      {
        id: 42,
        tripId: 10,
        driverId: 4,
        driverName: 'Demo Driver 01',
        type: 1,
        severity: 3,
        speedKmh: 68,
        latitude: 31.95,
        longitude: 35.91,
        occurredAt: '2026-12-23T10:00:00Z',
        reviewStatus: 2,
        disputeReason: 'Emergency braking due to pedestrian crossing.'
      }
    ]);
  });

  it('submits a driver dispute via POST /api/driving-events/:eventId/dispute', () => {
    const reason = 'Road work zone speed limit sign had already ended.';

    service.submitDispute(42, { reason }).subscribe(updated => {
      expect(normalizeReviewStatus(updated.reviewStatus)).toBe('Disputed');
    });

    const req = httpMock.expectOne(
      `${environment.apiUrl}/driving-events/42/dispute`
    );
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ reason });
    req.flush({
      id: 42,
      tripId: 10,
      driverId: 4,
      driverName: 'Demo Driver 01',
      type: 0,
      severity: 2,
      speedKmh: 92,
      latitude: 31.95,
      longitude: 35.91,
      occurredAt: '2026-12-23T10:00:00Z',
      reviewStatus: 2
    });
  });

  it('handles empty trips and partial per-trip failures gracefully in loadDriverEventsAcrossTrips', () => {
    let loaded: unknown[] | undefined;

    service.loadDriverEventsAcrossTrips().subscribe(events => {
      loaded = events;
    });

    const tripsReq = httpMock.expectOne(
      r => r.url === `${environment.apiUrl}/Trips/my-trips`
    );
    tripsReq.flush({
      items: [
        {
          id: 11,
          driverId: 4,
          driverName: 'Demo Driver 01',
          vehicleId: 1,
          vehiclePlate: 'SD-DEMO-001',
          vehicleModel: 'Toyota Corolla',
          startedAt: '2026-12-23T08:00:00Z',
          distanceKm: 24,
          score: 90,
          status: 2
        },
        {
          id: 12,
          driverId: 4,
          driverName: 'Demo Driver 01',
          vehicleId: 2,
          vehiclePlate: 'SD-DEMO-004',
          vehicleModel: 'Ford Transit',
          startedAt: '2026-12-24T08:00:00Z',
          distanceKm: 31,
          score: 86,
          status: 2
        }
      ],
      totalCount: 2,
      pageNumber: 1,
      pageSize: 50
    });

    httpMock
      .expectOne(`${environment.apiUrl}/driving-events/trip/11`)
      .flush('Trip Error', { status: 500, statusText: 'Server Error' });

    httpMock.expectOne(`${environment.apiUrl}/driving-events/trip/12`).flush([
      {
        id: 88,
        tripId: 12,
        driverId: 4,
        driverName: 'Demo Driver 01',
        type: 1,
        severity: 2,
        speedKmh: 58,
        latitude: 31.95,
        longitude: 35.91,
        occurredAt: '2026-12-24T08:12:00Z',
        reviewStatus: 0
      }
    ]);

    expect(loaded?.length).toBe(1);
  });

  it('evaluates EventReviewStatus enums and 7-day dispute eligibility window accurately', () => {
    const refNow = Date.parse('2026-12-25T12:00:00Z');

    expect(normalizeReviewStatus(0)).toBe('New');
    expect(normalizeReviewStatus('Reviewed')).toBe('Reviewed');
    expect(normalizeReviewStatus(2)).toBe('Disputed');
    expect(normalizeReviewStatus(3)).toBe('Accepted');
    expect(normalizeReviewStatus('Dismissed')).toBe('Dismissed');

    expect(
      isEligibleForDispute(
        { reviewStatus: 0, occurredAt: '2026-12-23T12:00:00Z' },
        refNow
      )
    ).toBe(true);

    // Older than 7 days -> not eligible
    expect(
      isEligibleForDispute(
        { reviewStatus: 0, occurredAt: '2026-12-10T12:00:00Z' },
        refNow
      )
    ).toBe(false);

    // Already disputed -> tracked in Submitted Disputes, not eligible
    expect(
      isEligibleForDispute(
        { reviewStatus: 2, occurredAt: '2026-12-23T12:00:00Z' },
        refNow
      )
    ).toBe(false);
    expect(isSubmittedDisputeStatus(2)).toBe(true);
    expect(isSubmittedDisputeStatus('Accepted')).toBe(true);
    expect(isSubmittedDisputeStatus(4)).toBe(true);
  });
});
