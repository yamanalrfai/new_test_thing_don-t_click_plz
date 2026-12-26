import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';

@Service()
export class DriverSimulationService {
  private readonly http = inject(HttpClient);

  private readonly baseUrl =
    `${environment.apiUrl}/driver-simulations`;

  getScenarios(): Observable<string[]> {
    return this.http.get<string[]>(
      `${this.baseUrl}/scenarios`
    );
  }
}