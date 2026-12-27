import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import {
  CreateVehicleRequest,
  UpdateVehicleRequest,
  Vehicle,
  VehicleFilter,
  VehiclePage
} from '../../Models/vehicle.models';

@Service()
export class VehicleService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/vehicles`;
  private readonly backendOrigin = environment.apiUrl.replace(/\/api\/?$/, '');

  getVehicles(filter: VehicleFilter): Observable<VehiclePage> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filter)) {
      if (value !== undefined && value !== null && value !== '') {
        params = params.set(key, String(value));
      }
    }

    return this.http.get<VehiclePage>(this.baseUrl, { params });
  }

  createVehicle(body: CreateVehicleRequest): Observable<Vehicle> {
    return this.http.post<Vehicle>(this.baseUrl, {
      plateNumber: body.plateNumber,
      model: body.model,
      type: body.type,
      year: body.year,
      photoUrl: null
    });
  }

  updateVehicle(id: number, body: UpdateVehicleRequest): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, body);
  }

  deactivateVehicle(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/${id}/deactivate`, {});
  }

  uploadVehicleImage(id: number, file: File): Observable<{ photoUrl: string }> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    return this.http.post<{ photoUrl: string }>(
      `${this.baseUrl}/${id}/upload-image`,
      formData
    );
  }

  resolveImageUrl(photoUrl: string | null): string | null {
    if (!photoUrl?.trim()) return null;
    if (/^https?:\/\//i.test(photoUrl)) return photoUrl;
    return photoUrl.startsWith('/')
      ? `${this.backendOrigin}${photoUrl}`
      : `${this.backendOrigin}/${photoUrl}`;
  }
}
