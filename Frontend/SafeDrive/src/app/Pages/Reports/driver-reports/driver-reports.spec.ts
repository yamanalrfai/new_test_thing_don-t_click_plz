import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';

import { environment } from '../../../../environments/environment';
import { DriverScorecardReportDto } from '../../../Models/report.models';
import { DriverReports } from './driver-reports';

const REPORT: DriverScorecardReportDto = {
  driverId: 7,
  driverName: 'Test Driver',
  fromDate: '2026-12-01T00:00:00Z',
  toDate: '2026-12-10T00:00:00Z',
  score: 88,
  riskLevel: 'NoData',
  totalDistanceKm: 32.5,
  trips: [
    { tripId: 101, startedAt: '2026-12-10T23:30:00Z', endedAt: null, distanceKm: 0, score: 100 }
  ],
  eventsByType: [{ eventType: 'HarshBraking', count: 2 }],
  coachingSessions: [
    { id: 1, scheduledAt: '2026-12-05T10:00:00Z', topic: 'Speed', status: 2, notes: null }
  ]
};

describe('DriverReports', () => {
  const url = `${environment.apiUrl}/reports/drivers/7/scorecard`;
  let fixture: ComponentFixture<DriverReports>;
  let component: DriverReports;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [DriverReports],
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });

    fixture = TestBed.createComponent(DriverReports);
    component = fixture.componentInstance;
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne(request => request.url.endsWith('/users/drivers'))
      .flush({ items: [{ id: 7, fullName: 'Test Driver' }] });
  });

  afterEach(() => {
    http.verify();
    vi.restoreAllMocks();
  });

  function showReport(): void {
    component.form.setValue({ driverId: 7, fromDate: '2026-12-01', toDate: '2026-12-10' });
    component.generate();
    http.expectOne(request => request.url === url).flush(REPORT);
    fixture.detectChanges();
  }

  it('requests the scorecard with UTC dates', () => {
    component.form.setValue({ driverId: 7, fromDate: '2026-12-01', toDate: '2026-12-10' });
    component.generate();

    const request = http.expectOne(item => item.url === url).request;
    expect(request.params.get('fromDate')).toBe('2026-12-01T00:00:00Z');
    expect(request.params.get('toDate')).toBe('2026-12-10T00:00:00Z');
  });

  it('shows the values returned by the backend', () => {
    showReport();
    const text = fixture.nativeElement.textContent;

    expect(text).toContain('88');
    expect(text).toContain('No Data');
    expect(text).toContain('Harsh Braking');
    expect(text).toContain('Completed');
    expect(text).toContain('Dec 10, 2026, 23:30');
    expect(text).toContain('In progress');
  });

  it.each([
    [null, '2026-12-01', '2026-12-10', 'Choose a driver'],
    [7, '', '2026-12-10', 'both dates'],
    [7, '2026-12-10', '2026-12-01', 'cannot be after'],
    [7, '2025-01-01', '2026-01-03', '366 days']
  ])('does not send an invalid filter (%s, %s, %s)', (driverId, fromDate, toDate, message) => {
    component.form.setValue({ driverId, fromDate, toDate });
    component.generate();

    expect(component.errorMessage()).toContain(message);
  });

  it('shows the backend message when the driver is not found', () => {
    component.form.setValue({ driverId: 7, fromDate: '2026-12-01', toDate: '2026-12-10' });
    component.generate();
    http.expectOne(request => request.url === url)
      .flush({ detail: 'Driver 7 was not found.' }, { status: 404, statusText: 'Not Found' });

    expect(component.errorMessage()).toBe('Driver 7 was not found.');
    expect(component.loading()).toBe(false);
  });

  it.each([
    ['pdf', 'pdf'],
    ['excel', 'xlsx']
  ] as const)('exports the report on screen as %s', (format, extension) => {
    let fileName = '';
    URL.createObjectURL = vi.fn(() => 'blob:test');
    URL.revokeObjectURL = vi.fn();
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (this: HTMLAnchorElement) {
      fileName = this.download;
    });
    showReport();

    // Changing the form must not change what is exported.
    component.form.controls.fromDate.setValue('2026-11-01');
    component.export(format);

    const request = http.expectOne(item => item.url === `${url}/${format}`);
    expect(request.request.params.get('fromDate')).toBe('2026-12-01T00:00:00Z');
    request.flush(new Blob(['file']));

    expect(fileName).toBe(`driver-7-scorecard-2026-12-01-to-2026-12-10.${extension}`);
    expect(component.exporting()).toBeNull();
  });
});
