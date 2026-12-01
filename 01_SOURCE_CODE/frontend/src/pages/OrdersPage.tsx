import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react';
import { useSearchParams } from 'react-router-dom';
import type { ColumnDef } from '@tanstack/react-table';
import {
  CalendarClock,
  CheckCircle2,
  Edit3,
  Info,
  Plus,
  Radar,
  RefreshCw,
  Search,
  ShoppingCart,
} from 'lucide-react';
import { wmsApi } from '../api/wmsApi';
import { Badge, type BadgeVariant } from '../components/ui/Badge';
import { Button } from '../components/ui/Button';
import { CodeCell } from '../components/ui/CodeCell';
import { DataTable } from '../components/ui/DataTable';
import { Input, Select } from '../components/ui/Input';
import { Modal } from '../components/ui/Modal';
import { useToast } from '../components/ui/Toast';
import { useAuth } from '../contexts/AuthContext';
import type {
  CreateOrderPayload,
  OrderDto,
  OrderStatus,
  OrderType,
  PriorityLevel,
  SparePartOverviewDto,
  UpdateOrderPayload,
  WarehouseCode,
} from '../types/wms';
import { formatDateTime, formatQty, toNumber } from '../utils/format';

export const ORDER_TYPE_FILTER_OPTIONS: { value: string; label: string }[] = [
  { value: '', label: 'Loại đơn: Tất cả' },
  { value: 'BELOW_MIN', label: 'Đơn dưới Min' },
  { value: 'ENGINEER_REQUEST', label: 'Đơn Kỹ sư gửi' },
];

export const ORDER_TYPE_EDIT_OPTIONS: { value: OrderType; label: string }[] = [
  { value: 'BELOW_MIN', label: 'Đơn dưới Min' },
  { value: 'ENGINEER_REQUEST', label: 'Đơn Kỹ sư gửi' },
];

export const ORDER_STATUS_LABELS: Record<OrderStatus, string> = {
  DA_LEN_DON: 'Đã lên đơn',
  DA_TIEP_NHAN: 'Đã tiếp nhận',
  DA_DAT_HANG: 'Đã đặt hàng',
  CHO_GIAO_HANG: 'Chờ giao hàng',
  DA_NHAN_HANG: 'Đã nhận hàng',
  HUY: 'Đã hủy',
};

export const ORDER_STATUS_OPTIONS: { value: string; label: string }[] = [
  { value: '', label: 'Tình trạng: Tất cả' },
  { value: 'DA_LEN_DON', label: 'Đã lên đơn' },
  { value: 'DA_TIEP_NHAN', label: 'Đã tiếp nhận' },
  { value: 'DA_DAT_HANG', label: 'Đã đặt hàng' },
  { value: 'CHO_GIAO_HANG', label: 'Chờ giao hàng' },
  { value: 'DA_NHAN_HANG', label: 'Đã nhận hàng' },
  { value: 'HUY', label: 'Đã hủy' },
];

export const ORDER_STATUS_EDIT_OPTIONS: { value: OrderStatus; label: string }[] = [
  { value: 'DA_LEN_DON', label: 'Đã lên đơn' },
  { value: 'DA_TIEP_NHAN', label: 'Đã tiếp nhận' },
  { value: 'DA_DAT_HANG', label: 'Đã đặt hàng' },
  { value: 'CHO_GIAO_HANG', label: 'Chờ giao hàng' },
  { value: 'DA_NHAN_HANG', label: 'Đã nhận hàng (Tự cộng tồn kho)' },
  { value: 'HUY', label: 'Đã hủy' },
];

export const PRIORITY_FILTER_OPTIONS: { value: string; label: string }[] = [
  { value: '', label: 'Ưu tiên: Tất cả' },
  { value: '1', label: '1 - Khẩn cấp' },
  { value: '2', label: '2 - Trung bình' },
  { value: '3', label: '3 - Thấp' },
];

export const PRIORITY_EDIT_OPTIONS: { value: string; label: string }[] = [
  { value: '1', label: '1 - Khẩn cấp' },
  { value: '2', label: '2 - Trung bình' },
  { value: '3', label: '3 - Thấp' },
];

const NEXT_STATUS_TRANSITIONS: Record<OrderStatus, OrderStatus[]> = {
  DA_LEN_DON: ['DA_TIEP_NHAN', 'DA_DAT_HANG', 'HUY'],
  DA_TIEP_NHAN: ['DA_DAT_HANG', 'CHO_GIAO_HANG', 'HUY'],
  DA_DAT_HANG: ['CHO_GIAO_HANG', 'DA_NHAN_HANG', 'HUY'],
  CHO_GIAO_HANG: ['DA_NHAN_HANG', 'HUY'],
  DA_NHAN_HANG: [],
  HUY: ['DA_LEN_DON'],
};

export function orderTypeLabel(orderType?: string | null): string {
  switch (orderType) {
    case 'BELOW_MIN':
      return 'Đơn dưới Min';
    case 'ENGINEER_REQUEST':
      return 'Đơn Kỹ sư gửi';
    default:
      return orderType || '—';
  }
}

export function orderTypeVariant(orderType?: string | null): BadgeVariant {
  switch (orderType) {
    case 'BELOW_MIN':
      return 'warning';
    case 'ENGINEER_REQUEST':
      return 'purple';
    default:
      return 'neutral';
  }
}

export function priorityLabel(priority?: number | null): string {
  switch (priority) {
    case 1:
      return '1 - Khẩn cấp';
    case 2:
      return '2 - Trung bình';
    case 3:
      return '3 - Thấp';
    default:
      return '—';
  }
}

export function priorityVariant(priority?: number | null): BadgeVariant {
  switch (priority) {
    case 1:
      return 'danger';
    case 2:
      return 'warning';
    case 3:
      return 'info';
    default:
      return 'neutral';
  }
}

export function orderStatusLabel(status?: string | null): string {
  if (!status) return '—';
  return ORDER_STATUS_LABELS[status as OrderStatus] ?? status;
}

export function orderStatusVariant(status: string): BadgeVariant {
  switch (status) {
    case 'DA_LEN_DON':
      return 'info';
    case 'DA_TIEP_NHAN':
      return 'purple';
    case 'DA_DAT_HANG':
      return 'warning';
    case 'CHO_GIAO_HANG':
      return 'warning';
    case 'DA_NHAN_HANG':
      return 'success';
    case 'HUY':
      return 'danger';
    default:
      return 'neutral';
  }
}

export function orderStatusClassName(status: string): string {
  if (status === 'DA_DAT_HANG') {
    return '!bg-[#F97316]/15 !text-[#FB923C] !border-[#F97316]/40';
  }
  return '';
}

export function formatOrderDate(val?: string | null): string {
  if (!val) return '—';
  if (/^\d{4}-\d{2}-\d{2}$/.test(val)) {
    const [y, m, d] = val.split('-');
    return `${d}/${m}/${y}`;
  }
  return formatDateTime(val);
}

function toDateInputValue(val?: string | null): string {
  if (!val) return '';
  const match = val.match(/^(\d{4}-\d{2}-\d{2})/);
  return match ? match[1] : '';
}

export function OrdersPage() {
  const [searchParams] = useSearchParams();
  const {
    user,
    tableDensity,
    isManagerOrAdmin,
    selectedWarehouse,
    globalRefreshNonce,
    refreshDashboardSummary,
  } = useAuth();
  const { pushToast } = useToast();

  const initialOrderType = searchParams.get('order_type') ?? '';
  const initialStatus = searchParams.get('tinh_trang_xu_ly') ?? '';
  const initialWarehouse =
    searchParams.get('kho_yeu_cau') ?? (selectedWarehouse === 'ALL' ? '' : selectedWarehouse);
  const initialPriority = searchParams.get('muc_do_uu_tien') ?? '';

  const [orderTypeFilter, setOrderTypeFilter] = useState<string>(initialOrderType);
  const [warehouseFilter, setWarehouseFilter] = useState<string>(initialWarehouse);
  const [statusFilter, setStatusFilter] = useState<string>(initialStatus);
  const [priorityFilter, setPriorityFilter] = useState<string>(initialPriority);
  const [searchText, setSearchText] = useState('');
  const [appliedQ, setAppliedQ] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize] = useState(50);

  const [orders, setOrders] = useState<OrderDto[]>([]);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(false);
  const [transitioningOrderId, setTransitioningOrderId] = useState<number | string | null>(null);

  // Debounce search input 250ms
  useEffect(() => {
    const trimmed = searchText.trim();
    if (trimmed === appliedQ) return;
    const timer = window.setTimeout(() => {
      setAppliedQ(trimmed);
      setPage(1);
    }, 250);
    return () => window.clearTimeout(timer);
  }, [searchText, appliedQ]);

  // Sync warehouseFilter whenever the top-right global Tất cả / H1 / H2 selector changes
  useEffect(() => {
    setWarehouseFilter(selectedWarehouse === 'ALL' ? '' : selectedWarehouse);
    setPage(1);
  }, [selectedWarehouse]);

  // Sync URL query params when navigating from Dashboard shortcuts
  useEffect(() => {
    const pType = searchParams.get('order_type');
    const pStatus = searchParams.get('tinh_trang_xu_ly');
    const pWh = searchParams.get('kho_yeu_cau');
    const pPri = searchParams.get('muc_do_uu_tien');
    if (pType !== null) setOrderTypeFilter(pType);
    if (pStatus !== null) setStatusFilter(pStatus);
    if (pWh !== null) setWarehouseFilter(pWh);
    if (pPri !== null) setPriorityFilter(pPri);
    if (pType !== null || pStatus !== null || pWh !== null || pPri !== null) {
      setPage(1);
    }
  }, [searchParams]);

  // Scan below-min Modal
  const [showScanModal, setShowScanModal] = useState(false);
  const [scanWarehouse, setScanWarehouse] = useState<WarehouseCode>(
    user?.home_plant_code === 'HTMV1' ? 'H1' : 'H2',
  );
  const [scanPriority, setScanPriority] = useState<PriorityLevel>(2);
  const [scanning, setScanning] = useState(false);

  // Create Order Modal
  const defaultOrderType: OrderType =
    user?.role === 'ENGINEER' ? 'ENGINEER_REQUEST' : 'BELOW_MIN';
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [materialOptions, setMaterialOptions] = useState<SparePartOverviewDto[]>([]);
  const [loadingMaterials, setLoadingMaterials] = useState(false);
  const [createOrderType, setCreateOrderType] = useState<OrderType>(defaultOrderType);
  const [createMaVatTu, setCreateMaVatTu] = useState('');
  const [createWarehouse, setCreateWarehouse] = useState<WarehouseCode>(
    user?.home_plant_code === 'HTMV1' ? 'H1' : 'H2',
  );
  const [createPriority, setCreatePriority] = useState<PriorityLevel>(2);
  const [createSlCanDat, setCreateSlCanDat] = useState('1');
  const [createNgayCan, setCreateNgayCan] = useState('');
  const [createPurpose, setCreatePurpose] = useState('');
  const [createWorkshop, setCreateWorkshop] = useState('');
  const [createEditInfo, setCreateEditInfo] = useState('');
  const [creating, setCreating] = useState(false);

  // Edit Order Modal
  const [editingOrder, setEditingOrder] = useState<OrderDto | null>(null);
  const [editStatus, setEditStatus] = useState<OrderStatus>('DA_LEN_DON');
  const [editPriority, setEditPriority] = useState<PriorityLevel>(2);
  const [editQty, setEditQty] = useState('');
  const [editNgayCan, setEditNgayCan] = useState('');
  const [editPurpose, setEditPurpose] = useState('');
  const [editWorkshop, setEditWorkshop] = useState('');
  const [editThongTinCanSua, setEditThongTinCanSua] = useState('');
  const [savingEdit, setSavingEdit] = useState(false);

  const loadOrders = useCallback(
    async (signal?: AbortSignal) => {
      setLoading(true);
      try {
        const res = await wmsApi.getOrders(
          {
            order_type: (orderTypeFilter || undefined) as OrderType | undefined,
            kho_yeu_cau: (warehouseFilter || undefined) as WarehouseCode | undefined,
            tinh_trang_xu_ly: (statusFilter || undefined) as OrderStatus | undefined,
            muc_do_uu_tien: priorityFilter ? (Number(priorityFilter) as PriorityLevel) : undefined,
            q: appliedQ || undefined,
            page,
            page_size: pageSize,
          },
          signal,
        );
        if (signal?.aborted) return;
        setOrders(res.items);
        setTotal(res.total);
      } catch (err) {
        if (signal?.aborted || (err instanceof Error && err.name === 'AbortError')) return;
        setOrders([]);
        setTotal(0);
        pushToast(
          'error',
          'Không tải được danh sách đơn đặt hàng',
          err instanceof Error ? err.message : undefined,
        );
      } finally {
        if (!signal?.aborted) {
          setLoading(false);
        }
      }
    },
    [orderTypeFilter, warehouseFilter, statusFilter, priorityFilter, appliedQ, page, pageSize, pushToast],
  );

  useEffect(() => {
    const controller = new AbortController();
    void loadOrders(controller.signal);
    return () => controller.abort();
  }, [loadOrders, globalRefreshNonce]);

  const closeScanModal = useCallback(() => setShowScanModal(false), []);
  const closeCreateModal = useCallback(() => setShowCreateModal(false), []);
  const closeEditModal = useCallback(() => setEditingOrder(null), []);

  const openCreateModal = async () => {
    setCreateOrderType(user?.role === 'ENGINEER' ? 'ENGINEER_REQUEST' : 'BELOW_MIN');
    setCreateWarehouse(user?.home_plant_code === 'HTMV1' ? 'H1' : 'H2');
    setCreatePriority(2);
    setCreateNgayCan('');
    setShowCreateModal(true);
    if (materialOptions.length === 0) {
      setLoadingMaterials(true);
      try {
        const res = await wmsApi.getOverview({ page: 1, page_size: 100 });
        setMaterialOptions(res.items);
      } catch {
        setMaterialOptions([]);
      } finally {
        setLoadingMaterials(false);
      }
    }
  };

  const selectedMaterialObj = useMemo(
    () => materialOptions.find((m) => m.ma_vat_tu === createMaVatTu) ?? null,
    [materialOptions, createMaVatTu],
  );

  const handleSelectMaterial = (code: string) => {
    setCreateMaVatTu(code);
    const found = materialOptions.find((m) => m.ma_vat_tu === code);
    if (found) {
      const minVal = toNumber(found.min_qty, 0);
      const tongTon = toNumber(found.tong_ton_kho, 0);
      const calc = Math.max(0, minVal - tongTon);
      setCreateSlCanDat(String(calc > 0 ? calc : 1));
    }
  };

  const handleScanBelowMin = async (e: FormEvent) => {
    e.preventDefault();
    setScanning(true);
    try {
      const res = await wmsApi.scanBelowMinOrders({
        kho_yeu_cau: scanWarehouse,
        muc_do_uu_tien: scanPriority,
      });
      const createdCount = res.created_count ?? 0;
      const skippedCount = res.skipped_existing_count ?? 0;
      pushToast(
        'success',
        `Quét vật tư dưới Min (${res.kho_yeu_cau || scanWarehouse}) hoàn tất`,
        `Đã tạo mới ${createdCount} Đơn dưới Min (bỏ qua ${skippedCount} mã đã có đơn mở).`,
      );
      setShowScanModal(false);
      await Promise.all([loadOrders(), refreshDashboardSummary()]);
    } catch (err) {
      pushToast(
        'error',
        'Quét vật tư dưới Min thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setScanning(false);
    }
  };

  const handleCreateOrder = async (e: FormEvent) => {
    e.preventDefault();
    const qty = Number(createSlCanDat);
    if (!createMaVatTu.trim() || !Number.isFinite(qty) || qty <= 0) return;
    setCreating(true);
    try {
      const payload: CreateOrderPayload = {
        order_type: createOrderType,
        ma_vat_tu: createMaVatTu.trim(),
        kho_yeu_cau: createWarehouse,
        sl_can_dat: qty,
        muc_do_uu_tien: createPriority,
        ngay_can: createOrderType === 'ENGINEER_REQUEST' ? createNgayCan.trim() || null : null,
        muc_dich_su_dung: createPurpose.trim() || null,
        xuong_yeu_cau: createWorkshop.trim() || null,
        thong_tin_can_sua: createEditInfo.trim() || null,
      };
      await wmsApi.createOrder(payload);
      pushToast(
        'success',
        `Đã tạo ${orderTypeLabel(createOrderType)} cho ${createMaVatTu.trim()}`,
      );
      setShowCreateModal(false);
      setCreateMaVatTu('');
      setCreateSlCanDat('1');
      setCreateNgayCan('');
      setCreatePurpose('');
      setCreateWorkshop('');
      setCreateEditInfo('');
      await Promise.all([loadOrders(), refreshDashboardSummary()]);
    } catch (err) {
      pushToast(
        'error',
        'Không tạo được đơn đặt hàng',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setCreating(false);
    }
  };

  const openEditModal = useCallback((order: OrderDto) => {
    setEditingOrder(order);
    setEditStatus((order.tinh_trang_xu_ly as OrderStatus) || 'DA_LEN_DON');
    setEditPriority(([1, 2, 3].includes(Number(order.muc_do_uu_tien))
      ? Number(order.muc_do_uu_tien)
      : 2) as PriorityLevel);
    setEditQty(String(toNumber(order.sl_can_dat, 1)));
    setEditNgayCan(toDateInputValue(order.ngay_can));
    setEditPurpose(order.muc_dich_su_dung ?? '');
    setEditWorkshop(order.xuong_yeu_cau ?? '');
    setEditThongTinCanSua(order.thong_tin_can_sua ?? '');
  }, []);

  const notifyStatusResult = useCallback(
    (orderId: number | string, status: OrderStatus) => {
      if (status === 'DA_NHAN_HANG') {
        pushToast(
          'success',
          `Đơn #${orderId}: Đã nhận hàng`,
          'Đã xác nhận nhận hàng — Hệ thống tự động ghi Ngày nhận, cộng tồn kho và đồng bộ thông tin sang Kho H1/H2.',
        );
      } else {
        pushToast('success', `Đã cập nhật đơn #${orderId} → ${orderStatusLabel(status)}`);
      }
    },
    [pushToast],
  );

  const handleSaveEdit = async (e: FormEvent) => {
    e.preventDefault();
    if (!editingOrder) return;
    const qty = Number(editQty);
    setSavingEdit(true);
    try {
      const payload: UpdateOrderPayload = {
        tinh_trang_xu_ly: editStatus,
        muc_do_uu_tien: editPriority,
        muc_dich_su_dung: editPurpose.trim() || null,
        xuong_yeu_cau: editWorkshop.trim() || null,
        thong_tin_can_sua: editThongTinCanSua.trim() || null,
        sl_can_dat: Number.isFinite(qty) && qty > 0 ? qty : undefined,
        ...(editingOrder.order_type === 'ENGINEER_REQUEST'
          ? { ngay_can: editNgayCan.trim() || null }
          : {}),
      };
      await wmsApi.updateOrder(editingOrder.order_id, payload);
      notifyStatusResult(editingOrder.order_id, editStatus);
      setEditingOrder(null);
      await Promise.all([loadOrders(), refreshDashboardSummary()]);
    } catch (err) {
      pushToast(
        'error',
        'Cập nhật đơn đặt hàng thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setSavingEdit(false);
    }
  };

  const handleQuickTransition = useCallback(
    async (order: OrderDto, nextStatus: OrderStatus) => {
      setTransitioningOrderId(order.order_id);
      try {
        await wmsApi.updateOrder(order.order_id, { tinh_trang_xu_ly: nextStatus });
        notifyStatusResult(order.order_id, nextStatus);
        await Promise.all([loadOrders(), refreshDashboardSummary()]);
      } catch (err) {
        pushToast(
          'error',
          'Không thể chuyển tình trạng xử lý',
          err instanceof Error ? err.message : undefined,
        );
      } finally {
        setTransitioningOrderId(null);
      }
    },
    [loadOrders, notifyStatusResult, pushToast, refreshDashboardSummary],
  );

  const columns = useMemo<ColumnDef<OrderDto, unknown>[]>(
    () => [
      {
        accessorKey: 'order_id',
        header: 'Đơn / Loại / Mã VT',
        size: 195,
        cell: ({ row }) => (
          <div className="space-y-1">
            <div className="flex flex-wrap items-center gap-1.5">
              <span className="font-mono text-[10px] text-[#64748B]">#{row.original.order_id}</span>
              <Badge variant={orderTypeVariant(row.original.order_type)}>
                {orderTypeLabel(row.original.order_type)}
              </Badge>
            </div>
            <CodeCell rawCode={row.original.ma_vat_tu} />
          </div>
        ),
      },
      {
        accessorKey: 'ten_vat_tu',
        header: 'Tên vật tư / Kho',
        size: 215,
        cell: ({ row }) => (
          <div className="max-w-[205px]">
            <p className="truncate font-medium text-[#F1F5F9]" title={row.original.ten_vat_tu ?? ''}>
              {row.original.ten_vat_tu || row.original.ma_vat_tu}
            </p>
            <div className="mt-0.5 flex items-center gap-1.5">
              <Badge variant={row.original.kho_yeu_cau === 'H1' ? 'info' : 'teal'}>
                Kho {row.original.kho_yeu_cau}
              </Badge>
              {row.original.don_vi && (
                <span className="text-[11px] text-[#94A3B8]">{row.original.don_vi}</span>
              )}
            </div>
          </div>
        ),
      },
      {
        accessorKey: 'sl_can_dat',
        header: 'SL cần đặt',
        size: 115,
        cell: ({ row }) => (
          <div>
            <p className="wms-tabular font-bold text-[#10B981]">
              {formatQty(row.original.sl_can_dat)}
            </p>
            {(row.original.current_stock_snapshot != null ||
              row.original.min_qty_snapshot != null) && (
              <p className="wms-tabular text-[10px] text-[#64748B]">
                Tồn {formatQty(row.original.current_stock_snapshot)} / Min{' '}
                {formatQty(row.original.min_qty_snapshot)}
              </p>
            )}
          </div>
        ),
      },
      {
        accessorKey: 'muc_do_uu_tien',
        header: 'Ưu tiên',
        size: 115,
        cell: ({ row }) => (
          <Badge variant={priorityVariant(row.original.muc_do_uu_tien)}>
            {priorityLabel(row.original.muc_do_uu_tien)}
          </Badge>
        ),
      },
      {
        accessorKey: 'ngay_can',
        header: 'Ngày cần / Nhận',
        size: 155,
        cell: ({ row }) => (
          <div className="space-y-0.5 text-[11px]">
            {row.original.order_type === 'ENGINEER_REQUEST' ? (
              <p className="wms-tabular text-[#F1F5F9]">
                <span className="text-[#64748B]">Cần: </span>
                {formatOrderDate(row.original.ngay_can)}
              </p>
            ) : (
              <p className="text-[10px] text-[#64748B]">Không yêu cầu ngày cần</p>
            )}
            {row.original.ngay_nhan && (
              <p className="wms-tabular font-medium text-[#10B981]">
                Nhận: {formatOrderDate(row.original.ngay_nhan)}
              </p>
            )}
          </div>
        ),
      },
      {
        accessorKey: 'nguoi_dat',
        header: 'Người đặt / Xưởng',
        size: 145,
        cell: ({ row }) => (
          <div>
            <p className="truncate text-[#F1F5F9]">{row.original.nguoi_dat || '—'}</p>
            <p className="truncate text-[11px] text-[#94A3B8]">
              {row.original.xuong_yeu_cau || '—'}
            </p>
          </div>
        ),
      },
      {
        accessorKey: 'muc_dich_su_dung',
        header: 'Mục đích / Thông tin sửa',
        size: 210,
        cell: ({ row }) => (
          <div className="max-w-[200px] space-y-0.5">
            <p
              className="truncate text-[#94A3B8]"
              title={row.original.muc_dich_su_dung ?? ''}
            >
              {row.original.muc_dich_su_dung || '—'}
            </p>
            {row.original.thong_tin_can_sua && (
              <p
                className="truncate text-[11px] text-[#F59E0B]"
                title={row.original.thong_tin_can_sua}
              >
                Sửa: {row.original.thong_tin_can_sua}
              </p>
            )}
          </div>
        ),
      },
      {
        accessorKey: 'tinh_trang_xu_ly',
        header: 'Tình trạng xử lý',
        size: 155,
        cell: ({ row }) => (
          <div className="space-y-0.5">
            <Badge
              variant={orderStatusVariant(row.original.tinh_trang_xu_ly)}
              className={orderStatusClassName(row.original.tinh_trang_xu_ly)}
            >
              {orderStatusLabel(row.original.tinh_trang_xu_ly)}
            </Badge>
            {row.original.tinh_trang_xu_ly === 'DA_NHAN_HANG' && row.original.ngay_nhan && (
              <p className="wms-tabular text-[10px] text-[#10B981]">
                Ngày nhận: {formatOrderDate(row.original.ngay_nhan)}
              </p>
            )}
          </div>
        ),
      },
      {
        accessorKey: 'created_at',
        header: 'Ngày tạo',
        size: 135,
        cell: ({ row }) => (
          <span className="wms-tabular text-[11px] text-[#94A3B8]">
            {formatDateTime(row.original.created_at)}
          </span>
        ),
      },
      {
        id: 'actions',
        header: 'Thao tác',
        size: 215,
        cell: ({ row }) => {
          const curStatus = row.original.tinh_trang_xu_ly as OrderStatus;
          const nextList = NEXT_STATUS_TRANSITIONS[curStatus] ?? [];
          const primaryNext = nextList[0];
          return (
            <div className="flex flex-wrap items-center gap-1.5">
              <Button
                size="sm"
                variant="secondary"
                className="h-7 px-2 text-[11px]"
                onClick={(e) => {
                  e.stopPropagation();
                  openEditModal(row.original);
                }}
                icon={<Edit3 className="h-3 w-3" />}
              >
                Sửa
              </Button>
              {primaryNext && (
                <Button
                  size="sm"
                  variant={primaryNext === 'DA_NHAN_HANG' ? 'primary' : 'secondary'}
                  loading={transitioningOrderId === row.original.order_id}
                  disabled={transitioningOrderId !== null}
                  className={`h-7 px-2 text-[11px] ${
                    primaryNext === 'DA_NHAN_HANG'
                      ? '!border-[#10B981] !bg-[#10B981] !text-[#052E16] hover:!bg-[#059669] hover:!text-white'
                      : ''
                  }`}
                  onClick={(e) => {
                    e.stopPropagation();
                    void handleQuickTransition(row.original, primaryNext);
                  }}
                  icon={<CheckCircle2 className="h-3 w-3" />}
                >
                  → {orderStatusLabel(primaryNext)}
                </Button>
              )}
            </div>
          );
        },
      },
    ],
    [handleQuickTransition, openEditModal, transitioningOrderId],
  );

  const renderOrderMobileCard = useCallback(
    (order: OrderDto) => (
      <div className="space-y-2">
        <div className="flex flex-wrap items-start justify-between gap-2">
          <div className="space-y-1">
            <div className="flex flex-wrap items-center gap-1.5">
              <span className="font-mono text-[10px] text-[#64748B]">#{order.order_id}</span>
              <Badge variant={orderTypeVariant(order.order_type)}>
                {orderTypeLabel(order.order_type)}
              </Badge>
              <Badge variant={priorityVariant(order.muc_do_uu_tien)}>
                {priorityLabel(order.muc_do_uu_tien)}
              </Badge>
            </div>
            <CodeCell rawCode={order.ma_vat_tu} />
          </div>
          <Badge
            variant={orderStatusVariant(order.tinh_trang_xu_ly)}
            className={orderStatusClassName(order.tinh_trang_xu_ly)}
          >
            {orderStatusLabel(order.tinh_trang_xu_ly)}
          </Badge>
        </div>
        <p className="text-xs font-medium text-[#F1F5F9]">
          {order.ten_vat_tu || order.ma_vat_tu}
        </p>
        <div className="grid grid-cols-3 gap-2 rounded-lg bg-[#090F1C] p-2 text-[11px]">
          <div>
            <span className="text-[#64748B]">Kho yêu cầu</span>
            <p className="font-semibold text-[#F1F5F9]">Kho {order.kho_yeu_cau}</p>
          </div>
          <div>
            <span className="text-[#64748B]">SL cần đặt</span>
            <p className="wms-tabular font-bold text-[#10B981]">
              {formatQty(order.sl_can_dat)}
            </p>
          </div>
          <div>
            <span className="text-[#64748B]">Người đặt</span>
            <p className="truncate text-[#94A3B8]">{order.nguoi_dat || '—'}</p>
          </div>
        </div>
        <div className="flex flex-wrap items-center justify-between gap-2 text-[11px] text-[#94A3B8]">
          <span>Xưởng: {order.xuong_yeu_cau || '—'}</span>
          {order.order_type === 'ENGINEER_REQUEST' && (
            <span>Ngày cần: {formatOrderDate(order.ngay_can)}</span>
          )}
          {order.ngay_nhan && (
            <span className="font-medium text-[#10B981]">
              Ngày nhận: {formatOrderDate(order.ngay_nhan)}
            </span>
          )}
        </div>
        {order.muc_dich_su_dung && (
          <p className="text-[11px] text-[#94A3B8]">Mục đích: {order.muc_dich_su_dung}</p>
        )}
        {order.thong_tin_can_sua && (
          <p className="text-[11px] text-[#F59E0B]">Cần sửa: {order.thong_tin_can_sua}</p>
        )}
        <div className="flex justify-end gap-2">
          <Button size="sm" variant="secondary" onClick={() => openEditModal(order)}>
            Sửa / Chuyển tình trạng
          </Button>
        </div>
      </div>
    ),
    [openEditModal],
  );

  return (
    <div className="space-y-4">
      {/* Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="flex items-center gap-2 text-xl font-bold text-[#F1F5F9]">
            <ShoppingCart className="h-5 w-5 text-[#F59E0B]" />
            Quản lý Đơn đặt hàng
          </h1>
          <p className="mt-0.5 text-xs text-[#94A3B8]">
            Theo dõi Đơn dưới Min và Đơn Kỹ sư gửi qua các trạng thái: Đã lên đơn → Đã tiếp nhận → Đã đặt hàng → Chờ giao hàng → Đã nhận hàng (tự động cộng tồn kho H1/H2) / Đã hủy.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          {isManagerOrAdmin && (
            <Button
              size="sm"
              variant="warning"
              onClick={() => setShowScanModal(true)}
              icon={<Radar className="h-3.5 w-3.5" />}
            >
              Quét vật tư dưới Min tự động
            </Button>
          )}
          <Button
            size="sm"
            onClick={() => void openCreateModal()}
            icon={<Plus className="h-3.5 w-3.5" />}
          >
            Tạo đơn đặt hàng
          </Button>
        </div>
      </div>

      {/* Filters */}
      <div className="grid gap-3 rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3.5 md:grid-cols-12">
        <div className="md:col-span-3">
          <form
            onSubmit={(e) => {
              e.preventDefault();
              setAppliedQ(searchText);
              setPage(1);
            }}
            className="flex gap-2"
          >
            <Input
              value={searchText}
              onChange={(e) => setSearchText(e.target.value)}
              leftIcon={<Search className="h-3.5 w-3.5" />}
              placeholder="Tìm Mã VT, người đặt, xưởng..."
            />
            <Button type="submit" variant="secondary">
              Lọc
            </Button>
          </form>
        </div>

        <div className="md:col-span-2">
          <Select
            value={orderTypeFilter}
            onChange={(e) => {
              setOrderTypeFilter(e.target.value);
              setPage(1);
            }}
            options={ORDER_TYPE_FILTER_OPTIONS}
          />
        </div>

        <div className="md:col-span-2">
          <Select
            value={warehouseFilter}
            onChange={(e) => {
              setWarehouseFilter(e.target.value);
              setPage(1);
            }}
            options={[
              { value: '', label: 'Kho: Tất cả (H1 & H2)' },
              { value: 'H1', label: 'Kho 1 (H1)' },
              { value: 'H2', label: 'Kho 2 (H2)' },
            ]}
          />
        </div>

        <div className="md:col-span-2">
          <Select
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value);
              setPage(1);
            }}
            options={ORDER_STATUS_OPTIONS}
          />
        </div>

        <div className="md:col-span-2">
          <Select
            value={priorityFilter}
            onChange={(e) => {
              setPriorityFilter(e.target.value);
              setPage(1);
            }}
            options={PRIORITY_FILTER_OPTIONS}
          />
        </div>

        <div className="flex items-center justify-end md:col-span-1">
          <Button
            variant="ghost"
            size="sm"
            disabled={loading}
            onClick={() => {
              void loadOrders();
              void refreshDashboardSummary();
              pushToast('info', 'Đã làm mới danh sách đơn đặt hàng');
            }}
            icon={<RefreshCw className={`h-3.5 w-3.5 ${loading ? 'animate-spin text-[#3B82F6]' : ''}`} />}
            title="Làm mới danh sách đơn đặt hàng"
          />
        </div>
      </div>

      {/* Orders Table */}
      <DataTable
        data={orders}
        columns={columns}
        loading={loading}
        density={tableDensity}
        page={page}
        pageSize={pageSize}
        total={total}
        onPageChange={setPage}
        emptyMessage="Chưa có đơn đặt hàng nào khớp bộ lọc. Bấm 'Quét vật tư dưới Min tự động' hoặc 'Tạo đơn đặt hàng'."
        renderMobileCard={renderOrderMobileCard}
      />

      {/* Modal: Quét vật tư dưới Min tự động */}
      <Modal
        open={showScanModal}
        onClose={closeScanModal}
        title="Quét vật tư dưới Min tự động"
        subtitle="Tự động tạo Đơn dưới Min cho các vật tư có tổng tồn kho (H1 + H2) thấp hơn định mức Min"
      >
        <form onSubmit={handleScanBelowMin} className="space-y-3">
          <Select
            label="Kho yêu cầu"
            value={scanWarehouse}
            onChange={(e) => setScanWarehouse(e.target.value as WarehouseCode)}
            options={[
              { value: 'H1', label: 'Kho 1 (H1)' },
              { value: 'H2', label: 'Kho 2 (H2)' },
            ]}
          />
          <Select
            label="Mức độ ưu tiên mặc định"
            value={String(scanPriority)}
            onChange={(e) => setScanPriority(Number(e.target.value) as PriorityLevel)}
            options={PRIORITY_EDIT_OPTIONS}
          />
          <div className="flex justify-end gap-2 pt-2">
            <Button variant="secondary" onClick={closeScanModal}>
              Hủy
            </Button>
            <Button
              type="submit"
              variant="warning"
              loading={scanning}
              icon={<Radar className="h-3.5 w-3.5" />}
            >
              Chạy quét tự động
            </Button>
          </div>
        </form>
      </Modal>

      {/* Modal: Tạo đơn đặt hàng */}
      <Modal
        open={showCreateModal}
        onClose={closeCreateModal}
        title="Tạo đơn đặt hàng vật tư"
        subtitle="Hỗ trợ tạo Đơn dưới Min và Đơn Kỹ sư gửi"
        maxWidthClass="max-w-lg"
      >
        <form onSubmit={handleCreateOrder} className="space-y-3">
          <div className="grid grid-cols-2 gap-3">
            <Select
              label="Loại đơn *"
              value={createOrderType}
              onChange={(e) => {
                const nextType = e.target.value as OrderType;
                setCreateOrderType(nextType);
                if (nextType === 'BELOW_MIN') {
                  setCreateNgayCan('');
                }
              }}
              options={ORDER_TYPE_EDIT_OPTIONS}
            />
            <Select
              label="Mức độ ưu tiên *"
              value={String(createPriority)}
              onChange={(e) => setCreatePriority(Number(e.target.value) as PriorityLevel)}
              options={PRIORITY_EDIT_OPTIONS}
            />
          </div>

          {materialOptions.length > 0 ? (
            <Select
              label="Chọn vật tư từ danh mục"
              value={createMaVatTu}
              onChange={(e) => handleSelectMaterial(e.target.value)}
              options={[
                {
                  value: '',
                  label: loadingMaterials ? 'Đang tải danh mục...' : '-- Chọn vật tư --',
                },
                ...materialOptions.map((m) => ({
                  value: m.ma_vat_tu,
                  label: `${m.ma_vat_tu} — ${m.ten_vat_tu} (Tồn: ${formatQty(m.tong_ton_kho)} / Min: ${formatQty(m.min_qty)})`,
                })),
              ]}
            />
          ) : null}

          <Input
            label="Mã vật tư *"
            value={createMaVatTu}
            onChange={(e) => setCreateMaVatTu(e.target.value)}
            placeholder="Nhập hoặc chọn Mã vật tư"
            required
          />

          {selectedMaterialObj && (
            <div className="grid grid-cols-3 gap-2 rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-2.5 text-[11px]">
              <div>
                <span className="text-[#64748B]">Tổng tồn (H1+H2)</span>
                <p className="wms-tabular font-semibold text-[#F1F5F9]">
                  {formatQty(selectedMaterialObj.tong_ton_kho)} {selectedMaterialObj.don_vi}
                </p>
              </div>
              <div>
                <span className="text-[#64748B]">Định mức Min</span>
                <p className="wms-tabular font-semibold text-[#F59E0B]">
                  {formatQty(selectedMaterialObj.min_qty)}
                </p>
              </div>
              <div>
                <span className="text-[#64748B]">Gợi ý (Min - Tồn)</span>
                <p className="wms-tabular font-bold text-[#10B981]">
                  {formatQty(
                    Math.max(
                      0,
                      toNumber(selectedMaterialObj.min_qty, 0) -
                        toNumber(selectedMaterialObj.tong_ton_kho, 0),
                    ),
                  )}
                </p>
              </div>
            </div>
          )}

          <div className="grid grid-cols-2 gap-3">
            <Select
              label="Kho yêu cầu *"
              value={createWarehouse}
              onChange={(e) => setCreateWarehouse(e.target.value as WarehouseCode)}
              options={[
                { value: 'H1', label: 'Kho 1 (H1)' },
                { value: 'H2', label: 'Kho 2 (H2)' },
              ]}
            />
            <Input
              label="Số lượng cần đặt *"
              type="number"
              step="0.0001"
              min="0.0001"
              value={createSlCanDat}
              onChange={(e) => setCreateSlCanDat(e.target.value)}
              required
            />
          </div>

          {createOrderType === 'ENGINEER_REQUEST' ? (
            <Input
              label="Ngày cần"
              type="date"
              value={createNgayCan}
              onChange={(e) => setCreateNgayCan(e.target.value)}
              leftIcon={<CalendarClock className="h-3.5 w-3.5" />}
            />
          ) : (
            <div className="flex items-start gap-2 rounded-lg border border-[#3B82F6]/30 bg-[#3B82F6]/10 px-3 py-2 text-[11px] text-[#94A3B8]">
              <Info className="mt-0.5 h-3.5 w-3.5 shrink-0 text-[#3B82F6]" />
              <span>
                Lưu ý: Trường <strong className="text-[#F1F5F9]">Ngày cần</strong> chỉ áp dụng cho{' '}
                <strong className="text-[#F1F5F9]">Đơn Kỹ sư gửi</strong>. Đơn dưới Min không yêu cầu ngày cần.
              </span>
            </div>
          )}

          <Input
            label="Người đặt"
            value={user?.full_name || user?.username || ''}
            disabled
          />

          <Input
            label="Mục đích sử dụng"
            value={createPurpose}
            onChange={(e) => setCreatePurpose(e.target.value)}
            placeholder="Nhập mục đích sử dụng..."
          />

          <div className="grid grid-cols-2 gap-3">
            <Input
              label="Xưởng yêu cầu"
              value={createWorkshop}
              onChange={(e) => setCreateWorkshop(e.target.value)}
              placeholder="vd: BS, PS, ASS, QC, ME..."
            />
            <Input
              label="Thông tin cần sửa"
              value={createEditInfo}
              onChange={(e) => setCreateEditInfo(e.target.value)}
              placeholder="Ghi chú/thông tin cần điều chỉnh..."
            />
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <Button variant="secondary" onClick={() => setShowCreateModal(false)}>
              Hủy
            </Button>
            <Button type="submit" loading={creating} icon={<Plus className="h-3.5 w-3.5" />}>
              Tạo đơn đặt hàng
            </Button>
          </div>
        </form>
      </Modal>

      {/* Modal: Sửa đơn & Chuyển tình trạng xử lý */}
      <Modal
        open={Boolean(editingOrder)}
        onClose={closeEditModal}
        title={
          editingOrder
            ? `Cập nhật đơn #${editingOrder.order_id} — ${editingOrder.ma_vat_tu}`
            : ''
        }
        subtitle="Cập nhật thông tin và trạng thái đơn đặt hàng (tự động cộng tồn kho khi chuyển sang Đã nhận hàng)"
        maxWidthClass="max-w-lg"
      >
        {editingOrder && (
          <form onSubmit={handleSaveEdit} className="space-y-3">
            <div className="flex flex-wrap items-center gap-2 rounded-lg border border-[#1E2D4A] bg-[#090F1C] px-3 py-2 text-xs">
              <Badge variant={orderTypeVariant(editingOrder.order_type)}>
                {orderTypeLabel(editingOrder.order_type)}
              </Badge>
              <Badge variant={editingOrder.kho_yeu_cau === 'H1' ? 'info' : 'teal'}>
                Kho {editingOrder.kho_yeu_cau}
              </Badge>
              {editingOrder.ngay_nhan && (
                <span className="wms-tabular text-[11px] text-[#10B981]">
                  Ngày nhận: {formatOrderDate(editingOrder.ngay_nhan)}
                </span>
              )}
            </div>

            <div className="grid grid-cols-2 gap-3">
              <Select
                label="Tình trạng xử lý"
                value={editStatus}
                onChange={(e) => setEditStatus(e.target.value as OrderStatus)}
                options={ORDER_STATUS_EDIT_OPTIONS}
              />
              <Select
                label="Mức độ ưu tiên"
                value={String(editPriority)}
                onChange={(e) => setEditPriority(Number(e.target.value) as PriorityLevel)}
                options={PRIORITY_EDIT_OPTIONS}
              />
            </div>

            {editStatus === 'DA_NHAN_HANG' && (
              <div className="flex items-start gap-2 rounded-lg border border-[#10B981]/40 bg-[#10B981]/10 px-3 py-2 text-[11px] text-[#10B981]">
                <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0" />
                <span>
                  Khi lưu trạng thái <strong>Đã nhận hàng</strong>, hệ thống tự động ghi <strong>Ngày nhận</strong>, cộng tồn kho và đồng bộ thông tin sang <strong>Kho {editingOrder.kho_yeu_cau}</strong>.
                </span>
              </div>
            )}

            <div className="grid grid-cols-2 gap-3">
              <Input
                label="Số lượng cần đặt"
                type="number"
                step="0.0001"
                min="0.0001"
                value={editQty}
                onChange={(e) => setEditQty(e.target.value)}
                required
              />
              {editingOrder.order_type === 'ENGINEER_REQUEST' ? (
                <Input
                  label="Ngày cần"
                  type="date"
                  value={editNgayCan}
                  onChange={(e) => setEditNgayCan(e.target.value)}
                />
              ) : (
                <Input
                  label="Ngày cần"
                  value="Chỉ áp dụng cho Đơn Kỹ sư gửi"
                  disabled
                />
              )}
            </div>

            <Input
              label="Mục đích sử dụng"
              value={editPurpose}
              onChange={(e) => setEditPurpose(e.target.value)}
              placeholder="Nhập mục đích sử dụng..."
            />

            <div className="grid grid-cols-2 gap-3">
              <Input
                label="Xưởng yêu cầu"
                value={editWorkshop}
                onChange={(e) => setEditWorkshop(e.target.value)}
                placeholder="Nhập xưởng yêu cầu..."
              />
              <Input
                label="Thông tin cần sửa"
                value={editThongTinCanSua}
                onChange={(e) => setEditThongTinCanSua(e.target.value)}
                placeholder="Thông tin cần điều chỉnh..."
              />
            </div>

            <div className="flex justify-end gap-2 pt-2">
              <Button variant="secondary" onClick={() => setEditingOrder(null)}>
                Hủy
              </Button>
              <Button type="submit" loading={savingEdit}>
                Lưu thay đổi
              </Button>
            </div>
          </form>
        )}
      </Modal>
    </div>
  );
}
