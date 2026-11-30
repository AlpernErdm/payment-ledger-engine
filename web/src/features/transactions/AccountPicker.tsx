import { useQuery } from '@tanstack/react-query';
import { clsx } from 'clsx';
import { ChevronLeft, Hash, Search, UserRound } from 'lucide-react';
import { useState } from 'react';
import { accountsApi } from '@/api/endpoints';
import { useCustomerAccounts, useCustomerSearch } from '@/api/queries';
import type { Account, Customer, Recipient } from '@/api/types';
import { useAuth } from '@/auth/AuthContext';
import { AccountStatusBadge } from '@/components/ui/Badge';
import { Button } from '@/components/ui/Button';
import { Avatar } from '@/components/ui/Data';
import { Spinner } from '@/components/ui/Feedback';
import { Input } from '@/components/ui/Form';
import { useDebouncedValue } from '@/hooks/useDebouncedValue';
import { formatAccountNumber, formatMoney } from '@/lib/format';

export type SelectedDestination = { kind: 'account'; account: Account } | { kind: 'number'; recipient: Recipient };

interface AccountPickerProps {
  source: Account;
  onSelect: (destination: SelectedDestination) => void;
}

function disabledReason(candidate: { accountNumber: string; currency: string; status: string }, source: Account): string | null {
  if (candidate.accountNumber === source.accountNumber) {
    return 'Kaynak hesap';
  }
  if (candidate.currency !== source.currency) {
    return `${candidate.currency} hesabı, transfer ${source.currency} cinsinden`;
  }
  return candidate.status === 'Inactive' ? 'Pasif hesap' : null;
}

function Section({ title, children, className }: { title: string; children: React.ReactNode; className?: string }) {
  return (
    <div className={clsx('rounded-xl border border-line bg-surface-sunken/50 p-3', className)}>
      <p className="mb-2 text-xs font-medium text-ink-tertiary">{title}</p>
      {children}
    </div>
  );
}

function AccountOptions({
  customerId,
  source,
  onSelect,
  hideWhenEmpty,
}: {
  customerId: string;
  source: Account;
  onSelect: (destination: SelectedDestination) => void;
  hideWhenEmpty?: boolean;
}) {
  const accounts = useCustomerAccounts(customerId);

  if (accounts.isPending) {
    return (
      <div className="flex justify-center py-6">
        <Spinner />
      </div>
    );
  }

  const options = (accounts.data ?? []).filter((account) => account.id !== source.id);
  if (options.length === 0) {
    return hideWhenEmpty ? null : <p className="py-4 text-center text-[13px] text-ink-tertiary">Uygun hesap yok.</p>;
  }

  return (
    <ul className="space-y-1.5">
      {options.map((account) => {
        const reason = disabledReason(account, source);
        return (
          <li key={account.id}>
            <button
              type="button"
              disabled={Boolean(reason)}
              onClick={() => onSelect({ kind: 'account', account })}
              className={clsx(
                'flex w-full items-center justify-between gap-3 rounded-xl border border-line bg-surface px-3 py-2.5 text-left transition-colors',
                reason ? 'cursor-not-allowed opacity-50' : 'hover:border-accent hover:bg-accent-soft',
              )}
            >
              <span>
                <span className="tabular block text-[13px] font-medium tracking-wide text-ink">
                  {formatAccountNumber(account.accountNumber)}
                </span>
                <span className="block text-xs text-ink-tertiary">
                  {reason ?? formatMoney(account.balance, account.currency)}
                </span>
              </span>
              <AccountStatusBadge status={account.status} />
            </button>
          </li>
        );
      })}
    </ul>
  );
}

function AccountNumberLookup({ source, onSelect }: AccountPickerProps) {
  const [input, setInput] = useState('');
  const accountNumber = input.replace(/\D/g, '');
  const complete = accountNumber.length === 16;

  const lookup = useQuery({
    queryKey: ['accounts', 'recipient', accountNumber],
    queryFn: ({ signal }) => accountsApi.recipient(accountNumber, signal),
    enabled: complete,
    retry: false,
  });

  const reason = lookup.data ? disabledReason(lookup.data, source) : null;

  return (
    <div className="space-y-2">
      <Input
        aria-label="Alıcı hesap numarası"
        inputMode="numeric"
        placeholder="16 haneli hesap numarası"
        leading={<Hash />}
        value={formatAccountNumber(accountNumber)}
        maxLength={19}
        onChange={(event) => setInput(event.target.value)}
        className="tabular tracking-wider"
      />
      {complete && lookup.isPending && (
        <div className="flex justify-center py-3">
          <Spinner />
        </div>
      )}
      {complete && lookup.isError && <p className="px-1 text-[13px] text-negative">Bu numarayla bir hesap bulunamadı.</p>}
      {lookup.data && (
        <div className="flex items-center justify-between gap-3 rounded-xl border border-line bg-surface px-3 py-2.5">
          <div className="flex min-w-0 items-center gap-3">
            <span className="grid size-8 shrink-0 place-items-center rounded-full bg-accent-soft text-accent-ink">
              <UserRound className="size-4" />
            </span>
            <div className="min-w-0">
              <p className="truncate text-[13px] font-semibold tracking-wide text-ink">{lookup.data.maskedHolderName}</p>
              <p className="text-xs text-ink-tertiary">{reason ?? `${lookup.data.currency} hesabı`}</p>
            </div>
          </div>
          <Button size="sm" disabled={Boolean(reason)} onClick={() => onSelect({ kind: 'number', recipient: lookup.data })}>
            Seç
          </Button>
        </div>
      )}
    </div>
  );
}

function CustomerSearchPicker({ source, onSelect }: AccountPickerProps) {
  const [search, setSearch] = useState('');
  const [customer, setCustomer] = useState<Customer | null>(null);
  const debounced = useDebouncedValue(search.trim());
  const results = useCustomerSearch(debounced, 1, 6);

  if (customer) {
    return (
      <div>
        <button
          type="button"
          onClick={() => setCustomer(null)}
          className="mb-3 inline-flex items-center gap-1 text-[13px] font-medium text-ink-secondary hover:text-ink"
        >
          <ChevronLeft className="size-4" />
          {customer.firstName} {customer.lastName}
        </button>
        <AccountOptions customerId={customer.id} source={source} onSelect={onSelect} />
      </div>
    );
  }

  return (
    <>
      <Input
        type="search"
        aria-label="Alıcı müşteri ara"
        placeholder="Ad, soyad veya e-posta"
        leading={<Search />}
        value={search}
        onChange={(event) => setSearch(event.target.value)}
      />
      {debounced && (
        <ul className="scrollbar-thin mt-2 max-h-56 space-y-0.5 overflow-y-auto">
          {results.isPending && (
            <li className="flex justify-center py-4">
              <Spinner />
            </li>
          )}
          {results.data?.items.length === 0 && (
            <li className="flex items-center gap-2 px-2 py-3 text-[13px] text-ink-tertiary">
              <UserRound className="size-4" />
              Eşleşen müşteri yok
            </li>
          )}
          {results.data?.items.map((candidate) => (
            <li key={candidate.id}>
              <button
                type="button"
                onClick={() => setCustomer(candidate)}
                className="flex w-full items-center gap-3 rounded-lg px-2 py-2 text-left transition-colors hover:bg-surface"
              >
                <Avatar firstName={candidate.firstName} lastName={candidate.lastName} size="sm" />
                <span className="min-w-0">
                  <span className="block truncate text-[13px] font-medium text-ink">
                    {candidate.firstName} {candidate.lastName}
                  </span>
                  <span className="block truncate text-xs text-ink-tertiary">{candidate.email}</span>
                </span>
              </button>
            </li>
          ))}
        </ul>
      )}
    </>
  );
}

export function AccountPicker({ source, onSelect }: AccountPickerProps) {
  const { can } = useAuth();

  return (
    <div className="space-y-3">
      <OwnAccounts
        source={source}
        onSelect={onSelect}
        title={can.isCustomer ? 'Kendi hesaplarım' : 'Müşterinin diğer hesapları'}
      />
      <Section title="Hesap numarasıyla gönder">
        <AccountNumberLookup source={source} onSelect={onSelect} />
      </Section>
      {can.browseCustomers && (
        <Section title="Müşteri arayarak gönder">
          <CustomerSearchPicker source={source} onSelect={onSelect} />
        </Section>
      )}
    </div>
  );
}

function OwnAccounts({ source, onSelect, title }: AccountPickerProps & { title: string }) {
  const accounts = useCustomerAccounts(source.customerId);
  const hasOthers = (accounts.data ?? []).some((account) => account.id !== source.id);

  if (!hasOthers) {
    return null;
  }

  return (
    <Section title={title}>
      <AccountOptions customerId={source.customerId} source={source} onSelect={onSelect} hideWhenEmpty />
    </Section>
  );
}
