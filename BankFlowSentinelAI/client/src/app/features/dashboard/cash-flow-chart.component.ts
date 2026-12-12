import { Component, computed, input, linkedSignal, signal } from '@angular/core';
import { CashFlowMonth } from '../../core/models/bank.models';
import { MoneyPipe } from '../../shared/format';

@Component({
  selector: 'app-cash-flow-chart',
  imports: [MoneyPipe],
  templateUrl: './cash-flow-chart.component.html',
  styleUrl: './cash-flow-chart.component.css',
})
export class CashFlowChartComponent {
  readonly months = input.required<CashFlowMonth[]>();
  readonly titleId = input.required<string>();

  protected readonly asTable = signal(false);
  protected readonly active = signal<number | null>(null);

  protected readonly currencies = computed(() => [...new Set(this.months().map((m) => m.currency))]);

  /** Starts on the currency with the most movement. */
  protected readonly currency = linkedSignal(() => {
    const volume = (c: string) =>
      this.months().filter((m) => m.currency === c).reduce((sum, m) => sum + m.moneyIn + m.moneyOut, 0);
    return [...this.currencies()].sort((a, b) => volume(b) - volume(a))[0] ?? 'USD';
  });

  private readonly rows = computed(() => this.months().filter((m) => m.currency === this.currency()));

  protected readonly scale = computed(() => {
    const max = Math.max(1, ...this.rows().flatMap((m) => [m.moneyIn, m.moneyOut]));
    const rough = max / 4;
    const power = 10 ** Math.floor(Math.log10(rough));
    const step = [1, 2, 2.5, 5, 10].map((n) => n * power).find((n) => n >= rough) ?? 10 * power;
    const count = Math.ceil(max / step);
    const top = step * count;
    const format = new Intl.NumberFormat('en-US', top >= 10_000 ? { notation: 'compact' } : {});
    return { top, ticks: Array.from({ length: count + 1 }, (_, i) => ({ at: (i / count) * 100, label: format.format(i * step) })) };
  });

  protected readonly bars = computed(() =>
    this.rows().map((m) => {
      const date = new Date(m.year, m.month - 1, 1);
      return {
        ...m,
        key: `${m.year}-${m.month}`,
        short: date.toLocaleDateString('en-US', { month: 'short' }),
        long: date.toLocaleDateString('en-US', { month: 'long', year: 'numeric' }),
        inHeight: (m.moneyIn / this.scale().top) * 100,
        outHeight: (m.moneyOut / this.scale().top) * 100,
      };
    }),
  );
}
