import { ComponentFixture, TestBed } from '@angular/core/testing';

import { TableFooter } from './table-footer';

describe('TableFooter', () => {
  let fixture: ComponentFixture<TableFooter>;

  function show(inputs: Record<string, unknown>): void {
    fixture = TestBed.createComponent(TableFooter);
    for (const [name, value] of Object.entries({ page: 1, pageSize: 10, ...inputs })) {
      fixture.componentRef.setInput(name, value);
    }
    fixture.detectChanges();
  }

  const summary = () => fixture.nativeElement.querySelector('.table-footer-summary').textContent;
  const buttons = () => Array.from<HTMLButtonElement>(fixture.nativeElement.querySelectorAll('button'));
  const labels = () => buttons().map(button => button.textContent!.trim());

  it('shows the range, total and page numbers', () => {
    show({ page: 5, totalCount: 45, itemLabel: 'drivers' });

    expect(summary()).toBe('Showing 41 to 45 of 45 drivers');
    expect(labels()).toEqual(['Previous', '1', '2', '3', '4', '5', 'Next']);
    expect(buttons().at(-1)!.disabled).toBe(true);
  });

  it('works without a total', () => {
    show({ page: 2, shownCount: 10, hasNextPage: true, itemLabel: 'users' });

    expect(summary()).toBe('Showing 11 to 20 users');
    expect(labels()).toEqual(['Previous', '1', '2', '3', 'Next']);
  });

  it('stops at the last page without a total', () => {
    show({ page: 2, shownCount: 4, itemLabel: 'users' });

    expect(summary()).toBe('Showing 11 to 14 users');
    expect(buttons().at(-1)!.disabled).toBe(true);
  });

  it('shows zero for an empty table', () => {
    show({ totalCount: 0, itemLabel: 'trips' });

    expect(summary()).toBe('Showing 0 trips');
    expect(labels()).toEqual(['Previous', '1', 'Next']);
  });

  it('reports the chosen page and page size', () => {
    show({ page: 2, totalCount: 45 });
    const pages: number[] = [];
    const sizes: number[] = [];
    fixture.componentInstance.pageChange.subscribe(page => pages.push(page));
    fixture.componentInstance.pageSizeChange.subscribe(size => sizes.push(size));

    buttons().forEach(button => button.click());
    const select = fixture.nativeElement.querySelector('select');
    expect(select.value).toBe('10');
    select.value = '50';
    select.dispatchEvent(new Event('change'));

    expect(pages).toEqual([1, 1, 3, 4, 5, 3]);
    expect(sizes).toEqual([50]);
  });

  it('blocks page changes while loading and can hide the page size', () => {
    show({ page: 2, totalCount: 45, loading: true, showPageSize: false });
    const pages: number[] = [];
    fixture.componentInstance.pageChange.subscribe(page => pages.push(page));

    buttons().forEach(button => button.click());

    expect(pages).toEqual([]);
    expect(fixture.nativeElement.querySelector('select')).toBeNull();
  });
});
