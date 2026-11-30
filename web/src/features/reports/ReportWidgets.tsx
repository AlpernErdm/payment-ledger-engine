import { clsx } from 'clsx';
import { CircleCheck, CircleX, ShieldCheck } from 'lucide-react';
import type { ReactNode } from 'react';
import type { Currency, CurrencyCashFlow, FailureReasonCount, StatisticsReport } from '@/api/types';
import { tableClasses } from '@/components/ui/Data';
import { formatCount, formatMoney, formatPercent } from '@/lib/format';
import { errorMessageFor, transactionTypeLabels } from '@/lib/labels';

interface StatTileProps {
  label: string;
  value: string;
  detail?: ReactNode;
  icon?: ReactNode;
}

export function StatTile({ label, value, detail, icon }: StatTileProps) {
  return (
    <div className="rounded-2xl border border-line bg-surface p-5 shadow-card">
      <div className="flex items-center justify-between gap-2">
        <p className="text-[13px] font-medium text-ink-secondary">{label}</p>
        {icon && <span className="text-ink-tertiary [&_svg]:size-4">{icon}</span>}
      </div>
      <p className="mt-3 truncate text-[28px] font-semibold leading-none tracking-tight text-ink">{value}</p>
      {detail && <div className="mt-2 text-xs text-ink-tertiary">{detail}</div>}
    </div>
  );
}

export function StatisticsTiles({ statistics }: { statistics: StatisticsReport }) {
  return (
    <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
      <StatTile label="Toplam işlem" value={formatCount(statistics.totalCount)} detail="Seçilen dönemdeki tüm talepler" />
      <StatTile
        label="Başarı oranı"
        value={formatPercent(statistics.successRate)}
        icon={<ShieldCheck />}
        detail="Sonuçlanan işlemler içinde"
      />
      <StatTile
        label="Başarılı"
        value={formatCount(statistics.completedCount)}
        icon={<CircleCheck className="text-positive" />}
        detail="Bakiyeye yansıyan işlemler"
      />
      <StatTile
        label="Başarısız"
        value={formatCount(statistics.failedCount)}
        icon={<CircleX className="text-negative" />}
        detail="Kayıt altına alındı, bakiye değişmedi"
      />
    </div>
  );
}

export function CashFlowSummary({ flow }: { flow: CurrencyCashFlow | undefined }) {
  if (!flow) {
    return <p className="px-5 py-10 text-center text-[13px] text-ink-tertiary">Bu para biriminde hareket yok.</p>;
  }

  const total = flow.totalInflow + flow.totalOutflow;
  const inflowShare = total === 0 ? 0 : (flow.totalInflow / total) * 100;
  const money = (value: number) => formatMoney(value, flow.currency);

  return (
    <div className="space-y-5 px-5 pb-5 pt-4">
      <div>
        <p className="text-xs text-ink-tertiary">Net akış</p>
        <p className={clsx('mt-1 text-3xl font-semibold tracking-tight', flow.netFlow < 0 ? 'text-negative' : 'text-ink')}>
          {flow.netFlow > 0 ? '+' : ''}
          {money(flow.netFlow)}
        </p>
      </div>
      <div
        className="flex h-2 gap-0.5 overflow-hidden rounded-full"
        role="img"
        aria-label={`Giriş payı ${formatPercent(inflowShare)}, çıkış payı ${formatPercent(100 - inflowShare)}`}
      >
        {inflowShare > 0 && <span className="rounded-full bg-series-1" style={{ width: `${inflowShare}%` }} />}
        {inflowShare < 100 && <span className="flex-1 rounded-full bg-series-2" />}
      </div>
      <dl className="grid grid-cols-2 gap-4 text-[13px]">
        <div>
          <dt className="flex items-center gap-2 text-ink-secondary">
            <span className="size-2 rounded-full bg-series-1" />
            Giriş
          </dt>
          <dd className="tabular mt-1 font-semibold text-ink">{money(flow.totalInflow)}</dd>
          <dd className="text-xs text-ink-tertiary">{formatCount(flow.depositCount)} yatırma</dd>
        </div>
        <div>
          <dt className="flex items-center gap-2 text-ink-secondary">
            <span className="size-2 rounded-full bg-series-2" />
            Çıkış
          </dt>
          <dd className="tabular mt-1 font-semibold text-ink">{money(flow.totalOutflow)}</dd>
          <dd className="text-xs text-ink-tertiary">{formatCount(flow.withdrawalCount)} çekim</dd>
        </div>
      </dl>
      <div className="flex items-center justify-between rounded-xl bg-surface-sunken px-3.5 py-2.5 text-[13px]">
        <span className="text-ink-secondary">İç transfer hacmi</span>
        <span className="tabular font-semibold text-ink">
          {money(flow.transferVolume)}
          <span className="ml-1.5 font-normal text-ink-tertiary">· {formatCount(flow.transferCount)}</span>
        </span>
      </div>
    </div>
  );
}

export function FailureReasons({ reasons }: { reasons: FailureReasonCount[] }) {
  if (reasons.length === 0) {
    return <p className="px-5 py-10 text-center text-[13px] text-ink-tertiary">Bu dönemde başarısız işlem yok.</p>;
  }

  const max = Math.max(...reasons.map((reason) => reason.count));

  return (
    <ul className="space-y-4 px-5 pb-5 pt-4">
      {reasons.map((reason) => (
        <li key={reason.failureCode}>
          <div className="flex items-baseline justify-between gap-3 text-[13px]">
            <span className="truncate text-ink-secondary">{errorMessageFor(reason.failureCode, reason.failureCode)}</span>
            <span className="tabular font-semibold text-ink">{formatCount(reason.count)}</span>
          </div>
          <div className="mt-1.5 h-1.5 rounded-full bg-surface-sunken">
            <div className="h-full rounded-full bg-series-1" style={{ width: `${(reason.count / max) * 100}%` }} />
          </div>
        </li>
      ))}
    </ul>
  );
}

export function TypeBreakdown({ statistics }: { statistics: StatisticsReport }) {
  return (
    <div className={tableClasses.wrapper}>
      <table className={tableClasses.table}>
        <thead className={tableClasses.head}>
          <tr>
            <th className={tableClasses.headCell}>İşlem türü</th>
            <th className={clsx(tableClasses.headCell, 'text-right')}>Toplam</th>
            <th className={clsx(tableClasses.headCell, 'text-right')}>Başarılı</th>
            <th className={clsx(tableClasses.headCell, 'text-right')}>Başarısız</th>
            <th className={clsx(tableClasses.headCell, 'w-40')}>Başarı oranı</th>
          </tr>
        </thead>
        <tbody>
          {statistics.byType.map((row) => {
            const finalized = row.completed + row.failed;
            const rate = finalized === 0 ? 0 : (row.completed / finalized) * 100;
            return (
              <tr key={row.type} className={tableClasses.row}>
                <td className={clsx(tableClasses.cell, 'font-medium text-ink')}>{transactionTypeLabels[row.type]}</td>
                <td className={clsx(tableClasses.cell, 'tabular text-right')}>{formatCount(row.total)}</td>
                <td className={clsx(tableClasses.cell, 'tabular text-right')}>{formatCount(row.completed)}</td>
                <td className={clsx(tableClasses.cell, 'tabular text-right text-ink-secondary')}>{formatCount(row.failed)}</td>
                <td className={tableClasses.cell}>
                  <div className="flex items-center gap-2">
                    <div className="h-1.5 flex-1 rounded-full bg-surface-sunken">
                      <div className="h-full rounded-full bg-series-1" style={{ width: `${rate}%` }} />
                    </div>
                    <span className="tabular w-12 text-right text-xs text-ink-secondary">{formatPercent(rate)}</span>
                  </div>
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}

export function pickCurrency(available: Currency[], preferred: Currency): Currency {
  return available.includes(preferred) ? preferred : (available[0] ?? preferred);
}
