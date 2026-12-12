import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { BankApiService } from '../../../core/api/bank-api.service';
import { errorMessage } from '../../../core/api/error-message';
import { loadable } from '../../../core/api/loadable';
import { Suggestion } from '../../../core/models/bank.models';
import { AccountNumberPipe, MoneyPipe } from '../../../shared/format';
import { LoadErrorComponent } from '../../../shared/load-error.component';
import { StatusTagComponent } from '../../../shared/status-tag.component';
import { RiskScoreComponent } from '../risk-score.component';

type Task = 'decide' | 'analyze' | 'account';

@Component({
  selector: 'app-fraud-case',
  imports: [AccountNumberPipe, DatePipe, FormsModule, LoadErrorComponent, MoneyPipe, RiskScoreComponent, RouterLink, StatusTagComponent],
  templateUrl: './fraud-case.component.html',
  styleUrl: './fraud-case.component.css',
})
export class FraudCaseComponent implements OnInit {
  private readonly api = inject(BankApiService);

  readonly id = input.required<string>();

  protected readonly case = loadable(() => this.api.fraudCase(this.id()), { immediate: false });
  protected readonly busy = signal<Task | null>(null);
  protected readonly failure = signal<{ task: Task; message: string } | null>(null);
  protected readonly noteMissing = signal(false);
  protected note = '';

  protected readonly suggestions: Record<Suggestion, string> = {
    Approve: 'Approve',
    Reject: 'Reject',
    AskCustomer: 'Ask the customer first',
  };

  ngOnInit(): void {
    this.case.reload();
  }

  protected decide(decision: 'approve' | 'reject'): void {
    this.noteMissing.set(!this.note.trim());
    if (this.noteMissing()) return;
    this.run('decide', this.api.resolveCase(this.id(), decision, this.note), (updated) => this.case.set(updated));
  }

  protected analyze(): void {
    this.run('analyze', this.api.analyzeCase(this.id()), (analysis) => this.case.set({ ...this.case.data()!, analysis }));
  }

  protected setFrozen(frozen: boolean): void {
    const accountId = this.case.data()!.sourceAccount.id;
    this.run('account', this.api.changeAccount(accountId, frozen ? 'freeze' : 'activate'), (sourceAccount) =>
      this.case.set({ ...this.case.data()!, sourceAccount }),
    );
  }

  private run<T>(task: Task, request: Observable<T>, done: (value: T) => void): void {
    if (this.busy()) return;
    this.busy.set(task);
    this.failure.set(null);
    request.subscribe({
      next: (value) => {
        done(value);
        this.busy.set(null);
      },
      error: (e: unknown) => {
        this.failure.set({ task, message: errorMessage(e) });
        this.busy.set(null);
      },
    });
  }
}
