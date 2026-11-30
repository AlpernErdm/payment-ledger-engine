import { clsx } from 'clsx';
import { ArrowRight, Eye, EyeOff, KeyRound, LockKeyhole, Mail, ShieldCheck } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { Link, Navigate, useLocation, useNavigate } from 'react-router';
import { ApiError } from '@/api/client';
import { useAuth } from '@/auth/AuthContext';
import { AuthLayout } from '@/components/layout/AuthLayout';
import { Button } from '@/components/ui/Button';
import { InlineError } from '@/components/ui/Feedback';
import { Field, Input } from '@/components/ui/Form';
import { SegmentedControl } from '@/components/ui/Navigation';
import { errorMessageFor } from '@/lib/labels';

type Mode = 'customer' | 'staff';

interface Demo {
  identifier: string;
  secret: string;
  title: string;
  detail: string;
}

const modes: Record<
  Mode,
  {
    title: string;
    subtitle: string;
    identifierLabel: string;
    placeholder: string;
    secretLabel: string;
    autoComplete: string;
    demos: Demo[];
  }
> = {
  customer: {
    title: 'İnternet şubesi',
    subtitle: 'E-posta adresiniz ve şifrenizle hesaplarınıza ulaşın.',
    identifierLabel: 'E-posta',
    placeholder: 'ornek@eposta.com',
    secretLabel: 'Şifre',
    autoComplete: 'email',
    demos: [
      { identifier: 'ayse.yilmaz@example.com', secret: 'DemoMusteri1', title: 'Demo müşteri', detail: 'Ayşe Yılmaz · bireysel' },
    ],
  },
  staff: {
    title: 'Personel girişi',
    subtitle: 'İstemci kimliğiniz ve parolanızla oturum açın.',
    identifierLabel: 'İstemci kimliği',
    placeholder: 'ör. operator',
    secretLabel: 'Parola',
    autoComplete: 'username',
    demos: [
      { identifier: 'admin', secret: 'admin-dev-secret', title: 'Yönetici', detail: 'Tüm yetkiler' },
      { identifier: 'operator', secret: 'operator-dev-secret', title: 'Operasyon', detail: 'Müşteri ve para hareketleri' },
      { identifier: 'auditor', secret: 'auditor-dev-secret', title: 'Denetçi', detail: 'Okuma ve raporlar' },
    ],
  },
};

export function LoginPage() {
  const { session, signIn, signInCustomer } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const routeState = location.state as { from?: string; email?: string; activated?: boolean } | null;
  const [mode, setMode] = useState<Mode>('customer');
  const [identifier, setIdentifier] = useState(routeState?.email ?? '');
  const [secret, setSecret] = useState('');
  const [showSecret, setShowSecret] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  if (session) {
    return <Navigate to={routeState?.from ?? '/'} replace />;
  }

  const config = modes[mode];

  const switchMode = (next: Mode) => {
    setMode(next);
    setIdentifier('');
    setSecret('');
    setError(null);
  };

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setSubmitting(true);
    setError(null);
    try {
      await (mode === 'customer' ? signInCustomer(identifier.trim(), secret) : signIn(identifier.trim(), secret));
      navigate(routeState?.from ?? '/', { replace: true });
    } catch (caught) {
      setError(caught instanceof ApiError ? errorMessageFor(caught.code, caught.message) : 'Giriş yapılamadı.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <AuthLayout>
      <SegmentedControl<Mode>
        label="Giriş türü"
        value={mode}
        onChange={switchMode}
        options={[
          { value: 'customer', label: 'Bireysel müşteri' },
          { value: 'staff', label: 'Personel' },
        ]}
      />

      <h2 className="mt-8 text-2xl font-semibold tracking-tight">{config.title}</h2>
      <p className="mt-1.5 text-sm text-ink-secondary">{config.subtitle}</p>

      {routeState?.activated && mode === 'customer' && (
        <p className="mt-5 rounded-xl border border-positive/20 bg-positive-soft px-4 py-3 text-[13px] text-ink">
          Dijital bankacılığınız etkinleştirildi. Yeni şifrenizle giriş yapabilirsiniz.
        </p>
      )}

      <form onSubmit={submit} className="mt-8 space-y-5" noValidate>
        <Field label={config.identifierLabel} htmlFor="identifier">
          <Input
            id="identifier"
            type={mode === 'customer' ? 'email' : 'text'}
            autoComplete={config.autoComplete}
            value={identifier}
            onChange={(event) => setIdentifier(event.target.value)}
            leading={mode === 'customer' ? <Mail /> : <KeyRound />}
            placeholder={config.placeholder}
            required
          />
        </Field>
        <Field label={config.secretLabel} htmlFor="secret">
          <Input
            id="secret"
            type={showSecret ? 'text' : 'password'}
            autoComplete="current-password"
            value={secret}
            onChange={(event) => setSecret(event.target.value)}
            leading={<LockKeyhole />}
            required
            action={
              <button
                type="button"
                onClick={() => setShowSecret((value) => !value)}
                className="grid size-7 place-items-center rounded-md text-ink-tertiary hover:bg-surface-sunken hover:text-ink"
                aria-label={showSecret ? 'Şifreyi gizle' : 'Şifreyi göster'}
              >
                {showSecret ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
              </button>
            }
          />
        </Field>

        {error && <InlineError message={error} />}

        <Button type="submit" className="w-full" loading={submitting} disabled={!identifier || !secret}>
          Giriş yap
          {!submitting && <ArrowRight />}
        </Button>
      </form>

      {mode === 'customer' && (
        <div className="mt-5 grid grid-cols-2 gap-2">
          <Link
            to="/register"
            className="rounded-xl border border-line bg-surface px-3 py-2.5 text-center transition-[border-color,box-shadow] hover:border-line-strong hover:shadow-card"
          >
            <span className="block text-[13px] font-semibold text-ink">Müşteri olun</span>
            <span className="block text-[11px] text-ink-tertiary">Bankamızda kaydınız yoksa</span>
          </Link>
          <Link
            to="/activate"
            className="rounded-xl border border-line bg-surface px-3 py-2.5 text-center transition-[border-color,box-shadow] hover:border-line-strong hover:shadow-card"
          >
            <span className="block text-[13px] font-semibold text-ink">Şifre belirleyin</span>
            <span className="block text-[11px] text-ink-tertiary">Müşteriyseniz, ilk girişte</span>
          </Link>
        </div>
      )}

      <div className="mt-10">
        <div className="flex items-center gap-3 text-xs font-medium text-ink-tertiary">
          <span className="h-px flex-1 bg-line" />
          <span className="inline-flex items-center gap-1.5">
            <ShieldCheck className="size-3.5" aria-hidden />
            Demo hesapları
          </span>
          <span className="h-px flex-1 bg-line" />
        </div>
        <div className={clsx('mt-4 grid gap-2', config.demos.length > 1 ? 'grid-cols-3' : 'grid-cols-1')}>
          {config.demos.map((demo) => {
            const selected = identifier === demo.identifier;
            return (
              <button
                key={demo.identifier}
                type="button"
                onClick={() => {
                  setIdentifier(demo.identifier);
                  setSecret(demo.secret);
                  setError(null);
                }}
                className={clsx(
                  'rounded-xl border px-3 py-2.5 text-left transition-[border-color,box-shadow,background-color]',
                  selected
                    ? 'border-accent bg-accent-soft ring-4 ring-accent-soft'
                    : 'border-line bg-surface hover:border-line-strong hover:shadow-card',
                )}
              >
                <p className="text-[13px] font-semibold text-ink">{demo.title}</p>
                <p className="mt-0.5 text-[11px] leading-snug text-ink-tertiary">{demo.detail}</p>
              </button>
            );
          })}
        </div>
      </div>
    </AuthLayout>
  );
}
