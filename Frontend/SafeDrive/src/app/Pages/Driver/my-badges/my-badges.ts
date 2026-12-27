import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  computed,
  DestroyRef,
  inject,
  OnInit,
  signal
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize, forkJoin } from 'rxjs';

import { BadgeService } from
  '../../../Core/Services/badge-service';

import {
  BadgeDto,
  DriverBadgeDto
} from '../../../Models/badge.models';

@Component({
  selector: 'app-my-badges',
  standalone: true,
  imports: [DatePipe],
  templateUrl: './my-badges.html',
  styleUrl: './my-badges.css'
})
export class MyBadges implements OnInit {

  private readonly badgeService = inject(BadgeService);
  private readonly destroyRef = inject(DestroyRef);

  readonly loading = signal(false);
  readonly errorMessage = signal('');

  readonly badges = signal<BadgeDto[]>([]);
  readonly awards = signal<DriverBadgeDto[]>([]);

  readonly latestAwards = computed(() => {
    const result = new Map<number, DriverBadgeDto>();

    for (const award of this.awards()) {
      const previous = result.get(award.badgeId);

      if (
        !previous ||
        Date.parse(award.earnedAt) >
          Date.parse(previous.earnedAt)
      ) {
        result.set(award.badgeId, award);
      }
    }

    return result;
  });

  readonly earnedCount = computed(() =>
    this.badges().filter(badge =>
      this.latestAwards().has(badge.id)
    ).length
  );

  readonly totalAwards = computed(() =>
    this.awards().length
  );

  ngOnInit(): void {
    this.loadBadges();
  }

  loadBadges(): void {
    if (this.loading()) return;

    this.loading.set(true);
    this.errorMessage.set('');

    forkJoin({
      badges: this.badgeService.getAllBadges(),
      awards: this.badgeService.getMyBadges()
    })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: ({ badges, awards }) => {
          this.badges.set(badges);
          this.awards.set(awards);
        },

        error: (error: HttpErrorResponse) => {
          if (error.status === 403) {
            this.errorMessage.set(
              'Only drivers can access My Badges.'
            );
          } else {
            this.errorMessage.set(
              'Unable to load badges. Please try again.'
            );
          }
        }
      });
  }
}