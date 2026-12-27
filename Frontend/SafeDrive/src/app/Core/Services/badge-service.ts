import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';

import {
  BadgeDto,
  DriverBadgeDto
} from '../../Models/badge.models';

@Service()
export class BadgeService {

  private readonly http = inject(HttpClient);

  private readonly baseUrl =
    `${environment.apiUrl}/badges`;

  getAllBadges(): Observable<BadgeDto[]> {
    return this.http.get<BadgeDto[]>(
      this.baseUrl
    );
  }

  getMyBadges(): Observable<DriverBadgeDto[]> {
    return this.http.get<DriverBadgeDto[]>(
      `${this.baseUrl}/my-badges`
    );
  }
}