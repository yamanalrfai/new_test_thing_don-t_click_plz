// import { HttpClient } from '@angular/common/http';
// import { Injectable, inject } from '@angular/core';
// import { Observable } from 'rxjs';
// import { environment } from '../../../environments/environment';
// import { LeaderboardEntry, MyRanking } from './leaderboard.model';

// @Injectable({ providedIn: 'root' })
// export class LeaderboardService {
//   private http = inject(HttpClient);
//   private readonly baseUrl = `${environment.apiUrl}/scores`;

//   getLeaderboard(): Observable<LeaderboardEntry[]> {
//     return this.http.get<LeaderboardEntry[]>(`${this.baseUrl}/leaderboard`);
//   }

//   getMyRanking(): Observable<MyRanking> {
//     return this.http.get<MyRanking>(`${this.baseUrl}/my-ranking`);
//   }
// }