import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { catchError, combineLatest, debounceTime, distinctUntilChanged, map, of, startWith, switchMap } from 'rxjs';
import { BankApiService } from '../../../core/api/bank-api.service';
import { errorMessage } from '../../../core/api/error-message';
import { loadable } from '../../../core/api/loadable';
import { Account, Payment, Recipient } from '../../../core/models/bank.models';
import { AccountNumberPipe, MoneyPipe, formatMoney } from '../../../shared/format';
import { GuillocheComponent } from '../../../shared/guilloche.component';
import { LoadErrorComponent } from '../../../shared/load-error.component';

type Lookup = { state: 'empty' | 'searching' } | { state: 'found'; recipient: Recipient } | { state: 'failed'; message: string };

/** Exactly what the customer saw and confirmed. Later changes to the form or lookup cannot alter it. */
interface Draft {
  source: Account;
  recipient: { accountNumber: string; name: string };
  amount: number;
  reference: string;
  idempotencyKey: string;
}

const ACCOUNT_NUMBER = /^BF\d{9}$/;

@Component({
  selector: 'app-send-money',
  imports: [AccountNumberPipe, GuillocheComponent, LoadErrorComponent, MoneyPipe, ReactiveFormsModule, RouterLink],
  templateUrl: './send-money.component.html',
  styleUrl: './send-money.component.css',
})
export class SendMoneyComponent {
  private readonly api = inject(BankApiService);

  /** Preselected source account, from the query string. */
  readonly from = input<string>();

  protected readonly accounts = loadable(() => this.api.accounts());
  protected readonly step = signal<'details' | 'review' | 'done'>('details');
  protected readonly submitted = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly result = signal<Payment | null>(null);
  protected readonly draft = signal<Draft | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group({
    sourceId: [''],
    kind: ['someone' as 'someone' | 'own'],
    ownId: [''],
    number: [''],
    amount: [null as number | null],
    reference: [''],
  });

  protected readonly value = toSignal(this.form.valueChanges.pipe(startWith(null), map(() => this.form.getRawValue())), {
    initialValue: this.form.getRawValue(),
  });

  protected readonly active = computed(() => this.accounts.data()?.filter((a) => a.status === 'Active') ?? []);
  protected readonly source = computed(() => this.active().find((a) => a.id === this.value().sourceId));
  protected readonly ownTargets = computed(() =>
    this.active().filter((a) => a.id !== this.source()?.id && a.currency === this.source()?.currency),
  );

  private readonly typedNumber = computed(() => this.value().number.replace(/\s/g, '').toUpperCase());

  protected readonly lookup = toSignal(
    combineLatest([toObservable(this.typedNumber).pipe(distinctUntilChanged(), debounceTime(250))]).pipe(
      switchMap(([number]) =>
        !ACCOUNT_NUMBER.test(number)
          ? of<Lookup>({ state: 'empty' })
          : this.api.lookup(number).pipe(
              map((recipient): Lookup => ({ state: 'found', recipient })),
              catchError((e: unknown) => of<Lookup>({ state: 'failed', message: errorMessage(e) })),
              startWith<Lookup>({ state: 'searching' }),
            ),
      ),
      takeUntilDestroyed(),
    ),
    { initialValue: { state: 'empty' } as Lookup },
  );

  /** Who gets the money, once that is known for certain. */
  protected readonly recipient = computed(() => {
    if (this.value().kind === 'own') {
      const own = this.ownTargets().find((a) => a.id === this.value().ownId);
      return own ? { accountNumber: own.accountNumber, name: `Your ${own.type.toLowerCase()} account`, currency: own.currency } : null;
    }
    const lookup = this.lookup();
    return lookup.state === 'found' && lookup.recipient.accountNumber === this.typedNumber()
      ? {
          accountNumber: lookup.recipient.accountNumber,
          name: lookup.recipient.isOwnAccount ? 'Your own account' : lookup.recipient.holderName,
          currency: lookup.recipient.currency,
        }
      : null;
  });

  protected readonly recipientError = computed(() => {
    const source = this.source();
    const recipient = this.recipient();
    if (recipient && source && recipient.accountNumber === source.accountNumber) return 'Choose a different account from the one you are paying from.';
    if (recipient && source && recipient.currency !== source.currency)
      return `This account holds ${recipient.currency}. Pay from a ${recipient.currency} account instead.`;
    const lookup = this.lookup();
    if (this.value().kind === 'someone' && lookup.state === 'failed') return lookup.message;
    if (!recipient && this.submitted())
      return this.value().kind === 'own' ? 'Choose which account to move money to.' : 'Enter an account number: BF followed by 9 digits.';
    return null;
  });

  protected readonly amountError = computed(() => {
    const amount = this.value().amount;
    const source = this.source();
    if (amount === null) return this.submitted() ? 'Enter an amount.' : null;
    if (amount <= 0) return 'Enter an amount above zero.';
    if (Math.abs(amount * 100 - Math.round(amount * 100)) > 1e-6) return 'Use at most 2 decimals.';
    if (source && amount > source.balance) return `You have ${formatMoney(source.balance, source.currency)} in this account.`;
    return null;
  });

  constructor() {
    // Pick the source account once accounts arrive: the linked one if usable, otherwise the first.
    effect(() => {
      const accounts = this.active();
      if (!accounts.length || this.form.controls.sourceId.value) return;
      const linked = accounts.find((a) => a.id === this.from());
      this.form.controls.sourceId.setValue((linked ?? accounts[0]).id);
    });
  }

  protected review(): void {
    this.submitted.set(true);
    const source = this.source();
    const recipient = this.recipient();
    const { amount, reference } = this.form.getRawValue();
    if (!source || !recipient || this.recipientError() || amount === null || this.amountError()) return;

    this.draft.set({
      source,
      recipient,
      amount,
      reference: reference.trim(),
      // One key per reviewed payment. Pressing send again after a lost connection reuses it, so the
      // bank recognises the retry instead of paying twice.
      idempotencyKey: crypto.randomUUID(),
    });
    this.error.set(null);
    this.step.set('review');
  }

  protected send(): void {
    const draft = this.draft();
    if (!draft || this.busy()) return;

    this.busy.set(true);
    this.error.set(null);
    this.api
      .pay(
        {
          sourceAccountId: draft.source.id,
          destinationAccountNumber: draft.recipient.accountNumber,
          amount: draft.amount,
          reference: draft.reference,
        },
        draft.idempotencyKey,
      )
      .subscribe({
        next: (payment) => {
          this.result.set(payment);
          this.busy.set(false);
          this.step.set('done');
        },
        error: (e: unknown) => {
          const unknownOutcome = e instanceof HttpErrorResponse && (e.status === 0 || e.status >= 500);
          this.error.set(
            unknownOutcome
              ? 'We did not get an answer from the bank. Press send again: it is safe, and you will not pay twice.'
              : errorMessage(e),
          );
          this.busy.set(false);
        },
      });
  }

  protected startOver(): void {
    this.form.patchValue({ number: '', ownId: '', amount: null, reference: '' });
    this.submitted.set(false);
    this.result.set(null);
    this.step.set('details');
    this.accounts.reload();
  }
}
