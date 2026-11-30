import { ArrowLeft, Check, Fingerprint, LockKeyhole, Mail } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router';
import { ApiError } from '@/api/client';
import { authApi } from '@/api/endpoints';
import { AuthLayout } from '@/components/layout/AuthLayout';
import { Button } from '@/components/ui/Button';
import { InlineError } from '@/components/ui/Feedback';
import { Field, Input } from '@/components/ui/Form';
import { errorMessageFor } from '@/lib/labels';
import { isValidEmail, isValidNationalId } from '@/lib/validation';

const passwordRules = [
  { label: 'En az 10 karakter', test: (value: string) => value.length >= 10 },
  { label: 'Büyük ve küçük harf', test: (value: string) => /\p{Lu}/u.test(value) && /\p{Ll}/u.test(value) },
  { label: 'En az bir rakam', test: (value: string) => /\d/.test(value) },
];

type Errors = Partial<Record<'nationalId' | 'email' | 'password' | 'confirmation', string>>;

export function ActivatePage() {
  const navigate = useNavigate();
  const [nationalId, setNationalId] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [confirmation, setConfirmation] = useState('');
  const [errors, setErrors] = useState<Errors>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const validate = (): Errors => {
    const found: Errors = {};
    if (!isValidNationalId(nationalId)) {
      found.nationalId = 'Geçerli bir T.C. kimlik numarası girin.';
    }
    if (!isValidEmail(email)) {
      found.email = 'Bankaya kayıtlı e-posta adresinizi girin.';
    }
    if (!passwordRules.every((rule) => rule.test(password))) {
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
    setFormError(null);
    if (Object.keys(found).length > 0) {
      return;
    }

    setSubmitting(true);
    try {
      await authApi.activateDigitalBanking(nationalId, email.trim(), password);
      navigate('/login', { replace: true, state: { email: email.trim(), activated: true } });
    } catch (caught) {
      setFormError(caught instanceof ApiError ? errorMessageFor(caught.code, caught.message) : 'Etkinleştirme tamamlanamadı.');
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
        Kimlik numaranız ve bankaya kayıtlı e-postanızla kendi şifrenizi belirleyin. Şifrenizi personel dahil kimse göremez.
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
        <ul className="-mt-2 grid grid-cols-3 gap-2">
          {passwordRules.map((rule) => {
            const met = rule.test(password);
            return (
              <li
                key={rule.label}
                className={`flex items-center gap-1.5 text-[11px] ${met ? 'text-positive' : 'text-ink-tertiary'}`}
              >
                <Check className={`size-3.5 ${met ? 'opacity-100' : 'opacity-30'}`} aria-hidden />
                {rule.label}
              </li>
            );
          })}
        </ul>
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

        {formError && <InlineError message={formError} />}

        <Button type="submit" className="w-full" loading={submitting}>
          Etkinleştir
        </Button>
      </form>
    </AuthLayout>
  );
}
