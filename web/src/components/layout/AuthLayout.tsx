import { clsx } from 'clsx';
import { LockKeyhole, Sparkles, Workflow } from 'lucide-react';
import type { ReactNode } from 'react';
import { BrandName } from './BrandMark';

const highlights = [
  {
    icon: LockKeyhole,
    title: 'Değiştirilemez defter',
    text: 'Her hareket borç/alacak kaydı ve işlem sonrası bakiyeyle saklanır.',
  },
  { icon: Workflow, title: 'Eşzamanlılık güvencesi', text: 'Satır kilitleri ve idempotency ile çift işlem ve eksi bakiye yok.' },
  { icon: Sparkles, title: 'Anlık raporlama', text: 'Nakit akışı, dönemsel hacim ve başarı oranları tek ekranda.' },
];

function LedgerIllustration() {
  const rows = [
    { label: 'Transfer', amount: '−₺250,00', width: 'w-24' },
    { label: 'Para yatırma', amount: '+₺1.000,50', width: 'w-32' },
    { label: 'Para çekme', amount: '−₺120,00', width: 'w-20' },
  ];

  return (
    <div className="relative mt-12 max-w-sm">
      <div className="absolute -inset-x-6 -bottom-6 top-6 rounded-3xl bg-white/5 blur-2xl" />
      <div className="relative rounded-2xl border border-white/15 bg-white/10 p-5 shadow-2xl backdrop-blur-md">
        <div className="flex items-center justify-between">
          <p className="text-xs font-medium uppercase tracking-[0.14em] text-white/60">Kullanılabilir bakiye</p>
          <span className="rounded-full bg-white/15 px-2 py-0.5 text-[11px] font-medium text-white/80">TRY</span>
        </div>
        <p className="mt-2 text-3xl font-semibold tracking-tight text-white">₺48.630,50</p>
        <div className="mt-5 space-y-3">
          {rows.map((row) => (
            <div key={row.label} className="flex items-center justify-between gap-4">
              <div className="flex items-center gap-3">
                <span className="size-2 rounded-full bg-white/70" />
                <span className={clsx('h-2 rounded-full bg-white/25', row.width)} />
              </div>
              <span className="tabular text-sm font-medium text-white/85">{row.amount}</span>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}

function BrandPanel() {
  return (
    <section className="relative hidden overflow-hidden bg-[#0f3f7a] px-14 py-12 text-white lg:flex lg:flex-col lg:justify-between">
      <div
        aria-hidden
        className="absolute inset-0 opacity-[0.12]"
        style={{
          backgroundImage:
            'linear-gradient(to right, rgba(255,255,255,.5) 1px, transparent 1px), linear-gradient(to bottom, rgba(255,255,255,.5) 1px, transparent 1px)',
          backgroundSize: '44px 44px',
          maskImage: 'radial-gradient(ellipse at 30% 20%, black 20%, transparent 75%)',
        }}
      />
      <div aria-hidden className="absolute -right-32 -top-32 size-[520px] rounded-full bg-[#2370cd] opacity-60 blur-3xl" />
      <div aria-hidden className="absolute -bottom-40 -left-24 size-[420px] rounded-full bg-[#00a888] opacity-25 blur-3xl" />

      <div className="relative flex items-center gap-2.5">
        <svg viewBox="0 0 32 32" aria-hidden className="size-8">
          <rect width="32" height="32" rx="9" fill="rgba(255,255,255,.16)" />
          <rect x="8" y="9" width="16" height="3" rx="1.5" fill="#fff" />
          <rect x="8" y="14.5" width="11" height="3" rx="1.5" fill="#fff" opacity="0.75" />
          <rect x="8" y="20" width="7" height="3" rx="1.5" fill="#fff" opacity="0.5" />
        </svg>
        <span className="text-[15px] font-semibold tracking-tight">Ledger</span>
      </div>

      <div className="relative">
        <h1 className="max-w-md text-4xl font-semibold leading-[1.15] tracking-tight">
          Her kuruşun izi,
          <br />
          tek bir defterde.
        </h1>
        <p className="mt-4 max-w-md text-[15px] leading-relaxed text-white/70">
          Hesaplarınızı yönetin, para hareketlerini güvenle gerçekleştirin ve tüm finansal akışı gerçek zamanlı izleyin.
        </p>
        <LedgerIllustration />
      </div>

      <ul className="relative grid grid-cols-3 gap-6">
        {highlights.map(({ icon: Icon, title, text }) => (
          <li key={title}>
            <Icon className="size-5 text-white/80" aria-hidden />
            <p className="mt-3 text-sm font-semibold">{title}</p>
            <p className="mt-1 text-[13px] leading-relaxed text-white/60">{text}</p>
          </li>
        ))}
      </ul>
    </section>
  );
}

export function AuthLayout({ children }: { children: ReactNode }) {
  return (
    <div className="grid min-h-dvh lg:grid-cols-[1.05fr_1fr]">
      <BrandPanel />
      <section className="flex items-center justify-center px-6 py-12">
        <div className="w-full max-w-[400px] animate-rise-in">
          <div className="mb-10 lg:hidden">
            <BrandName />
          </div>
          {children}
        </div>
      </section>
    </div>
  );
}
