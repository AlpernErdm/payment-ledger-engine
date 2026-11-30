import { clsx } from 'clsx';
import { Check, Copy } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import type { Currency } from '@/api/types';
import { formatMoney, initials } from '@/lib/format';

export function Money({
  amount,
  currency,
  className,
  tabular = true,
}: {
  amount: number;
  currency: Currency;
  className?: string;
  tabular?: boolean;
}) {
  return <span className={clsx(tabular && 'tabular', 'whitespace-nowrap', className)}>{formatMoney(amount, currency)}</span>;
}

export function Avatar({ firstName, lastName, size = 'md' }: { firstName: string; lastName: string; size?: 'sm' | 'md' | 'lg' }) {
  const sizes = { sm: 'size-8 text-xs', md: 'size-9 text-[13px]', lg: 'size-14 text-lg' };
  return (
    <span
      aria-hidden
      className={clsx(
        'grid shrink-0 place-items-center rounded-full bg-accent-soft font-semibold text-accent-ink ring-1 ring-accent/10',
        sizes[size],
      )}
    >
      {initials(firstName, lastName)}
    </span>
  );
}

export function CopyButton({ value, label }: { value: string; label: string }) {
  const [copied, setCopied] = useState(false);

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(value);
      setCopied(true);
      window.setTimeout(() => setCopied(false), 1500);
    } catch {
      setCopied(false);
    }
  };

  return (
    <button
      type="button"
      onClick={copy}
      aria-label={label}
      title={label}
      className="inline-grid size-6 place-items-center rounded-md text-ink-tertiary transition-colors hover:bg-surface-sunken hover:text-ink [&_svg]:size-3.5"
    >
      {copied ? <Check className="text-positive" /> : <Copy />}
    </button>
  );
}

export function DescriptionList({ items }: { items: { term: string; value: ReactNode }[] }) {
  return (
    <dl className="divide-y divide-line">
      {items.map((item) => (
        <div key={item.term} className="flex items-center justify-between gap-6 py-2.5 text-[13px]">
          <dt className="text-ink-secondary">{item.term}</dt>
          <dd className="min-w-0 text-right font-medium text-ink">{item.value}</dd>
        </div>
      ))}
    </dl>
  );
}

export const tableClasses = {
  wrapper: 'scrollbar-thin overflow-x-auto',
  table: 'w-full border-collapse text-left text-[13px]',
  head: 'border-b border-line text-xs font-medium text-ink-tertiary',
  headCell: 'whitespace-nowrap px-5 py-2.5 font-medium',
  row: 'border-b border-line last:border-b-0 transition-colors',
  interactiveRow: 'cursor-pointer hover:bg-surface-sunken/70 focus-visible:bg-surface-sunken/70',
  cell: 'whitespace-nowrap px-5 py-3 align-middle',
};
