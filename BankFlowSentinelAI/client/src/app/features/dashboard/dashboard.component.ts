import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BankApiService } from '../../core/api/bank-api.service';
import { loadable } from '../../core/api/loadable';
import { AuthService } from '../../core/auth/auth.service';
import { AccountNumberPipe, MoneyPipe } from '../../shared/format';
import { GuillocheComponent } from '../../shared/guilloche.component';
import { LoadErrorComponent } from '../../shared/load-error.component';
import { StatusTagComponent } from '../../shared/status-tag.component';
import { TransactionTableComponent } from '../../shared/transaction-table.component';
import { CashFlowChartComponent } from './cash-flow-chart.component';

@Component({
  selector: 'app-dashboard',
  imports: [
    AccountNumberPipe, CashFlowChartComponent, GuillocheComponent, LoadErrorComponent, MoneyPipe,
    RouterLink, StatusTagComponent, TransactionTableComponent,
  ],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.css',
})
export class DashboardComponent {
  private readonly api = inject(BankApiService);
  private readonly auth = inject(AuthService);

  protected readonly accounts = loadable(() => this.api.accounts());
  protected readonly cashFlow = loadable(() => this.api.cashFlow(6));
  protected readonly recent = loadable(() => this.api.transactions(1, 8));
  protected readonly held = loadable(() => this.api.payments(1, 'UnderReview'));

  protected readonly seed = computed(() => this.auth.user()?.id ?? '');
  protected readonly openAccounts = computed(() => this.accounts.data()?.filter((a) => a.status !== 'Closed') ?? []);

  /** One total per currency. Adding different currencies together would be meaningless. */
  protected readonly totals = computed(() => {
    const totals = new Map<string, number>();
    for (const a of this.openAccounts()) totals.set(a.currency, (totals.get(a.currency) ?? 0) + a.balance);
    return [...totals].map(([currency, amount]) => ({ currency, amount }));
  });

  protected readonly greeting = computed(() => {
    const hour = new Date().getHours();
    const part = hour < 12 ? 'morning' : hour < 18 ? 'afternoon' : 'evening';
    return `Good ${part}, ${this.auth.user()?.displayName.split(' ')[0] ?? ''}`;
  });
}
