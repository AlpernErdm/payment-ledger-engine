import { clsx } from 'clsx';
import { ChevronLeft, Search, UserRound } from 'lucide-react';
import { useState } from 'react';
import { useCustomerAccounts, useCustomerSearch } from '@/api/queries';
import type { Account, Customer } from '@/api/types';
import { AccountStatusBadge } from '@/components/ui/Badge';
import { Avatar } from '@/components/ui/Data';
import { Spinner } from '@/components/ui/Feedback';
import { Input } from '@/components/ui/Form';
import { useDebouncedValue } from '@/hooks/useDebouncedValue';
import { formatAccountNumber, formatMoney } from '@/lib/format';

interface AccountPickerProps {
  source: Account;
  ownerCustomerId: string;
  onSelect: (account: Account) => void;
}

function disabledReason(candidate: Account, source: Account): string | null {
  if (candidate.id === source.id) {
    return 'Kaynak hesap';
  }
  if (candidate.currency !== source.currency) {
    return `${candidate.currency} hesabı`;
  }
  return candidate.status === 'Inactive' ? 'Pasif hesap' : null;
}

interface AccountOptionsProps {
  customerId: string;
  source: Account;
  onSelect: (account: Account) => void;
  title?: string;
}

function AccountOptions({ customerId, source, onSelect, title }: AccountOptionsProps) {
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
    return title ? null : <p className="py-4 text-center text-[13px] text-ink-tertiary">Bu müşterinin uygun hesabı yok.</p>;
  }

  return (
    <div>
      {title && <p className="mb-2 text-xs font-medium text-ink-tertiary">{title}</p>}
      <ul className="space-y-1.5">
        {options.map((account) => {
          const reason = disabledReason(account, source);
          return (
            <li key={account.id}>
              <button
                type="button"
                disabled={Boolean(reason)}
                onClick={() => onSelect(account)}
                className={clsx(
                  'flex w-full items-center justify-between gap-3 rounded-xl border border-line px-3 py-2.5 text-left transition-colors',
                  reason ? 'cursor-not-allowed opacity-50' : 'hover:border-accent hover:bg-accent-soft',
                )}
              >
                <span>
                  <span className="block tabular text-[13px] font-medium tracking-wide text-ink">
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
    </div>
  );
}

export function AccountPicker({ source, ownerCustomerId, onSelect }: AccountPickerProps) {
  const [search, setSearch] = useState('');
  const [customer, setCustomer] = useState<Customer | null>(null);
  const debounced = useDebouncedValue(search.trim());
  const results = useCustomerSearch(debounced, 1, 6);

  if (customer) {
    return (
      <div className="rounded-xl border border-line bg-surface-sunken/50 p-3">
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
    <div className="space-y-3">
      <AccountOptions customerId={ownerCustomerId} source={source} onSelect={onSelect} title="Müşterinin diğer hesapları" />
      <div className="rounded-xl border border-line bg-surface-sunken/50 p-3">
        <p className="mb-2 text-xs font-medium text-ink-tertiary">Başka bir müşteriye gönder</p>
        <Input
          type="search"
          aria-label="Alıcı müşteri ara"
          placeholder="Ad, soyad veya e-posta"
          leading={<Search />}
          value={search}
          onChange={(event) => setSearch(event.target.value)}
        />
        {debounced && (
          <ul className="mt-2 max-h-56 space-y-0.5 overflow-y-auto scrollbar-thin">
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
      </div>
    </div>
  );
}
