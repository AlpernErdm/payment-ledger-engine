import { clsx } from 'clsx';
import { CircleCheck, CircleDashed, CirclePause, CircleX, Clock3 } from 'lucide-react';
import type { ReactNode } from 'react';
import type { AccountStatus, TransactionStatus } from '@/api/types';
import { accountStatusLabels, transactionStatusLabels } from '@/lib/labels';

type Tone = 'neutral' | 'positive' | 'negative' | 'caution' | 'accent';

const toneClasses: Record<Tone, string> = {
  neutral: 'bg-surface-sunken text-ink-secondary ring-line',
  positive: 'bg-positive-soft text-positive ring-positive/15',
  negative: 'bg-negative-soft text-negative ring-negative/15',
  caution: 'bg-caution-soft text-caution ring-caution/20',
  accent: 'bg-accent-soft text-accent-ink ring-accent/15',
};

export function Badge({ tone = 'neutral', icon, children }: { tone?: Tone; icon?: ReactNode; children: ReactNode }) {
  return (
    <span
      className={clsx(
        'inline-flex items-center gap-1 whitespace-nowrap rounded-full px-2 py-0.5 text-xs font-medium ring-1 ring-inset [&_svg]:size-3.5',
        toneClasses[tone],
      )}
    >
      {icon}
      {children}
    </span>
  );
}

const transactionTones: Record<TransactionStatus, { tone: Tone; icon: ReactNode }> = {
  Completed: { tone: 'positive', icon: <CircleCheck aria-hidden /> },
  Failed: { tone: 'negative', icon: <CircleX aria-hidden /> },
  Pending: { tone: 'caution', icon: <Clock3 aria-hidden /> },
};

export function TransactionStatusBadge({ status }: { status: TransactionStatus }) {
  const { tone, icon } = transactionTones[status];
  return (
    <Badge tone={tone} icon={icon}>
      {transactionStatusLabels[status]}
    </Badge>
  );
}

export function AccountStatusBadge({ status }: { status: AccountStatus }) {
  return status === 'Active' ? (
    <Badge tone="positive" icon={<CircleDashed aria-hidden />}>
      {accountStatusLabels.Active}
    </Badge>
  ) : (
    <Badge tone="neutral" icon={<CirclePause aria-hidden />}>
      {accountStatusLabels.Inactive}
    </Badge>
  );
}
