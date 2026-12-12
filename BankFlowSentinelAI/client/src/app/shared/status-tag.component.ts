import { Component, computed, input } from '@angular/core';

const STATUSES: Record<string, { label: string; tone: 'good' | 'wait' | 'bad' | 'quiet'; icon: string }> = {
  Active: { label: 'Active', tone: 'good', icon: 'M3 8.5l3.2 3L13 4.5' },
  Completed: { label: 'Completed', tone: 'good', icon: 'M3 8.5l3.2 3L13 4.5' },
  Approved: { label: 'Approved', tone: 'good', icon: 'M3 8.5l3.2 3L13 4.5' },
  UnderReview: { label: 'Under review', tone: 'wait', icon: 'M14 8A6 6 0 1 1 2 8a6 6 0 0 1 12 0M8 5v3.2l2 1.3' },
  Open: { label: 'Waiting', tone: 'wait', icon: 'M14 8A6 6 0 1 1 2 8a6 6 0 0 1 12 0M8 5v3.2l2 1.3' },
  Frozen: { label: 'Frozen', tone: 'wait', icon: 'M6 4v8M10 4v8' },
  Rejected: { label: 'Rejected', tone: 'bad', icon: 'M4.5 4.5l7 7M11.5 4.5l-7 7' },
  Failed: { label: 'Failed', tone: 'bad', icon: 'M4.5 4.5l7 7M11.5 4.5l-7 7' },
  Closed: { label: 'Closed', tone: 'quiet', icon: 'M4 8h8' },
};

@Component({
  selector: 'app-status-tag',
  template: `
    <span class="tag" [class]="view().tone">
      <svg viewBox="0 0 16 16" aria-hidden="true"><path [attr.d]="view().icon" /></svg>{{ view().label }}
    </span>
  `,
  styles: `
    .tag { display: inline-flex; align-items: center; gap: 5px; padding: 2px 9px 2px 6px; border-radius: 4px; font-size: 13px; font-weight: 600; white-space: nowrap; }
    svg { width: 14px; height: 14px; fill: none; stroke: currentColor; stroke-width: 1.8; stroke-linecap: round; stroke-linejoin: round; }
    .good { color: var(--green-800); background: var(--mint-100); }
    .wait { color: var(--amber-ink); background: var(--amber-wash); }
    .bad { color: var(--red-ink); background: var(--red-wash); }
    .quiet { color: var(--muted); background: var(--ground); }
  `,
})
export class StatusTagComponent {
  readonly status = input.required<string>();
  protected readonly view = computed(
    () => STATUSES[this.status()] ?? { label: this.status(), tone: 'quiet' as const, icon: 'M4 8h8' },
  );
}
