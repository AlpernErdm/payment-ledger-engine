import { clsx } from 'clsx';
import { FileText } from 'lucide-react';
import { useMemo, useState } from 'react';
import { useStatement } from '@/api/queries';
import type { Account } from '@/api/types';
import { tableClasses } from '@/components/ui/Data';
import { EmptyState, InlineError, LoadingBlock } from '@/components/ui/Feedback';
import { Pagination, SegmentedControl } from '@/components/ui/Navigation';
import { lastDays, rangePresets, type RangePreset } from '@/lib/dates';
import { formatDateTime, formatMoney } from '@/lib/format';
import { transactionTypeLabels } from '@/lib/labels';

const pageSize = 10;

function SummaryFigure({ label, value, emphasis }: { label: string; value: string; emphasis?: boolean }) {
  return (
    <div className="min-w-0 px-5 py-4">
      <p className="text-xs text-ink-tertiary">{label}</p>
      <p
        className={clsx(
          'mt-1 truncate text-lg tracking-tight',
          emphasis ? 'font-semibold text-ink' : 'font-medium text-ink-secondary',
        )}
      >
        {value}
      </p>
    </div>
  );
}

export function StatementPanel({ account }: { account: Account }) {
  const [preset, setPreset] = useState<RangePreset>(30);
  const [page, setPage] = useState(1);
  const range = useMemo(() => lastDays(preset), [preset]);
  const statement = useStatement(account.id, range, page, pageSize);
  const money = (value: number) => formatMoney(value, account.currency);

  return (
    <div>
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-line p-4">
        <SegmentedControl
          label="Ekstre dönemi"
          options={rangePresets.map((option) => ({ value: option.value, label: `Son ${option.label}` }))}
          value={preset}
          onChange={(value) => {
            setPreset(value);
            setPage(1);
          }}
        />
        <p className="text-xs text-ink-tertiary">Bakiyeler değiştirilemez defter kayıtlarından hesaplanır.</p>
      </div>

      {statement.isPending && <LoadingBlock />}
      {statement.isError && (
        <div className="p-5">
          <InlineError message="Ekstre yüklenemedi." />
        </div>
      )}

      {statement.data && (
        <div className={clsx(statement.isPlaceholderData && 'opacity-60 transition-opacity')}>
          <div className="grid grid-cols-2 divide-line border-b border-line lg:grid-cols-4 lg:divide-x">
            <SummaryFigure label="Açılış bakiyesi" value={money(statement.data.openingBalance)} />
            <SummaryFigure label="Toplam alacak" value={`+${money(statement.data.totalCredits)}`} />
            <SummaryFigure label="Toplam borç" value={`−${money(statement.data.totalDebits)}`} />
            <SummaryFigure label="Kapanış bakiyesi" value={money(statement.data.closingBalance)} emphasis />
          </div>

          {statement.data.lines.items.length === 0 ? (
            <EmptyState icon={<FileText />} title="Bu dönemde hareket yok" description="Daha uzun bir dönem seçmeyi deneyin." />
          ) : (
            <>
              <div className={tableClasses.wrapper}>
                <table className={tableClasses.table}>
                  <thead className={tableClasses.head}>
                    <tr>
                      <th className={tableClasses.headCell}>Tarih</th>
                      <th className={tableClasses.headCell}>İşlem</th>
                      <th className={clsx(tableClasses.headCell, 'text-right')}>Borç</th>
                      <th className={clsx(tableClasses.headCell, 'text-right')}>Alacak</th>
                      <th className={clsx(tableClasses.headCell, 'text-right')}>Bakiye</th>
                    </tr>
                  </thead>
                  <tbody>
                    {statement.data.lines.items.map((line) => (
                      <tr key={line.entryId} className={tableClasses.row}>
                        <td className={clsx(tableClasses.cell, 'text-ink-secondary')}>{formatDateTime(line.createdAt)}</td>
                        <td className={tableClasses.cell}>
                          <p className="font-medium text-ink">{transactionTypeLabels[line.transactionType]}</p>
                          <p className="tabular text-xs tracking-wide text-ink-tertiary">{line.referenceNumber}</p>
                        </td>
                        <td className={clsx(tableClasses.cell, 'tabular text-right text-ink')}>
                          {line.direction === 'Debit' ? money(line.amount) : ''}
                        </td>
                        <td className={clsx(tableClasses.cell, 'tabular text-right text-positive')}>
                          {line.direction === 'Credit' ? money(line.amount) : ''}
                        </td>
                        <td className={clsx(tableClasses.cell, 'tabular text-right font-medium text-ink')}>
                          {money(line.balanceAfter)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <Pagination page={page} pageSize={pageSize} totalCount={statement.data.entryCount} onPageChange={setPage} />
            </>
          )}
        </div>
      )}
    </div>
  );
}
