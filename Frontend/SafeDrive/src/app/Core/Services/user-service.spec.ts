import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { environment } from '../../../environments/environment';
import {
  formatRoleLabel,
  formatSafeDriveId,
  formatUserStatus,
  isUserActive
} from '../../Models/user.models';
import { UserService } from './user-service';

describe('UserService', () => {
  let service: UserService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });

    service = TestBed.inject(UserService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('queries /api/users with search, roleId, isActive, sortBy, and pagination params', () => {
    service
      .getUsers({
        search: 'driver',
        roleId: 3,
        isActive: true,
        sortBy: 'fullName',
        descending: false,
        page: 2,
        pageSize: 10
      })
      .subscribe(users => {
        expect(users.length).toBe(1);
        expect(users[0].fullName).toBe('Demo Driver 01');
      });

    const req = httpMock.expectOne(
      r =>
        r.url === `${environment.apiUrl}/users` &&
        r.params.get('search') === 'driver' &&
        r.params.get('roleId') === '3' &&
        r.params.get('isActive') === 'true' &&
        r.params.get('sortBy') === 'fullName' &&
        r.params.get('descending') === 'false' &&
        r.params.get('page') === '2' &&
        r.params.get('pageSize') === '10'
    );
    expect(req.request.method).toBe('GET');
    req.flush([
      {
        id: 4,
        fullName: 'Demo Driver 01',
        email: 'driver01@safedrive.test',
        phoneNumber: '+962790000004',
        role: 'Driver',
        status: 'Active'
      }
    ]);
  });

  it('sends matching userId and role in PATCH /api/users/:id/role', () => {
    service.changeRole(7, 'SafetyManager').subscribe();

    const req = httpMock.expectOne(`${environment.apiUrl}/users/7/role`);
    expect(req.request.method).toBe('PATCH');
    expect(req.request.body).toEqual({ userId: 7, role: 'SafetyManager' });
    req.flush({
      id: 7,
      fullName: 'Test User',
      email: 'test@safedrive.test',
      phoneNumber: '+962791234567',
      role: 'SafetyManager',
      status: 'Active'
    });
  });

  it('formats role, status, and SD-XXXX identifiers consistently', () => {
    expect(formatSafeDriveId(14)).toBe('SD-0014');
    expect(formatRoleLabel('SafetyManager')).toBe('Safety Manager');
    expect(formatUserStatus('Deactive')).toBe('Inactive');
    expect(isUserActive({ status: 'Active' })).toBe(true);
    expect(isUserActive({ status: 'Deactive' })).toBe(false);
  });
});
