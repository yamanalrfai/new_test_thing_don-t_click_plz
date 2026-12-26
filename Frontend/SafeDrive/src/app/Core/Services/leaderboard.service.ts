import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../api.config';
import { LeaderboardEntry, MyRanking } from '../../Models/leaderboard.model';

@Injectable({ providedIn: 'root' })
export class LeaderboardService {
  private http = inject(HttpClient);

  getLeaderboard(): Observable<LeaderboardEntry[]> {
    return this.http.get<LeaderboardEntry[]>(`${API_URL}/scores/leaderboard`);
  }

  getMyRanking(): Observable<MyRanking> {
    return this.http.get<MyRanking>(`${API_URL}/scores/my-ranking`);
  }
}