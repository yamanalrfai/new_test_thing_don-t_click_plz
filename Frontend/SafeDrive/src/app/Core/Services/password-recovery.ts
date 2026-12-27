
import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';

import {
  ForgotPasswordRequest,
  ForgotPasswordResponse
} from '../../Models/password-recovery.models';

@Service()
export class PasswordRecoveryService {
  private readonly http = inject(HttpClient);

  private readonly baseUrl = `${environment.apiUrl}/auth`;

  forgotPassword(
    request: ForgotPasswordRequest
  ): Observable<ForgotPasswordResponse> {
    return this.http.post<ForgotPasswordResponse>(
      `${this.baseUrl}/forgot-password`,
      request
    );
  }
}
