import { clsx } from 'clsx';
import { Check } from 'lucide-react';

const rules = [
  { label: 'En az 10 karakter', test: (value: string) => value.length >= 10 },
  { label: 'Büyük ve küçük harf', test: (value: string) => /\p{Lu}/u.test(value) && /\p{Ll}/u.test(value) },
  { label: 'En az bir rakam', test: (value: string) => /\d/.test(value) },
];

export function isStrongPassword(password: string): boolean {
  return rules.every((rule) => rule.test(password));
}

export function PasswordRules({ password }: { password: string }) {
  return (
    <ul className="-mt-2 grid grid-cols-3 gap-2">
      {rules.map((rule) => {
        const met = rule.test(password);
        return (
          <li
            key={rule.label}
            className={clsx('flex items-center gap-1.5 text-[11px]', met ? 'text-positive' : 'text-ink-tertiary')}
          >
            <Check className={clsx('size-3.5', met ? 'opacity-100' : 'opacity-30')} aria-hidden />
            {rule.label}
          </li>
        );
      })}
    </ul>
  );
}
