import { Component, input } from '@angular/core';

@Component({
  selector: 'app-risk-score',
  template: `
    <span class="track" aria-hidden="true"><span [style.width.%]="score()" [class.high]="score() >= 75"></span></span>
    <span><strong>{{ score() }}</strong> of 100</span>
  `,
  styles: `
    :host { display: inline-flex; align-items: center; gap: 10px; white-space: nowrap; }
    .track { width: 72px; height: 8px; border-radius: 4px; background: var(--line); overflow: hidden; }
    .track span { display: block; height: 100%; background: #c98a1b; }
    .track .high { background: #bf3b32; }
  `,
})
export class RiskScoreComponent {
  readonly score = input.required<number>();
}
