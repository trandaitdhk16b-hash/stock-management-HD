import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { ArrowRight, CheckCircle2, ClipboardList, Edit3, RefreshCw } from 'lucide-react';
import { wmsApi } from '../api/wmsApi';
import { Badge } from '../components/ui/Badge';
import { Button } from '../components/ui/Button';
import { CodeCell } from '../components/ui/CodeCell';
import { HorizontalScrollBar } from '../components/ui/HorizontalScrollBar';
import { Input, Select } from '../components/ui/Input';
import { Modal } from '../components/ui/Modal';
import { useToast } from '../components/ui/Toast';
import { useAuth } from '../contexts/AuthContext';
import type {
  OrderDto,
  OrderStatus,
  OrderType,
  PriorityLevel,
  UpdateOrderPayload,
} from '../types/wms';
import { formatDateTime, formatQty } from '../utils/format';
import {
  ORDER_STATUS_EDIT_OPTIONS,
  ORDER_STATUS_OPTIONS,
  ORDER_TYPE_FILTER_OPTIONS,
  PRIORITY_EDIT_OPTIONS,
  formatOrderDate,
  orderStatusClassName,
  orderStatusLabel,
  orderStatusVariant,
  orderTypeLabel,
  orderTypeVariant,
  priorityLabel,
  priorityVariant,
} from './OrdersPage';

function toDateInputValue(val?: string | null): string {
  if (!val) return '';
  const match = val.match(/^(\d{4}-\d{2}-\d{2})/);
  return match ? match[1] : '';
}

export function MyTasksPage() {
  const navigate = useNavigate();
  const { user, refreshDashboardSummary } = useAuth();
  const { pushToast } = useToast();

  const [orders, setOrders] = useState<OrderDto[]>([]);
  const [orderTypeFilter, setOrderTypeFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [loading, setLoading] = useState(false);
  const tasksTableRef = useRef<HTMLDivElement>(null);

  const [editingOrder, setEditingOrder] = useState<OrderDto | null>(null);
  const [editStatus, setEditStatus] = useState<OrderStatus>('DA_LEN_DON');
  const [editPriority, setEditPriority] = useState<PriorityLevel>(2);
  const [editNgayCan, setEditNgayCan] = useState('');
  const [editPurpose, setEditPurpose] = useState('');
  const [editWorkshop, setEditWorkshop] = useState('');
  const [editThongTinCanSua, setEditThongTinCanSua] = useState('');
  const [saving, setSaving] = useState(false);

  const loadMine = useCallback(
    async (signal?: AbortSignal) => {
      setLoading(true);
      try {
        const res = await wmsApi.getOrders(
          {
            mine: true,
            order_type: (orderTypeFilter || undefined) as OrderType | undefined,
            tinh_trang_xu_ly: (statusFilter || undefined) as OrderStatus | undefined,
            page: 1,
            page_size: 100,
          },
          signal,
        );
        if (signal?.aborted) return;
        setOrders(res.items);
      } catch (err) {
        if (signal?.aborted || (err instanceof Error && err.name === 'AbortError')) return;
        pushToast(
          'error',
          'Không tải được danh sách đơn đặt hàng của bạn',
          err instanceof Error ? err.message : undefined,
        );
      } finally {
        if (!signal?.aborted) {
          setLoading(false);
        }
      }
    },
    [orderTypeFilter, statusFilter, pushToast],
  );

  useEffect(() => {
    const controller = new AbortController();
    void loadMine(controller.signal);
    return () => controller.abort();
  }, [loadMine]);

  const openEdit = (order: OrderDto) => {
    setEditingOrder(order);
    setEditStatus((order.tinh_trang_xu_ly as OrderStatus) || 'DA_LEN_DON');
    setEditPriority(([1, 2, 3].includes(Number(order.muc_do_uu_tien))
      ? Number(order.muc_do_uu_tien)
      : 2) as PriorityLevel);
    setEditNgayCan(toDateInputValue(order.ngay_can));
    setEditPurpose(order.muc_dich_su_dung ?? '');
    setEditWorkshop(order.xuong_yeu_cau ?? '');
    setEditThongTinCanSua(order.thong_tin_can_sua ?? '');
  };

  const handleSave = async (e: FormEvent) => {
    e.preventDefault();
    if (!editingOrder) return;
    setSaving(true);
    try {
      const payload: UpdateOrderPayload = {
        tinh_trang_xu_ly: editStatus,
        muc_do_uu_tien: editPriority,
        muc_dich_su_dung: editPurpose.trim() || null,
        xuong_yeu_cau: editWorkshop.trim() || null,
        thong_tin_can_sua: editThongTinCanSua.trim() || null,
        ...(editingOrder.order_type === 'ENGINEER_REQUEST'
          ? { ngay_can: editNgayCan.trim() || null }
          : {}),
      };
      await wmsApi.updateOrder(editingOrder.order_id, payload);
      if (editStatus === 'DA_NHAN_HANG') {
        pushToast(
          'success',
          `Đơn #${editingOrder.order_id}: Đã nhận hàng`,
          'Đã xác nhận nhận hàng — Hệ thống tự động ghi Ngày nhận, cộng tồn kho và đồng bộ thông tin sang Kho H1/H2.',
        );
      } else {
        pushToast('success', `Đã cập nhật đơn #${editingOrder.order_id}`);
      }
      setEditingOrder(null);
      await Promise.all([loadMine(), refreshDashboardSummary()]);
    } catch (err) {
      pushToast(
        'error',
        'Cập nhật đơn thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h1 className="flex items-center gap-2 text-xl font-bold text-[#F1F5F9]">
            <ClipboardList className="h-5 w-5 text-[#3B82F6]" />
            Công việc của tôi
          </h1>
          <p className="mt-0.5 text-xs text-[#94A3B8]">
            Tài khoản đang đăng nhập:{' '}
            <strong className="text-[#F1F5F9]">{user?.full_name || user?.username}</strong> • Theo dõi tiến độ Đơn dưới Min và Đơn Kỹ sư gửi do bạn tạo.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <Button
            size="sm"
            variant="secondary"
            loading={loading}
            onClick={() => void loadMine()}
            icon={<RefreshCw className="h-3.5 w-3.5" />}
          >
            Làm mới
          </Button>
          <Button
            size="sm"
            onClick={() => navigate('/orders')}
            icon={<ArrowRight className="h-3.5 w-3.5" />}
          >
            Tất cả đơn hàng
          </Button>
        </div>
      </div>

      {/* Filters */}
      <div className="flex flex-wrap items-center gap-3 rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3">
        <div className="w-full max-w-xs">
          <Select
            value={orderTypeFilter}
            onChange={(e) => setOrderTypeFilter(e.target.value)}
            options={ORDER_TYPE_FILTER_OPTIONS}
          />
        </div>
        <div className="w-full max-w-xs">
          <Select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            options={ORDER_STATUS_OPTIONS}
          />
        </div>
        <span className="text-xs text-[#94A3B8]">
          Tổng số đơn của tôi:{' '}
          <strong className="wms-tabular text-[#F1F5F9]">{orders.length}</strong>
        </span>
      </div>

      {/* Desktop Table */}
      <div className="hidden overflow-x-clip rounded-xl border border-[#1E2D4A] bg-[#111B2E] md:block">
        <div ref={tasksTableRef} className="overflow-x-auto rounded-t-xl">
          <table className="w-full text-left text-xs">
          <thead className="border-b border-[#1E2D4A] bg-[#090F1C] text-[11px] uppercase text-[#94A3B8]">
            <tr>
              <th className="px-4 py-3">Đơn / Loại / Mã VT</th>
              <th className="px-4 py-3">Kho</th>
              <th className="px-4 py-3">SL đặt</th>
              <th className="px-4 py-3">Ưu tiên</th>
              <th className="px-4 py-3">Ngày cần / Nhận</th>
              <th className="px-4 py-3">Mục đích / Cần sửa</th>
              <th className="px-4 py-3">Tình trạng xử lý</th>
              <th className="px-4 py-3">Ngày tạo</th>
              <th className="px-4 py-3 text-right">Thao tác</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-[#1E2D4A]/60">
            {orders.length === 0 ? (
              <tr>
                <td colSpan={9} className="px-4 py-10 text-center text-[#94A3B8]">
                  {loading
                    ? 'Đang tải danh sách đơn đặt hàng của bạn...'
                    : 'Bạn chưa tạo đơn đặt hàng nào.'}
                </td>
              </tr>
            ) : (
              orders.map((order) => (
                <tr key={order.order_id} className="hover:bg-[#16223A]">
                  <td className="px-4 py-2.5">
                    <div className="mb-1 flex flex-wrap items-center gap-1.5">
                      <span className="font-mono text-[10px] text-[#64748B]">
                        #{order.order_id}
                      </span>
                      <Badge variant={orderTypeVariant(order.order_type)}>
                        {orderTypeLabel(order.order_type)}
                      </Badge>
                    </div>
                    <CodeCell rawCode={order.ma_vat_tu} />
                    {order.ten_vat_tu && (
                      <p className="mt-0.5 max-w-[200px] truncate text-[11px] text-[#94A3B8]">
                        {order.ten_vat_tu}
                      </p>
                    )}
                  </td>
                  <td className="px-4 py-2.5">
                    <Badge variant={order.kho_yeu_cau === 'H1' ? 'info' : 'teal'}>
                      Kho {order.kho_yeu_cau}
                    </Badge>
                  </td>
                  <td className="wms-tabular px-4 py-2.5 font-bold text-[#10B981]">
                    {formatQty(order.sl_can_dat)}
                    {order.don_vi && (
                      <span className="ml-1 font-normal text-[#94A3B8]">{order.don_vi}</span>
                    )}
                  </td>
                  <td className="px-4 py-2.5">
                    <Badge variant={priorityVariant(order.muc_do_uu_tien)}>
                      {priorityLabel(order.muc_do_uu_tien)}
                    </Badge>
                  </td>
                  <td className="px-4 py-2.5 text-[11px]">
                    {order.order_type === 'ENGINEER_REQUEST' ? (
                      <p className="wms-tabular text-[#F1F5F9]">
                        <span className="text-[#64748B]">Cần: </span>
                        {formatOrderDate(order.ngay_can)}
                      </p>
                    ) : (
                      <p className="text-[10px] text-[#64748B]">—</p>
                    )}
                    {order.ngay_nhan && (
                      <p className="wms-tabular font-medium text-[#10B981]">
                        Nhận: {formatOrderDate(order.ngay_nhan)}
                      </p>
                    )}
                  </td>
                  <td className="max-w-[240px] px-4 py-2.5">
                    <p
                      className="truncate text-[#94A3B8]"
                      title={order.muc_dich_su_dung ?? ''}
                    >
                      {order.muc_dich_su_dung || '—'}
                    </p>
                    {order.thong_tin_can_sua && (
                      <p
                        className="truncate text-[11px] text-[#F59E0B]"
                        title={order.thong_tin_can_sua}
                      >
                        Sửa: {order.thong_tin_can_sua}
                      </p>
                    )}
                    {order.xuong_yeu_cau && (
                      <p className="text-[10px] text-[#64748B]">Xưởng: {order.xuong_yeu_cau}</p>
                    )}
                  </td>
                  <td className="px-4 py-2.5">
                    <Badge
                      variant={orderStatusVariant(order.tinh_trang_xu_ly)}
                      className={orderStatusClassName(order.tinh_trang_xu_ly)}
                    >
                      {orderStatusLabel(order.tinh_trang_xu_ly)}
                    </Badge>
                  </td>
                  <td className="wms-tabular px-4 py-2.5 text-[#94A3B8]">
                    {formatDateTime(order.created_at)}
                  </td>
                  <td className="px-4 py-2.5 text-right">
                    <Button
                      size="sm"
                      variant="secondary"
                      onClick={() => openEdit(order)}
                      icon={<Edit3 className="h-3 w-3" />}
                    >
                      Cập nhật
                    </Button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
        </div>
        <HorizontalScrollBar scrollContainerRef={tasksTableRef} label="Trượt ngang danh sách đơn" />
      </div>

      {/* Mobile Cards (<768px) */}
      <div className="divide-y divide-[#1E2D4A] overflow-hidden rounded-xl border border-[#1E2D4A] bg-[#111B2E] md:hidden">
        {orders.length === 0 ? (
          <div className="p-6 text-center text-xs text-[#94A3B8]">
            {loading ? 'Đang tải...' : 'Bạn chưa tạo đơn đặt hàng nào.'}
          </div>
        ) : (
          orders.map((order) => (
            <div key={order.order_id} className="space-y-2 p-3.5 text-xs">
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
              <div className="flex flex-wrap items-center justify-between gap-2 text-[11px] text-[#94A3B8]">
                <span>
                  <Badge variant={order.kho_yeu_cau === 'H1' ? 'info' : 'teal'}>
                    Kho {order.kho_yeu_cau}
                  </Badge>{' '}
                  • SL:{' '}
                  <strong className="wms-tabular text-[#10B981]">
                    {formatQty(order.sl_can_dat)}
                  </strong>
                </span>
                <span>{order.xuong_yeu_cau || '—'}</span>
              </div>
              <div className="flex flex-wrap items-center gap-3 text-[11px]">
                {order.order_type === 'ENGINEER_REQUEST' && (
                  <span className="text-[#94A3B8]">
                    Ngày cần: <strong className="text-[#F1F5F9]">{formatOrderDate(order.ngay_can)}</strong>
                  </span>
                )}
                {order.ngay_nhan && (
                  <span className="font-medium text-[#10B981]">
                    Ngày nhận: {formatOrderDate(order.ngay_nhan)}
                  </span>
                )}
              </div>
              <p className="text-[11px] text-[#94A3B8]">
                Mục đích: {order.muc_dich_su_dung || '—'}
              </p>
              {order.thong_tin_can_sua && (
                <p className="text-[11px] text-[#F59E0B]">
                  Thông tin cần sửa: {order.thong_tin_can_sua}
                </p>
              )}
              <div className="flex justify-end">
                <Button size="sm" variant="secondary" onClick={() => openEdit(order)}>
                  Cập nhật
                </Button>
              </div>
            </div>
          ))
        )}
      </div>

      <Modal
        open={Boolean(editingOrder)}
        onClose={() => setEditingOrder(null)}
        title={editingOrder ? `Cập nhật đơn #${editingOrder.order_id} — ${editingOrder.ma_vat_tu}` : ''}
        maxWidthClass="max-w-lg"
      >
        {editingOrder && (
          <form onSubmit={handleSave} className="space-y-3">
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
                  Khi chuyển sang <strong>Đã nhận hàng</strong>, hệ thống tự động ghi <strong>Ngày nhận</strong>, cộng tồn kho và đồng bộ thông tin sang <strong>Kho {editingOrder.kho_yeu_cau}</strong>.
                </span>
              </div>
            )}

            {editingOrder.order_type === 'ENGINEER_REQUEST' && (
              <Input
                label="Ngày cần"
                type="date"
                value={editNgayCan}
                onChange={(e) => setEditNgayCan(e.target.value)}
              />
            )}

            <Input
              label="Mục đích sử dụng"
              value={editPurpose}
              onChange={(e) => setEditPurpose(e.target.value)}
            />
            <div className="grid grid-cols-2 gap-3">
              <Input
                label="Xưởng yêu cầu"
                value={editWorkshop}
                onChange={(e) => setEditWorkshop(e.target.value)}
              />
              <Input
                label="Thông tin cần sửa"
                value={editThongTinCanSua}
                onChange={(e) => setEditThongTinCanSua(e.target.value)}
              />
            </div>
            <div className="flex justify-end gap-2 pt-2">
              <Button variant="secondary" onClick={() => setEditingOrder(null)}>
                Hủy
              </Button>
              <Button type="submit" loading={saving}>
                Lưu
              </Button>
            </div>
          </form>
        )}
      </Modal>
    </div>
  );
}
