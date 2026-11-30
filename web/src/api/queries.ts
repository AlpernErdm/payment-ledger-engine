import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { accountsApi, customersApi, reportsApi, transactionsApi } from './endpoints';
import type { DateRange, HistoryFilters, ReportPeriod } from './types';

export const queryKeys = {
  customers: ['customers'] as const,
  customerSearch: (search: string, page: number, pageSize: number) => ['customers', 'search', search, page, pageSize] as const,
  customer: (customerId: string) => ['customers', 'detail', customerId] as const,
  customerAccounts: (customerId: string) => ['customers', 'accounts', customerId] as const,
  accounts: ['accounts'] as const,
  account: (accountId: string) => ['accounts', 'detail', accountId] as const,
  accountHistory: (accountId: string, filters: HistoryFilters) => ['accounts', 'history', accountId, filters] as const,
  transaction: (transactionId: string) => ['transactions', transactionId] as const,
  transactionByReference: (reference: string) => ['transactions', 'reference', reference] as const,
  reports: ['reports'] as const,
  cashFlow: (range: DateRange) => ['reports', 'cash-flow', range] as const,
  periodic: (range: DateRange, period: ReportPeriod, accountId?: string) =>
    ['reports', 'periodic', range, period, accountId] as const,
  statistics: (range: DateRange, accountId?: string) => ['reports', 'statistics', range, accountId] as const,
  statement: (accountId: string, range: DateRange, page: number) => ['reports', 'statement', accountId, range, page] as const,
};

export function useCustomerSearch(search: string, page: number, pageSize: number) {
  return useQuery({
    queryKey: queryKeys.customerSearch(search, page, pageSize),
    queryFn: ({ signal }) => customersApi.search(search, page, pageSize, signal),
    placeholderData: keepPreviousData,
  });
}

export function useCustomer(customerId: string | undefined) {
  return useQuery({
    queryKey: queryKeys.customer(customerId ?? ''),
    queryFn: ({ signal }) => customersApi.get(customerId ?? '', signal),
    enabled: Boolean(customerId),
  });
}

export function useCustomerAccounts(customerId: string | undefined) {
  return useQuery({
    queryKey: queryKeys.customerAccounts(customerId ?? ''),
    queryFn: ({ signal }) => customersApi.accounts(customerId ?? '', signal),
    enabled: Boolean(customerId),
  });
}

export function useAccount(accountId: string | undefined) {
  return useQuery({
    queryKey: queryKeys.account(accountId ?? ''),
    queryFn: ({ signal }) => accountsApi.get(accountId ?? '', signal),
    enabled: Boolean(accountId),
  });
}

export function useAccountHistory(accountId: string, filters: HistoryFilters) {
  return useQuery({
    queryKey: queryKeys.accountHistory(accountId, filters),
    queryFn: ({ signal }) => accountsApi.history(accountId, filters, signal),
    placeholderData: keepPreviousData,
  });
}

export function useTransaction(transactionId: string | null) {
  return useQuery({
    queryKey: queryKeys.transaction(transactionId ?? ''),
    queryFn: ({ signal }) => transactionsApi.get(transactionId ?? '', signal),
    enabled: Boolean(transactionId),
  });
}

export function useCashFlow(range: DateRange, enabled = true) {
  return useQuery({
    queryKey: queryKeys.cashFlow(range),
    queryFn: ({ signal }) => reportsApi.cashFlow(range, signal),
    placeholderData: keepPreviousData,
    enabled,
  });
}

export function usePeriodicReport(range: DateRange, period: ReportPeriod, accountId?: string, enabled = true) {
  return useQuery({
    queryKey: queryKeys.periodic(range, period, accountId),
    queryFn: ({ signal }) => reportsApi.periodic(range, period, accountId, signal),
    placeholderData: keepPreviousData,
    enabled,
  });
}

export function useStatistics(range: DateRange, accountId?: string, enabled = true) {
  return useQuery({
    queryKey: queryKeys.statistics(range, accountId),
    queryFn: ({ signal }) => reportsApi.statistics(range, accountId, signal),
    placeholderData: keepPreviousData,
    enabled,
  });
}

export function useStatement(accountId: string, range: DateRange, page: number, pageSize: number, enabled = true) {
  return useQuery({
    queryKey: queryKeys.statement(accountId, range, page),
    queryFn: ({ signal }) => reportsApi.statement(accountId, range, page, pageSize, signal),
    placeholderData: keepPreviousData,
    enabled,
  });
}
