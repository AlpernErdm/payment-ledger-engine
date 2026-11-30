import type { DateRange } from '@/api/types';

const dayInMs = 24 * 60 * 60 * 1000;

export type RangePreset = 7 | 30 | 90 | 365;

export const rangePresets: { value: RangePreset; label: string }[] = [
  { value: 7, label: '7 gün' },
  { value: 30, label: '30 gün' },
  { value: 90, label: '90 gün' },
  { value: 365, label: '1 yıl' },
];

function startOfTomorrow(): Date {
  const date = new Date();
  date.setHours(24, 0, 0, 0);
  return date;
}

export function lastDays(days: RangePreset): DateRange {
  const to = startOfTomorrow();
  const from = new Date(to.getTime() - days * dayInMs);
  return { from: from.toISOString(), to: to.toISOString() };
}

export function dayStartIso(date: string): string | undefined {
  return date ? new Date(`${date}T00:00:00`).toISOString() : undefined;
}

export function dayEndExclusiveIso(date: string): string | undefined {
  if (!date) {
    return undefined;
  }

  const end = new Date(`${date}T00:00:00`);
  end.setDate(end.getDate() + 1);
  return end.toISOString();
}
