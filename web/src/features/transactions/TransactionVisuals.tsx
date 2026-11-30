import { clsx } from 'clsx';
import { ArrowDownLeft, ArrowLeftRight, ArrowUpRight } from 'lucide-react';
import type { EntryDirection, TransactionStatus, TransactionType } from '@/api/types';

export function DirectionIcon({ type, direction }: { type: TransactionType; direction: EntryDirection }) {
  const incoming = direction === 'Credit';
  const Icon = type === 'Transfer' ? ArrowLeftRight : incoming ? ArrowDownLeft : ArrowUpRight;

  return (
    <span
      aria-hidden
      className={clsx(
        'grid size-8 shrink-0 place-items-center rounded-full ring-1 ring-inset [&_svg]:size-4',
        incoming ? 'bg-positive-soft text-positive ring-positive/15' : 'bg-surface-sunken text-ink-secondary ring-line',
      )}
    >
      <Icon />
    </span>
  );
}

export function amountClasses(direction: EntryDirection, status: TransactionStatus): string {
  if (status === 'Failed') {
    return 'text-ink-tertiary line-through decoration-ink-tertiary/60';
  }
  return direction === 'Credit' ? 'text-positive' : 'text-ink';
}
