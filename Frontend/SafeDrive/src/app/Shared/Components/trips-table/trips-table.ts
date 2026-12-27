import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, EventEmitter, Input, Output } from '@angular/core';
import { RouterLink } from '@angular/router';

import {
  PAGE_SIZE_OPTIONS,
  SCORE_BAND_GOOD,
  SCORE_BAND_WARN,
  SortDirection,
  TRIP_STATUS_LABELS,
  TripResponseDto,
  TripSortField,
  TripStatus,
  tripDuration
} from '../../../Models/trip.models';

export interface TripSortChange {
  sortBy: TripSortField;
  sortDirection: SortDirection;
}

// Display-only table: it shows the page the parent loaded and tells the
// parent when the user changes sorting, page or page size.
@Component({
  selector: 'app-trips-table',
  standalone: true,
  imports: [DatePipe, DecimalPipe, RouterLink],
  templateUrl: './trips-table.html',
  styleUrl: './trips-table.css'
})
export class TripsTable {
  @Input() trips: TripResponseDto[] = [];
  @Input() loading = false;
  @Input() showDriver = true;
  @Input() detailsBaseUrl = '';

  @Input() sortBy: TripSortField = 'startedAt';
  @Input() sortDirection: SortDirection = 'desc';

  @Input() pageNumber = 1;
  @Input() pageSize = 10;
  @Input() totalCount = 0;
  @Input() totalPages = 0;

  @Output() sortChange = new EventEmitter<TripSortChange>();
  @Output() pageChange = new EventEmitter<number>();
  @Output() pageSizeChange = new EventEmitter<number>();

  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly statusLabels = TRIP_STATUS_LABELS;
  readonly InProgress = TripStatus.InProgress;

  // Clicking the active column flips the direction; a new column starts at desc.
  onSort(field: TripSortField): void {
    const direction: SortDirection =
      field === this.sortBy && this.sortDirection === 'desc' ? 'asc' : 'desc';

    this.sortChange.emit({ sortBy: field, sortDirection: direction });
  }

  sortIcon(field: TripSortField): string {
    if (field !== this.sortBy) return '↕';
    return this.sortDirection === 'asc' ? '↑' : '↓';
  }

  goToPage(page: number): void {
    if (page >= 1 && page <= this.totalPages && page !== this.pageNumber) {
      this.pageChange.emit(page);
    }
  }

  onPageSize(value: string): void {
    this.pageSizeChange.emit(Number(value));
  }

  // Up to 5 page numbers around the current page.
  get pages(): number[] {
    const start = Math.max(1, Math.min(this.pageNumber - 2, this.totalPages - 4));
    const end = Math.min(this.totalPages, start + 4);
    const result: number[] = [];

    for (let page = start; page <= end; page++) {
      result.push(page);
    }

    return result;
  }

  get firstItem(): number {
    return this.totalCount === 0 ? 0 : (this.pageNumber - 1) * this.pageSize + 1;
  }

  get lastItem(): number {
    return Math.min(this.pageNumber * this.pageSize, this.totalCount);
  }

  // Text color for a score the backend already calculated.
  scoreClass(score: number): string {
    if (score >= SCORE_BAND_GOOD) return 'sd-score-good';
    if (score >= SCORE_BAND_WARN) return 'sd-score-warn';
    return 'sd-score-bad';
  }

  duration(trip: TripResponseDto): string {
    return tripDuration(trip.startedAt, trip.endedAt);
  }

  // Link to /admin/trips/5, /safety/trips/5 or /driver/trips/5.
  detailsLink(trip: TripResponseDto): string[] {
    return [this.detailsBaseUrl, String(trip.id)];
  }
}
