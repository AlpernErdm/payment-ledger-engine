import { ArrowLeftRight, Plus, ReceiptText, ShieldCheck, WalletCards } from 'lucide-react';
import { useState } from 'react';
import { useNavigate } from 'react-router';
import { useCustomer, useCustomerAccounts } from '@/api/queries';
import type { Account, Currency } from '@/api/types';
import { useAuth } from '@/auth/AuthContext';
import { PageHeader } from '@/components/layout/PageHeader';
import { Button } from '@/components/ui/Button';
import { Card } from '@/components/ui/Card';
import { EmptyState, InlineError, Skeleton } from '@/components/ui/Feedback';
import { AccountCard } from '@/features/accounts/AccountCard';
import { OpenAccountDialog } from '@/features/customers/OpenAccountDialog';
import { formatMoney } from '@/lib/format';
import { currencyNames } from '@/lib/labels';

function totalsByCurrency(accounts: Account[]): [Currency, number][] {
  const totals = new Map<Currency, number>();
  for (const account of accounts) {
    totals.set(account.currency, (totals.get(account.currency) ?? 0) + account.balance);
  }
  return [...totals.entries()];
}

export function MyAccountsPage() {
  const { session } = useAuth();
  const navigate = useNavigate();
  const customerId = session?.customerId ?? undefined;
  const profile = useCustomer(customerId);
  const accounts = useCustomerAccounts(customerId);
  const [opening, setOpening] = useState(false);

  const list = accounts.data ?? [];
  const totals = totalsByCurrency(list);
  const firstActive = list.find((account) => account.status === 'Active');

  return (
    <>
      <PageHeader
        title={`Merhaba, ${profile.data?.firstName ?? session?.displayName ?? ''}`}
        description="Hesaplarınız, bakiyeleriniz ve para hareketleriniz tek yerde."
        actions={
          <Button icon={<Plus />} onClick={() => setOpening(true)}>
            Yeni hesap aç
          </Button>
        }
      />

      {accounts.isError && <InlineError message="Hesaplarınız yüklenemedi." />}

      <Card className="relative overflow-hidden">
        <div
          aria-hidden
          className="pointer-events-none absolute -right-20 -top-24 size-72 rounded-full bg-accent opacity-[0.08] blur-2xl"
        />
        <div className="relative flex flex-wrap items-end justify-between gap-6 p-6 sm:p-8">
          <div>
            <p className="text-[13px] font-medium text-ink-secondary">Toplam varlık</p>
            {accounts.isPending ? (
              <Skeleton className="mt-3 h-12 w-64" />
            ) : totals.length === 0 ? (
              <p className="mt-2 text-4xl font-semibold tracking-tight text-ink">{formatMoney(0, 'TRY')}</p>
            ) : (
              <div className="mt-2 flex flex-wrap items-baseline gap-x-8 gap-y-2">
                {totals.map(([currency, total]) => (
                  <div key={currency}>
                    <p className="text-4xl font-semibold tracking-tight text-ink">{formatMoney(total, currency)}</p>
                    <p className="mt-1 text-xs text-ink-tertiary">{currencyNames[currency]}</p>
                  </div>
                ))}
              </div>
            )}
          </div>
          <div className="flex flex-wrap gap-2">
            <Button
              variant="secondary"
              icon={<ArrowLeftRight />}
              disabled={!firstActive}
              onClick={() => firstActive && navigate(`/accounts/${firstActive.id}`)}
            >
              Para gönder
            </Button>
            <Button variant="secondary" icon={<ReceiptText />} onClick={() => navigate('/transactions')}>
              İşlem sorgula
            </Button>
          </div>
        </div>
        <div className="relative flex items-center gap-2 border-t border-line bg-surface-sunken/40 px-6 py-3 text-xs text-ink-secondary sm:px-8">
          <ShieldCheck className="size-4 text-positive" aria-hidden />
          Tüm işlemleriniz değiştirilemez bir defterde kayıt altına alınır; tekrar gönderimler ikinci kez işlenmez.
        </div>
      </Card>

      <section className="mt-10">
        <h2 className="mb-4 text-[15px] font-semibold tracking-tight">Hesaplarım</h2>

        {accounts.isPending && (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {[0, 1, 2].map((index) => (
              <Skeleton key={index} className="h-[164px] rounded-2xl" />
            ))}
          </div>
        )}

        {accounts.data && list.length === 0 && (
          <Card>
            <EmptyState
              icon={<WalletCards />}
              title="Henüz hesabınız yok"
              description="TRY, USD, EUR veya GBP cinsinden ilk hesabınızı hemen açabilirsiniz."
              action={
                <Button icon={<Plus />} onClick={() => setOpening(true)}>
                  Hesap aç
                </Button>
              }
            />
          </Card>
        )}

        {list.length > 0 && (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {list.map((account) => (
              <AccountCard key={account.id} account={account} />
            ))}
          </div>
        )}
      </section>

      {customerId && <OpenAccountDialog customerId={customerId} open={opening} onClose={() => setOpening(false)} />}
    </>
  );
}
