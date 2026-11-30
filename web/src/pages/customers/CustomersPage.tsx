import { clsx } from 'clsx';
import { Search, UserPlus, Users } from 'lucide-react';
import { useState } from 'react';
import { useNavigate } from 'react-router';
import { useCustomerSearch } from '@/api/queries';
import { useAuth } from '@/auth/AuthContext';
import { PageHeader } from '@/components/layout/PageHeader';
import { Button } from '@/components/ui/Button';
import { Card } from '@/components/ui/Card';
import { Avatar, tableClasses } from '@/components/ui/Data';
import { EmptyState, InlineError, LoadingBlock } from '@/components/ui/Feedback';
import { Input } from '@/components/ui/Form';
import { Pagination } from '@/components/ui/Navigation';
import { CustomerFormDialog } from '@/features/customers/CustomerFormDialog';
import { useDebouncedValue } from '@/hooks/useDebouncedValue';
import { formatDate } from '@/lib/format';

const pageSize = 12;

export function CustomersPage() {
  const { can } = useAuth();
  const navigate = useNavigate();
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [creating, setCreating] = useState(false);
  const debouncedSearch = useDebouncedValue(search.trim());
  const customers = useCustomerSearch(debouncedSearch, page, pageSize);

  const openCustomer = (customerId: string) => navigate(`/customers/${customerId}`);

  return (
    <>
      <PageHeader
        title="Müşteriler"
        description="Müşteri kayıtlarını arayın, yeni müşteri ekleyin ve hesaplarına ulaşın."
        actions={
          can.manageCustomers && (
            <Button icon={<UserPlus />} onClick={() => setCreating(true)}>
              Yeni müşteri
            </Button>
          )
        }
      />

      <Card>
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-line p-4">
          <div className="w-full max-w-sm">
            <Input
              type="search"
              aria-label="Müşteri ara"
              placeholder="Ad, soyad veya e-posta ile ara"
              leading={<Search />}
              value={search}
              onChange={(event) => {
                setSearch(event.target.value);
                setPage(1);
              }}
            />
          </div>
          {customers.data && (
            <p className="text-[13px] text-ink-tertiary">
              <span className="tabular font-medium text-ink-secondary">{customers.data.totalCount}</span> müşteri
            </p>
          )}
        </div>

        {customers.isPending && <LoadingBlock />}
        {customers.isError && (
          <div className="p-5">
            <InlineError message="Müşteri listesi yüklenemedi." />
          </div>
        )}

        {customers.data && customers.data.items.length === 0 && (
          <EmptyState
            icon={<Users />}
            title={debouncedSearch ? 'Eşleşen müşteri bulunamadı' : 'Henüz müşteri yok'}
            description={debouncedSearch ? 'Farklı bir ad veya e-posta ile tekrar deneyin.' : 'İlk müşteriyi ekleyerek başlayın.'}
            action={
              can.manageCustomers &&
              !debouncedSearch && (
                <Button icon={<UserPlus />} onClick={() => setCreating(true)}>
                  Yeni müşteri
                </Button>
              )
            }
          />
        )}

        {customers.data && customers.data.items.length > 0 && (
          <>
            <div className={clsx(tableClasses.wrapper, customers.isPlaceholderData && 'opacity-60 transition-opacity')}>
              <table className={tableClasses.table}>
                <thead className={tableClasses.head}>
                  <tr>
                    <th className={tableClasses.headCell}>Müşteri</th>
                    <th className={clsx(tableClasses.headCell, 'hidden md:table-cell')}>Telefon</th>
                    <th className={clsx(tableClasses.headCell, 'hidden lg:table-cell')}>T.C. kimlik no</th>
                    <th className={clsx(tableClasses.headCell, 'hidden text-right sm:table-cell')}>Kayıt tarihi</th>
                  </tr>
                </thead>
                <tbody>
                  {customers.data.items.map((customer) => (
                    <tr
                      key={customer.id}
                      tabIndex={0}
                      onClick={() => openCustomer(customer.id)}
                      onKeyDown={(event) => event.key === 'Enter' && openCustomer(customer.id)}
                      className={clsx(tableClasses.row, tableClasses.interactiveRow)}
                    >
                      <td className={tableClasses.cell}>
                        <div className="flex items-center gap-3">
                          <Avatar firstName={customer.firstName} lastName={customer.lastName} />
                          <div className="min-w-0">
                            <p className="font-medium text-ink">
                              {customer.firstName} {customer.lastName}
                            </p>
                            <p className="truncate text-ink-tertiary">{customer.email}</p>
                          </div>
                        </div>
                      </td>
                      <td className={clsx(tableClasses.cell, 'tabular hidden text-ink-secondary md:table-cell')}>
                        {customer.phoneNumber}
                      </td>
                      <td className={clsx(tableClasses.cell, 'tabular hidden tracking-wider text-ink-secondary lg:table-cell')}>
                        {customer.maskedNationalId}
                      </td>
                      <td className={clsx(tableClasses.cell, 'hidden text-right text-ink-secondary sm:table-cell')}>
                        {formatDate(customer.createdAt)}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination page={page} pageSize={pageSize} totalCount={customers.data.totalCount} onPageChange={setPage} />
          </>
        )}
      </Card>

      <CustomerFormDialog
        open={creating}
        onClose={() => setCreating(false)}
        onSaved={(customer) => navigate(`/customers/${customer.id}`)}
      />
    </>
  );
}
