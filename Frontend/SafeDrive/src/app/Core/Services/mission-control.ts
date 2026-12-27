
import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';

import {
  StartSimulationRequest,
  SimulationStatusResponse
} from '../../Models/simulation.models';

@Service()
export class MissionControlService {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = `${environment.apiUrl}/simulations`;

  getScenarios(): Observable<string[]> {
    return this.http.get<string[]>(
      `${this.apiUrl}/scenarios`
    );
  }

  startSimulation(
    request: StartSimulationRequest
  ): Observable<SimulationStatusResponse> {
    return this.http.post<SimulationStatusResponse>(
      this.apiUrl,
      request
    );
  }

  getSimulation(
    id: string
  ): Observable<SimulationStatusResponse> {
    return this.http.get<SimulationStatusResponse>(
      `${this.apiUrl}/${id}`
    );
  }

  cancelSimulation(
    id: string
  ): Observable<SimulationStatusResponse> {
    return this.http.post<SimulationStatusResponse>(
      `${this.apiUrl}/${id}/cancel`,
      {}
    );
  }
}
