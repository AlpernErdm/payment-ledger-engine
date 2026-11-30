import { clsx } from 'clsx';
import { CircleAlert } from 'lucide-react';
import { Link } from 'react-router';
import { useTransaction } from '@/api/queries';
import type { Transaction } from '@/api/types';
import { TransactionStatusBadge } from '@/components/ui/Badge';
import { CopyButton, DescriptionList, tableClasses } from '@/components/ui/Data';
import { Dialog } from '@/components/ui/Dialog';
import { InlineError, LoadingBlock } from '@/components/ui/Feedback';
import { formatDateTime, formatMoney, shortId } from '@/lib/format';
import { errorMessageFor, transactionTypeLabels } from '@/lib/labels';

function AccountLink({ accountId }: { accountId: string | null }) {
  if (!accountId) {
    return <span className="text-ink-tertiary">—</span>;
  }

  return (
    <Link to={`/accounts/${accountId}`} className="tabular text-accent-ink hover:underline">
      …{shortId(accountId)}
    </Link>
  );
}

export function TransactionDetails({ transaction }: { transaction: Transaction }) {
  return (
    <div className="space-y-6">
      <div className="rounded-2xl border border-line bg-surface-sunken/50 p-5">
        <div className="flex items-center justify-between gap-3">
          <p className="text-[13px] font-medium text-ink-secondary">{transactionTypeLabels[transaction.type]}</p>
          <TransactionStatusBadge status={transaction.status} />
        </div>
        <p
          className={clsx(
            'mt-3 text-3xl font-semibold tracking-tight',
            transaction.status === 'Failed' ? 'text-ink-tertiary' : 'text-ink',
          )}
        >
          {formatMoney(transaction.amount, transaction.currency)}
        </p>
        <div className="mt-3 flex items-center gap-1 text-[13px] text-ink-secondary">
          <span className="tabular tracking-wide">{transaction.referenceNumber}</span>
          <CopyButton value={transaction.referenceNumber} label="İşlem numarasını kopyala" />
        </div>
      </div>

      {transaction.status === 'Failed' && (
        <div className="flex gap-3 rounded-xl border border-negative/20 bg-negative-soft px-4 py-3 text-[13px]">
          <CircleAlert className="mt-0.5 size-4 shrink-0 text-negative" aria-hidden />
          <div>
            <p className="font-semibold text-ink">{errorMessageFor(transaction.failureCode)}</p>
            <p className="mt-0.5 text-ink-secondary">
              Başarısız işlem kayıt altına alındı; bakiyelerde değişiklik yapılmadı.
            </p>
          </div>
        </div>
      )}

      <DescriptionList
        items={[
          { term: 'Kaynak hesap', value: <AccountLink accountId={transaction.sourceAccountId} /> },
          { term: 'Hedef hesap', value: <AccountLink accountId={transaction.destinationAccountId} /> },
          { term: 'Oluşturulma', value: formatDateTime(transaction.createdAt) },
          { term: 'Sonuçlanma', value: transaction.processedAt ? formatDateTime(transaction.processedAt) : '—' },
          { term: 'Açıklama', value: transaction.description ?? '—' },
        ]}
      />

      <div>
        <h3 className="mb-2 text-[13px] font-semibold text-ink">Defter kayıtları</h3>
        {transaction.ledgerEntries.length === 0 ? (
          <p className="rounded-xl border border-dashed border-line px-4 py-5 text-center text-[13px] text-ink-tertiary">
            Bu işlem bakiyeleri değiştirmediği için defter kaydı oluşmadı.
          </p>
        ) : (
          <div className="overflow-hidden rounded-xl border border-line">
            <table className={tableClasses.table}>
              <thead className={clsx(tableClasses.head, 'bg-surface-sunken/60')}>
                <tr>
                  <th className="px-4 py-2 font-medium">Hesap</th>
                  <th className="px-4 py-2 font-medium">Yön</th>
                  <th className="px-4 py-2 text-right font-medium">Tutar</th>
                  <th className="px-4 py-2 text-right font-medium">Sonraki bakiye</th>
                </tr>
              </thead>
              <tbody>
                {transaction.ledgerEntries.map((entry) => (
                  <tr key={entry.id} className={tableClasses.row}>
                    <td className="px-4 py-2.5">
                      <AccountLink accountId={entry.accountId} />
                    </td>
                    <td className="px-4 py-2.5 text-ink-secondary">{entry.direction === 'Credit' ? 'Alacak' : 'Borç'}</td>
                    <td
                      className={clsx(
                        'tabular px-4 py-2.5 text-right font-medium',
                        entry.direction === 'Credit' ? 'text-positive' : 'text-ink',
                      )}
                    >
                      {entry.direction === 'Credit' ? '+' : '−'}
                      {formatMoney(entry.amount, transaction.currency)}
                    </td>
                    <td className="tabular px-4 py-2.5 text-right text-ink-secondary">
                      {formatMoney(entry.balanceAfter, transaction.currency)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}

export function TransactionDrawer({ transactionId, onClose }: { transactionId: string | null; onClose: () => void }) {
  const transaction = useTransaction(transactionId);

  return (
    <Dialog open={transactionId !== null} onClose={onClose} variant="drawer" title="İşlem detayı">
      {transaction.isPending && <LoadingBlock />}
      {transaction.isError && <InlineError message="İşlem yüklenemedi." />}
      {transaction.data && <TransactionDetails transaction={transaction.data} />}
    </Dialog>
  );
}
