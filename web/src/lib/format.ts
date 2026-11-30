import type { Currency } from '@/api/types';

const locale = 'tr-TR';
const moneyFormatters = new Map<string, Intl.NumberFormat>();

function moneyFormatter(currency: Currency, compact: boolean): Intl.NumberFormat {
  const key = `${currency}:${compact}`;
  let formatter = moneyFormatters.get(key);
  if (!formatter) {
    formatter = new Intl.NumberFormat(locale, {
      style: 'currency',
      currency,
      notation: compact ? 'compact' : 'standard',
      minimumFractionDigits: compact ? 0 : 2,
      maximumFractionDigits: compact ? 1 : 2,
    });
    moneyFormatters.set(key, formatter);
  }

  return formatter;
}

export function formatMoney(amount: number, currency: Currency, options: { compact?: boolean } = {}): string {
  return moneyFormatter(currency, options.compact ?? false).format(amount);
}

export function formatSignedMoney(amount: number, currency: Currency, sign: 1 | -1): string {
  return `${sign > 0 ? '+' : '−'}${formatMoney(Math.abs(amount), currency)}`;
}

const integerFormatter = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 });
const compactFormatter = new Intl.NumberFormat(locale, { notation: 'compact', maximumFractionDigits: 1 });
const percentFormatter = new Intl.NumberFormat(locale, { style: 'percent', maximumFractionDigits: 1 });

export function formatCount(value: number): string {
  return integerFormatter.format(value);
}

export function formatCompact(value: number): string {
  return compactFormatter.format(value);
}

export function formatPercent(value: number): string {
  return percentFormatter.format(value / 100);
}

const dateTimeFormatter = new Intl.DateTimeFormat(locale, {
  day: '2-digit',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
});
const dateFormatter = new Intl.DateTimeFormat(locale, { day: '2-digit', month: 'short', year: 'numeric' });
const shortDateFormatter = new Intl.DateTimeFormat(locale, { day: 'numeric', month: 'short' });
const monthFormatter = new Intl.DateTimeFormat(locale, { month: 'long', year: 'numeric' });

export function formatDateTime(iso: string): string {
  return dateTimeFormatter.format(new Date(iso));
}

export function formatDate(iso: string): string {
  return dateFormatter.format(new Date(iso));
}

export function formatShortDate(iso: string): string {
  return shortDateFormatter.format(new Date(iso));
}

export function formatMonth(iso: string): string {
  return monthFormatter.format(new Date(iso));
}

export function formatAccountNumber(accountNumber: string): string {
  return accountNumber.replace(/(.{4})(?=.)/g, '$1 ');
}

export function initials(firstName: string, lastName: string): string {
  return `${firstName.charAt(0)}${lastName.charAt(0)}`.toLocaleUpperCase(locale);
}

export function shortId(id: string): string {
  return id.slice(-8).toUpperCase();
}
