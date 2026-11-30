import { ArrowRight, ReceiptText, UserPlus, Users } from 'lucide-react';
import { useMemo, useState, type ReactNode } from 'react';
import { Link, useNavigate } from 'react-router';
import { useCustomerSearch } from '@/api/queries';
import type { Currency } from '@/api/types';
import { useAuth } from '@/auth/AuthContext';
import { roleLabels } from '@/auth/session';
import { PageHeader } from '@/components/layout/PageHeader';
import { Card, CardHeader } from '@/components/ui/Card';
import { Avatar } from '@/components/ui/Data';
import { EmptyState, LoadingBlock } from '@/components/ui/Feedback';
import { CustomerFormDialog } from '@/features/customers/CustomerFormDialog';
import { AnalyticsOverview } from '@/features/reports/AnalyticsOverview';
import { CurrencySelect } from '@/features/reports/CurrencySelect';
import { lastDays } from '@/lib/dates';
import { formatDate } from '@/lib/format';

function greeting(): string {
  const hour = new Date().getHours();
  if (hour < 12) {
    return 'Günaydın';
  }
  return hour < 18 ? 'İyi günler' : 'İyi akşamlar';
}

interface QuickActionProps {
  icon: ReactNode;
  title: string;
  description: string;
  onClick: () => void;
}

function QuickAction({ icon, title, description, onClick }: QuickActionProps) {
  return (
    <button
      type="button"
      onClick={onClick}
      className="group flex items-start gap-4 rounded-2xl border border-line bg-surface p-5 text-left shadow-card transition-[border-color,box-shadow,transform] hover:-translate-y-0.5 hover:border-line-strong hover:shadow-pop"
    >
      <span className="grid size-10 shrink-0 place-items-center rounded-xl bg-accent-soft text-accent-ink [&_svg]:size-5">
        {icon}
      </span>
      <span className="min-w-0 flex-1">
        <span className="flex items-center justify-between gap-2 text-sm font-semibold text-ink">
          {title}
          <ArrowRight className="size-4 text-ink-tertiary transition-transform group-hover:translate-x-0.5 group-hover:text-ink" />
        </span>
        <span className="mt-1 block text-[13px] leading-relaxed text-ink-secondary">{description}</span>
      </span>
    </button>
  );
}

function RecentCustomers() {
  const recent = useCustomerSearch('', 1, 6);

  return (
    <Card>
      <CardHeader
        title="Son eklenen müşteriler"
        actions={
          <Link to="/customers" className="text-[13px] font-medium text-accent-ink hover:underline">
            Tümünü gör
          </Link>
        }
      />
      <div className="px-2 pb-2 pt-3">
        {recent.isPending && <LoadingBlock />}
        {recent.data && recent.data.items.length === 0 && <EmptyState icon={<Users />} title="Henüz müşteri yok" />}
        {recent.data?.items.map((customer) => (
          <Link
            key={customer.id}
            to={`/customers/${customer.id}`}
            className="flex items-center gap-3 rounded-xl px-3 py-2.5 transition-colors hover:bg-surface-sunken/70"
          >
            <Avatar firstName={customer.firstName} lastName={customer.lastName} size="sm" />
            <div className="min-w-0 flex-1">
              <p className="truncate text-[13px] font-medium text-ink">
                {customer.firstName} {customer.lastName}
              </p>
              <p className="truncate text-xs text-ink-tertiary">{customer.email}</p>
            </div>
            <span className="text-xs text-ink-tertiary">{formatDate(customer.createdAt)}</span>
          </Link>
        ))}
      </div>
    </Card>
  );
}

export function DashboardPage() {
  const { session, can } = useAuth();
  const navigate = useNavigate();
  const [creating, setCreating] = useState(false);
  const [currency, setCurrency] = useState<Currency>('TRY');
  const range = useMemo(() => lastDays(30), []);
  const role = session?.roles[0];

  return (
    <>
      <PageHeader
        title={`${greeting()}, ${session?.clientId ?? ''}`}
        description={role ? `${roleLabels[role]} yetkisiyle oturum açtınız.` : undefined}
      />

      <div className="grid gap-4 md:grid-cols-3">
        {can.manageCustomers && (
          <QuickAction
            icon={<UserPlus />}
            title="Yeni müşteri"
            description="Kimlik ve iletişim bilgileriyle müşteri kaydı açın."
            onClick={() => setCreating(true)}
          />
        )}
        <QuickAction
          icon={<Users />}
          title="Müşteri bul"
          description="Hesaplara ve para hareketlerine müşteri üzerinden ulaşın."
          onClick={() => navigate('/customers')}
        />
        <QuickAction
          icon={<ReceiptText />}
          title="İşlem sorgula"
          description="İşlem numarasıyla bir hareketin tüm defter kayıtlarını görün."
          onClick={() => navigate('/transactions')}
        />
      </div>

      {can.viewReports && (
        <section className="mt-10">
          <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
            <div>
              <h2 className="text-[15px] font-semibold tracking-tight">Son 30 gün</h2>
              <p className="text-[13px] text-ink-secondary">İşlem adedi, başarı oranı ve günlük hacim</p>
            </div>
            <CurrencySelect value={currency} onChange={setCurrency} />
          </div>
          <AnalyticsOverview range={range} period="Daily" currency={currency} />
        </section>
      )}

      <div className="mt-10">
        <RecentCustomers />
      </div>

      <CustomerFormDialog
        open={creating}
        onClose={() => setCreating(false)}
        onSaved={(customer) => navigate(`/customers/${customer.id}`)}
      />
    </>
  );
}
