import { Component, computed, input } from '@angular/core';

/**
 * A guilloché: the engraved line pattern printed on banknotes and cheques. The seed decides the
 * shape, so an account number always draws the same pattern and people can recognise an account
 * by sight. Purely visual; always show the number as text next to it.
 */
@Component({
  selector: 'app-guilloche',
  template: `
    <svg viewBox="-100 -100 200 200" aria-hidden="true" focusable="false">
      @for (path of paths(); track $index) {
        <path [attr.d]="path" fill="none" stroke="currentColor" [attr.stroke-width]="strokeWidth()" />
      }
    </svg>
  `,
  styles: `
    :host { display: block; aspect-ratio: 1; }
    svg { display: block; width: 100%; height: 100%; overflow: visible; }
  `,
})
export class GuillocheComponent {
  readonly seed = input.required<string>();
  /** Fine detail for large sizes. Small emblems need fewer, heavier lines to stay legible. */
  readonly detailed = input(false);

  protected readonly strokeWidth = computed(() => (this.detailed() ? 0.35 : 1.7));

  protected readonly paths = computed(() => {
    const random = seededRandom(this.seed());
    const petals = 5 + Math.floor(random() * 8);
    const ripple = petals * (2 + Math.floor(random() * 2));
    const depth = 0.2 + random() * 0.16;
    const twist = random() * Math.PI;
    const lines = this.detailed() ? 22 : 5;
    const steps = this.detailed() ? 480 : 200;

    return Array.from({ length: lines }, (_, line) => {
      const phase = (line / lines) * Math.PI * 2;
      let d = '';
      for (let i = 0; i < steps; i++) {
        const angle = (i / steps) * Math.PI * 2;
        const radius =
          96 * (1 - depth - 0.09 + depth * Math.cos(petals * angle + phase) + 0.09 * Math.cos(ripple * angle - phase + twist));
        d += `${i ? 'L' : 'M'}${(radius * Math.cos(angle)).toFixed(2)} ${(radius * Math.sin(angle)).toFixed(2)}`;
      }
      return d + 'Z';
    });
  });
}

/** Small deterministic generator (FNV-1a hash into mulberry32). Not for anything security-related. */
function seededRandom(seed: string): () => number {
  let state = 2166136261;
  for (const char of seed) state = Math.imul(state ^ char.charCodeAt(0), 16777619);
  return () => {
    state = (state + 0x6d2b79f5) | 0;
    let t = Math.imul(state ^ (state >>> 15), 1 | state);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}
