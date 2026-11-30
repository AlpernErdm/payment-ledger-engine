export function isValidNationalId(value: string): boolean {
  if (!/^[1-9]\d{10}$/.test(value)) {
    return false;
  }

  const digits = [...value].map(Number);
  const at = (index: number) => digits[index] ?? 0;
  const odd = at(0) + at(2) + at(4) + at(6) + at(8);
  const even = at(1) + at(3) + at(5) + at(7);
  const tenth = (((odd * 7 - even) % 10) + 10) % 10;
  const eleventh = digits.slice(0, 10).reduce((sum, digit) => sum + digit, 0) % 10;

  return at(9) === tenth && at(10) === eleventh;
}

export function isValidEmail(value: string): boolean {
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value.trim());
}

export function isValidPhone(value: string): boolean {
  return /^\+[1-9]\d{7,14}$/.test(value.trim());
}

export function isValidPersonName(value: string): boolean {
  return /^\p{L}[\p{L}\s'.-]*$/u.test(value.trim());
}

export function parseAmount(input: string): number | null {
  const normalized = input
    .trim()
    .replace(/\s/g, '')
    .replace(/\.(?=\d{3}(\D|$))/g, '')
    .replace(',', '.');
  if (!/^\d+(\.\d{1,2})?$/.test(normalized)) {
    return null;
  }

  const amount = Number(normalized);
  return amount > 0 && amount <= 1_000_000_000 ? amount : null;
}

export function newIdempotencyKey(): string {
  return crypto.randomUUID();
}
