import { request, send } from './client';
import type {
  AccessToken,
  Account,
  AccountStatus,
  CashFlowReport,
  Currency,
  Customer,
  CustomerInput,
  CustomerRegistration,
  DateRange,
  HistoryFilters,
  HistoryItem,
  MovementResult,
  NewCustomerInput,
  PagedResult,
  PeriodicReport,
  Recipient,
  ReportPeriod,
  StatementReport,
  StatisticsReport,
  Transaction,
  TransferDestination,
} from './types';

const base = '/api/v1';

export const authApi = {
  issueToken: (clientId: string, clientSecret: string) =>
    request<AccessToken>(`${base}/auth/token`, { method: 'POST', body: { clientId, clientSecret } }),
  issueCustomerToken: (email: string, password: string) =>
    request<AccessToken>(`${base}/auth/customers/token`, { method: 'POST', body: { email, password } }),
  registerCustomer: (input: CustomerRegistration) =>
    request<AccessToken>(`${base}/auth/customers/register`, { method: 'POST', body: input }),
  activateDigitalBanking: (nationalId: string, email: string, password: string) =>
    request<undefined>(`${base}/auth/customers/activate`, { method: 'POST', body: { nationalId, email, password } }),
};

export const customersApi = {
  search: (search: string, page: number, pageSize: number, signal?: AbortSignal) =>
    request<PagedResult<Customer>>(`${base}/customers`, { query: { search, page, pageSize }, signal }),
  get: (customerId: string, signal?: AbortSignal) => request<Customer>(`${base}/customers/${customerId}`, { signal }),
  create: (input: NewCustomerInput) => request<Customer>(`${base}/customers`, { method: 'POST', body: input }),
  update: (customerId: string, input: CustomerInput, version: number) =>
    request<Customer>(`${base}/customers/${customerId}`, {
      method: 'PUT',
      body: input,
      headers: { 'If-Match': `"${version}"` },
    }),
  accounts: (customerId: string, signal?: AbortSignal) =>
    request<Account[]>(`${base}/customers/${customerId}/accounts`, { signal }),
  openAccount: (customerId: string, currency: Currency) =>
    request<Account>(`${base}/customers/${customerId}/accounts`, { method: 'POST', body: { currency } }),
};

export const accountsApi = {
  get: (accountId: string, signal?: AbortSignal) => request<Account>(`${base}/accounts/${accountId}`, { signal }),
  recipient: (accountNumber: string, signal?: AbortSignal) =>
    request<Recipient>(`${base}/accounts/recipient`, { query: { accountNumber }, signal }),
  changeStatus: (accountId: string, status: AccountStatus) =>
    request<Account>(`${base}/accounts/${accountId}/status`, { method: 'PUT', body: { status } }),
  history: (accountId: string, filters: HistoryFilters, signal?: AbortSignal) =>
    request<PagedResult<HistoryItem>>(`${base}/accounts/${accountId}/transactions`, {
      query: { ...filters },
      signal,
    }),
};

async function moveMoney(resource: string, body: object, idempotencyKey: string): Promise<MovementResult> {
  const { data, headers } = await send<Transaction>(`${base}/transactions/${resource}`, {
    method: 'POST',
    body,
    headers: { 'Idempotency-Key': idempotencyKey },
  });
  return { transaction: data, replayed: headers.get('Idempotent-Replayed') === 'true' };
}

export const transactionsApi = {
  deposit: (accountId: string, amount: number, description: string | undefined, idempotencyKey: string) =>
    moveMoney('deposits', { accountId, amount, description }, idempotencyKey),
  withdraw: (accountId: string, amount: number, description: string | undefined, idempotencyKey: string) =>
    moveMoney('withdrawals', { accountId, amount, description }, idempotencyKey),
  transfer: (
    sourceAccountId: string,
    destination: TransferDestination,
    amount: number,
    description: string | undefined,
    idempotencyKey: string,
  ) =>
    moveMoney(
      'transfers',
      {
        sourceAccountId,
        destinationAccountId: destination.accountId,
        destinationAccountNumber: destination.accountNumber,
        amount,
        description,
      },
      idempotencyKey,
    ),
  get: (transactionId: string, signal?: AbortSignal) => request<Transaction>(`${base}/transactions/${transactionId}`, { signal }),
  getByReference: (referenceNumber: string, signal?: AbortSignal) =>
    request<Transaction>(`${base}/transactions/by-reference/${encodeURIComponent(referenceNumber)}`, { signal }),
};

export const reportsApi = {
  cashFlow: (range: DateRange, signal?: AbortSignal) =>
    request<CashFlowReport>(`${base}/reports/cash-flow`, { query: { ...range }, signal }),
  periodic: (range: DateRange, period: ReportPeriod, accountId?: string, signal?: AbortSignal) =>
    request<PeriodicReport>(`${base}/reports/periodic`, { query: { ...range, period, accountId }, signal }),
  statistics: (range: DateRange, accountId?: string, signal?: AbortSignal) =>
    request<StatisticsReport>(`${base}/reports/statistics`, { query: { ...range, accountId }, signal }),
  statement: (accountId: string, range: DateRange, page: number, pageSize: number, signal?: AbortSignal) =>
    request<StatementReport>(`${base}/reports/accounts/${accountId}/statement`, {
      query: { ...range, page, pageSize },
      signal,
    }),
};
