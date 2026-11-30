import type { ReactNode } from 'react';

export type BadgeVariant = 'success' | 'danger' | 'warning' | 'info' | 'purple' | 'teal' | 'neutral';

interface BadgeProps {
  variant?: BadgeVariant;
  children: ReactNode;
  className?: string;
  title?: string;
}

const VARIANT_CLASSES: Record<BadgeVariant, string> = {
  success: 'bg-[#10B981]/15 text-[#10B981] border-[#10B981]/35',
  danger: 'bg-[#EF4444]/15 text-[#EF4444] border-[#EF4444]/35',
  warning: 'bg-[#F59E0B]/15 text-[#F59E0B] border-[#F59E0B]/35',
  info: 'bg-[#3B82F6]/15 text-[#3B82F6] border-[#3B82F6]/35',
  purple: 'bg-[#A855F7]/15 text-[#A855F7] border-[#A855F7]/35',
  teal: 'bg-[#14B8A6]/15 text-[#14B8A6] border-[#14B8A6]/35',
  neutral: 'bg-[#16223A] text-[#94A3B8] border-[#1E2D4A]',
};

export function Badge({ variant = 'neutral', children, className = '', title }: BadgeProps) {
  return (
    <span
      title={title}
      className={`inline-flex items-center gap-1 rounded-md border px-2 py-0.5 text-[11px] font-medium tracking-wide ${VARIANT_CLASSES[variant]} ${className}`}
    >
      {children}
    </span>
  );
}
