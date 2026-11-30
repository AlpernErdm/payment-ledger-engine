import { CalendarDays, Fingerprint, Mail, PencilLine, Phone, Plus, WalletCards } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import { useParams } from 'react-router';
import { useCustomer, useCustomerAccounts } from '@/api/queries';
import { useAuth } from '@/auth/AuthContext';
import { PageHeader } from '@/components/layout/PageHeader';
import { Button } from '@/components/ui/Button';
import { Card } from '@/components/ui/Card';
import { Avatar } from '@/components/ui/Data';
import { EmptyState, InlineError, LoadingBlock, Skeleton } from '@/components/ui/Feedback';
import { AccountCard } from '@/features/accounts/AccountCard';
import { CustomerFormDialog } from '@/features/customers/CustomerFormDialog';
import { OpenAccountDialog } from '@/features/customers/OpenAccountDialog';
import { formatDate } from '@/lib/format';

function ContactItem({ icon, label, value }: { icon: ReactNode; label: string; value: ReactNode }) {
  return (
    <div className="flex items-center gap-3">
      <span className="grid size-8 place-items-center rounded-lg bg-surface-sunken text-ink-tertiary ring-1 ring-line [&_svg]:size-4">
        {icon}
      </span>
      <div className="min-w-0">
        <p className="text-xs text-ink-tertiary">{label}</p>
        <p className="truncate text-[13px] font-medium text-ink">{value}</p>
      </div>
    </div>
  );
}

export function CustomerDetailPage() {
  const { customerId } = useParams();
  const { can } = useAuth();
  const customer = useCustomer(customerId);
  const accounts = useCustomerAccounts(customerId);
  const [editing, setEditing] = useState(false);
  const [openingAccount, setOpeningAccount] = useState(false);

  if (customer.isPending) {
    return <LoadingBlock />;
  }

  if (customer.isError || !customerId) {
    return <InlineError title="Müşteri bulunamadı" message="Kayıt silinmiş olabilir ya da bağlantı hatalı." />;
  }

  const profile = customer.data;
  const fullName = `${profile.firstName} ${profile.lastName}`;
  const totalAccounts = accounts.data?.length ?? 0;

  return (
    <>
      <PageHeader
        breadcrumbs={[{ label: 'Müşteriler', to: '/customers' }, { label: fullName }]}
        title={fullName}
        description="Müşteri profili ve hesapları"
        actions={
          can.manageCustomers && (
            <>
              <Button variant="secondary" icon={<PencilLine />} onClick={() => setEditing(true)}>
                Düzenle
              </Button>
              <Button icon={<Plus />} onClick={() => setOpeningAccount(true)}>
                Hesap aç
              </Button>
            </>
          )
        }
      />

      <Card className="p-6">
        <div className="flex flex-wrap items-center gap-6">
          <div className="flex items-center gap-4">
            <Avatar firstName={profile.firstName} lastName={profile.lastName} size="lg" />
            <div>
              <p className="text-lg font-semibold tracking-tight text-ink">{fullName}</p>
              <p className="text-[13px] text-ink-tertiary">
                {totalAccounts > 0 ? `${totalAccounts} hesap` : 'Henüz hesabı yok'}
              </p>
            </div>
          </div>
          <div className="grid flex-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <ContactItem icon={<Mail />} label="E-posta" value={profile.email} />
            <ContactItem icon={<Phone />} label="Telefon" value={<span className="tabular">{profile.phoneNumber}</span>} />
            <ContactItem
              icon={<Fingerprint />}
              label="T.C. kimlik no"
              value={<span className="tabular tracking-wider">{profile.maskedNationalId}</span>}
            />
            <ContactItem icon={<CalendarDays />} label="Müşteri olduğu tarih" value={formatDate(profile.createdAt)} />
          </div>
        </div>
      </Card>

      <section className="mt-10">
        <div className="mb-4 flex items-center justify-between">
          <h2 className="text-[15px] font-semibold tracking-tight">Hesaplar</h2>
        </div>

        {accounts.isPending && (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {[0, 1, 2].map((index) => (
              <Skeleton key={index} className="h-[164px] rounded-2xl" />
            ))}
          </div>
        )}

        {accounts.data && accounts.data.length === 0 && (
          <Card>
            <EmptyState
              icon={<WalletCards />}
              title="Bu müşterinin hesabı yok"
              description="TRY, USD, EUR veya GBP cinsinden ilk hesabı açın."
              action={
                can.manageCustomers && (
                  <Button icon={<Plus />} onClick={() => setOpeningAccount(true)}>
                    Hesap aç
                  </Button>
                )
              }
            />
          </Card>
        )}

        {accounts.data && accounts.data.length > 0 && (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {accounts.data.map((account) => (
              <AccountCard key={account.id} account={account} />
            ))}
          </div>
        )}
      </section>

      <CustomerFormDialog open={editing} onClose={() => setEditing(false)} customer={profile} />
      <OpenAccountDialog customerId={customerId} open={openingAccount} onClose={() => setOpeningAccount(false)} />
    </>
  );
}
