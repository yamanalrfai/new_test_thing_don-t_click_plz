
import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';

import {
  DrivingEventFilterDto,
  DrivingEventResponseDto
} from '../../Models/driving-event.models';

import { PagedResult } from '../../Models/trip.models';

@Service()
export class DrivingEventsService {

  private readonly http = inject(HttpClient);

  private readonly apiUrl =
    `${environment.apiUrl}/driving-events`;

  getEvents(
    filter: DrivingEventFilterDto
  ): Observable<PagedResult<DrivingEventResponseDto>> {

    let params = new HttpParams();

    for (const [key, value] of Object.entries(filter)) {
      if (
        value !== null &&
        value !== undefined &&
        value !== ''
      ) {
        params = params.set(key, String(value));
      }
    }

    return this.http.get<PagedResult<DrivingEventResponseDto>>(
      this.apiUrl,
      { params }
    );
  }

  markReviewed(
    eventId: number
  ): Observable<DrivingEventResponseDto> {

    return this.http.post<DrivingEventResponseDto>(
      `${this.apiUrl}/${eventId}/review`,
      {}
    );
  }
}
