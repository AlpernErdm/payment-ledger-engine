import { useMutation, useQueryClient } from '@tanstack/react-query';
import { clsx } from 'clsx';
import { useState } from 'react';
import { useNavigate } from 'react-router';
import { ApiError } from '@/api/client';
import { customersApi } from '@/api/endpoints';
import { queryKeys } from '@/api/queries';
import { currencies, type Currency } from '@/api/types';
import { Button } from '@/components/ui/Button';
import { Dialog } from '@/components/ui/Dialog';
import { InlineError } from '@/components/ui/Feedback';
import { useToast } from '@/components/ui/Toast';
import { formatAccountNumber } from '@/lib/format';
import { currencyNames, currencySymbols, errorMessageFor } from '@/lib/labels';

export function OpenAccountDialog({ customerId, open, onClose }: { customerId: string; open: boolean; onClose: () => void }) {
  const [currency, setCurrency] = useState<Currency>('TRY');
  const queryClient = useQueryClient();
  const navigate = useNavigate();
  const { notify } = useToast();

  const mutation = useMutation({
    mutationFn: () => customersApi.openAccount(customerId, currency),
    onSuccess: async (account) => {
      await queryClient.invalidateQueries({ queryKey: queryKeys.customerAccounts(customerId) });
      notify({ tone: 'success', title: 'Hesap açıldı', description: formatAccountNumber(account.accountNumber) });
      onClose();
      navigate(`/accounts/${account.id}`);
    },
  });

  return (
    <Dialog
      open={open}
      onClose={onClose}
      title="Yeni hesap aç"
      description="Her hesap tek bir para biriminde bakiye tutar."
      width="sm"
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Vazgeç
          </Button>
          <Button loading={mutation.isPending} onClick={() => mutation.mutate()}>
            Hesabı aç
          </Button>
        </>
      }
    >
      <div role="radiogroup" aria-label="Para birimi" className="grid grid-cols-2 gap-2">
        {currencies.map((code) => {
          const selected = code === currency;
          return (
            <button
              key={code}
              type="button"
              role="radio"
              aria-checked={selected}
              onClick={() => setCurrency(code)}
              className={clsx(
                'flex items-center gap-3 rounded-xl border p-3 text-left transition-[border-color,box-shadow,background-color]',
                selected ? 'border-accent bg-accent-soft ring-4 ring-accent-soft' : 'border-line hover:border-line-strong',
              )}
            >
              <span
                className={clsx(
                  'grid size-9 place-items-center rounded-lg text-base font-semibold',
                  selected ? 'bg-accent text-white' : 'bg-surface-sunken text-ink-secondary',
                )}
              >
                {currencySymbols[code]}
              </span>
              <span>
                <span className="block text-sm font-semibold text-ink">{code}</span>
                <span className="block text-xs text-ink-tertiary">{currencyNames[code]}</span>
              </span>
            </button>
          );
        })}
      </div>
      {mutation.error && (
        <div className="mt-4">
          <InlineError
            message={
              mutation.error instanceof ApiError
                ? errorMessageFor(mutation.error.code, mutation.error.message)
                : 'Hesap açılamadı.'
            }
          />
        </div>
      )}
    </Dialog>
  );
}
