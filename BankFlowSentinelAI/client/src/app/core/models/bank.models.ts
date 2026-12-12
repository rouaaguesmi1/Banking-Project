export interface Page<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export type AccountStatus = 'Active' | 'Frozen' | 'Closed';
export type AccountType = 'Checking' | 'Savings';

export interface Account {
  id: string;
  ownerId: string;
  accountNumber: string;
  type: AccountType;
  balance: number;
  currency: string;
  status: AccountStatus;
  frozenByBank: boolean;
  createdAtUtc: string;
}

export interface Transaction {
  id: string;
  accountId: string;
  accountNumber: string;
  paymentId: string | null;
  direction: 'Debit' | 'Credit';
  amount: number;
  currency: string;
  balanceAfter: number;
  description: string;
  counterpartyAccountNumber: string | null;
  isInternal: boolean;
  occurredAtUtc: string;
}

export interface Recipient {
  accountNumber: string;
  holderName: string;
  currency: string;
  isOwnAccount: boolean;
}

export type PaymentStatus = 'UnderReview' | 'Completed' | 'Rejected' | 'Failed';

export interface Payment {
  id: string;
  sourceAccountNumber: string;
  destinationAccountNumber: string;
  amount: number;
  currency: string;
  reference: string;
  status: PaymentStatus;
  statusReason: string | null;
  createdAtUtc: string;
  completedAtUtc: string | null;
}

export interface NewPayment {
  sourceAccountId: string;
  destinationAccountNumber: string;
  amount: number;
  reference: string;
}

export interface CashFlowMonth {
  year: number;
  month: number;
  currency: string;
  moneyIn: number;
  moneyOut: number;
}

export interface AssistantAnswer {
  /** Null when the records answer the question by themselves. */
  answer: string | null;
  /** The AI model that worded the answer, or null when the bank's own code did. */
  model: string | null;
  records: { label: string; lines: string[] }[];
  articles: { article: string; section: string; text: string }[];
}

export interface FraudSignal {
  code: string;
  description: string;
  points: number;
}

export type Suggestion = 'Approve' | 'Reject' | 'AskCustomer';

export interface AlertAnalysis {
  summary: string;
  suggestion: Suggestion;
  model: string | null;
  generatedAtUtc: string;
}

export interface FraudCase {
  id: string;
  score: number;
  signals: FraudSignal[];
  status: 'Open' | 'Approved' | 'Rejected';
  createdAtUtc: string;
  reviewedBy: string | null;
  reviewNote: string | null;
  reviewedAtUtc: string | null;
  customerName: string;
  customerEmail: string;
  customerSinceUtc: string;
  payment: Payment;
  sourceAccount: Account;
  analysis: AlertAnalysis | null;
}

export interface FraudSummary {
  openCount: number;
  approvedCount: number;
  rejectedCount: number;
  oldestOpenUtc: string | null;
}

export interface AuditEntry {
  id: number;
  occurredAtUtc: string;
  actor: string;
  action: string;
  entityType: string;
  entityId: string;
  details: string;
}
