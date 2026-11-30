import { currencies, type Currency } from '@/api/types';
import { Select } from '@/components/ui/Form';
import { currencyNames } from '@/lib/labels';

export function CurrencySelect({ value, onChange }: { value: Currency; onChange: (currency: Currency) => void }) {
  return (
    <div className="w-48">
      <Select aria-label="Para birimi" value={value} onChange={(event) => onChange(event.target.value as Currency)}>
        {currencies.map((currency) => (
          <option key={currency} value={currency}>
            {currency} · {currencyNames[currency]}
          </option>
        ))}
      </Select>
    </div>
  );
}
