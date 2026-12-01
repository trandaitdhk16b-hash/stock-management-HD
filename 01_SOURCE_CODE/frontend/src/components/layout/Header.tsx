import { useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Bell,
  Factory,
  LogOut,
  Menu,
  Search,
  Settings,
  User as UserIcon,
} from 'lucide-react';
import { useAuth } from '../../contexts/AuthContext';
import { Badge } from '../ui/Badge';
import { Button } from '../ui/Button';

interface HeaderProps {
  onOpenMobileNav: () => void;
}

export function Header({ onOpenMobileNav }: HeaderProps) {
  const navigate = useNavigate();
  const {
    user,
    selectedWarehouse,
    setSelectedWarehouse,
    tableDensity,
    setTableDensity,
    dashboardSummary,
    canEditH1,
    canEditH2,
    logout,
  } = useAuth();

  const [globalSearch, setGlobalSearch] = useState('');
  const [openPopover, setOpenPopover] = useState<'notifications' | 'settings' | null>(null);

  const handleGlobalSearch = (e: FormEvent) => {
    e.preventDefault();
    const trimmed = globalSearch.trim();
    if (!trimmed) {
      navigate('/catalog');
    } else {
      navigate(`/catalog?q=${encodeURIComponent(trimmed)}`);
    }
  };

  const belowMinCount = dashboardSummary?.below_min_count ?? 0;
  const pendingDuplicatesCount = dashboardSummary?.pending_duplicates_count ?? 0;
  const pendingCodesCount = dashboardSummary?.pending_codes_count ?? 0;
  const pendingMinMaxCount = dashboardSummary?.pending_minmax_count ?? 0;
  const openOrdersCount = dashboardSummary?.open_orders_count ?? 0;
  const alertCount = belowMinCount + pendingDuplicatesCount + pendingCodesCount + pendingMinMaxCount;

  return (
    <header className="sticky top-0 z-30 flex h-14 min-w-0 items-center justify-between gap-1.5 border-b border-[#1E2D4A] bg-[#090F1C] px-2.5 sm:gap-2 md:px-5">
      {/* 1. Logo & Menu Button (ẩn trên Desktop >=1024px vì Sidebar đã ghim cố định) */}
      <div className="flex shrink-0 items-center gap-1.5 sm:gap-2">
        <button
          type="button"
          onClick={onOpenMobileNav}
          className="rounded-lg p-1.5 text-[#94A3B8] hover:bg-[#16223A] hover:text-[#F1F5F9] lg:hidden"
          aria-label="Mở menu điều hướng"
        >
          <Menu className="h-5 w-5" />
        </button>
        <div className="flex items-center lg:hidden">
          <span className="rounded bg-[#3B82F6] px-1.5 py-0.5 font-mono text-[11px] font-bold text-white sm:text-xs">
            WMS
          </span>
        </div>
      </div>

      {/* 2. Ô tìm kiếm toàn hệ thống */}
      <form onSubmit={handleGlobalSearch} className="hidden max-w-md flex-1 sm:block">
        <div className="relative flex items-center">
          <Search className="pointer-events-none absolute left-3 h-3.5 w-3.5 text-[#64748B]" />
          <input
            type="text"
            value={globalSearch}
            onChange={(e) => setGlobalSearch(e.target.value)}
            placeholder="Tìm nhanh Mã vật tư, Tên vật tư hoặc Đặc điểm KT..."
            className="h-8 w-full rounded-lg border border-[#1E2D4A] bg-[#111B2E] pl-8 pr-3 text-xs text-[#F1F5F9] placeholder-[#64748B] focus:border-[#3B82F6] focus:outline-none"
          />
        </div>
      </form>

      {/* 3-6. Bộ chọn kho H1/H2 + Thông báo + Cài đặt + Tài khoản */}
      <div className="relative flex min-w-0 items-center gap-1 sm:gap-2">
        {/* 3. Bộ chọn kho Tất cả / H1 / H2 */}
        <div className="flex shrink-0 items-center rounded-lg border border-[#1E2D4A] bg-[#111B2E] p-0.5">
          <button
            type="button"
            onClick={() => setSelectedWarehouse('ALL')}
            className={`rounded-md px-1.5 py-1 text-[11px] font-semibold transition-colors sm:px-2 sm:text-xs ${
              selectedWarehouse === 'ALL'
                ? 'bg-[#3B82F6] text-white'
                : 'text-[#94A3B8] hover:text-[#F1F5F9]'
            }`}
            title="Xem tổng hợp cả Kho H1 & Kho H2"
          >
            Tất cả
          </button>
          <button
            type="button"
            onClick={() => setSelectedWarehouse('H1')}
            className={`inline-flex items-center gap-1 rounded-md px-1.5 py-1 text-[11px] font-semibold transition-colors sm:px-2 sm:text-xs ${
              selectedWarehouse === 'H1'
                ? 'bg-[#3B82F6] text-white'
                : 'text-[#94A3B8] hover:text-[#F1F5F9]'
            }`}
            title={`Kho H1 (${canEditH1 ? 'Quyền sửa' : 'Chỉ xem'})`}
          >
            <Factory className="hidden h-3 w-3 sm:block" />
            <span>H1</span>
          </button>
          <button
            type="button"
            onClick={() => setSelectedWarehouse('H2')}
            className={`inline-flex items-center gap-1 rounded-md px-1.5 py-1 text-[11px] font-semibold transition-colors sm:px-2 sm:text-xs ${
              selectedWarehouse === 'H2'
                ? 'bg-[#14B8A6] text-[#090F1C]'
                : 'text-[#94A3B8] hover:text-[#F1F5F9]'
            }`}
            title={`Kho H2 (${canEditH2 ? 'Quyền sửa' : 'Chỉ xem'})`}
          >
            <Factory className="hidden h-3 w-3 sm:block" />
            <span>H2</span>
          </button>
        </div>

        {/* 4. Thông báo */}
        <div className="relative shrink-0">
          <button
            type="button"
            onClick={() =>
              setOpenPopover((p) => (p === 'notifications' ? null : 'notifications'))
            }
            className="relative rounded-lg border border-[#1E2D4A] bg-[#111B2E] p-1 text-[#94A3B8] hover:bg-[#16223A] hover:text-[#F1F5F9] sm:p-1.5"
            aria-label="Thông báo kho"
          >
            <Bell className="h-3.5 w-3.5 sm:h-4 sm:w-4" />
            {alertCount > 0 && (
              <span className="absolute -right-1 -top-1 flex h-3.5 min-w-3.5 items-center justify-center rounded-full bg-[#EF4444] px-1 text-[9px] font-bold text-white sm:h-4 sm:min-w-4 sm:text-[10px]">
                {alertCount > 99 ? '99+' : alertCount}
              </span>
            )}
          </button>

          {openPopover === 'notifications' && (
            <div className="absolute right-0 mt-2 w-80 max-w-[calc(100vw-1.5rem)] rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3 text-xs shadow-card">
              <div className="mb-2 flex items-center justify-between border-b border-[#1E2D4A] pb-2">
                <span className="font-semibold text-[#F1F5F9]">Thông báo kho</span>
                <button
                  type="button"
                  onClick={() => setOpenPopover(null)}
                  className="text-[11px] text-[#3B82F6] hover:underline"
                >
                  Đóng
                </button>
              </div>
              <div className="space-y-2">
                <button
                  type="button"
                  onClick={() => {
                    setOpenPopover(null);
                    navigate('/inventory?below_min=true');
                  }}
                  className="w-full rounded-lg border border-[#EF4444]/35 bg-[#EF4444]/10 p-2 text-left text-[#EF4444] hover:bg-[#EF4444]/15"
                >
                  <strong>Vật tư dưới Min:</strong> {belowMinCount.toLocaleString('en-US')} mã cần kiểm tra &amp; đặt hàng.
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setOpenPopover(null);
                    navigate('/approvals?tab=duplicates');
                  }}
                  className="w-full rounded-lg border border-[#A855F7]/35 bg-[#A855F7]/10 p-2 text-left text-[#A855F7] hover:bg-[#A855F7]/15"
                >
                  <strong>Mã trùng chờ Admin:</strong> {pendingDuplicatesCount.toLocaleString('en-US')} mã trùng cần duyệt.
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setOpenPopover(null);
                    navigate('/approvals?tab=pending_codes');
                  }}
                  className="w-full rounded-lg border border-[#3B82F6]/35 bg-[#3B82F6]/10 p-2 text-left text-[#60A5FA] hover:bg-[#3B82F6]/15"
                >
                  <strong>Vật tư chờ gắn mã:</strong> {pendingCodesCount.toLocaleString('en-US')} vật tư chờ cấp mã chính thức.
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setOpenPopover(null);
                    navigate('/approvals?tab=missing-minmax');
                  }}
                  className="w-full rounded-lg border border-[#14B8A6]/35 bg-[#14B8A6]/10 p-2 text-left text-[#5EEAD4] hover:bg-[#14B8A6]/15"
                >
                  <strong>Thiếu định mức Min/Max:</strong> {pendingMinMaxCount.toLocaleString('en-US')} vật tư chưa điền Min/Max cần bổ sung.
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setOpenPopover(null);
                    navigate('/orders');
                  }}
                  className="w-full rounded-lg border border-[#F59E0B]/35 bg-[#F59E0B]/10 p-2 text-left text-[#F59E0B] hover:bg-[#F59E0B]/15"
                >
                  <strong>Đơn đặt hàng đang mở:</strong> {openOrdersCount.toLocaleString('en-US')} đơn.
                </button>
              </div>
            </div>
          )}
        </div>

        {/* 5. Cài đặt giao diện */}
        <div className="relative shrink-0">
          <button
            type="button"
            onClick={() => setOpenPopover((p) => (p === 'settings' ? null : 'settings'))}
            className="rounded-lg border border-[#1E2D4A] bg-[#111B2E] p-1 text-[#94A3B8] hover:bg-[#16223A] hover:text-[#F1F5F9] sm:p-1.5"
            aria-label="Cài đặt hiển thị"
          >
            <Settings className="h-3.5 w-3.5 sm:h-4 sm:w-4" />
          </button>

          {openPopover === 'settings' && (
            <div className="absolute right-0 mt-2 w-60 max-w-[calc(100vw-1.5rem)] rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3 text-xs shadow-card">
              <p className="mb-2 border-b border-[#1E2D4A] pb-2 font-semibold text-[#F1F5F9]">
                Cài đặt hiển thị
              </p>
              <div>
                <p className="mb-1.5 text-[#94A3B8]">Mật độ bảng dữ liệu</p>
                <div className="grid grid-cols-2 gap-1.5">
                  <button
                    type="button"
                    onClick={() => setTableDensity('compact')}
                    className={`rounded-md border px-2 py-1.5 text-xs font-medium transition-colors ${
                      tableDensity === 'compact'
                        ? 'border-[#3B82F6] bg-[#3B82F6]/20 text-[#F1F5F9]'
                        : 'border-[#1E2D4A] bg-[#090F1C] text-[#94A3B8] hover:text-[#F1F5F9]'
                    }`}
                  >
                    Thu gọn
                  </button>
                  <button
                    type="button"
                    onClick={() => setTableDensity('comfortable')}
                    className={`rounded-md border px-2 py-1.5 text-xs font-medium transition-colors ${
                      tableDensity === 'comfortable'
                        ? 'border-[#3B82F6] bg-[#3B82F6]/20 text-[#F1F5F9]'
                        : 'border-[#1E2D4A] bg-[#090F1C] text-[#94A3B8] hover:text-[#F1F5F9]'
                    }`}
                  >
                    Thoáng
                  </button>
                </div>
              </div>
            </div>
          )}
        </div>

        {/* 6. Tài khoản người dùng */}
        <div className="flex shrink-0 items-center gap-1 rounded-lg border border-[#1E2D4A] bg-[#111B2E] py-0.5 pl-1.5 pr-0.5 sm:gap-2 sm:py-1 sm:pl-2.5 sm:pr-1">
          <UserIcon className="hidden h-3.5 w-3.5 text-[#94A3B8] md:block" />
          <div className="hidden text-left md:block">
            <p className="text-xs font-semibold leading-none text-[#F1F5F9]">
              {user?.username ?? 'guest'}
            </p>
            <p className="mt-0.5 text-[10px] leading-none text-[#94A3B8]">
              {!user?.home_plant_code || user.home_plant_code === 'ALL'
                ? 'Kho H1 & H2'
                : user.home_plant_code}
            </p>
          </div>
          <Badge
            className="px-1.5 py-0.5 text-[10px] sm:text-[11px]"
            variant={
              user?.role === 'ADMIN'
                ? 'purple'
                : user?.role === 'MANAGER'
                  ? 'info'
                  : 'neutral'
            }
          >
            {user?.role ?? 'GUEST'}
          </Badge>
          <Button
            variant="ghost"
            size="sm"
            onClick={logout}
            title="Đăng xuất"
            className="h-6 w-6 px-0 sm:h-7 sm:w-auto sm:px-2"
            icon={<LogOut className="h-3.5 w-3.5 text-[#EF4444]" />}
          >
            <span className="sr-only">Đăng xuất</span>
          </Button>
        </div>
      </div>
    </header>
  );
}
