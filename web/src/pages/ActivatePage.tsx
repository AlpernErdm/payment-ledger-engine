import { ArrowLeft, Fingerprint, LockKeyhole, Mail } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router';
import { ApiError } from '@/api/client';
import { authApi } from '@/api/endpoints';
import { AuthLayout } from '@/components/layout/AuthLayout';
import { Button } from '@/components/ui/Button';
import { InlineError } from '@/components/ui/Feedback';
import { Field, Input } from '@/components/ui/Form';
import { isStrongPassword, PasswordRules } from '@/features/auth/PasswordRules';
import { errorMessageFor } from '@/lib/labels';
import { isValidEmail, isValidNationalId } from '@/lib/validation';

type Errors = Partial<Record<'nationalId' | 'email' | 'password' | 'confirmation', string>>;

export function ActivatePage() {
  const navigate = useNavigate();
  const [nationalId, setNationalId] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [confirmation, setConfirmation] = useState('');
  const [errors, setErrors] = useState<Errors>({});
  const [failure, setFailure] = useState<{ message: string; notACustomer: boolean } | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const validate = (): Errors => {
    const found: Errors = {};
    if (!isValidNationalId(nationalId)) {
      found.nationalId = 'Geçerli bir T.C. kimlik numarası girin.';
    }
    if (!isValidEmail(email)) {
      found.email = 'Bankaya kayıtlı e-posta adresinizi girin.';
    }
    if (!isStrongPassword(password)) {
      found.password = 'Şifre aşağıdaki kuralların tümünü karşılamalı.';
    }
    if (confirmation !== password) {
      found.confirmation = 'Şifreler eşleşmiyor.';
    }
    return found;
  };

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    const found = validate();
    setErrors(found);
    setFailure(null);
    if (Object.keys(found).length > 0) {
      return;
    }

    setSubmitting(true);
    try {
      await authApi.activateDigitalBanking(nationalId, email.trim(), password);
      navigate('/login', { replace: true, state: { email: email.trim(), activated: true } });
    } catch (caught) {
      setFailure(
        caught instanceof ApiError
          ? {
              message: errorMessageFor(caught.code, caught.message),
              notACustomer: caught.code === 'DIGITAL_BANKING_ACTIVATION_REJECTED',
            }
          : { message: 'Etkinleştirme tamamlanamadı.', notACustomer: false },
      );
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <AuthLayout>
      <Link to="/login" className="inline-flex items-center gap-1 text-[13px] font-medium text-ink-secondary hover:text-ink">
        <ArrowLeft className="size-4" />
        Girişe dön
      </Link>
      <h2 className="mt-6 text-2xl font-semibold tracking-tight">Dijital bankacılığı etkinleştirin</h2>
      <p className="mt-1.5 text-sm text-ink-secondary">
        Zaten müşterimizseniz, kimlik numaranız ve bankaya kayıtlı e-postanızla kendi şifrenizi belirleyin. Şifrenizi personel
        dahil kimse göremez.
      </p>

      <form onSubmit={submit} noValidate className="mt-8 space-y-5">
        <Field label="T.C. kimlik numarası" htmlFor="nationalId" error={errors.nationalId}>
          <Input
            id="nationalId"
            inputMode="numeric"
            maxLength={11}
            value={nationalId}
            onChange={(event) => setNationalId(event.target.value.replace(/\D/g, ''))}
            leading={<Fingerprint />}
            invalid={Boolean(errors.nationalId)}
            className="tabular tracking-wider"
          />
        </Field>
        <Field label="E-posta" htmlFor="email" error={errors.email}>
          <Input
            id="email"
            type="email"
            autoComplete="email"
            value={email}
            onChange={(event) => setEmail(event.target.value)}
            leading={<Mail />}
            invalid={Boolean(errors.email)}
          />
        </Field>
        <Field label="Yeni şifre" htmlFor="password" error={errors.password}>
          <Input
            id="password"
            type="password"
            autoComplete="new-password"
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            leading={<LockKeyhole />}
            invalid={Boolean(errors.password)}
          />
        </Field>
        <PasswordRules password={password} />
        <Field label="Yeni şifre (tekrar)" htmlFor="confirmation" error={errors.confirmation}>
          <Input
            id="confirmation"
            type="password"
            autoComplete="new-password"
            value={confirmation}
            onChange={(event) => setConfirmation(event.target.value)}
            leading={<LockKeyhole />}
            invalid={Boolean(errors.confirmation)}
          />
        </Field>

        {failure && (
          <div className="space-y-2">
            <InlineError message={failure.message} />
            {failure.notACustomer && (
              <p className="text-[13px] text-ink-secondary">
                Henüz müşterimiz değil misiniz?{' '}
                <Link to="/register" className="font-medium text-accent-ink hover:underline">
                  Hemen müşteri olun
                </Link>
              </p>
            )}
          </div>
        )}

        <Button type="submit" className="w-full" loading={submitting}>
          Etkinleştir
        </Button>
      </form>

      <p className="mt-6 text-center text-[13px] text-ink-secondary">
        Bankamızda kaydınız yok mu?{' '}
        <Link to="/register" className="font-medium text-accent-ink hover:underline">
          Müşteri olun
        </Link>
      </p>
    </AuthLayout>
  );
}
