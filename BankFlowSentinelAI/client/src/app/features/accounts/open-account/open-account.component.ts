import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { BankApiService } from '../../../core/api/bank-api.service';
import { errorMessage } from '../../../core/api/error-message';
import { AccountType } from '../../../core/models/bank.models';

@Component({
  selector: 'app-open-account',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './open-account.component.html',
})
export class OpenAccountComponent {
  private readonly api = inject(BankApiService);
  private readonly router = inject(Router);

  protected readonly types: { value: AccountType; note: string }[] = [
    { value: 'Checking', note: 'For everyday payments' },
    { value: 'Savings', note: 'For money you want to set aside' },
  ];
  protected readonly currencies = ['USD', 'EUR', 'GBP'];
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group({
    type: ['Checking' as AccountType],
    currency: ['USD'],
    openingBalance: [1000, [Validators.required, Validators.min(0), Validators.max(50_000), Validators.pattern(/^\d+(\.\d{1,2})?$/)]],
  });

  protected submit(): void {
    if (this.form.invalid || this.busy()) return;
    const { type, currency, openingBalance } = this.form.getRawValue();

    this.busy.set(true);
    this.error.set(null);
    this.api.openAccount(type, currency, openingBalance).subscribe({
      next: (account) => void this.router.navigate(['/accounts', account.id]),
      error: (e: unknown) => {
        this.error.set(errorMessage(e));
        this.busy.set(false);
      },
    });
  }
}
