import { useQuery } from '@tanstack/react-query';
import { ReceiptText, Search } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { useSearchParams } from 'react-router';
import { ApiError } from '@/api/client';
import { transactionsApi } from '@/api/endpoints';
import { queryKeys } from '@/api/queries';
import { PageHeader } from '@/components/layout/PageHeader';
import { Button } from '@/components/ui/Button';
import { Card } from '@/components/ui/Card';
import { EmptyState, InlineError, LoadingBlock } from '@/components/ui/Feedback';
import { Input } from '@/components/ui/Form';
import { TransactionDetails } from '@/features/transactions/TransactionDrawer';
import { errorMessageFor } from '@/lib/labels';

export function TransactionLookupPage() {
  const [params, setParams] = useSearchParams();
  const reference = params.get('ref') ?? '';
  const [input, setInput] = useState(reference);

  const lookup = useQuery({
    queryKey: queryKeys.transactionByReference(reference),
    queryFn: ({ signal }) => transactionsApi.getByReference(reference, signal),
    enabled: reference.length > 0,
  });

  const submit = (event: FormEvent) => {
    event.preventDefault();
    const value = input.trim().toUpperCase();
    setParams(value ? { ref: value } : {});
  };

  return (
    <>
      <PageHeader
        title="İşlem sorgula"
        description="İşlem numarasıyla bir hareketin sonucunu ve defter kayıtlarını görüntüleyin."
      />

      <Card className="p-5">
        <form onSubmit={submit} className="flex flex-col gap-3 sm:flex-row">
          <div className="flex-1">
            <Input
              aria-label="İşlem numarası"
              placeholder="ör. TX20261130K7M2Q9XA4B"
              leading={<Search />}
              value={input}
              onChange={(event) => setInput(event.target.value)}
              className="tabular uppercase tracking-wide"
            />
          </div>
          <Button type="submit" disabled={!input.trim()}>
            Sorgula
          </Button>
        </form>
      </Card>

      <div className="mt-6">
        {!reference && (
          <Card>
            <EmptyState
              icon={<ReceiptText />}
              title="Bir işlem numarası girin"
              description="Her para hareketi TX ile başlayan, tarih içeren benzersiz bir numara alır."
            />
          </Card>
        )}
        {reference && lookup.isPending && <LoadingBlock />}
        {lookup.isError && (
          <InlineError
            title="Sonuç bulunamadı"
            message={lookup.error instanceof ApiError ? errorMessageFor(lookup.error.code) : 'İşlem sorgulanamadı.'}
          />
        )}
        {lookup.data && (
          <Card className="mx-auto max-w-2xl p-6">
            <TransactionDetails transaction={lookup.data} />
          </Card>
        )}
      </div>
    </>
  );
}
