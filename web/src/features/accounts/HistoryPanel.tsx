import { clsx } from 'clsx';
import { FilterX, ReceiptText } from 'lucide-react';
import { useMemo, useState } from 'react';
import { ApiError } from '@/api/client';
import { useAccountHistory } from '@/api/queries';
import type { Account, HistoryFilters, SortDirection, SortField, TransactionStatus, TransactionType } from '@/api/types';
import { Button } from '@/components/ui/Button';
import { TransactionStatusBadge } from '@/components/ui/Badge';
import { tableClasses } from '@/components/ui/Data';
import { EmptyState, InlineError, LoadingBlock } from '@/components/ui/Feedback';
import { Input, Select } from '@/components/ui/Form';
import { Pagination } from '@/components/ui/Navigation';
import { amountClasses, DirectionIcon } from '@/features/transactions/TransactionVisuals';
import { dayEndExclusiveIso, dayStartIso } from '@/lib/dates';
import { formatDateTime, formatMoney, shortId } from '@/lib/format';
import { errorMessageFor, transactionStatusLabels, transactionTypeLabels } from '@/lib/labels';
import { parseAmount } from '@/lib/validation';

const pageSize = 10;

const sortOptions: { value: string; label: string; sortBy: SortField; sortDirection: SortDirection }[] = [
  { value: 'date-desc', label: 'En yeni önce', sortBy: 'CreatedAt', sortDirection: 'Desc' },
  { value: 'date-asc', label: 'En eski önce', sortBy: 'CreatedAt', sortDirection: 'Asc' },
  { value: 'amount-desc', label: 'Tutar: yüksekten', sortBy: 'Amount', sortDirection: 'Desc' },
  { value: 'amount-asc', label: 'Tutar: düşükten', sortBy: 'Amount', sortDirection: 'Asc' },
];

interface FilterState {
  type: '' | TransactionType;
  status: '' | TransactionStatus;
  from: string;
  to: string;
  minAmount: string;
  maxAmount: string;
  sort: string;
}

const emptyFilters: FilterState = { type: '', status: '', from: '', to: '', minAmount: '', maxAmount: '', sort: 'date-desc' };

function toQuery(filters: FilterState, page: number): HistoryFilters {
  const sort = sortOptions.find((option) => option.value === filters.sort) ?? sortOptions[0];
  return {
    type: filters.type || undefined,
    status: filters.status || undefined,
    from: dayStartIso(filters.from),
    to: dayEndExclusiveIso(filters.to),
    minAmount: parseAmount(filters.minAmount) ?? undefined,
    maxAmount: parseAmount(filters.maxAmount) ?? undefined,
    sortBy: sort?.sortBy ?? 'CreatedAt',
    sortDirection: sort?.sortDirection ?? 'Desc',
    page,
    pageSize,
  };
}

export function HistoryPanel({ account, onSelect }: { account: Account; onSelect: (transactionId: string) => void }) {
  const [filters, setFilters] = useState<FilterState>(emptyFilters);
  const [page, setPage] = useState(1);
  const query = useMemo(() => toQuery(filters, page), [filters, page]);
  const history = useAccountHistory(account.id, query);

  const isFiltered = JSON.stringify({ ...filters, sort: '' }) !== JSON.stringify({ ...emptyFilters, sort: '' });

  const set = <K extends keyof FilterState>(key: K, value: FilterState[K]) => {
    setFilters((current) => ({ ...current, [key]: value }));
    setPage(1);
  };

  return (
    <div>
      <div className="flex flex-wrap items-center gap-2 border-b border-line p-4 [&>*]:shrink-0">
        <div className="w-[150px]">
          <Select
            aria-label="İşlem türü"
            value={filters.type}
            onChange={(event) => set('type', event.target.value as FilterState['type'])}
          >
            <option value="">Tüm türler</option>
            {(Object.keys(transactionTypeLabels) as TransactionType[]).map((type) => (
              <option key={type} value={type}>
                {transactionTypeLabels[type]}
              </option>
            ))}
          </Select>
        </div>
        <div className="w-[150px]">
          <Select
            aria-label="İşlem durumu"
            value={filters.status}
            onChange={(event) => set('status', event.target.value as FilterState['status'])}
          >
            <option value="">Tüm durumlar</option>
            {(['Completed', 'Failed'] as TransactionStatus[]).map((status) => (
              <option key={status} value={status}>
                {transactionStatusLabels[status]}
              </option>
            ))}
          </Select>
        </div>
        <div className="w-[160px]">
          <Select aria-label="Sıralama" value={filters.sort} onChange={(event) => set('sort', event.target.value)}>
            {sortOptions.map((option) => (
              <option key={option.value} value={option.value}>
                {option.label}
              </option>
            ))}
          </Select>
        </div>
        <div className="flex items-center gap-1.5">
          <div className="w-[150px]">
            <Input
              type="date"
              aria-label="Başlangıç tarihi"
              value={filters.from}
              max={filters.to || undefined}
              onChange={(event) => set('from', event.target.value)}
            />
          </div>
          <span className="text-ink-tertiary">–</span>
          <div className="w-[150px]">
            <Input
              type="date"
              aria-label="Bitiş tarihi"
              value={filters.to}
              min={filters.from || undefined}
              onChange={(event) => set('to', event.target.value)}
            />
          </div>
        </div>
        <div className="flex items-center gap-1.5">
          <div className="w-24">
            <Input
              aria-label="En düşük tutar"
              inputMode="decimal"
              placeholder="Min"
              value={filters.minAmount}
              onChange={(event) => set('minAmount', event.target.value)}
            />
          </div>
          <span className="text-ink-tertiary">–</span>
          <div className="w-24">
            <Input
              aria-label="En yüksek tutar"
              inputMode="decimal"
              placeholder="Maks"
              value={filters.maxAmount}
              onChange={(event) => set('maxAmount', event.target.value)}
            />
          </div>
          {isFiltered && (
            <Button
              variant="ghost"
              size="icon"
              onClick={() => {
                setFilters(emptyFilters);
                setPage(1);
              }}
              aria-label="Filtreleri temizle"
              title="Filtreleri temizle"
            >
              <FilterX />
            </Button>
          )}
        </div>
      </div>

      {history.isPending && <LoadingBlock />}
      {history.isError && (
        <div className="p-5">
          <InlineError
            message={history.error instanceof ApiError ? errorMessageFor(history.error.code) : 'Hareketler yüklenemedi.'}
          />
        </div>
      )}

      {history.data && history.data.items.length === 0 && (
        <EmptyState
          icon={<ReceiptText />}
          title={isFiltered ? 'Filtrelere uyan hareket yok' : 'Henüz hareket yok'}
          description={
            isFiltered ? 'Filtreleri genişletip tekrar deneyin.' : 'Para yatırma, çekme ve transferler burada listelenir.'
          }
        />
      )}

      {history.data && history.data.items.length > 0 && (
        <>
          <div className={clsx(tableClasses.wrapper, history.isPlaceholderData && 'opacity-60 transition-opacity')}>
            <table className={tableClasses.table}>
              <thead className={tableClasses.head}>
                <tr>
                  <th className={tableClasses.headCell}>İşlem</th>
                  <th className={clsx(tableClasses.headCell, 'hidden sm:table-cell')}>Tarih</th>
                  <th className={clsx(tableClasses.headCell, 'hidden lg:table-cell')}>Karşı hesap</th>
                  <th className={clsx(tableClasses.headCell, 'hidden md:table-cell')}>Durum</th>
                  <th className={clsx(tableClasses.headCell, 'text-right')}>Tutar</th>
                </tr>
              </thead>
              <tbody>
                {history.data.items.map((item) => (
                  <tr
                    key={item.id}
                    tabIndex={0}
                    onClick={() => onSelect(item.id)}
                    onKeyDown={(event) => event.key === 'Enter' && onSelect(item.id)}
                    className={clsx(tableClasses.row, tableClasses.interactiveRow)}
                  >
                    <td className={tableClasses.cell}>
                      <div className="flex items-center gap-3">
                        <DirectionIcon type={item.type} direction={item.direction} />
                        <div className="min-w-0">
                          <p className="font-medium text-ink">
                            {transactionTypeLabels[item.type]}
                            {item.type === 'Transfer' && (
                              <span className="font-normal text-ink-tertiary">
                                {item.direction === 'Credit' ? ' · gelen' : ' · giden'}
                              </span>
                            )}
                          </p>
                          <p className="max-w-[260px] truncate text-ink-tertiary">{item.description ?? item.referenceNumber}</p>
                        </div>
                      </div>
                    </td>
                    <td className={clsx(tableClasses.cell, 'hidden text-ink-secondary sm:table-cell')}>
                      {formatDateTime(item.createdAt)}
                    </td>
                    <td className={clsx(tableClasses.cell, 'tabular hidden text-ink-secondary lg:table-cell')}>
                      {item.counterpartyAccountId ? `…${shortId(item.counterpartyAccountId)}` : '—'}
                    </td>
                    <td className={clsx(tableClasses.cell, 'hidden md:table-cell')}>
                      <TransactionStatusBadge status={item.status} />
                    </td>
                    <td
                      className={clsx(
                        tableClasses.cell,
                        'tabular text-right font-semibold',
                        amountClasses(item.direction, item.status),
                      )}
                    >
                      {item.direction === 'Credit' ? '+' : '−'}
                      {formatMoney(item.amount, item.currency)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination page={page} pageSize={pageSize} totalCount={history.data.totalCount} onPageChange={setPage} />
        </>
      )}
    </div>
  );
}
