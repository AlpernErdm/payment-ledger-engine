import { useMutation, useQueryClient } from '@tanstack/react-query';
import { ArrowDownLeft, ArrowLeftRight, ArrowUpRight, ShieldCheck, X } from 'lucide-react';
import { useState, type FormEvent, type ReactNode } from 'react';
import { ApiError } from '@/api/client';
import { transactionsApi } from '@/api/endpoints';
import { queryKeys } from '@/api/queries';
import type { Account, MovementResult } from '@/api/types';
import { Button } from '@/components/ui/Button';
import { Dialog } from '@/components/ui/Dialog';
import { InlineError } from '@/components/ui/Feedback';
import { Field, Input, Textarea } from '@/components/ui/Form';
import { useToast } from '@/components/ui/Toast';
import { formatAccountNumber, formatMoney } from '@/lib/format';
import { currencySymbols, errorMessageFor } from '@/lib/labels';
import { newIdempotencyKey, parseAmount } from '@/lib/validation';
import { AccountPicker, type SelectedDestination } from './AccountPicker';

function destinationNumber(destination: SelectedDestination): string {
  return destination.kind === 'account' ? destination.account.accountNumber : destination.recipient.accountNumber;
}

function destinationCurrency(destination: SelectedDestination): string {
  return destination.kind === 'account' ? destination.account.currency : destination.recipient.currency;
}

export type MovementKind = 'deposit' | 'withdraw' | 'transfer';

const kinds: Record<MovementKind, { title: string; description: string; submit: string; icon: ReactNode }> = {
  deposit: {
    title: 'Para yatır',
    description: 'Tutar hesaba alacak kaydı olarak eklenir.',
    submit: 'Yatır',
    icon: <ArrowDownLeft />,
  },
  withdraw: {
    title: 'Para çek',
    description: 'Tutar bakiye yeterliyse hesaptan düşülür.',
    submit: 'Çek',
    icon: <ArrowUpRight />,
  },
  transfer: {
    title: 'Transfer',
    description: 'Aynı para birimindeki başka bir hesaba anında transfer.',
    submit: 'Transfer et',
    icon: <ArrowLeftRight />,
  },
};

interface MovementFormProps {
  kind: MovementKind;
  account: Account;
  onClose: () => void;
}

function MovementForm({ kind, account, onClose }: MovementFormProps) {
  const queryClient = useQueryClient();
  const { notify } = useToast();
  const [idempotencyKey] = useState(newIdempotencyKey);
  const [amountInput, setAmountInput] = useState('');
  const [description, setDescription] = useState('');
  const [destination, setDestination] = useState<SelectedDestination | null>(null);
  const [amountError, setAmountError] = useState<string | null>(null);
  const [failure, setFailure] = useState<{ message: string; reference?: string } | null>(null);

  const invalidateLedger = () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: queryKeys.accounts }),
      queryClient.invalidateQueries({ queryKey: queryKeys.customers }),
      queryClient.invalidateQueries({ queryKey: queryKeys.reports }),
    ]);

  const mutation = useMutation({
    mutationFn: (amount: number): Promise<MovementResult> => {
      const note = description.trim() || undefined;
      if (kind === 'deposit') {
        return transactionsApi.deposit(account.id, amount, note, idempotencyKey);
      }
      if (kind === 'withdraw') {
        return transactionsApi.withdraw(account.id, amount, note, idempotencyKey);
      }
      const target =
        destination?.kind === 'account'
          ? { accountId: destination.account.id }
          : { accountNumber: destination?.recipient.accountNumber };
      return transactionsApi.transfer(account.id, target, amount, note, idempotencyKey);
    },
    onSuccess: async ({ transaction, replayed }) => {
      await invalidateLedger();
      notify({
        tone: 'success',
        title: replayed ? 'İşlem zaten tamamlanmıştı' : 'İşlem tamamlandı',
        description: `${formatMoney(transaction.amount, transaction.currency)} · ${transaction.referenceNumber}`,
      });
      onClose();
    },
    onError: async (error) => {
      if (error instanceof ApiError) {
        if (error.problem.transaction) {
          await invalidateLedger();
        }
        setFailure({
          message: errorMessageFor(error.code, error.message),
          reference: error.problem.transaction?.referenceNumber,
        });
        return;
      }
      setFailure({ message: 'İşlem gönderilemedi.' });
    },
  });

  const submit = (event: FormEvent) => {
    event.preventDefault();
    setFailure(null);
    const amount = parseAmount(amountInput);
    if (amount === null) {
      setAmountError('Sıfırdan büyük, en fazla iki ondalıklı bir tutar girin.');
      return;
    }
    if (kind === 'transfer' && !destination) {
      setFailure({ message: 'Alıcı hesabı seçin.' });
      return;
    }
    mutation.mutate(amount);
  };

  const parsed = parseAmount(amountInput);
  const projectedBalance = parsed === null ? null : account.balance + (kind === 'deposit' ? parsed : -parsed);
  const projectedHint =
    projectedBalance === null ? undefined : `İşlem sonrası bakiye: ${formatMoney(projectedBalance, account.currency)}`;

  return (
    <form onSubmit={submit} noValidate className="space-y-5">
      <div className="flex items-center justify-between rounded-xl border border-line bg-surface-sunken/60 px-4 py-3 text-[13px]">
        <div>
          <p className="text-ink-tertiary">{kind === 'deposit' ? 'Alıcı hesap' : 'Kaynak hesap'}</p>
          <p className="tabular font-medium tracking-wide text-ink">{formatAccountNumber(account.accountNumber)}</p>
        </div>
        <div className="text-right">
          <p className="text-ink-tertiary">Bakiye</p>
          <p className="tabular font-medium text-ink">{formatMoney(account.balance, account.currency)}</p>
        </div>
      </div>

      {kind === 'transfer' && (
        <div>
          <p className="mb-2 text-[13px] font-medium text-ink-secondary">Alıcı hesap</p>
          {destination ? (
            <div className="flex items-center justify-between gap-3 rounded-xl border border-accent/40 bg-accent-soft px-4 py-3">
              <div className="text-[13px]">
                {destination.kind === 'number' && (
                  <p className="font-semibold tracking-wide text-ink">{destination.recipient.maskedHolderName}</p>
                )}
                <p className="tabular font-medium tracking-wide text-ink">
                  {formatAccountNumber(destinationNumber(destination))}
                </p>
                <p className="text-ink-secondary">{destinationCurrency(destination)} hesabı</p>
              </div>
              <Button variant="ghost" size="icon" onClick={() => setDestination(null)} aria-label="Alıcıyı değiştir">
                <X />
              </Button>
            </div>
          ) : (
            <AccountPicker source={account} onSelect={setDestination} />
          )}
        </div>
      )}

      <Field label="Tutar" htmlFor="amount" error={amountError ?? undefined} hint={projectedHint}>
        <Input
          id="amount"
          inputMode="decimal"
          autoComplete="off"
          placeholder="0,00"
          value={amountInput}
          onChange={(event) => {
            setAmountInput(event.target.value);
            setAmountError(null);
          }}
          invalid={Boolean(amountError)}
          leading={<span className="text-sm font-medium">{currencySymbols[account.currency]}</span>}
          trailing={account.currency}
          className="tabular text-base font-medium"
          autoFocus={kind !== 'transfer'}
        />
      </Field>

      <Field label="Açıklama" htmlFor="description" hint="İsteğe bağlı, en fazla 250 karakter">
        <Textarea
          id="description"
          rows={2}
          maxLength={250}
          value={description}
          onChange={(event) => setDescription(event.target.value)}
        />
      </Field>

      {failure && (
        <InlineError
          title="İşlem gerçekleşmedi"
          message={failure.reference ? `${failure.message} Kayıt numarası: ${failure.reference}` : failure.message}
        />
      )}

      <div className="flex items-center justify-between gap-3 pt-1">
        <p className="inline-flex items-center gap-1.5 text-xs text-ink-tertiary">
          <ShieldCheck className="size-3.5" aria-hidden />
          Tekrar gönderimlere karşı korumalı
        </p>
        <div className="flex gap-2">
          <Button variant="secondary" onClick={onClose}>
            Vazgeç
          </Button>
          <Button type="submit" loading={mutation.isPending}>
            {kinds[kind].submit}
          </Button>
        </div>
      </div>
    </form>
  );
}

interface MoneyMovementDialogProps {
  kind: MovementKind | null;
  account: Account;
  onClose: () => void;
}

export function MoneyMovementDialog({ kind, account, onClose }: MoneyMovementDialogProps) {
  const current = kind ?? 'deposit';
  return (
    <Dialog
      open={kind !== null}
      onClose={onClose}
      title={
        <span className="inline-flex items-center gap-2 [&_svg]:size-4 [&_svg]:text-accent">
          {kinds[current].icon}
          {kinds[current].title}
        </span>
      }
      description={kinds[current].description}
    >
      {kind && <MovementForm key={kind} kind={kind} account={account} onClose={onClose} />}
    </Dialog>
  );
}
