import { Component, computed, input, output } from '@angular/core';

// Shared footer for tables with pages. It only shows the paging state and tells
// the page what the user chose; each page loads its own data.
@Component({
  selector: 'app-table-footer',
  standalone: true,
  templateUrl: './table-footer.html',
  styleUrl: './table-footer.css'
})
export class TableFooter {
  readonly page = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly itemLabel = input('items');
  readonly loading = input(false);
  readonly showPageSize = input(true);

  // Leave totalCount null when the API does not return a total,
  // and pass shownCount and hasNextPage instead.
  readonly totalCount = input<number | null>(null);
  readonly shownCount = input(0);
  readonly hasNextPage = input(false);

  readonly pageChange = output<number>();
  readonly pageSizeChange = output<number>();

  readonly pageSizeOptions = [10, 20, 50];

  // The last page that can be opened from here.
  readonly lastPage = computed(() => {
    const total = this.totalCount();
    if (total === null) return this.page() + (this.hasNextPage() ? 1 : 0);
    return Math.max(1, Math.ceil(total / this.pageSize()));
  });

  // Up to 5 page numbers around the current page.
  readonly pages = computed(() => {
    const last = this.lastPage();
    const start = Math.max(1, Math.min(this.page() - 2, last - 4));
    const count = Math.min(5, last - start + 1);
    return Array.from({ length: count }, (_, index) => start + index);
  });

  readonly summary = computed(() => {
    const total = this.totalCount();
    const label = this.itemLabel();
    const first = (this.page() - 1) * this.pageSize() + 1;
    const last = total === null
      ? first + this.shownCount() - 1
      : Math.min(first + this.pageSize() - 1, total);

    if (last < first) return `Showing 0 ${label}`;
    return total === null
      ? `Showing ${first} to ${last} ${label}`
      : `Showing ${first} to ${last} of ${total} ${label}`;
  });

  goTo(page: number): void {
    if (this.loading() || page === this.page() || page < 1 || page > this.lastPage()) return;
    this.pageChange.emit(page);
  }

  changePageSize(value: string): void {
    this.pageSizeChange.emit(Number(value));
  }
}
