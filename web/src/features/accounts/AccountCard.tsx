import { clsx } from 'clsx';
import { ArrowUpRight } from 'lucide-react';
import { Link } from 'react-router';
import type { Account } from '@/api/types';
import { AccountStatusBadge } from '@/components/ui/Badge';
import { formatAccountNumber, formatMoney } from '@/lib/format';
import { currencyNames } from '@/lib/labels';

export function AccountCard({ account }: { account: Account }) {
  const inactive = account.status === 'Inactive';

  return (
    <Link
      to={`/accounts/${account.id}`}
      className={clsx(
        'group relative flex flex-col overflow-hidden rounded-2xl border border-line bg-surface p-5 shadow-card transition-[box-shadow,transform,border-color] duration-200 hover:-translate-y-0.5 hover:border-line-strong hover:shadow-pop',
        inactive && 'opacity-75',
      )}
    >
      <div aria-hidden className="absolute inset-x-0 top-0 h-px bg-gradient-to-r from-transparent via-accent/40 to-transparent" />
      <div className="flex items-start justify-between gap-3">
        <div className="flex items-center gap-2.5">
          <span className="grid h-7 min-w-11 place-items-center rounded-md bg-surface-sunken px-2 text-xs font-semibold tracking-wide text-ink-secondary ring-1 ring-line">
            {account.currency}
          </span>
          <span className="text-[13px] text-ink-tertiary">{currencyNames[account.currency]}</span>
        </div>
        <ArrowUpRight className="size-4 text-ink-tertiary transition-transform group-hover:-translate-y-0.5 group-hover:translate-x-0.5 group-hover:text-ink" />
      </div>
      <p className="mt-6 text-[26px] font-semibold tracking-tight text-ink">{formatMoney(account.balance, account.currency)}</p>
      <div className="mt-4 flex items-center justify-between gap-3">
        <span className="tabular text-[13px] tracking-wide text-ink-secondary">{formatAccountNumber(account.accountNumber)}</span>
        <AccountStatusBadge status={account.status} />
      </div>
    </Link>
  );
}
