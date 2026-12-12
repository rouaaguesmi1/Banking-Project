import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BankApiService } from '../../../core/api/bank-api.service';
import { loadable } from '../../../core/api/loadable';
import { MoneyPipe } from '../../../shared/format';
import { LoadErrorComponent } from '../../../shared/load-error.component';
import { PagerComponent } from '../../../shared/pager.component';
import { StatusTagComponent } from '../../../shared/status-tag.component';
import { RiskScoreComponent } from '../risk-score.component';

@Component({
  selector: 'app-review-queue',
  imports: [DatePipe, LoadErrorComponent, MoneyPipe, PagerComponent, RiskScoreComponent, RouterLink, StatusTagComponent],
  templateUrl: './review-queue.component.html',
})
export class ReviewQueueComponent {
  private readonly api = inject(BankApiService);

  protected readonly open = signal(true);
  private readonly page = signal(1);
  protected readonly summary = loadable(() => this.api.fraudSummary());
  protected readonly cases = loadable(() => this.api.fraudCases(this.open(), this.page()));

  protected show(open: boolean): void {
    this.open.set(open);
    this.goTo(1);
  }

  protected goTo(page: number): void {
    this.page.set(page);
    this.cases.reload();
  }
}
