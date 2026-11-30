import { clsx } from 'clsx';
import { CircleAlert, LoaderCircle } from 'lucide-react';
import type { ReactNode } from 'react';

export function Spinner({ className }: { className?: string }) {
  return <LoaderCircle className={clsx('size-5 animate-spin text-ink-tertiary', className)} aria-label="Yükleniyor" />;
}

export function LoadingBlock({ label = 'Yükleniyor' }: { label?: string }) {
  return (
    <div className="flex items-center justify-center gap-2 py-16 text-sm text-ink-tertiary">
      <Spinner className="size-4" />
      {label}
    </div>
  );
}

export function Skeleton({ className }: { className?: string }) {
  return <div className={clsx('animate-pulse rounded-md bg-surface-sunken', className)} />;
}

interface EmptyStateProps {
  icon: ReactNode;
  title: string;
  description?: ReactNode;
  action?: ReactNode;
  className?: string;
}

export function EmptyState({ icon, title, description, action, className }: EmptyStateProps) {
  return (
    <div className={clsx('flex flex-col items-center justify-center px-6 py-14 text-center', className)}>
      <div className="mb-4 grid size-11 place-items-center rounded-xl bg-surface-sunken text-ink-tertiary ring-1 ring-line [&_svg]:size-5">
        {icon}
      </div>
      <p className="text-sm font-semibold text-ink">{title}</p>
      {description && <p className="mt-1 max-w-sm text-[13px] text-ink-secondary">{description}</p>}
      {action && <div className="mt-5">{action}</div>}
    </div>
  );
}

export function InlineError({ title, message }: { title?: string; message: string }) {
  return (
    <div role="alert" className="flex gap-3 rounded-xl border border-negative/20 bg-negative-soft px-4 py-3 text-[13px]">
      <CircleAlert className="mt-0.5 size-4 shrink-0 text-negative" aria-hidden />
      <div>
        {title && <p className="font-semibold text-ink">{title}</p>}
        <p className="text-ink-secondary">{message}</p>
      </div>
    </div>
  );
}
