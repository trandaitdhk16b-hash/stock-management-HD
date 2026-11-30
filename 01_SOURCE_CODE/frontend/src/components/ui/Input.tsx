import type { InputHTMLAttributes, ReactNode, SelectHTMLAttributes } from 'react';

interface InputProps extends InputHTMLAttributes<HTMLInputElement> {
  label?: string;
  error?: string;
  leftIcon?: ReactNode;
}

export function Input({ label, error, leftIcon, className = '', id, ...rest }: InputProps) {
  return (
    <div className="min-w-0 w-full">
      {label && (
        <label htmlFor={id} className="mb-1 block truncate text-xs font-medium text-[#94A3B8]">
          {label}
        </label>
      )}
      <div className="relative flex items-center">
        {leftIcon && (
          <span className="pointer-events-none absolute left-3 text-[#94A3B8]">{leftIcon}</span>
        )}
        <input
          id={id}
          className={`h-9 w-full rounded-lg border border-[#1E2D4A] bg-[#090F1C] px-3 text-sm text-[#F1F5F9] placeholder-[#64748B] transition-colors focus:border-[#3B82F6] focus:outline-none focus:ring-1 focus:ring-[#3B82F6]/50 disabled:cursor-not-allowed disabled:opacity-50 ${
            leftIcon ? 'pl-9' : ''
          } ${error ? 'border-[#EF4444]' : ''} ${className}`}
          {...rest}
        />
      </div>
      {error && <p className="mt-1 text-xs text-[#EF4444]">{error}</p>}
    </div>
  );
}

interface SelectOption {
  value: string;
  label: string;
}

interface SelectProps extends SelectHTMLAttributes<HTMLSelectElement> {
  label?: string;
  options: SelectOption[];
}

export function Select({ label, options, className = '', id, ...rest }: SelectProps) {
  return (
    <div className="min-w-0 w-full">
      {label && (
        <label htmlFor={id} className="mb-1 block truncate text-xs font-medium text-[#94A3B8]">
          {label}
        </label>
      )}
      <select
        id={id}
        className={`h-9 w-full truncate rounded-lg border border-[#1E2D4A] bg-[#090F1C] px-2.5 text-sm text-[#F1F5F9] transition-colors focus:border-[#3B82F6] focus:outline-none focus:ring-1 focus:ring-[#3B82F6]/50 disabled:cursor-not-allowed disabled:opacity-50 ${className}`}
        {...rest}
      >
        {options.map((opt) => (
          <option key={opt.value} value={opt.value} className="bg-[#111B2E] text-[#F1F5F9]">
            {opt.label}
          </option>
        ))}
      </select>
    </div>
  );
}
