import { useMemo, useState } from 'react';
import type { Currency, ReportPeriod } from '@/api/types';
import { PageHeader } from '@/components/layout/PageHeader';
import { SegmentedControl } from '@/components/ui/Navigation';
import { AnalyticsOverview } from '@/features/reports/AnalyticsOverview';
import { CurrencySelect } from '@/features/reports/CurrencySelect';
import { lastDays, rangePresets, type RangePreset } from '@/lib/dates';
import { formatDate } from '@/lib/format';
import { periodLabels } from '@/lib/labels';

const periods: ReportPeriod[] = ['Daily', 'Weekly', 'Monthly'];

export function ReportsPage() {
  const [preset, setPreset] = useState<RangePreset>(30);
  const [period, setPeriod] = useState<ReportPeriod>('Daily');
  const [currency, setCurrency] = useState<Currency>('TRY');
  const range = useMemo(() => lastDays(preset), [preset]);

  return (
    <>
      <PageHeader
        title="Raporlar"
        description={`${formatDate(range.from)} – ${formatDate(new Date(new Date(range.to).getTime() - 1).toISOString())} arası finansal hareketler`}
      />

      <div className="mb-6 flex flex-wrap items-center gap-3">
        <SegmentedControl
          label="Dönem"
          options={rangePresets.map((option) => ({ value: option.value, label: option.label }))}
          value={preset}
          onChange={setPreset}
        />
        <SegmentedControl
          label="Gruplama"
          options={periods.map((value) => ({ value, label: periodLabels[value] }))}
          value={period}
          onChange={setPeriod}
        />
        <CurrencySelect value={currency} onChange={setCurrency} />
      </div>

      <AnalyticsOverview range={range} period={period} currency={currency} detailed />
    </>
  );
}
