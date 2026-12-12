import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  Account,
  AccountType,
  AlertAnalysis,
  AssistantAnswer,
  AuditEntry,
  CashFlowMonth,
  FraudCase,
  FraudSummary,
  NewPayment,
  Page,
  Payment,
  PaymentStatus,
  Recipient,
  Transaction,
} from '../models/bank.models';

@Injectable({ providedIn: 'root' })
export class BankApiService {
  private readonly http = inject(HttpClient);
  private readonly url = environment.apiUrl;

  accounts(): Observable<Account[]> {
    return this.http.get<Account[]>(`${this.url}/accounts`);
  }

  account(id: string): Observable<Account> {
    return this.http.get<Account>(`${this.url}/accounts/${id}`);
  }

  openAccount(type: AccountType, currency: string, openingBalance: number): Observable<Account> {
    return this.http.post<Account>(`${this.url}/accounts`, { type, currency, openingBalance });
  }

  changeAccount(id: string, action: 'freeze' | 'activate' | 'close'): Observable<Account> {
    return this.http.post<Account>(`${this.url}/accounts/${id}/${action}`, null);
  }

  lookup(accountNumber: string): Observable<Recipient> {
    return this.http.get<Recipient>(`${this.url}/accounts/lookup`, { params: { accountNumber } });
  }

  transactions(page: number, pageSize: number, accountId?: string): Observable<Page<Transaction>> {
    const path = accountId ? `accounts/${accountId}/transactions` : 'transactions';
    return this.http.get<Page<Transaction>>(`${this.url}/${path}`, { params: { page, pageSize } });
  }

  cashFlow(months: number): Observable<CashFlowMonth[]> {
    return this.http.get<CashFlowMonth[]>(`${this.url}/insights/cash-flow`, { params: { months } });
  }

  /** Reuse the same key when retrying, so a lost response can never cause a second payment. */
  pay(payment: NewPayment, idempotencyKey: string): Observable<Payment> {
    return this.http.post<Payment>(`${this.url}/payments`, payment, { headers: { 'Idempotency-Key': idempotencyKey } });
  }

  payments(page: number, status?: PaymentStatus): Observable<Page<Payment>> {
    return this.http.get<Page<Payment>>(`${this.url}/payments`, { params: { page, pageSize: 15, ...(status && { status }) } });
  }

  ask(question: string): Observable<AssistantAnswer> {
    return this.http.post<AssistantAnswer>(`${this.url}/assistant/questions`, { question });
  }

  fraudSummary(): Observable<FraudSummary> {
    return this.http.get<FraudSummary>(`${this.url}/fraud/summary`);
  }

  fraudCases(open: boolean, page: number): Observable<Page<FraudCase>> {
    return this.http.get<Page<FraudCase>>(`${this.url}/fraud/alerts`, { params: { open, page, pageSize: 15 } });
  }

  fraudCase(id: string): Observable<FraudCase> {
    return this.http.get<FraudCase>(`${this.url}/fraud/alerts/${id}`);
  }

  resolveCase(id: string, decision: 'approve' | 'reject', note: string): Observable<FraudCase> {
    return this.http.post<FraudCase>(`${this.url}/fraud/alerts/${id}/${decision}`, { note });
  }

  analyzeCase(id: string): Observable<AlertAnalysis> {
    return this.http.post<AlertAnalysis>(`${this.url}/fraud/alerts/${id}/analysis`, null);
  }

  audit(page: number, search: string): Observable<Page<AuditEntry>> {
    return this.http.get<Page<AuditEntry>>(`${this.url}/audit`, { params: { page, pageSize: 25, search } });
  }
}
