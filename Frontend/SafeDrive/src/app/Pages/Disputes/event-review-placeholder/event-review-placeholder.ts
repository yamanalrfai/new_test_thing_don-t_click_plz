// Placeholder for Doha's Event Review component
import { ChangeDetectorRef, Component, OnDestroy, OnInit, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';

import { AuthService } from '../../../Core/Services/auth';
import { formatEventCode } from '../../../Models/dispute.models';

@Component({
  selector: 'app-event-review-placeholder',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './event-review-placeholder.html',
  styleUrl: './event-review-placeholder.css'
})
export class EventReviewPlaceholder implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly cdr = inject(ChangeDetectorRef);
  readonly auth = inject(AuthService);

  eventId: number | null = null;
  private querySub?: Subscription;

  readonly formatEventCode = formatEventCode;

  ngOnInit(): void {
    this.querySub = this.route.queryParamMap.subscribe(params => {
      const raw = Number(params.get('eventId'));
      this.eventId = Number.isInteger(raw) && raw > 0 ? raw : null;
      this.cdr.markForCheck();
    });
  }

  ngOnDestroy(): void {
    this.querySub?.unsubscribe();
  }

  get backToDisputesRoute(): string {
    return this.auth.isAdmin() ? '/admin/disputes' : '/safety/disputes';
  }
}
