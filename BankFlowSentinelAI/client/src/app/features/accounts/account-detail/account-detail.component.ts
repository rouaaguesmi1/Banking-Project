import { DatePipe } from '@angular/common';
import { Component, ElementRef, OnInit, inject, input, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BankApiService } from '../../../core/api/bank-api.service';
import { errorMessage } from '../../../core/api/error-message';
import { loadable } from '../../../core/api/loadable';
import { AccountNumberPipe, MoneyPipe } from '../../../shared/format';
import { GuillocheComponent } from '../../../shared/guilloche.component';
import { LoadErrorComponent } from '../../../shared/load-error.component';
import { PagerComponent } from '../../../shared/pager.component';
import { StatusTagComponent } from '../../../shared/status-tag.component';
import { TransactionTableComponent } from '../../../shared/transaction-table.component';

@Component({
  selector: 'app-account-detail',
  imports: [
    AccountNumberPipe, DatePipe, GuillocheComponent, LoadErrorComponent, MoneyPipe, PagerComponent,
    RouterLink, StatusTagComponent, TransactionTableComponent,
  ],
  templateUrl: './account-detail.component.html',
  styleUrl: './account-detail.component.css',
})
export class AccountDetailComponent implements OnInit {
  private readonly api = inject(BankApiService);

  readonly id = input.required<string>();

  protected readonly page = signal(1);
  protected readonly account = loadable(() => this.api.account(this.id()), { immediate: false });
  protected readonly transactions = loadable(() => this.api.transactions(this.page(), 15, this.id()), { immediate: false });

  protected readonly busy = signal(false);
  protected readonly actionError = signal<string | null>(null);
  protected readonly copied = signal(false);
  private readonly closeDialog = viewChild<ElementRef<HTMLDialogElement>>('closeDialog');

  ngOnInit(): void {
    this.account.reload();
    this.transactions.reload();
  }

  protected goTo(page: number): void {
    this.page.set(page);
    this.transactions.reload();
  }

  protected copy(accountNumber: string): void {
    void navigator.clipboard.writeText(accountNumber).then(() => {
      this.copied.set(true);
      setTimeout(() => this.copied.set(false), 2000);
    });
  }

  protected change(action: 'freeze' | 'activate' | 'close'): void {
    this.closeDialog()?.nativeElement.close();
    this.busy.set(true);
    this.actionError.set(null);
    this.api.changeAccount(this.id(), action).subscribe({
      next: (account) => {
        this.account.set(account);
        this.busy.set(false);
      },
      error: (e: unknown) => {
        this.actionError.set(errorMessage(e));
        this.busy.set(false);
      },
    });
  }
}
