import { ArrowLeft, Fingerprint, LockKeyhole, Mail, Phone, UserRound } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router';
import { ApiError } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import { AuthLayout } from '@/components/layout/AuthLayout';
import { Button } from '@/components/ui/Button';
import { InlineError } from '@/components/ui/Feedback';
import { Field, Input } from '@/components/ui/Form';
import { useToast } from '@/components/ui/Toast';
import { isStrongPassword, PasswordRules } from '@/features/auth/PasswordRules';
import { errorMessageFor } from '@/lib/labels';
import { isValidEmail, isValidNationalId, isValidPersonName, isValidPhone } from '@/lib/validation';

type FieldName = 'firstName' | 'lastName' | 'email' | 'phoneNumber' | 'nationalId' | 'password' | 'confirmation';
type Values = Record<FieldName, string>;
type Errors = Partial<Record<FieldName, string>>;

const initialValues: Values = {
  firstName: '',
  lastName: '',
  email: '',
  phoneNumber: '+90',
  nationalId: '',
  password: '',
  confirmation: '',
};

function validate(values: Values): Errors {
  const errors: Errors = {};
  if (!isValidPersonName(values.firstName)) {
    errors.firstName = 'Adınızı girin.';
  }
  if (!isValidPersonName(values.lastName)) {
    errors.lastName = 'Soyadınızı girin.';
  }
  if (!isValidEmail(values.email)) {
    errors.email = 'Geçerli bir e-posta adresi girin.';
  }
  if (!isValidPhone(values.phoneNumber)) {
    errors.phoneNumber = 'Ülke koduyla girin, ör. +905321234567.';
  }
  if (!isValidNationalId(values.nationalId)) {
    errors.nationalId = 'Geçerli bir T.C. kimlik numarası girin.';
  }
  if (!isStrongPassword(values.password)) {
    errors.password = 'Şifre aşağıdaki kuralların tümünü karşılamalı.';
  }
  if (values.confirmation !== values.password) {
    errors.confirmation = 'Şifreler eşleşmiyor.';
  }
  return errors;
}

export function RegisterPage() {
  const { registerCustomer } = useAuth();
  const { notify } = useToast();
  const navigate = useNavigate();
  const [values, setValues] = useState<Values>(initialValues);
  const [errors, setErrors] = useState<Errors>({});
  const [failure, setFailure] = useState<{ message: string; alreadyCustomer: boolean } | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const update = (field: FieldName) => (event: { target: { value: string } }) => {
    const value = field === 'nationalId' ? event.target.value.replace(/\D/g, '') : event.target.value;
    setValues((current) => ({ ...current, [field]: value }));
    setErrors((current) => ({ ...current, [field]: undefined }));
  };

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    const found = validate(values);
    setErrors(found);
    setFailure(null);
    if (Object.keys(found).length > 0) {
      return;
    }

    setSubmitting(true);
    try {
      await registerCustomer({
        firstName: values.firstName.trim(),
        lastName: values.lastName.trim(),
        email: values.email.trim(),
        phoneNumber: values.phoneNumber.trim(),
        nationalId: values.nationalId,
        password: values.password,
      });
      notify({ tone: 'success', title: 'Aramıza hoş geldiniz', description: 'TRY vadesiz hesabınız açıldı.' });
      navigate('/', { replace: true });
    } catch (caught) {
      if (caught instanceof ApiError) {
        setErrors((current) => ({ ...current, ...caught.fieldErrors() }));
        setFailure({
          message: errorMessageFor(caught.code, caught.message),
          alreadyCustomer: caught.code === 'CUSTOMER_NATIONAL_ID_EXISTS',
        });
      } else {
        setFailure({ message: 'Kayıt tamamlanamadı.', alreadyCustomer: false });
      }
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
      <h2 className="mt-6 text-2xl font-semibold tracking-tight">Müşteri olun</h2>
      <p className="mt-1.5 text-sm text-ink-secondary">
        Birkaç bilgiyle hemen müşterimiz olun; TRY vadesiz hesabınız otomatik açılır ve doğrudan giriş yaparsınız.
      </p>

      <form onSubmit={submit} noValidate className="mt-8 space-y-4">
        <div className="grid grid-cols-2 gap-3">
          <Field label="Ad" htmlFor="firstName" error={errors.firstName}>
            <Input
              id="firstName"
              autoComplete="given-name"
              value={values.firstName}
              onChange={update('firstName')}
              leading={<UserRound />}
              invalid={Boolean(errors.firstName)}
            />
          </Field>
          <Field label="Soyad" htmlFor="lastName" error={errors.lastName}>
            <Input
              id="lastName"
              autoComplete="family-name"
              value={values.lastName}
              onChange={update('lastName')}
              invalid={Boolean(errors.lastName)}
            />
          </Field>
        </div>
        <Field label="T.C. kimlik numarası" htmlFor="nationalId" error={errors.nationalId}>
          <Input
            id="nationalId"
            inputMode="numeric"
            maxLength={11}
            value={values.nationalId}
            onChange={update('nationalId')}
            leading={<Fingerprint />}
            invalid={Boolean(errors.nationalId)}
            className="tabular tracking-wider"
          />
        </Field>
        <div className="grid grid-cols-2 gap-3">
          <Field label="E-posta" htmlFor="email" error={errors.email}>
            <Input
              id="email"
              type="email"
              autoComplete="email"
              value={values.email}
              onChange={update('email')}
              leading={<Mail />}
              invalid={Boolean(errors.email)}
            />
          </Field>
          <Field label="Telefon" htmlFor="phoneNumber" error={errors.phoneNumber}>
            <Input
              id="phoneNumber"
              inputMode="tel"
              autoComplete="tel"
              value={values.phoneNumber}
              onChange={update('phoneNumber')}
              leading={<Phone />}
              invalid={Boolean(errors.phoneNumber)}
            />
          </Field>
        </div>
        <Field label="Şifre" htmlFor="password" error={errors.password}>
          <Input
            id="password"
            type="password"
            autoComplete="new-password"
            value={values.password}
            onChange={update('password')}
            leading={<LockKeyhole />}
            invalid={Boolean(errors.password)}
          />
        </Field>
        <PasswordRules password={values.password} />
        <Field label="Şifre (tekrar)" htmlFor="confirmation" error={errors.confirmation}>
          <Input
            id="confirmation"
            type="password"
            autoComplete="new-password"
            value={values.confirmation}
            onChange={update('confirmation')}
            leading={<LockKeyhole />}
            invalid={Boolean(errors.confirmation)}
          />
        </Field>

        {failure && (
          <div className="space-y-2">
            <InlineError message={failure.message} />
            {failure.alreadyCustomer && (
              <p className="text-[13px] text-ink-secondary">
                Zaten müşterimizsiniz.{' '}
                <Link to="/activate" className="font-medium text-accent-ink hover:underline">
                  Dijital bankacılığı etkinleştirin
                </Link>
              </p>
            )}
          </div>
        )}

        <Button type="submit" className="w-full" loading={submitting}>
          Müşteri ol
        </Button>
      </form>

      <p className="mt-6 text-center text-[13px] text-ink-secondary">
        Zaten müşteri misiniz?{' '}
        <Link to="/login" className="font-medium text-accent-ink hover:underline">
          Giriş yapın
        </Link>
      </p>
    </AuthLayout>
  );
}
