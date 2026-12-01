import { useNavigate } from 'react-router-dom';
import {
  AlertTriangle,
  CopyCheck,
  Factory,
  Gauge,
  RefreshCw,
  ShoppingCart,
  Tag,
  WifiOff,
} from 'lucide-react';
import { useAuth } from '../../contexts/AuthContext';
import { Badge } from '../ui/Badge';
import { Button } from '../ui/Button';

export function SyncStatusBar() {
  const navigate = useNavigate();
  const {
    dashboardSummary,
    summaryError,
    selectedWarehouse,
    refreshingGlobal,
    lastRefreshedAt,
    triggerGlobalRefresh,
  } = useAuth();

  const belowMin = dashboardSummary?.below_min_count ?? 0;
  const pendingDuplicates = dashboardSummary?.pending_duplicates_count ?? 0;
  const pendingCodes = dashboardSummary?.pending_codes_count ?? 0;
  const pendingMinMax = dashboardSummary?.pending_minmax_count ?? 0;
  const openOrders = dashboardSummary?.open_orders_count ?? 0;

  return (
    <div className="border-b border-[#1E2D4A] bg-[#0B1220] px-3 py-2 text-xs md:px-5">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="flex min-w-0 flex-wrap items-center gap-2">
          {selectedWarehouse !== 'ALL' && (
            <Badge
              variant={selectedWarehouse === 'H1' ? 'info' : 'success'}
              title={`Đang lọc dữ liệu theo Kho ${selectedWarehouse} (bao gồm vật tư dùng chung H1 & H2)`}
            >
              <Factory className="h-3 w-3" />
              <span>
                Phạm vi: Kho {selectedWarehouse} (+ dùng chung H1 &amp; H2)
              </span>
            </Badge>
          )}

          <button
            type="button"
            onClick={() => navigate('/inventory?below_min=true')}
            className="inline-flex items-center transition-opacity hover:opacity-85"
            title="Xem danh sách vật tư dưới ngưỡng định mức tối thiểu (Min)"
          >
            <Badge variant={belowMin > 0 ? 'danger' : 'success'}>
              <AlertTriangle className="h-3 w-3" />
              <span>Dưới Min: {belowMin.toLocaleString('en-US')}</span>
            </Badge>
          </button>

          <button
            type="button"
            onClick={() => navigate('/approvals?tab=duplicates')}
            className="inline-flex items-center transition-opacity hover:opacity-85"
            title="Mở hàng đợi đối soát mã vật tư trùng"
          >
            <Badge variant={pendingDuplicates > 0 ? 'purple' : 'neutral'}>
              <CopyCheck className="h-3 w-3" />
              <span>Mã trùng: {pendingDuplicates.toLocaleString('en-US')}</span>
            </Badge>
          </button>

          <button
            type="button"
            onClick={() => navigate('/approvals?tab=pending_codes')}
            className="inline-flex items-center transition-opacity hover:opacity-85"
            title="Mở hàng đợi vật tư chờ gắn mã chính thức"
          >
            <Badge variant={pendingCodes > 0 ? 'warning' : 'neutral'}>
              <Tag className="h-3 w-3" />
              <span>Chờ gắn mã: {pendingCodes.toLocaleString('en-US')}</span>
            </Badge>
          </button>

          <button
            type="button"
            onClick={() => navigate('/approvals?tab=missing-minmax')}
            className="inline-flex items-center transition-opacity hover:opacity-85"
            title="Mở hàng đợi vật tư bỏ trống định mức Min/Max cần bổ sung"
          >
            <Badge variant={pendingMinMax > 0 ? 'info' : 'neutral'}>
              <Gauge className="h-3 w-3" />
              <span>Thiếu Min/Max: {pendingMinMax.toLocaleString('en-US')}</span>
            </Badge>
          </button>

          <button
            type="button"
            onClick={() => navigate('/orders')}
            className="hidden items-center transition-opacity hover:opacity-85 sm:inline-flex"
            title="Xem các đơn đặt hàng vật tư đang xử lý"
          >
            <Badge variant={openOrders > 0 ? 'warning' : 'neutral'}>
              <ShoppingCart className="h-3 w-3" />
              <span>Đơn đang xử lý: {openOrders.toLocaleString('en-US')}</span>
            </Badge>
          </button>
        </div>

        <div className="flex shrink-0 items-center gap-2">
          {lastRefreshedAt && (
            <span className="hidden text-[11px] text-[#64748B] md:inline">
              Cập nhật lúc {lastRefreshedAt.toLocaleTimeString('vi-VN')}
            </span>
          )}
          <Button
            variant="ghost"
            size="sm"
            className="shrink-0"
            disabled={refreshingGlobal}
            onClick={() => void triggerGlobalRefresh()}
            icon={
              <RefreshCw
                className={`h-3.5 w-3.5 ${refreshingGlobal ? 'animate-spin text-[#3B82F6]' : ''}`}
              />
            }
            title="Làm mới toàn bộ dữ liệu kho và màn hình hiện tại"
          >
            {refreshingGlobal ? 'Đang làm mới...' : 'Làm mới'}
          </Button>
        </div>
      </div>

      {summaryError && (
        <div className="mt-1.5 flex items-center gap-2 rounded-lg border border-[#EF4444]/35 bg-[#EF4444]/10 px-3 py-1.5 text-[11px] text-[#EF4444]">
          <WifiOff className="h-3.5 w-3.5 shrink-0" />
          <span>{summaryError}</span>
        </div>
      )}
    </div>
  );
}
