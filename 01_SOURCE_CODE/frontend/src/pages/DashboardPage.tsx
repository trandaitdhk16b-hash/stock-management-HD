import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  AlertTriangle,
  ArrowRight,
  Boxes,
  CheckCircle2,
  CheckSquare,
  CopyCheck,
  Factory,
  Gauge,
  Package,
  RefreshCw,
  ShoppingCart,
  Tag,
  Upload,
  Wrench,
} from 'lucide-react';
import { wmsApi } from '../api/wmsApi';
import { Badge } from '../components/ui/Badge';
import { Button } from '../components/ui/Button';
import { KpiCard } from '../components/ui/KpiCard';
import { useAuth } from '../contexts/AuthContext';
import type { DashboardSummaryDto, WorkshopStatDto } from '../types/wms';
import { formatQty, toNumber } from '../utils/format';

const WORKSHOP_LABELS: Record<string, string> = {
  BS: 'Body Shop (Xưởng Hàn)',
  PS: 'Paint Shop (Xưởng Sơn)',
  ASS: 'Assembly (Lắp ráp)',
  QC: 'Quality Control (Kiểm định)',
  ME: 'Maintenance / ME (Bảo trì)',
  ES: 'Xưởng ES / Cơ điện',
};

const DEFAULT_WORKSHOP_ORDER = ['BS', 'PS', 'ASS', 'QC', 'ME', 'ES'];

const displayWorkshopCode = (code: string) => code;

export function DashboardPage() {
  const navigate = useNavigate();
  const {
    dashboardSummary,
    refreshDashboardSummary,
    selectedWarehouse,
    globalRefreshNonce,
    canEditH1,
    canEditH2,
  } = useAuth();

  const [summary, setSummary] = useState<DashboardSummaryDto | null>(dashboardSummary);
  const [loading, setLoading] = useState(!dashboardSummary);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  const loadDashboard = async () => {
    setLoading(true);
    setErrorMsg(null);
    try {
      const data = await wmsApi.getDashboardSummary(selectedWarehouse);
      setSummary(data);
      void refreshDashboardSummary();
    } catch (err) {
      setErrorMsg(
        err instanceof Error
          ? err.message
          : 'Không tải được dữ liệu tổng quan kho. Vui lòng thử lại.',
      );
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void loadDashboard();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [selectedWarehouse, globalRefreshNonce]);

  useEffect(() => {
    if (dashboardSummary) {
      setSummary(dashboardSummary);
    }
  }, [dashboardSummary]);

  const rawStats = summary?.workshop_stats ?? [];
  const workshopStats: WorkshopStatDto[] =
    rawStats.length > 0
      ? rawStats
      : DEFAULT_WORKSHOP_ORDER.map((code) => ({
          workshop_code: code,
          workshop_name: WORKSHOP_LABELS[code] ?? code,
          material_count: 0,
          total_allocated_qty: 0,
          total_actual_qty: 0,
          utilization_pct: 0,
        }));

  const belowMinOrdersCount = summary?.below_min_orders_count ?? 0;
  const engineerOrdersCount = summary?.engineer_orders_count ?? 0;
  const receivedOrdersCount = summary?.received_orders_count ?? 0;
  const pendingDuplicatesCount = summary?.pending_duplicates_count ?? 0;
  const pendingCodesCount = summary?.pending_codes_count ?? 0;
  const pendingMinMaxCount = summary?.pending_minmax_count ?? 0;

  return (
    <div className="space-y-5">
      {/* Page Header */}
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-xl font-bold text-[#F1F5F9]">
            Tổng quan vận hành kho
          </h1>
          <p className="mt-0.5 text-xs text-[#94A3B8]">
            Theo dõi tồn kho H1 &amp; H2, vật tư dưới định mức Min, đơn đặt hàng và phân bổ 5 xưởng (BS, PS, ASS, QC, ME).
          </p>
        </div>
        <Button
          variant="secondary"
          size="sm"
          loading={loading}
          onClick={() => void loadDashboard()}
          icon={<RefreshCw className="h-3.5 w-3.5" />}
        >
          Tải lại số liệu
        </Button>
      </div>

      {errorMsg && (
        <div className="rounded-xl border border-[#EF4444]/40 bg-[#EF4444]/10 p-3 text-xs text-[#EF4444]">
          <strong>Lỗi tải dữ liệu tổng quan:</strong> {errorMsg}
        </div>
      )}

      {/* Row 1: 4 Master & Stock KPI Cards */}
      <div className="grid gap-3.5 sm:grid-cols-2 xl:grid-cols-4">
        <KpiCard
          title="Tổng vật tư"
          value={summary ? summary.total_materials.toLocaleString('en-US') : '—'}
          subtitle="Tổng số mã vật tư đang quản lý"
          badgeText="DANH MỤC"
          badgeVariant="info"
          accent="info"
          icon={<Package className="h-4 w-4 text-[#3B82F6]" />}
          onClick={() => navigate('/catalog')}
        />
        <KpiCard
          title="Tổng tồn Kho H1"
          value={summary ? formatQty(summary.total_stock_h1) : '—'}
          subtitle={canEditH1 ? 'Được phép cập nhật Kho H1' : 'Kho H1 (Chỉ xem)'}
          badgeText="KHO H1"
          badgeVariant="info"
          accent="info"
          icon={<Boxes className="h-4 w-4 text-[#3B82F6]" />}
          onClick={() => navigate('/inventory')}
        />
        <KpiCard
          title="Tổng tồn Kho H2"
          value={summary ? formatQty(summary.total_stock_h2) : '—'}
          subtitle={canEditH2 ? 'Được phép cập nhật Kho H2' : 'Kho H2 (Chỉ xem)'}
          badgeText="KHO H2"
          badgeVariant="teal"
          accent="teal"
          icon={<Boxes className="h-4 w-4 text-[#14B8A6]" />}
          onClick={() => navigate('/inventory')}
        />
        <KpiCard
          title="Vật tư dưới Min"
          value={summary ? summary.below_min_count.toLocaleString('en-US') : '—'}
          subtitle="Tổng tồn (H1 + H2) thấp hơn định mức Min"
          badgeText="DƯỚI MIN"
          badgeVariant="danger"
          accent="danger"
          icon={<AlertTriangle className="h-4 w-4 text-[#EF4444]" />}
          onClick={() => navigate('/inventory?below_min=true')}
        />
      </div>

      {/* Row 2: 6 Orders & Queue KPI Cards */}
      <div className="grid gap-3.5 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-6">
        <KpiCard
          title="Đơn dưới Min"
          value={summary ? belowMinOrdersCount.toLocaleString('en-US') : '—'}
          subtitle={
            summary
              ? `Tổng đơn đang mở: ${summary.open_orders_count.toLocaleString('en-US')}`
              : 'Đơn bổ sung vật tư dưới Min'
          }
          badgeText="DƯỚI MIN"
          badgeVariant="warning"
          accent="warning"
          icon={<ShoppingCart className="h-4 w-4 text-[#F59E0B]" />}
          onClick={() => navigate('/orders?order_type=BELOW_MIN')}
        />
        <KpiCard
          title="Đơn Kỹ sư gửi"
          value={summary ? engineerOrdersCount.toLocaleString('en-US') : '—'}
          subtitle="Đơn yêu cầu kỹ thuật có ngày cần"
          badgeText="KỸ SƯ"
          badgeVariant="purple"
          accent="purple"
          icon={<Wrench className="h-4 w-4 text-[#A855F7]" />}
          onClick={() => navigate('/orders?order_type=ENGINEER_REQUEST')}
        />
        <KpiCard
          title="Đã nhận hàng"
          value={summary ? receivedOrdersCount.toLocaleString('en-US') : '—'}
          subtitle="Đã ghi ngày nhận và cộng tồn kho H1/H2"
          badgeText="ĐÃ NHẬN"
          badgeVariant="success"
          accent="success"
          icon={<CheckCircle2 className="h-4 w-4 text-[#10B981]" />}
          onClick={() => navigate('/orders?tinh_trang_xu_ly=DA_NHAN_HANG')}
        />
        <KpiCard
          title="Mã trùng chờ gộp"
          value={summary ? pendingDuplicatesCount.toLocaleString('en-US') : '—'}
          subtitle="Vật tư nghi trùng chờ Quản lý / Admin duyệt gộp"
          badgeText="MÃ TRÙNG"
          badgeVariant={pendingDuplicatesCount > 0 ? 'purple' : 'success'}
          accent={pendingDuplicatesCount > 0 ? 'purple' : 'success'}
          icon={<CopyCheck className="h-4 w-4 text-[#A855F7]" />}
          onClick={() => navigate('/approvals?tab=duplicates')}
        />
        <KpiCard
          title="Chờ gắn mã"
          value={summary ? pendingCodesCount.toLocaleString('en-US') : '—'}
          subtitle="Vật tư mới chờ nhân viên kho gắn mã chuẩn"
          badgeText="CHỜ GẮN MÃ"
          badgeVariant={pendingCodesCount > 0 ? 'warning' : 'success'}
          accent={pendingCodesCount > 0 ? 'warning' : 'success'}
          icon={<Tag className="h-4 w-4 text-[#F59E0B]" />}
          onClick={() => navigate('/approvals?tab=pending_codes')}
        />
        <KpiCard
          title="Thiếu Min / Max"
          value={summary ? pendingMinMaxCount.toLocaleString('en-US') : '—'}
          subtitle="Vật tư bỏ trống Min/Max cần bổ sung để lưu kho"
          badgeText="BỔ SUNG MIN/MAX"
          badgeVariant={pendingMinMaxCount > 0 ? 'info' : 'success'}
          accent={pendingMinMaxCount > 0 ? 'info' : 'success'}
          icon={<Gauge className="h-4 w-4 text-[#3B82F6]" />}
          onClick={() => navigate('/approvals?tab=missing-minmax')}
        />
      </div>

      {/* 5 Workshops Analytics (BS, PS, ASS, QC, ME) */}
      <div className="rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-4 shadow-card">
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[#1E2D4A] pb-3">
          <div>
            <h2 className="flex items-center gap-2 text-sm font-semibold text-[#F1F5F9]">
              <Factory className="h-4 w-4 text-[#3B82F6]" />
              Thống kê phân bổ &amp; sử dụng thực tế 5 Xưởng (BS, PS, ASS, QC, ME)
            </h2>
            <p className="mt-0.5 text-xs text-[#94A3B8]">
              Số lượng thực tế luôn nhỏ hơn hoặc bằng số thiết bị sử dụng trên từng xưởng. Bấm vào xưởng để lọc danh mục vật tư.
            </p>
          </div>
          <Badge variant="info">{workshopStats.length} xưởng</Badge>
        </div>

        {/* 5 Cards */}
        <div className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
          {workshopStats.map((ws) => {
            const allocated = toNumber(ws.total_allocated_qty, 0);
            const actual = toNumber(ws.total_actual_qty, 0);
            const computedPct =
              typeof ws.utilization_pct === 'number'
                ? ws.utilization_pct
                : allocated > 0
                  ? Math.round((actual / allocated) * 1000) / 10
                  : 0;
            const barWidth = Math.max(0, Math.min(100, computedPct));
            const matCount =
              typeof ws.material_count === 'number'
                ? ws.material_count
                : toNumber(
                    (ws as unknown as Record<string, unknown>).materials_count as
                      | number
                      | string
                      | undefined,
                    0,
                  );

            return (
              <button
                key={ws.workshop_code}
                type="button"
                onClick={() => navigate(`/catalog?workshop=${encodeURIComponent(ws.workshop_code)}`)}
                className="flex flex-col justify-between rounded-xl border border-[#1E2D4A] bg-[#090F1C] p-3.5 text-left transition-colors hover:border-[#3B82F6] hover:bg-[#16223A]"
              >
                <div className="flex items-center justify-between gap-2">
                  <span className="font-mono text-sm font-bold text-[#F1F5F9]">
                    {displayWorkshopCode(ws.workshop_code)}
                  </span>
                  <Badge variant="info">{matCount.toLocaleString('en-US')} VT</Badge>
                </div>
                <p className="mt-1 truncate text-[11px] text-[#94A3B8]">
                  {ws.workshop_name || WORKSHOP_LABELS[ws.workshop_code] || ws.workshop_code}
                </p>

                <div className="mt-3 space-y-1.5 text-[11px]">
                  <div className="flex items-center justify-between text-[#94A3B8]">
                    <span>SL thực tế / Phân bổ</span>
                    <span className="wms-tabular font-semibold text-[#F1F5F9]">
                      {formatQty(actual)} / {formatQty(allocated)}
                    </span>
                  </div>
                  <div className="h-2 w-full overflow-hidden rounded-full bg-[#16223A]">
                    <div
                      className={`h-full rounded-full transition-all ${
                        barWidth >= 90
                          ? 'bg-[#10B981]'
                          : barWidth >= 50
                            ? 'bg-[#3B82F6]'
                            : 'bg-[#14B8A6]'
                      }`}
                      style={{ width: `${barWidth}%` }}
                    />
                  </div>
                  <div className="flex items-center justify-between text-[10px] text-[#64748B]">
                    <span>Tỷ lệ sử dụng</span>
                    <span className="wms-tabular font-semibold text-[#14B8A6]">
                      {computedPct.toFixed(1)}%
                    </span>
                  </div>
                </div>
              </button>
            );
          })}
        </div>

        {/* Summary Table */}
        <div className="mt-4 overflow-x-auto rounded-lg border border-[#1E2D4A]">
          <table className="w-full text-left text-xs">
            <thead className="border-b border-[#1E2D4A] bg-[#090F1C] text-[11px] uppercase text-[#94A3B8]">
              <tr>
                <th className="px-3.5 py-2.5">Mã xưởng</th>
                <th className="px-3.5 py-2.5">Tên xưởng</th>
                <th className="px-3.5 py-2.5 text-right">Số vật tư</th>
                <th className="px-3.5 py-2.5 text-right">Thiết bị phân bổ</th>
                <th className="px-3.5 py-2.5 text-right">SL thực tế</th>
                <th className="px-3.5 py-2.5 text-right">Tiến độ %</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#1E2D4A]/60">
              {workshopStats.map((ws) => {
                const allocated = toNumber(ws.total_allocated_qty, 0);
                const actual = toNumber(ws.total_actual_qty, 0);
                const pct =
                  typeof ws.utilization_pct === 'number'
                    ? ws.utilization_pct
                    : allocated > 0
                      ? (actual / allocated) * 100
                      : 0;
                const matCount =
                  typeof ws.material_count === 'number'
                    ? ws.material_count
                    : toNumber(
                        (ws as unknown as Record<string, unknown>).materials_count as
                          | number
                          | string
                          | undefined,
                        0,
                      );
                return (
                  <tr
                    key={ws.workshop_code}
                    onClick={() =>
                      navigate(`/catalog?workshop=${encodeURIComponent(ws.workshop_code)}`)
                    }
                    className="cursor-pointer hover:bg-[#16223A]"
                  >
                    <td className="px-3.5 py-2 font-mono font-semibold text-[#3B82F6]">
                      {displayWorkshopCode(ws.workshop_code)}
                    </td>
                    <td className="px-3.5 py-2 text-[#F1F5F9]">
                      {ws.workshop_name || WORKSHOP_LABELS[ws.workshop_code] || '—'}
                    </td>
                    <td className="wms-tabular px-3.5 py-2 text-right text-[#F1F5F9]">
                      {matCount.toLocaleString('en-US')}
                    </td>
                    <td className="wms-tabular px-3.5 py-2 text-right text-[#94A3B8]">
                      {formatQty(allocated)}
                    </td>
                    <td className="wms-tabular px-3.5 py-2 text-right font-semibold text-[#10B981]">
                      {formatQty(actual)}
                    </td>
                    <td className="wms-tabular px-3.5 py-2 text-right text-[#14B8A6]">
                      {pct.toFixed(1)}%
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </div>

      {/* Quick Actions */}
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <button
          type="button"
          onClick={() => navigate('/reports')}
          className="rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-4 text-left transition-colors hover:border-[#3B82F6] hover:bg-[#16223A]"
        >
          <Upload className="h-5 w-5 text-[#3B82F6]" />
          <p className="mt-2 text-xs font-semibold text-[#F1F5F9]">
            Nhập liệu &amp; Thẻ kho tổng
          </p>
          <p className="mt-1 text-[11px] text-[#94A3B8]">
            Nạp bảng kê vật tư, đối chiếu cột tự động, theo dõi Thẻ kho tổng H1 &amp; H2 và xuất báo cáo.
          </p>
          <span className="mt-2 inline-flex items-center gap-1 text-[11px] text-[#3B82F6]">
            Mở Nhập liệu &amp; Thẻ kho tổng <ArrowRight className="h-3 w-3" />
          </span>
        </button>

        <button
          type="button"
          onClick={() => navigate('/inventory')}
          className="rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-4 text-left transition-colors hover:border-[#14B8A6] hover:bg-[#16223A]"
        >
          <Boxes className="h-5 w-5 text-[#14B8A6]" />
          <p className="mt-2 text-xs font-semibold text-[#F1F5F9]">Tồn kho H1 &amp; H2</p>
          <p className="mt-1 text-[11px] text-[#94A3B8]">
            Cập nhật tồn kho, vị trí, phân loại theo quyền H1/H2 và theo dõi cảnh báo dưới Min.
          </p>
          <span className="mt-2 inline-flex items-center gap-1 text-[11px] text-[#14B8A6]">
            Mở Tồn kho H1 &amp; H2 <ArrowRight className="h-3 w-3" />
          </span>
        </button>

        <button
          type="button"
          onClick={() => navigate('/orders')}
          className="rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-4 text-left transition-colors hover:border-[#F59E0B] hover:bg-[#16223A]"
        >
          <ShoppingCart className="h-5 w-5 text-[#F59E0B]" />
          <p className="mt-2 text-xs font-semibold text-[#F1F5F9]">Đơn đặt hàng</p>
          <p className="mt-1 text-[11px] text-[#94A3B8]">
            Quét vật tư dưới Min, tạo đơn Kỹ sư gửi, theo dõi tình trạng xử lý và nhận hàng tự động cộng kho.
          </p>
          <span className="mt-2 inline-flex items-center gap-1 text-[11px] text-[#F59E0B]">
            Mở Đơn đặt hàng <ArrowRight className="h-3 w-3" />
          </span>
        </button>

        <button
          type="button"
          onClick={() => navigate('/approvals')}
          className="rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-4 text-left transition-colors hover:border-[#A855F7] hover:bg-[#16223A]"
        >
          <CheckSquare className="h-5 w-5 text-[#A855F7]" />
          <p className="mt-2 text-xs font-semibold text-[#F1F5F9]">Mã trùng, Chờ gắn mã &amp; Lịch sử</p>
          <p className="mt-1 text-[11px] text-[#94A3B8]">
            Duyệt gộp mã trùng, gắn mã vật tư mới và tra cứu lịch sử thao tác hệ thống.
          </p>
          <span className="mt-2 inline-flex items-center gap-1 text-[11px] text-[#A855F7]">
            Mở Hàng đợi &amp; Lịch sử <ArrowRight className="h-3 w-3" />
          </span>
        </button>
      </div>
    </div>
  );
}
