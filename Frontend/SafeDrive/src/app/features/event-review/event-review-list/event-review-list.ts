import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { EventReviewService } from '../../../Core/Services/event-review.service';
import { DrivingEvent } from '../../../Models/event-review.model';
import {
  EVENT_TYPE_LABELS,
  EventReviewStatus,
  EventType,
  REVIEW_STATUS_LABELS,
  SEVERITY_LABELS,
  SeverityLevel
} from '../../../Models/trip.models';

@Component({
  selector: 'app-event-review-list',
  imports: [DatePipe, ReactiveFormsModule],
  templateUrl: './event-review-list.html',
  styleUrl: './event-review-list.css',
})
export class EventReviewList implements OnInit {
  private service = inject(EventReviewService);
  private fb = inject(FormBuilder);

  Status = EventReviewStatus;
  events = signal<DrivingEvent[]>([]);
  dismissing = signal<DrivingEvent | null>(null);
  message = signal<{ type: 'success' | 'danger'; text: string } | null>(null);

  form = this.fb.nonNullable.group({
    note: ['', [Validators.required, Validators.maxLength(500)]],
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.service.getDisputes().subscribe({
      next: list => this.events.set(list),
      error: e => this.showError(e),
    });
  }

  typeLabel(t: number): string { return EVENT_TYPE_LABELS[t as EventType] ?? String(t); }
  severityLabel(s: number): string { return SEVERITY_LABELS[s as SeverityLevel] ?? String(s); }
  statusLabel(s: number): string { return REVIEW_STATUS_LABELS[s as EventReviewStatus] ?? String(s); }

  severityClass(s: number): string {
    switch (s) {
      case 3: return 'bg-red text-red-fg';
      case 2: return 'bg-yellow text-yellow-fg';
      default: return 'bg-green text-green-fg';
    }
  }

  markReviewed(ev: DrivingEvent): void {
    this.service.markReviewed(ev.id).subscribe({
      next: () => this.done('Event marked as reviewed.'),
      error: e => this.showError(e),
    });
  }

  accept(ev: DrivingEvent): void {
    this.service.accept(ev.id).subscribe({
      next: () => this.done('Event accepted. It stays in the score.'),
      error: e => this.showError(e),
    });
  }

  openDismiss(ev: DrivingEvent): void {
    this.form.reset({ note: '' });
    this.dismissing.set(ev);
  }

  closeDismiss(): void {
    this.dismissing.set(null);
  }

  confirmDismiss(): void {
    const ev = this.dismissing();
    if (!ev || this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.service.dismiss(ev.id, this.form.getRawValue().note.trim()).subscribe({
      next: () => {
        this.closeDismiss();
        this.done('Event dismissed. The score was recalculated.');
      },
      error: e => this.showError(e),
    });
  }

  private done(text: string): void {
    this.message.set({ type: 'success', text });
    this.load();
  }

  private showError(e: HttpErrorResponse): void {
    const text = e.error?.message ?? e.error?.detail ?? 'Something went wrong.';
    this.message.set({ type: 'danger', text });
  }
}
