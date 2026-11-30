export type Currency = 'TRY' | 'USD' | 'EUR' | 'GBP';
export type AccountStatus = 'Active' | 'Inactive';
export type TransactionType = 'Deposit' | 'Withdrawal' | 'Transfer';
export type TransactionStatus = 'Pending' | 'Completed' | 'Failed';
export type EntryDirection = 'Debit' | 'Credit';
export type ReportPeriod = 'Daily' | 'Weekly' | 'Monthly';
export type SortField = 'CreatedAt' | 'Amount';
export type SortDirection = 'Asc' | 'Desc';

export const currencies: readonly Currency[] = ['TRY', 'USD', 'EUR', 'GBP'];

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNextPage: boolean;
}

export interface AccessToken {
  accessToken: string;
  tokenType: string;
  expiresIn: number;
}

export interface Customer {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  maskedNationalId: string;
  createdAt: string;
  updatedAt: string;
  version: number;
}

export interface CustomerInput {
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
}

export interface NewCustomerInput extends CustomerInput {
  nationalId: string;
}

export interface Account {
  id: string;
  accountNumber: string;
  customerId: string;
  currency: Currency;
  balance: number;
  status: AccountStatus;
  createdAt: string;
  updatedAt: string;
}

export interface LedgerEntry {
  id: number;
  accountId: string;
  direction: EntryDirection;
  amount: number;
  balanceAfter: number;
  createdAt: string;
}

export interface Transaction {
  id: string;
  referenceNumber: string;
  type: TransactionType;
  status: TransactionStatus;
  amount: number;
  currency: Currency;
  sourceAccountId: string | null;
  destinationAccountId: string | null;
  description: string | null;
  failureCode: string | null;
  failureReason: string | null;
  createdAt: string;
  processedAt: string | null;
  ledgerEntries: LedgerEntry[];
}

export interface HistoryItem {
  id: string;
  referenceNumber: string;
  type: TransactionType;
  status: TransactionStatus;
  direction: EntryDirection;
  amount: number;
  currency: Currency;
  counterpartyAccountId: string | null;
  description: string | null;
  failureCode: string | null;
  createdAt: string;
}

export interface HistoryFilters {
  from?: string;
  to?: string;
  type?: TransactionType;
  status?: TransactionStatus;
  minAmount?: number;
  maxAmount?: number;
  sortBy: SortField;
  sortDirection: SortDirection;
  page: number;
  pageSize: number;
}

export interface CurrencyCashFlow {
  currency: Currency;
  totalInflow: number;
  totalOutflow: number;
  transferVolume: number;
  depositCount: number;
  withdrawalCount: number;
  transferCount: number;
  netFlow: number;
}

export interface CashFlowReport {
  from: string;
  to: string;
  currencies: CurrencyCashFlow[];
}

export interface PeriodicRow {
  periodStart: string;
  currency: Currency;
  transactionCount: number;
  completedCount: number;
  failedCount: number;
  depositAmount: number;
  withdrawalAmount: number;
  transferAmount: number;
}

export interface PeriodicReport {
  period: ReportPeriod;
  from: string;
  to: string;
  accountId: string | null;
  rows: PeriodicRow[];
}

export interface TypeStatistics {
  type: TransactionType;
  total: number;
  completed: number;
  failed: number;
}

export interface FailureReasonCount {
  failureCode: string;
  count: number;
}

export interface StatisticsReport {
  from: string;
  to: string;
  accountId: string | null;
  totalCount: number;
  completedCount: number;
  failedCount: number;
  pendingCount: number;
  successRate: number;
  byType: TypeStatistics[];
  topFailureReasons: FailureReasonCount[];
}

export interface StatementLine {
  entryId: number;
  transactionId: string;
  referenceNumber: string;
  transactionType: TransactionType;
  direction: EntryDirection;
  amount: number;
  balanceAfter: number;
  description: string | null;
  createdAt: string;
}

export interface StatementReport {
  accountId: string;
  accountNumber: string;
  currency: Currency;
  from: string;
  to: string;
  openingBalance: number;
  totalCredits: number;
  totalDebits: number;
  closingBalance: number;
  entryCount: number;
  lines: PagedResult<StatementLine>;
}

export interface DateRange {
  from: string;
  to: string;
}

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  code?: string;
  errors?: Record<string, string[]>;
  traceId?: string;
  transaction?: Transaction;
}

export interface MovementResult {
  transaction: Transaction;
  replayed: boolean;
}

export interface Recipient {
  accountNumber: string;
  currency: Currency;
  status: AccountStatus;
  maskedHolderName: string;
}

export interface TransferDestination {
  accountId?: string;
  accountNumber?: string;
}

export interface CustomerRegistration extends NewCustomerInput {
  password: string;
}
