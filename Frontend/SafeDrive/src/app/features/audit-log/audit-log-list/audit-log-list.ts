
import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { AuditLogService } from '../../../Core/Services/audit-log.service';
import { PagedResult } from '../../../Models/coaching.models';
import { AuditLogEntry } from '../../../Models/audit-log.model';
import { TableFooter } from '../../../Shared/Components/table-footer/table-footer';

@Component({
  selector: 'app-audit-log-list',
  standalone: true,
  imports: [DatePipe, ReactiveFormsModule, TableFooter],
  templateUrl: './audit-log-list.html',
  styleUrl: './audit-log-list.css',
})
export class AuditLogList implements OnInit {

  private service = inject(AuditLogService);
  private fb = inject(FormBuilder);

  readonly pageSize = 20;

  page = signal(1);
  result = signal<PagedResult<AuditLogEntry> | null>(null);
  selected = signal<AuditLogEntry | null>(null);
  error = signal<string | null>(null);

  filterForm = this.fb.group({
    userId: [null as number | null],
    action: [''],
    fromDate: [''],
    toDate: [''],
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    const v = this.filterForm.getRawValue();

    this.service.getLogs({
      userId: v.userId,
      action: v.action,
      fromDate: v.fromDate ? `${v.fromDate}T00:00:00Z` : null,
      toDate: v.toDate ? `${v.toDate}T23:59:59Z` : null,
      pageNumber: this.page(),
      pageSize: this.pageSize,
    }).subscribe({
      next: r => {
        this.result.set(r);
        this.error.set(null);
      },
      error: () => {
        this.error.set('Could not load the audit log.');
      }
    });
  }

  search(): void {
    this.page.set(1);
    this.load();
  }

  reset(): void {
    this.filterForm.reset({
      userId: null,
      action: '',
      fromDate: '',
      toDate: ''
    });

    this.search();
  }

  goTo(p: number): void {
    const total = this.result()?.totalPages ?? 1;

    if (p < 1 || p > total) return;

    this.page.set(p);
    this.load();
  }

  view(entry: AuditLogEntry): void {
    this.selected.set(entry);
  }

  close(): void {
    this.selected.set(null);
  }
}
