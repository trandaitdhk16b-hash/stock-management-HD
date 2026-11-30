import type { ReactNode } from 'react';
import { Badge, type BadgeVariant } from './Badge';

interface KpiCardProps {
  title: string;
  value: string | number;
  subtitle?: string;
  badgeText?: string;
  badgeVariant?: BadgeVariant;
  accent?: 'info' | 'success' | 'warning' | 'danger' | 'purple' | 'teal';
  icon?: ReactNode;
  onClick?: () => void;
}

const ACCENT_TOP: Record<NonNullable<KpiCardProps['accent']>, string> = {
  info: 'border-t-[#3B82F6]',
  success: 'border-t-[#10B981]',
  warning: 'border-t-[#F59E0B]',
  danger: 'border-t-[#EF4444]',
  purple: 'border-t-[#A855F7]',
  teal: 'border-t-[#14B8A6]',
};

export function KpiCard({
  title,
  value,
  subtitle,
  badgeText,
  badgeVariant = 'neutral',
  accent = 'info',
  icon,
  onClick,
}: KpiCardProps) {
  const Tag = onClick ? 'button' : 'div';
  return (
    <Tag
      type={onClick ? 'button' : undefined}
      onClick={onClick}
      className={`flex w-full flex-col justify-between rounded-xl border border-t-2 border-[#1E2D4A] bg-[#111B2E] p-4 text-left shadow-card transition-colors ${ACCENT_TOP[accent]} ${
        onClick ? 'cursor-pointer hover:border-[#2A3F66] hover:bg-[#16223A]' : ''
      }`}
    >
      <div className="flex items-start justify-between gap-2">
        <span className="text-xs font-medium uppercase tracking-wider text-[#94A3B8]">{title}</span>
        {icon && <span className="text-[#94A3B8]">{icon}</span>}
      </div>
      <div className="mt-2.5 flex items-baseline justify-between gap-2">
        <span className="wms-tabular text-2xl font-bold text-[#F1F5F9]">{value}</span>
        {badgeText && <Badge variant={badgeVariant}>{badgeText}</Badge>}
      </div>
      {subtitle && <p className="mt-2 text-xs text-[#94A3B8]">{subtitle}</p>}
    </Tag>
  );
}
