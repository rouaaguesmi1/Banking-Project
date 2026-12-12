import { Pipe, PipeTransform } from '@angular/core';

export function formatMoney(amount: number, currency: string, signed = false): string {
  return new Intl.NumberFormat('en-US', {
    style: 'currency',
    currency,
    signDisplay: signed ? 'exceptZero' : 'auto',
  })
    .format(amount)
    .replace('-', '−');
}

export function formatAccountNumber(value: string): string {
  return value.replace(/^([A-Z]{2})(\d{3})(\d{3})(\d{3})$/, '$1 $2 $3 $4');
}

/** {{ amount | money: 'USD' }} or {{ amount | money: 'USD' : true }} for an explicit sign. */
@Pipe({ name: 'money' })
export class MoneyPipe implements PipeTransform {
  transform(amount: number, currency: string, signed = false): string {
    return formatMoney(amount, currency, signed);
  }
}

@Pipe({ name: 'accountNumber' })
export class AccountNumberPipe implements PipeTransform {
  transform(value: string): string {
    return formatAccountNumber(value);
  }
}
