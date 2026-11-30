import { useMutation, useQueryClient } from '@tanstack/react-query';
import { ArrowDownLeft, ArrowLeftRight, ArrowUpRight, CirclePause, CirclePlay } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import { useParams } from 'react-router';
import { ApiError } from '@/api/client';
import { accountsApi } from '@/api/endpoints';
import { queryKeys, useAccount, useCustomer } from '@/api/queries';
import type { Account } from '@/api/types';
import { useAuth } from '@/auth/AuthContext';
import { PageHeader } from '@/components/layout/PageHeader';
import { AccountStatusBadge } from '@/components/ui/Badge';
import { Button } from '@/components/ui/Button';
import { Card } from '@/components/ui/Card';
import { CopyButton } from '@/components/ui/Data';
import { Dialog } from '@/components/ui/Dialog';
import { InlineError, LoadingBlock } from '@/components/ui/Feedback';
import { Tabs } from '@/components/ui/Navigation';
import { useToast } from '@/components/ui/Toast';
import { HistoryPanel } from '@/features/accounts/HistoryPanel';
import { StatementPanel } from '@/features/accounts/StatementPanel';
import { MoneyMovementDialog, type MovementKind } from '@/features/transactions/MoneyMovementDialog';
import { TransactionDrawer } from '@/features/transactions/TransactionDrawer';
import { formatAccountNumber, formatDate, formatDateTime, formatMoney } from '@/lib/format';
import { currencyNames, errorMessageFor } from '@/lib/labels';

type Tab = 'history' | 'statement';

function Meta({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div>
      <p className="text-xs text-ink-tertiary">{label}</p>
      <p className="mt-0.5 text-[13px] font-medium text-ink">{children}</p>
    </div>
  );
}

function StatusToggleDialog({ account, open, onClose }: { account: Account; open: boolean; onClose: () => void }) {
  const queryClient = useQueryClient();
  const { notify } = useToast();
  const deactivating = account.status === 'Active';

  const mutation = useMutation({
    mutationFn: () => accountsApi.changeStatus(account.id, deactivating ? 'Inactive' : 'Active'),
    onSuccess: async (updated) => {
      queryClient.setQueryData(queryKeys.account(updated.id), updated);
      await queryClient.invalidateQueries({ queryKey: queryKeys.customers });
      notify({ tone: 'success', title: deactivating ? 'Hesap pasife alındı' : 'Hesap aktifleştirildi' });
      onClose();
    },
  });

  return (
    <Dialog
      open={open}
      onClose={onClose}
      width="sm"
      title={deactivating ? 'Hesabı pasife al' : 'Hesabı aktifleştir'}
      description={
        deactivating
          ? 'Pasif hesaba para girişi ve çıkışı yapılamaz; bakiye ve geçmiş korunur.'
          : 'Hesap yeniden para yatırma, çekme ve transferlere açılır.'
      }
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Vazgeç
          </Button>
          <Button variant={deactivating ? 'danger' : 'primary'} loading={mutation.isPending} onClick={() => mutation.mutate()}>
            {deactivating ? 'Pasife al' : 'Aktifleştir'}
          </Button>
        </>
      }
    >
      <p className="tabular text-sm tracking-wide text-ink-secondary">{formatAccountNumber(account.accountNumber)}</p>
      {mutation.error && (
        <div className="mt-4">
          <InlineError
            message={mutation.error instanceof ApiError ? errorMessageFor(mutation.error.code) : 'Durum değiştirilemedi.'}
          />
        </div>
      )}
    </Dialog>
  );
}

export function AccountPage() {
  const { accountId } = useParams();
  const { can } = useAuth();
  const account = useAccount(accountId);
  const owner = useCustomer(account.data?.customerId);
  const [tab, setTab] = useState<Tab>('history');
  const [movement, setMovement] = useState<MovementKind | null>(null);
  const [togglingStatus, setTogglingStatus] = useState(false);
  const [selectedTransaction, setSelectedTransaction] = useState<string | null>(null);

  if (account.isPending) {
    return <LoadingBlock />;
  }

  if (account.isError) {
    return <InlineError title="Hesap bulunamadı" message="Hesap kaydına ulaşılamadı." />;
  }

  const data = account.data;
  const inactive = data.status === 'Inactive';
  const ownerName = owner.data ? `${owner.data.firstName} ${owner.data.lastName}` : 'Müşteri';

  return (
    <>
      <PageHeader
        breadcrumbs={
          can.isCustomer
            ? [{ label: 'Hesaplarım', to: '/' }, { label: `•••• ${data.accountNumber.slice(-4)}` }]
            : [
                { label: 'Müşteriler', to: '/customers' },
                { label: ownerName, to: `/customers/${data.customerId}` },
                { label: `•••• ${data.accountNumber.slice(-4)}` },
              ]
        }
        title={`${data.currency} hesabı`}
        description={`${ownerName} · ${currencyNames[data.currency]}`}
        actions={
          can.manageCustomers && (
            <Button
              variant="secondary"
              icon={inactive ? <CirclePlay /> : <CirclePause />}
              onClick={() => setTogglingStatus(true)}
            >
              {inactive ? 'Aktifleştir' : 'Pasife al'}
            </Button>
          )
        }
      />

      <Card className="relative overflow-hidden">
        <div
          aria-hidden
          className="pointer-events-none absolute -right-24 -top-24 size-72 rounded-full bg-accent opacity-[0.07] blur-2xl"
        />
        <div className="relative flex flex-wrap items-end justify-between gap-8 p-6 sm:p-8">
          <div>
            <div className="flex items-center gap-2">
              <p className="text-[13px] font-medium text-ink-secondary">Kullanılabilir bakiye</p>
              <AccountStatusBadge status={data.status} />
            </div>
            <p className="mt-2 text-5xl font-semibold tracking-tight text-ink">{formatMoney(data.balance, data.currency)}</p>
            <div className="mt-3 flex items-center gap-1 text-[13px] text-ink-secondary">
              <span className="tabular tracking-wider">{formatAccountNumber(data.accountNumber)}</span>
              <CopyButton value={data.accountNumber} label="Hesap numarasını kopyala" />
            </div>
          </div>

          {can.moveMoney && (
            <div className="flex flex-wrap gap-2">
              <Button variant="secondary" icon={<ArrowDownLeft />} disabled={inactive} onClick={() => setMovement('deposit')}>
                Para yatır
              </Button>
              <Button variant="secondary" icon={<ArrowUpRight />} disabled={inactive} onClick={() => setMovement('withdraw')}>
                Para çek
              </Button>
              <Button icon={<ArrowLeftRight />} disabled={inactive} onClick={() => setMovement('transfer')}>
                Transfer
              </Button>
            </div>
          )}
        </div>
        <div className="relative grid grid-cols-2 gap-6 border-t border-line bg-surface-sunken/40 px-6 py-4 sm:grid-cols-4 sm:px-8">
          <Meta label="Para birimi">{currencyNames[data.currency]}</Meta>
          <Meta label="Açılış tarihi">{formatDate(data.createdAt)}</Meta>
          <Meta label="Son güncelleme">{formatDateTime(data.updatedAt)}</Meta>
          <Meta label="Durum">{inactive ? 'Para hareketine kapalı' : 'Para hareketine açık'}</Meta>
        </div>
      </Card>

      <div className="mt-8">
        <Tabs<Tab>
          value={tab}
          onChange={setTab}
          tabs={[
            { value: 'history', label: 'Hareketler' },
            ...(can.viewStatement ? [{ value: 'statement' as const, label: 'Ekstre' }] : []),
          ]}
        />
        <Card className="mt-5">
          {tab === 'history' || !can.viewStatement ? (
            <HistoryPanel account={data} onSelect={setSelectedTransaction} />
          ) : (
            <StatementPanel account={data} />
          )}
        </Card>
      </div>

      <MoneyMovementDialog kind={movement} account={data} onClose={() => setMovement(null)} />
      <StatusToggleDialog account={data} open={togglingStatus} onClose={() => setTogglingStatus(false)} />
      <TransactionDrawer transactionId={selectedTransaction} onClose={() => setSelectedTransaction(null)} />
    </>
  );
}
