import { clsx } from 'clsx';
import { ChevronDown } from 'lucide-react';
import type { InputHTMLAttributes, ReactNode, SelectHTMLAttributes, TextareaHTMLAttributes } from 'react';

const controlClasses =
  'w-full rounded-lg border bg-surface text-sm text-ink transition-[border-color,box-shadow] placeholder:text-ink-tertiary focus:outline-none focus:ring-4 disabled:cursor-not-allowed disabled:opacity-60';

function stateClasses(invalid?: boolean): string {
  return invalid
    ? 'border-negative focus:border-negative focus:ring-negative-soft'
    : 'border-line-strong hover:border-ink-tertiary/50 focus:border-accent focus:ring-accent-soft';
}

interface InputProps extends InputHTMLAttributes<HTMLInputElement> {
  invalid?: boolean;
  leading?: ReactNode;
  trailing?: ReactNode;
  action?: ReactNode;
}

function rightPadding(trailing: ReactNode, action: ReactNode): string {
  if (action) {
    return 'pr-10';
  }

  return trailing ? 'pr-14' : 'pr-3';
}

export function Input({ invalid, leading, trailing, action, className, ...rest }: InputProps) {
  return (
    <div className="relative">
      {leading && (
        <span className="pointer-events-none absolute inset-y-0 left-3 flex items-center text-ink-tertiary [&_svg]:size-4">
          {leading}
        </span>
      )}
      <input
        aria-invalid={invalid || undefined}
        className={clsx(
          controlClasses,
          stateClasses(invalid),
          'h-10',
          leading ? 'pl-9' : 'pl-3',
          rightPadding(trailing, action),
          className,
        )}
        {...rest}
      />
      {action && <span className="absolute inset-y-0 right-1.5 flex items-center">{action}</span>}
      {trailing && !action && (
        <span className="pointer-events-none absolute inset-y-0 right-3 flex items-center text-xs font-medium text-ink-tertiary">
          {trailing}
        </span>
      )}
    </div>
  );
}

interface SelectProps extends SelectHTMLAttributes<HTMLSelectElement> {
  invalid?: boolean;
}

export function Select({ invalid, className, children, ...rest }: SelectProps) {
  return (
    <div className="relative">
      <select
        aria-invalid={invalid || undefined}
        className={clsx(controlClasses, stateClasses(invalid), 'h-10 appearance-none pl-3 pr-9', className)}
        {...rest}
      >
        {children}
      </select>
      <ChevronDown className="pointer-events-none absolute right-3 top-1/2 size-4 -translate-y-1/2 text-ink-tertiary" />
    </div>
  );
}

export function Textarea({ className, ...rest }: TextareaHTMLAttributes<HTMLTextAreaElement>) {
  return (
    <textarea
      className={clsx(controlClasses, stateClasses(false), 'min-h-20 resize-y px-3 py-2', className)}
      {...rest}
    />
  );
}

interface FieldProps {
  label: string;
  htmlFor: string;
  hint?: ReactNode;
  error?: string;
  children: ReactNode;
  className?: string;
}

export function Field({ label, htmlFor, hint, error, children, className }: FieldProps) {
  return (
    <div className={clsx('flex flex-col gap-1.5', className)}>
      <label htmlFor={htmlFor} className="text-[13px] font-medium text-ink-secondary">
        {label}
      </label>
      {children}
      {error ? (
        <p role="alert" className="text-xs text-negative">
          {error}
        </p>
      ) : (
        hint && <p className="text-xs text-ink-tertiary">{hint}</p>
      )}
    </div>
  );
}
