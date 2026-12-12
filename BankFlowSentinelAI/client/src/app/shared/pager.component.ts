import { Component, computed, input, output } from '@angular/core';

@Component({
  selector: 'app-pager',
  template: `
    @if (pages() > 1) {
      <nav aria-label="Pages">
        <button type="button" class="button quiet" [disabled]="page() <= 1" (click)="pageChange.emit(page() - 1)">Previous</button>
        <span>Page {{ page() }} of {{ pages() }}</span>
        <button type="button" class="button quiet" [disabled]="page() >= pages()" (click)="pageChange.emit(page() + 1)">Next</button>
      </nav>
    }
  `,
  styles: `
    nav { display: flex; align-items: center; justify-content: flex-end; gap: 16px; padding: 14px 20px; border-top: 1px solid var(--line); color: var(--muted); font-size: 14px; }
  `,
})
export class PagerComponent {
  readonly page = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly totalCount = input.required<number>();
  readonly pageChange = output<number>();

  protected readonly pages = computed(() => Math.max(1, Math.ceil(this.totalCount() / this.pageSize())));
}
