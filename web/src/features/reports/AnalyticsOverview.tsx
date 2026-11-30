import type { Currency, DateRange, ReportPeriod } from '@/api/types';
import { useCashFlow, usePeriodicReport, useStatistics } from '@/api/queries';
import { Card, CardHeader } from '@/components/ui/Card';
import { InlineError, Skeleton } from '@/components/ui/Feedback';
import { periodLabels } from '@/lib/labels';
import { CashFlowSummary, FailureReasons, StatisticsTiles, TypeBreakdown } from './ReportWidgets';
import { VolumeChart } from './VolumeChart';

interface AnalyticsOverviewProps {
  range: DateRange;
  period: ReportPeriod;
  currency: Currency;
  detailed?: boolean;
}

export function AnalyticsOverview({ range, period, currency, detailed = false }: AnalyticsOverviewProps) {
  const statistics = useStatistics(range);
  const cashFlow = useCashFlow(range);
  const periodic = usePeriodicReport(range, period);

  if (statistics.isError || cashFlow.isError || periodic.isError) {
    return <InlineError message="Rapor verileri yüklenemedi." />;
  }

  return (
    <div className="space-y-6">
      {statistics.data ? (
        <div className={statistics.isPlaceholderData ? 'opacity-60 transition-opacity' : undefined}>
          <StatisticsTiles statistics={statistics.data} />
        </div>
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
          {[0, 1, 2, 3].map((index) => (
            <Skeleton key={index} className="h-[118px] rounded-2xl" />
          ))}
        </div>
      )}

      <div className="grid gap-6 xl:grid-cols-3">
        <Card className="xl:col-span-2">
          <CardHeader title="İşlem hacmi" description={`${periodLabels[period]} · başarılı işlemler · ${currency}`} />
          {periodic.data ? (
            <VolumeChart
              rows={periodic.data.rows}
              currency={currency}
              period={period}
              range={range}
              refreshing={periodic.isPlaceholderData}
            />
          ) : (
            <Skeleton className="m-5 h-[300px]" />
          )}
        </Card>
        <Card>
          <CardHeader title="Nakit akışı" description={`Para girişi ve çıkışı · ${currency}`} />
          {cashFlow.data ? (
            <div className={cashFlow.isPlaceholderData ? 'opacity-60 transition-opacity' : undefined}>
              <CashFlowSummary flow={cashFlow.data.currencies.find((flow) => flow.currency === currency)} />
            </div>
          ) : (
            <Skeleton className="m-5 h-[240px]" />
          )}
        </Card>
      </div>

      {detailed && statistics.data && (
        <div className="grid gap-6 xl:grid-cols-3">
          <Card className="xl:col-span-2">
            <CardHeader title="Türlere göre işlemler" description="Tüm para birimleri" />
            <div className="mt-3">
              <TypeBreakdown statistics={statistics.data} />
            </div>
          </Card>
          <Card>
            <CardHeader title="Başarısızlık nedenleri" description="En sık karşılaşılan hata kodları" />
            <FailureReasons reasons={statistics.data.topFailureReasons} />
          </Card>
        </div>
      )}
    </div>
  );
}
