import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BankApiService } from '../../../core/api/bank-api.service';
import { loadable } from '../../../core/api/loadable';
import { PaymentStatus } from '../../../core/models/bank.models';
import { AccountNumberPipe, MoneyPipe } from '../../../shared/format';
import { LoadErrorComponent } from '../../../shared/load-error.component';
import { PagerComponent } from '../../../shared/pager.component';
import { StatusTagComponent } from '../../../shared/status-tag.component';

@Component({
  selector: 'app-payment-list',
  imports: [AccountNumberPipe, DatePipe, LoadErrorComponent, MoneyPipe, PagerComponent, RouterLink, StatusTagComponent],
  templateUrl: './payment-list.component.html',
})
export class PaymentListComponent {
  private readonly api = inject(BankApiService);

  protected readonly filters: { label: string; status?: PaymentStatus }[] = [
    { label: 'All' },
    { label: 'Under review', status: 'UnderReview' },
    { label: 'Completed', status: 'Completed' },
    { label: 'Rejected', status: 'Rejected' },
    { label: 'Failed', status: 'Failed' },
  ];
  protected readonly filter = signal(this.filters[0]);
  private readonly page = signal(1);
  protected readonly payments = loadable(() => this.api.payments(this.page(), this.filter().status));

  protected choose(filter: { label: string; status?: PaymentStatus }): void {
    this.filter.set(filter);
    this.goTo(1);
  }

  protected goTo(page: number): void {
    this.page.set(page);
    this.payments.reload();
  }
}
