import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { Transaction } from '../core/models/bank.models';
import { AccountNumberPipe, MoneyPipe } from './format';

@Component({
  selector: 'app-transaction-table',
  imports: [AccountNumberPipe, DatePipe, MoneyPipe],
  template: `
    <div class="table-scroll" tabindex="0" role="region" [attr.aria-label]="label()">
      <table>
        <thead>
          <tr>
            <th scope="col">Date</th>
            <th scope="col">Description</th>
            @if (showAccount()) { <th scope="col" class="wide">Account</th> }
            <th scope="col" class="number">Amount</th>
            @if (!showAccount()) { <th scope="col" class="number wide">Balance</th> }
          </tr>
        </thead>
        <tbody>
          @for (t of transactions(); track t.id) {
            <tr>
              <td class="date">{{ t.occurredAtUtc | date: 'MMM d, y' }}</td>
              <td>
                <span class="description">{{ t.description }}</span>
                @if (t.counterpartyAccountNumber; as other) {
                  <span class="sub">
                    {{ t.isInternal ? (t.direction === 'Debit' ? 'To your account' : 'From your account') : t.direction === 'Debit' ? 'To' : 'From' }}
                    {{ other | accountNumber }}
                  </span>
                }
              </td>
              @if (showAccount()) { <td class="wide sub-cell">{{ t.accountNumber | accountNumber }}</td> }
              <td class="number amount" [class.in]="t.direction === 'Credit'">
                {{ (t.direction === 'Credit' ? t.amount : -t.amount) | money: t.currency : true }}
              </td>
              @if (!showAccount()) { <td class="number wide sub-cell">{{ t.balanceAfter | money: t.currency }}</td> }
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: `
    .date { white-space: nowrap; color: var(--muted); }
    .description { display: block; font-weight: 600; overflow-wrap: anywhere; }
    .amount { font-weight: 600; white-space: nowrap; }
    .amount.in { color: var(--green-700); }
    .sub-cell { color: var(--muted); white-space: nowrap; }
    @media (max-width: 640px) { .wide { display: none; } }
  `,
})
export class TransactionTableComponent {
  readonly transactions = input.required<Transaction[]>();
  readonly label = input('Transactions');
  /** Show which account each line belongs to, instead of its running balance. */
  readonly showAccount = input(false);
}
