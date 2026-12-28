import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import {
  ScoreRule,
  UpdateScoreRuleRequest
} from '../../Models/score-rule.models';

@Service()
export class ScoreRuleService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/score-rules`;

  getRules(): Observable<ScoreRule[]> {
    return this.http.get<ScoreRule[]>(this.baseUrl);
  }

  updateRule(id: number, request: UpdateScoreRuleRequest): Observable<ScoreRule> {
    return this.http.put<ScoreRule>(`${this.baseUrl}/${id}`, request);
  }
}
