import { Component, OnInit, inject, signal } from '@angular/core';
import { LeaderboardService } from '../../../Core/Services/leaderboard.service';
import { getRole } from '../../../Core/role';
import { LeaderboardEntry, MyRanking } from '../../../Models/leaderboard.model';
import { RISK_LEVEL_LABELS, RiskLevel } from '../../../Models/driver.models';

@Component({
  selector: 'app-leaderboard',
  imports: [],
  templateUrl: './leaderboard.html',
  styleUrl: './leaderboard.css',
})
export class Leaderboard implements OnInit {
  private service = inject(LeaderboardService);

  isDriver = getRole() === 'Driver';
  top10 = signal<LeaderboardEntry[]>([]);
  mine = signal<MyRanking | null>(null);
  error = signal<string | null>(null);

  ngOnInit(): void {
    this.service.getLeaderboard().subscribe({
      next: list => this.top10.set([...list].sort((a, b) => a.rank - b.rank).slice(0, 10)),
      error: () => this.error.set('Could not load the leaderboard.'),
    });

    if (this.isDriver) {
      this.service.getMyRanking().subscribe({
        next: r => this.mine.set(r),
        error: () => this.mine.set(null),
      });
    }
  }

  riskLabel(r?: number): string {
    return r === undefined ? '' : (RISK_LEVEL_LABELS[r as RiskLevel] ?? '');
  }

  rankClass(rank: number): string {
    if (rank === 1) return 'bg-yellow text-yellow-fg';
    if (rank === 2) return 'bg-secondary text-secondary-fg';
    if (rank === 3) return 'bg-orange text-orange-fg';
    return 'bg-azure-lt';
  }

  scoreClass(score: number): string {
    if (score >= 80) return 'text-green';
    if (score >= 60) return 'text-yellow';
    return 'text-red';
  }
}