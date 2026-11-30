import { clsx } from 'clsx';

export function BrandMark({ className }: { className?: string }) {
  return (
    <svg viewBox="0 0 32 32" aria-hidden className={clsx('size-8', className)}>
      <rect width="32" height="32" rx="9" className="fill-accent" />
      <rect x="8" y="9" width="16" height="3" rx="1.5" fill="#fff" />
      <rect x="8" y="14.5" width="11" height="3" rx="1.5" fill="#fff" opacity="0.75" />
      <rect x="8" y="20" width="7" height="3" rx="1.5" fill="#fff" opacity="0.5" />
    </svg>
  );
}

export function BrandName() {
  return (
    <div className="flex items-center gap-2.5">
      <BrandMark />
      <div className="leading-tight">
        <p className="text-[15px] font-semibold tracking-tight text-ink">Ledger</p>
        <p className="text-[11px] font-medium uppercase tracking-[0.12em] text-ink-tertiary">Payment engine</p>
      </div>
    </div>
  );
}
