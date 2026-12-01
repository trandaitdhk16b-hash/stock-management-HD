import type { ComponentType } from 'react';
import { NavLink } from 'react-router-dom';
import {
  Boxes,
  CheckSquare,
  ClipboardList,
  FileSpreadsheet,
  LayoutDashboard,
  Package,
  ShieldCheck,
  ShoppingCart,
  X,
} from 'lucide-react';
import {
  NAV_GROUP_LABELS,
  SIDEBAR_NAV_ITEMS,
  type NavGroupKey,
  type SidebarNavItem,
} from '../../config/navigation';
import { useAuth } from '../../contexts/AuthContext';
import { Badge } from '../ui/Badge';

const ICON_MAP: Record<SidebarNavItem['iconName'], ComponentType<{ className?: string }>> = {
  LayoutDashboard,
  Package,
  Boxes,
  ShoppingCart,
  FileSpreadsheet,
  CheckSquare,
  ClipboardList,
  ShieldCheck,
};

interface SidebarProps {
  mobileOpen: boolean;
  onCloseMobile: () => void;
}

const GROUP_ORDER: NavGroupKey[] = ['overview', 'control', 'system'];

export function Sidebar({ mobileOpen, onCloseMobile }: SidebarProps) {
  const { dashboardSummary } = useAuth();

  const renderBadge = (item: SidebarNavItem) => {
    if (
      item.badgeKey === 'below_min' &&
      dashboardSummary &&
      dashboardSummary.below_min_count > 0
    ) {
      return (
        <Badge variant="danger">
          {dashboardSummary.below_min_count.toLocaleString('en-US')}
        </Badge>
      );
    }
    if (item.badgeKey === 'duplicates' && dashboardSummary) {
      const approvalAlerts =
        (dashboardSummary.pending_duplicates_count ?? 0) +
        (dashboardSummary.pending_codes_count ?? 0) +
        (dashboardSummary.pending_minmax_count ?? 0);
      if (approvalAlerts > 0) {
        return (
          <Badge
            variant="purple"
            title={`Mã trùng: ${(dashboardSummary.pending_duplicates_count ?? 0).toLocaleString('en-US')} • Chờ gắn mã: ${(dashboardSummary.pending_codes_count ?? 0).toLocaleString('en-US')} • Thiếu Min/Max: ${(dashboardSummary.pending_minmax_count ?? 0).toLocaleString('en-US')}`}
          >
            {approvalAlerts.toLocaleString('en-US')}
          </Badge>
        );
      }
    }
    if (
      item.badgeKey === 'open_orders' &&
      dashboardSummary &&
      dashboardSummary.open_orders_count > 0
    ) {
      return (
        <Badge variant="warning">
          {dashboardSummary.open_orders_count.toLocaleString('en-US')}
        </Badge>
      );
    }
    return null;
  };

  const navContent = (
    <div className="flex h-full flex-col border-r border-[#1E2D4A] bg-[#090F1C]">
      <div className="flex h-14 items-center justify-between border-b border-[#1E2D4A] px-4">
        <div className="flex items-center gap-2.5">
          <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-[#3B82F6] font-mono text-xs font-bold text-white">
            WMS
          </div>
          <div>
            <p className="text-sm font-bold leading-tight text-[#F1F5F9]">WMS KHO VẬT TƯ</p>
            <p className="text-[10px] text-[#94A3B8]">HTMV1 &amp; HTMV2</p>
          </div>
        </div>
        <button
          type="button"
          onClick={onCloseMobile}
          className="rounded-lg p-1 text-[#94A3B8] hover:bg-[#16223A] hover:text-[#F1F5F9] lg:hidden"
          aria-label="Đóng Menu"
        >
          <X className="h-4 w-4" />
        </button>
      </div>

      <nav className="flex-1 space-y-4 overflow-y-auto px-2.5 py-3">
        {GROUP_ORDER.map((groupKey) => {
          const items = SIDEBAR_NAV_ITEMS.filter((i) => i.group === groupKey);
          return (
            <div key={groupKey}>
              <p className="mb-1.5 px-2.5 text-[10px] font-semibold uppercase tracking-wider text-[#64748B]">
                {NAV_GROUP_LABELS[groupKey]}
              </p>
              <ul className="space-y-0.5">
                {items.map((item) => {
                  const Icon = ICON_MAP[item.iconName];
                  return (
                    <li key={item.id}>
                      <NavLink
                        to={item.path}
                        onClick={onCloseMobile}
                        className={({ isActive }) =>
                          `flex items-center justify-between gap-2 rounded-lg px-2.5 py-2 text-xs font-medium transition-colors ${
                            isActive
                              ? 'bg-[#16223A] text-[#F1F5F9] ring-1 ring-[#3B82F6]/40'
                              : 'text-[#94A3B8] hover:bg-[#111B2E] hover:text-[#F1F5F9]'
                          }`
                        }
                      >
                        <span className="flex min-w-0 items-center gap-2.5">
                          <Icon className="h-4 w-4 shrink-0" />
                          <span className="truncate">{item.label}</span>
                        </span>
                        {renderBadge(item)}
                      </NavLink>
                    </li>
                  );
                })}
              </ul>
            </div>
          );
        })}
      </nav>

      <div className="border-t border-[#1E2D4A] px-3 py-2.5 text-[11px] text-[#64748B]">
        <p className="font-medium text-[#94A3B8]">Nhà máy HTMV1 &amp; HTMV2</p>
      </div>
    </div>
  );

  return (
    <>
      {/* Desktop Fixed Sidebar (>= 1024px) */}
      <aside className="hidden lg:sticky lg:top-0 lg:flex lg:h-screen lg:w-64 lg:shrink-0 lg:flex-col">
        {navContent}
      </aside>

      {/* Tablet & Mobile Drawer (< 1024px) */}
      {mobileOpen && (
        <div
          className="fixed inset-0 z-50 flex bg-black/65 lg:hidden"
          onClick={onCloseMobile}
        >
          <aside className="h-full w-64" onClick={(e) => e.stopPropagation()}>
            {navContent}
          </aside>
        </div>
      )}
    </>
  );
}
