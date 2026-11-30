import { clsx } from 'clsx';
import { ChartColumn, Table2 } from 'lucide-react';
import { useMemo, useState } from 'react';
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import type { Currency, DateRange, PeriodicRow, ReportPeriod } from '@/api/types';
import { tableClasses } from '@/components/ui/Data';
import { SegmentedControl } from '@/components/ui/Navigation';
import { formatCompact, formatCount, formatMoney, formatMonth, formatShortDate } from '@/lib/format';

const series = [
  { key: 'deposit', label: 'Para yatırma', color: 'var(--series-1)' },
  { key: 'withdrawal', label: 'Para çekme', color: 'var(--series-2)' },
  { key: 'transfer', label: 'Transfer', color: 'var(--series-3)' },
] as const;

type SeriesKey = (typeof series)[number]['key'];

interface Bucket {
  key: string;
  label: string;
  deposit: number;
  withdrawal: number;
  transfer: number;
  count: number;
  failed: number;
}

const dayMs = 86_400_000;

function bucketLabel(iso: string, period: ReportPeriod): string {
  return period === 'Monthly' ? formatMonth(iso) : formatShortDate(iso);
}

function toBuckets(rows: PeriodicRow[], currency: Currency, period: ReportPeriod, range: DateRange): Bucket[] {
  const byStart = new Map(
    rows
      .filter((row) => row.currency === currency)
      .map((row) => [
        new Date(row.periodStart).toISOString(),
        {
          key: row.periodStart,
          label: bucketLabel(row.periodStart, period),
          deposit: row.depositAmount,
          withdrawal: row.withdrawalAmount,
          transfer: row.transferAmount,
          count: row.transactionCount,
          failed: row.failedCount,
        },
      ]),
  );

  if (period !== 'Daily') {
    return [...byStart.values()].sort((left, right) => left.key.localeCompare(right.key));
  }

  const buckets: Bucket[] = [];
  const start = new Date(range.from);
  const cursor = Date.UTC(start.getUTCFullYear(), start.getUTCMonth(), start.getUTCDate());
  for (let time = cursor; time < new Date(range.to).getTime(); time += dayMs) {
    const iso = new Date(time).toISOString();
    buckets.push(
      byStart.get(iso) ?? {
        key: iso,
        label: bucketLabel(iso, period),
        deposit: 0,
        withdrawal: 0,
        transfer: 0,
        count: 0,
        failed: 0,
      },
    );
  }
  return buckets;
}

interface TooltipEntry {
  dataKey?: unknown;
  value?: unknown;
}

function ChartTooltip({
  active,
  payload,
  label,
  currency,
}: {
  active?: boolean;
  payload?: readonly TooltipEntry[];
  label?: unknown;
  currency: Currency;
}) {
  if (!active || !payload?.length) {
    return null;
  }

  return (
    <div className="min-w-48 rounded-xl border border-line bg-surface-raised px-3.5 py-3 shadow-pop">
      <p className="mb-2 text-xs font-medium text-ink-tertiary">{String(label)}</p>
      <ul className="space-y-1.5">
        {series.map((item) => {
          const entry = payload.find((candidate) => candidate.dataKey === item.key);
          return (
            <li key={item.key} className="flex items-center justify-between gap-4">
              <span className="flex items-center gap-2 text-xs text-ink-secondary">
                <span className="h-0.5 w-3 rounded-full" style={{ background: item.color }} />
                {item.label}
              </span>
              <span className="tabular text-[13px] font-semibold text-ink">
                {formatMoney(Number(entry?.value ?? 0), currency)}
              </span>
            </li>
          );
        })}
      </ul>
    </div>
  );
}

interface VolumeChartProps {
  rows: PeriodicRow[];
  currency: Currency;
  period: ReportPeriod;
  range: DateRange;
  refreshing?: boolean;
}

export function VolumeChart({ rows, currency, period, range, refreshing }: VolumeChartProps) {
  const [view, setView] = useState<'chart' | 'table'>('chart');
  const buckets = useMemo(() => toBuckets(rows, currency, period, range), [rows, currency, period, range]);
  const hasData = buckets.some((bucket) => bucket.deposit + bucket.withdrawal + bucket.transfer > 0);
  const topSeries: SeriesKey = 'transfer';

  return (
    <div className={clsx('transition-opacity', refreshing && 'opacity-60')}>
      <div className="flex flex-wrap items-center justify-between gap-3 px-5 pt-4">
        <ul className="flex flex-wrap items-center gap-4" aria-label="Seriler">
          {series.map((item) => (
            <li key={item.key} className="flex items-center gap-2 text-xs text-ink-secondary">
              <span className="size-2.5 rounded-[3px]" style={{ background: item.color }} />
              {item.label}
            </li>
          ))}
        </ul>
        <SegmentedControl
          label="Görünüm"
          value={view}
          onChange={setView}
          options={[
            { value: 'chart', label: <ChartColumn className="size-4" aria-label="Grafik" /> },
            { value: 'table', label: <Table2 className="size-4" aria-label="Tablo" /> },
          ]}
        />
      </div>

      {!hasData && (
        <p className="px-5 py-16 text-center text-[13px] text-ink-tertiary">
          Seçilen dönemde {currency} cinsinden başarılı işlem yok.
        </p>
      )}

      {hasData && view === 'chart' && (
        <div className="h-[300px] px-2 pb-3 pt-4" role="img" aria-label={`${currency} işlem hacmi grafiği`}>
          <ResponsiveContainer width="100%" height="100%">
            <BarChart data={buckets} margin={{ top: 8, right: 16, bottom: 0, left: 4 }} barCategoryGap="28%">
              <CartesianGrid vertical={false} stroke="var(--grid)" />
              <XAxis
                dataKey="label"
                tickLine={false}
                axisLine={{ stroke: 'var(--axis)' }}
                tick={{ fill: 'var(--ink-tertiary)', fontSize: 11 }}
                minTickGap={16}
                interval="preserveStartEnd"
              />
              <YAxis
                tickLine={false}
                axisLine={false}
                width={56}
                tick={{ fill: 'var(--ink-tertiary)', fontSize: 11 }}
                tickFormatter={(value: number) => formatCompact(value)}
              />
              <Tooltip
                cursor={{ fill: 'var(--surface-sunken)' }}
                content={(props) => (
                  <ChartTooltip
                    active={props.active}
                    payload={props.payload as readonly TooltipEntry[] | undefined}
                    label={props.label}
                    currency={currency}
                  />
                )}
              />
              {series.map((item) => (
                <Bar
                  key={item.key}
                  dataKey={item.key}
                  name={item.label}
                  stackId="volume"
                  fill={item.color}
                  stroke="var(--surface)"
                  strokeWidth={2}
                  maxBarSize={24}
                  radius={item.key === topSeries ? [4, 4, 0, 0] : 0}
                  isAnimationActive={false}
                />
              ))}
            </BarChart>
          </ResponsiveContainer>
        </div>
      )}

      {hasData && view === 'table' && (
        <div className={clsx(tableClasses.wrapper, 'mt-3 max-h-[300px]')}>
          <table className={tableClasses.table}>
            <thead className={clsx(tableClasses.head, 'sticky top-0 bg-surface')}>
              <tr>
                <th className={tableClasses.headCell}>Dönem</th>
                {series.map((item) => (
                  <th key={item.key} className={clsx(tableClasses.headCell, 'text-right')}>
                    {item.label}
                  </th>
                ))}
                <th className={clsx(tableClasses.headCell, 'text-right')}>İşlem</th>
                <th className={clsx(tableClasses.headCell, 'text-right')}>Başarısız</th>
              </tr>
            </thead>
            <tbody>
              {buckets
                .filter((bucket) => bucket.count > 0)
                .map((bucket) => (
                  <tr key={bucket.key} className={tableClasses.row}>
                    <td className={tableClasses.cell}>{bucket.label}</td>
                    {series.map((item) => (
                      <td key={item.key} className={clsx(tableClasses.cell, 'tabular text-right')}>
                        {formatMoney(bucket[item.key], currency)}
                      </td>
                    ))}
                    <td className={clsx(tableClasses.cell, 'tabular text-right')}>{formatCount(bucket.count)}</td>
                    <td className={clsx(tableClasses.cell, 'tabular text-right text-ink-secondary')}>
                      {formatCount(bucket.failed)}
                    </td>
                  </tr>
                ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
