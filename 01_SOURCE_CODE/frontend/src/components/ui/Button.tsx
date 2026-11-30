import type { ButtonHTMLAttributes, ReactNode } from 'react';
import { Loader2 } from 'lucide-react';

export type ButtonVariant = 'primary' | 'secondary' | 'ghost' | 'warning' | 'danger';
export type ButtonSize = 'sm' | 'md';

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: ButtonVariant;
  size?: ButtonSize;
  loading?: boolean;
  icon?: ReactNode;
}

const VARIANT_STYLES: Record<ButtonVariant, string> = {
  primary: 'bg-[#3B82F6] text-white hover:bg-[#2563EB] border-[#3B82F6]',
  secondary: 'bg-[#16223A] text-[#F1F5F9] hover:bg-[#1E2D4A] border-[#1E2D4A]',
  ghost: 'bg-transparent text-[#94A3B8] hover:text-[#F1F5F9] hover:bg-[#16223A] border-transparent',
  warning: 'bg-[#F59E0B]/15 text-[#F59E0B] hover:bg-[#F59E0B]/25 border-[#F59E0B]/40',
  danger: 'bg-[#EF4444]/15 text-[#EF4444] hover:bg-[#EF4444]/25 border-[#EF4444]/40',
};

const SIZE_STYLES: Record<ButtonSize, string> = {
  sm: 'h-8 px-2.5 text-xs',
  md: 'h-9 px-3.5 text-sm',
};

export function Button({
  variant = 'primary',
  size = 'md',
  loading = false,
  disabled,
  icon,
  children,
  className = '',
  type = 'button',
  ...rest
}: ButtonProps) {
  return (
    <button
      type={type}
      disabled={disabled || loading}
      className={`inline-flex items-center justify-center gap-1.5 rounded-lg border font-medium transition-colors focus:outline-none focus:ring-2 focus:ring-[#3B82F6]/50 disabled:cursor-not-allowed disabled:opacity-45 ${VARIANT_STYLES[variant]} ${SIZE_STYLES[size]} ${className}`}
      {...rest}
    >
      {loading ? <Loader2 className="h-3.5 w-3.5 animate-spin" /> : icon}
      {children}
    </button>
  );
}
