import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BankApiService } from '../../core/api/bank-api.service';
import { loadable } from '../../core/api/loadable';
import { LoadErrorComponent } from '../../shared/load-error.component';
import { PagerComponent } from '../../shared/pager.component';

const ACTIONS: Record<string, string> = {
  'customer.registered': 'Customer signed up',
  'signin.succeeded': 'Signed in',
  'signin.failed': 'Sign-in failed',
  'account.opened': 'Account opened',
  'account.freeze': 'Account frozen',
  'account.activate': 'Account unfrozen',
  'account.close': 'Account closed',
  'payment.completed': 'Payment sent',
  'payment.held': 'Payment held',
  'alert.approved': 'Payment approved',
  'alert.rejected': 'Payment rejected',
  'alert.analyzed': 'AI explanation written',
  'assistant.asked': 'Question asked',
};

@Component({
  selector: 'app-audit-log',
  imports: [DatePipe, FormsModule, LoadErrorComponent, PagerComponent],
  templateUrl: './audit-log.component.html',
  styleUrl: './audit-log.component.css',
})
export class AuditLogComponent {
  private readonly api = inject(BankApiService);

  protected typed = '';
  protected readonly search = signal('');
  private readonly page = signal(1);
  protected readonly entries = loadable(() => this.api.audit(this.page(), this.search()));

  protected label(action: string): string {
    return ACTIONS[action] ?? action;
  }

  protected apply(): void {
    const typed = this.typed.trim();
    // Account numbers are shown with spaces but recorded without them.
    this.search.set(/^BF[\d\s]+$/i.test(typed) ? typed.replace(/\s/g, '') : typed);
    this.goTo(1);
  }

  protected goTo(page: number): void {
    this.page.set(page);
    this.entries.reload();
  }
}
