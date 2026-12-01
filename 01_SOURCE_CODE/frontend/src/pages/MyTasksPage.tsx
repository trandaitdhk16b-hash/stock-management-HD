import { useCallback, useEffect, useMemo, useRef, useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  AlertTriangle,
  ArrowRight,
  Calendar,
  CheckCircle2,
  ClipboardList,
  Clock,
  Download,
  Edit3,
  Lock,
  Plus,
  RefreshCw,
  Search,
  ShieldCheck,
  ShoppingCart,
  Trash2,
  Unlock,
  Users,
} from 'lucide-react';
import { triggerBlobDownload } from '../api/client';
import { wmsApi } from '../api/wmsApi';
import { Badge, type BadgeVariant } from '../components/ui/Badge';
import { Button } from '../components/ui/Button';
import { CodeCell } from '../components/ui/CodeCell';
import { HorizontalScrollBar } from '../components/ui/HorizontalScrollBar';
import { Input, Select } from '../components/ui/Input';
import { Modal } from '../components/ui/Modal';
import { useToast } from '../components/ui/Toast';
import { useAuth } from '../contexts/AuthContext';
import type {
  DailyTaskScheduleStatus,
  OrderDto,
  OrderStatus,
  OrderType,
  PriorityLevel,
  StaffDailyTaskDto,
  StaffDailyTaskSummaryDto,
  StaffMemberOptionDto,
  StaffTaskPerfStatDto,
  UpdateOrderPayload,
  WarehouseFilter,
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

type MyTasksTab = 'daily_tasks' | 'my_orders';

const EMPTY_SUMMARY: StaffDailyTaskSummaryDto = {
  total: 0,
  on_time_count: 0,
  completed_late_count: 0,
  in_progress_count: 0,
  overdue_count: 0,
};

const WORKSHOP_OPTIONS = [
  { value: '', label: 'Chung / Không gắn xưởng' },
  { value: 'BS', label: 'BS — Xưởng Hàn' },
  { value: 'PS', label: 'PS — Xưởng Sơn' },
  { value: 'ASS', label: 'ASS — Lắp ráp' },
  { value: 'QC', label: 'QC — Kiểm định' },
  { value: 'ME', label: 'ME — Bảo trì' },
  { value: 'ES', label: 'ES — Xưởng ES' },
];

const SCHEDULE_STATUS_FILTER_OPTIONS = [
  { value: 'ALL', label: 'Tiến độ: Tất cả' },
  { value: 'IN_PROGRESS', label: 'Đang thực hiện' },
  { value: 'OVERDUE', label: 'Quá hạn' },
  { value: 'ON_TIME', label: 'Hoàn thành đúng hạn' },
  { value: 'COMPLETED_LATE', label: 'Hoàn thành chậm' },
];

function formatLocalIsoDate(d: Date): string {
  const y = d.getFullYear();
  const m = String(d.getMonth() + 1).padStart(2, '0');
  const day = String(d.getDate()).padStart(2, '0');
  return `${y}-${m}-${day}`;
}

function getTodayIsoDate(): string {
  return formatLocalIsoDate(new Date());
}

function getWeekRangeIsoDates(): { from: string; to: string } {
  const now = new Date();
  const day = now.getDay(); // 0=Sun..6=Sat
  const diffToMon = day === 0 ? -6 : 1 - day;
  const mon = new Date(now);
  mon.setDate(now.getDate() + diffToMon);
  const sun = new Date(mon);
  sun.setDate(mon.getDate() + 6);
  return { from: formatLocalIsoDate(mon), to: formatLocalIsoDate(sun) };
}

function getMonthRangeIsoDates(): { from: string; to: string } {
  const now = new Date();
  const start = new Date(now.getFullYear(), now.getMonth(), 1);
  const end = new Date(now.getFullYear(), now.getMonth() + 1, 0);
  return { from: formatLocalIsoDate(start), to: formatLocalIsoDate(end) };
}

function getDefaultDeadlineLocal(): string {
  return `${getTodayIsoDate()}T17:00`;
}

function toDateInputValue(val?: string | null): string {
  if (!val) return '';
  const match = val.match(/^(\d{4}-\d{2}-\d{2})/);
  return match ? match[1] : '';
}

function toDateTimeLocalValue(iso?: string | null): string {
  if (!iso) return '';
  const dt = new Date(iso);
  if (Number.isNaN(dt.getTime())) return '';
  const y = dt.getFullYear();
  const m = String(dt.getMonth() + 1).padStart(2, '0');
  const d = String(dt.getDate()).padStart(2, '0');
  const hh = String(dt.getHours()).padStart(2, '0');
  const mm = String(dt.getMinutes()).padStart(2, '0');
  return `${y}-${m}-${d}T${hh}:${mm}`;
}

function scheduleStatusMeta(status: DailyTaskScheduleStatus): {
  label: string;
  variant: BadgeVariant;
} {
  switch (status) {
    case 'ON_TIME':
      return { label: 'Hoàn thành đúng hạn', variant: 'success' };
    case 'COMPLETED_LATE':
      return { label: 'Hoàn thành chậm', variant: 'warning' };
    case 'OVERDUE':
      return { label: 'Quá hạn', variant: 'danger' };
    default:
      return { label: 'Đang thực hiện', variant: 'info' };
  }
}

function warehouseScopeBadge(scope?: string | null) {
  const s = (scope || 'ALL').toUpperCase();
  if (s === 'H1') return <Badge variant="info">Kho H1</Badge>;
  if (s === 'H2') return <Badge variant="teal">Kho H2</Badge>;
  return <Badge variant="neutral">H1 &amp; H2</Badge>;
}

function isAutoScanBelowMinOrder(order: OrderDto): boolean {
  return (
    order.order_type === 'BELOW_MIN' &&
    Boolean(order.muc_dich_su_dung?.toLowerCase().includes('cảnh báo tự động tồn kho dưới min'))
  );
}

export function MyTasksPage() {
  const navigate = useNavigate();
  const {
    user,
    isAdmin,
    selectedWarehouse,
    globalRefreshNonce,
    refreshDashboardSummary,
  } = useAuth();
  const { pushToast } = useToast();

  const [activeTab, setActiveTab] = useState<MyTasksTab>('daily_tasks');

  // ==================== TAB 1: DAILY STAFF TASKS ====================
  const [tasks, setTasks] = useState<StaffDailyTaskDto[]>([]);
  const [summary, setSummary] = useState<StaffDailyTaskSummaryDto>(EMPTY_SUMMARY);
  const [staffOptions, setStaffOptions] = useState<StaffMemberOptionDto[]>([]);
  const [staffStats, setStaffStats] = useState<StaffTaskPerfStatDto[]>([]);
  const [tasksLoading, setTasksLoading] = useState(false);

  const [datePreset, setDatePreset] = useState<'all' | 'today' | 'week' | 'month' | 'custom'>('all');
  const [filterFromDate, setFilterFromDate] = useState('');
  const [filterToDate, setFilterToDate] = useState('');
  const [filterStaffId, setFilterStaffId] = useState('');
  const [filterScheduleStatus, setFilterScheduleStatus] = useState('ALL');
  const [taskSearchText, setTaskSearchText] = useState('');
  const [taskDebouncedQ, setTaskDebouncedQ] = useState('');
  const dailyTableRef = useRef<HTMLDivElement>(null);

  const applyDatePreset = (preset: 'all' | 'today' | 'week' | 'month') => {
    setDatePreset(preset);
    if (preset === 'all') {
      setFilterFromDate('');
      setFilterToDate('');
    } else if (preset === 'today') {
      const t = getTodayIsoDate();
      setFilterFromDate(t);
      setFilterToDate(t);
    } else if (preset === 'week') {
      const w = getWeekRangeIsoDates();
      setFilterFromDate(w.from);
      setFilterToDate(w.to);
    } else {
      const m = getMonthRangeIsoDates();
      setFilterFromDate(m.from);
      setFilterToDate(m.to);
    }
  };

  // Create / Edit Task Modal
  const [taskModalMode, setTaskModalMode] = useState<'create' | 'edit' | null>(null);
  const [editingTask, setEditingTask] = useState<StaffDailyTaskDto | null>(null);
  const [formWorkDate, setFormWorkDate] = useState(getTodayIsoDate());
  const [formAssignedUserId, setFormAssignedUserId] = useState('');
  const [formTitle, setFormTitle] = useState('');
  const [formDescription, setFormDescription] = useState('');
  const [formWarehouse, setFormWarehouse] = useState<WarehouseFilter>('ALL');
  const [formWorkshop, setFormWorkshop] = useState('');
  const [formDeadline, setFormDeadline] = useState(getDefaultDeadlineLocal());
  const [formStatus, setFormStatus] = useState<'IN_PROGRESS' | 'COMPLETED'>('IN_PROGRESS');
  const [formResultNote, setFormResultNote] = useState('');
  const [formIsLocked, setFormIsLocked] = useState(true);
  const [savingTask, setSavingTask] = useState(false);
  const [exportingTasks, setExportingTasks] = useState(false);
  const [quickCompletingId, setQuickCompletingId] = useState<number | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<StaffDailyTaskDto | null>(null);
  const [deleteReason, setDeleteReason] = useState('');
  const [deletingTask, setDeletingTask] = useState(false);

  // ==================== TAB 2: MY PERSONAL ORDERS ====================
  const [orders, setOrders] = useState<OrderDto[]>([]);
  const [orderTypeFilter, setOrderTypeFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [includeAutoScanOrders, setIncludeAutoScanOrders] = useState(false);
  const [ordersLoading, setOrdersLoading] = useState(false);
  const ordersTableRef = useRef<HTMLDivElement>(null);

  const [editingOrder, setEditingOrder] = useState<OrderDto | null>(null);
  const [editStatus, setEditStatus] = useState<OrderStatus>('DA_LEN_DON');
  const [editPriority, setEditPriority] = useState<PriorityLevel>(2);
  const [editNgayCan, setEditNgayCan] = useState('');
  const [editPurpose, setEditPurpose] = useState('');
  const [editWorkshop, setEditWorkshop] = useState('');
  const [editThongTinCanSua, setEditThongTinCanSua] = useState('');
  const [savingOrder, setSavingOrder] = useState(false);

  // Debounce daily task search
  useEffect(() => {
    const timer = window.setTimeout(() => {
      setTaskDebouncedQ(taskSearchText.trim());
    }, 250);
    return () => window.clearTimeout(timer);
  }, [taskSearchText]);

  const loadDailyTasks = useCallback(
    async (signal?: AbortSignal) => {
      setTasksLoading(true);
      try {
        const res = await wmsApi.getDailyTasks(
          {
            user_id: isAdmin && filterStaffId ? filterStaffId : undefined,
            from_date: filterFromDate || undefined,
            to_date: filterToDate || undefined,
            warehouse: selectedWarehouse,
            schedule_status: filterScheduleStatus,
            q: taskDebouncedQ || undefined,
          },
          signal,
        );
        if (signal?.aborted) return;
        setTasks(res.items ?? []);
        setSummary(res.summary ?? EMPTY_SUMMARY);
        setStaffOptions(res.staff_options ?? []);
        setStaffStats(res.staff_stats ?? []);
      } catch (err) {
        if (signal?.aborted || (err instanceof Error && err.name === 'AbortError')) return;
        pushToast(
          'error',
          'Không tải được danh sách công việc hàng ngày',
          err instanceof Error ? err.message : undefined,
        );
      } finally {
        if (!signal?.aborted) {
          setTasksLoading(false);
        }
      }
    },
    [
      isAdmin,
      filterStaffId,
      filterFromDate,
      filterToDate,
      selectedWarehouse,
      filterScheduleStatus,
      taskDebouncedQ,
      pushToast,
    ],
  );

  const loadMyOrders = useCallback(
    async (signal?: AbortSignal) => {
      setOrdersLoading(true);
      try {
        const res = await wmsApi.getOrders(
          {
            mine: true,
            order_type: (orderTypeFilter || undefined) as OrderType | undefined,
            tinh_trang_xu_ly: (statusFilter || undefined) as OrderStatus | undefined,
            warehouse: selectedWarehouse,
            page: 1,
            page_size: 100,
          },
          signal,
        );
        if (signal?.aborted) return;
        setOrders(res.items ?? []);
      } catch (err) {
        if (signal?.aborted || (err instanceof Error && err.name === 'AbortError')) return;
        pushToast(
          'error',
          'Không tải được danh sách đơn đặt hàng của bạn',
          err instanceof Error ? err.message : undefined,
        );
      } finally {
        if (!signal?.aborted) {
          setOrdersLoading(false);
        }
      }
    },
    [orderTypeFilter, statusFilter, selectedWarehouse, pushToast],
  );

  useEffect(() => {
    const controller = new AbortController();
    if (activeTab === 'daily_tasks') {
      void loadDailyTasks(controller.signal);
    } else {
      void loadMyOrders(controller.signal);
    }
    return () => controller.abort();
  }, [activeTab, loadDailyTasks, loadMyOrders, globalRefreshNonce]);

  const visibleOrders = useMemo(
    () => (includeAutoScanOrders ? orders : orders.filter((o) => !isAutoScanBelowMinOrder(o))),
    [orders, includeAutoScanOrders],
  );

  const hiddenAutoScanCount = useMemo(
    () => orders.filter((o) => isAutoScanBelowMinOrder(o)).length,
    [orders],
  );

  const openCreateTaskModal = () => {
    setEditingTask(null);
    setTaskModalMode('create');
    setFormWorkDate(filterFromDate || getTodayIsoDate());
    setFormAssignedUserId(user?.user_id ?? '');
    setFormTitle('');
    setFormDescription('');
    setFormWarehouse(selectedWarehouse);
    setFormWorkshop('');
    setFormDeadline(getDefaultDeadlineLocal());
    setFormStatus('IN_PROGRESS');
    setFormResultNote('');
    setFormIsLocked(true);
  };

  const openEditTaskModal = (task: StaffDailyTaskDto) => {
    setEditingTask(task);
    setTaskModalMode('edit');
    setFormWorkDate(toDateInputValue(task.work_date) || getTodayIsoDate());
    setFormAssignedUserId(task.assigned_user_id);
    setFormTitle(task.title);
    setFormDescription(task.description ?? '');
    setFormWarehouse((task.warehouse_scope as WarehouseFilter) || 'ALL');
    setFormWorkshop(task.workshop_code ?? '');
    setFormDeadline(toDateTimeLocalValue(task.deadline));
    setFormStatus(task.status);
    setFormResultNote(task.result_note ?? '');
    setFormIsLocked(task.is_locked);
  };

  const handleSaveTask = async (e: FormEvent) => {
    e.preventDefault();
    if (!formTitle.trim()) return;
    setSavingTask(true);
    try {
      const deadlineIso = formDeadline ? new Date(formDeadline).toISOString() : null;
      if (taskModalMode === 'create') {
        await wmsApi.createDailyTask({
          work_date: formWorkDate || getTodayIsoDate(),
          assigned_user_id: isAdmin && formAssignedUserId ? formAssignedUserId : undefined,
          title: formTitle.trim(),
          description: formDescription.trim() || null,
          warehouse_scope: formWarehouse,
          workshop_code: formWorkshop || null,
          deadline: deadlineIso,
          status: formStatus,
          result_note: formResultNote.trim() || null,
        });
        pushToast(
          'success',
          'Đã lưu & chốt công việc thành công',
          isAdmin
            ? 'Bản ghi đã được ghi nhận vào lịch sử theo dõi nhân sự.'
            : 'Công việc đã tự động khóa chốt. Nếu cần chỉnh sửa, vui lòng liên hệ Quản trị viên.',
        );
      } else if (editingTask) {
        await wmsApi.updateDailyTask(editingTask.task_id, {
          work_date: formWorkDate || undefined,
          assigned_user_id: isAdmin && formAssignedUserId ? formAssignedUserId : undefined,
          title: formTitle.trim(),
          description: formDescription.trim() || null,
          warehouse_scope: formWarehouse,
          workshop_code: formWorkshop || null,
          deadline: deadlineIso,
          status: formStatus,
          result_note: formResultNote.trim() || null,
          is_locked: isAdmin ? formIsLocked : true,
        });
        pushToast('success', 'Đã cập nhật công việc thành công');
      }
      setTaskModalMode(null);
      setEditingTask(null);
      await loadDailyTasks();
    } catch (err) {
      pushToast(
        'error',
        'Lưu công việc thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setSavingTask(false);
    }
  };

  const openEditOrderModal = (order: OrderDto) => {
    setEditingOrder(order);
    setEditStatus((order.tinh_trang_xu_ly as OrderStatus) || 'DA_LEN_DON');
    setEditPriority(
      ([1, 2, 3].includes(Number(order.muc_do_uu_tien))
        ? Number(order.muc_do_uu_tien)
        : 2) as PriorityLevel,
    );
    setEditNgayCan(toDateInputValue(order.ngay_can));
    setEditPurpose(order.muc_dich_su_dung ?? '');
    setEditWorkshop(order.xuong_yeu_cau ?? '');
    setEditThongTinCanSua(order.thong_tin_can_sua ?? '');
  };

  const handleSaveOrder = async (e: FormEvent) => {
    e.preventDefault();
    if (!editingOrder) return;
    setSavingOrder(true);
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
          'Hệ thống tự động ghi Ngày nhận và cộng tồn kho H1/H2.',
        );
      } else {
        pushToast('success', `Đã cập nhật đơn #${editingOrder.order_id}`);
      }
      setEditingOrder(null);
      await Promise.all([loadMyOrders(), refreshDashboardSummary()]);
    } catch (err) {
      pushToast(
        'error',
        'Cập nhật đơn thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setSavingOrder(false);
    }
  };

  const handleManualRefresh = () => {
    if (activeTab === 'daily_tasks') {
      void loadDailyTasks();
      pushToast('info', 'Đã làm mới nhật ký công việc hàng ngày');
    } else {
      void loadMyOrders();
      pushToast('info', 'Đã làm mới danh sách đơn đặt hàng của bạn');
    }
    void refreshDashboardSummary();
  };

  const handleExportDailyTasksXlsx = async () => {
    setExportingTasks(true);
    try {
      const { blob, filename } = await wmsApi.exportDailyTasksXlsx({
        user_id: isAdmin && filterStaffId ? filterStaffId : undefined,
        from_date: filterFromDate || undefined,
        to_date: filterToDate || undefined,
        warehouse: selectedWarehouse,
        schedule_status: filterScheduleStatus,
        q: taskDebouncedQ || undefined,
      });
      triggerBlobDownload(blob, filename);
      pushToast(
        'success',
        'Đã xuất Excel báo cáo công việc nhân sự',
        `File ${filename} đã kèm trạng thái tiến độ và bảng tổng hợp nhân sự.`,
      );
    } catch (err) {
      pushToast(
        'error',
        'Xuất Excel công việc thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setExportingTasks(false);
    }
  };

  const handleQuickCompleteTask = async (task: StaffDailyTaskDto) => {
    setQuickCompletingId(task.task_id);
    try {
      await wmsApi.updateDailyTask(task.task_id, {
        status: 'COMPLETED',
        result_note: task.result_note || 'Đã hoàn thành công việc',
        is_locked: true,
      });
      pushToast('success', `Đã chốt hoàn thành "${task.title}" (tự động khóa)`);
      await loadDailyTasks();
    } catch (err) {
      pushToast(
        'error',
        'Không thể chốt hoàn thành công việc',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setQuickCompletingId(null);
    }
  };

  const handleConfirmDeleteTask = async (e: FormEvent) => {
    e.preventDefault();
    if (!deleteTarget || !isAdmin) return;
    setDeletingTask(true);
    try {
      await wmsApi.deleteDailyTask(deleteTarget.task_id, deleteReason.trim() || undefined);
      pushToast('warning', `Đã xóa đầu việc "${deleteTarget.title}" và ghi Nhật ký thao tác`);
      setDeleteTarget(null);
      setDeleteReason('');
      await loadDailyTasks();
    } catch (err) {
      pushToast(
        'error',
        'Xóa công việc thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setDeletingTask(false);
    }
  };

  return (
    <div className="space-y-4">
      {/* Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="flex items-center gap-2 text-xl font-bold text-[#F1F5F9]">
            <ClipboardList className="h-5 w-5 text-[#3B82F6]" />
            {isAdmin ? 'Quản lý công việc & Tiến độ nhân sự' : 'Công việc của tôi'}
          </h1>
          <p className="mt-0.5 text-xs text-[#94A3B8]">
            Tài khoản:{' '}
            <strong className="text-[#F1F5F9]">{user?.full_name || user?.username}</strong> •{' '}
            {isAdmin
              ? 'Kiểm soát công việc hàng ngày, hạn hoàn thành và tình trạng đúng hạn / chậm / quá hạn của toàn bộ nhân sự kho.'
              : 'Cập nhật công việc thực hiện theo từng ngày. Sau khi lưu chốt, bản ghi tự động khóa — chỉ Quản trị viên mới được phép sửa.'}
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <Button
            size="sm"
            variant="secondary"
            loading={activeTab === 'daily_tasks' ? tasksLoading : ordersLoading}
            onClick={handleManualRefresh}
            icon={<RefreshCw className="h-3.5 w-3.5" />}
          >
            Làm mới
          </Button>
          {activeTab === 'daily_tasks' ? (
            <>
              <Button
                size="sm"
                variant="secondary"
                loading={exportingTasks}
                onClick={() => void handleExportDailyTasksXlsx()}
                icon={<Download className="h-3.5 w-3.5" />}
                title="Xuất Excel báo cáo công việc nhân sự theo bộ lọc hiện tại"
              >
                Xuất Excel
              </Button>
              <Button
                size="sm"
                onClick={openCreateTaskModal}
                icon={<Plus className="h-3.5 w-3.5" />}
              >
                {isAdmin ? 'Giao việc / Ghi nhận mới' : 'Ghi nhận công việc hôm nay'}
              </Button>
            </>
          ) : (
            <Button
              size="sm"
              onClick={() => navigate('/orders')}
              icon={<ArrowRight className="h-3.5 w-3.5" />}
            >
              Tất cả đơn đặt hàng
            </Button>
          )}
        </div>
      </div>

      {/* Sub-Tabs */}
      <div className="flex flex-wrap items-center gap-2 border-b border-[#1E2D4A] pb-3">
        <Button
          size="sm"
          variant={activeTab === 'daily_tasks' ? 'primary' : 'secondary'}
          onClick={() => setActiveTab('daily_tasks')}
          icon={<Calendar className="h-3.5 w-3.5" />}
        >
          1. Nhật ký công việc hàng ngày
          <span className="ml-1 rounded bg-black/25 px-1.5 py-0.5 font-mono text-[10px]">
            {summary.total}
          </span>
        </Button>
        <Button
          size="sm"
          variant={activeTab === 'my_orders' ? 'primary' : 'secondary'}
          onClick={() => setActiveTab('my_orders')}
          icon={<ShoppingCart className="h-3.5 w-3.5" />}
        >
          2. Đơn đặt hàng do tôi tạo
        </Button>
      </div>

      {/* ================================================================= */}
      {/* TAB 1: DAILY STAFF TASKS (QUẢN LÝ CÔNG VIỆC HÀNG NGÀY)            */}
      {/* ================================================================= */}
      {activeTab === 'daily_tasks' && (
        <div className="space-y-4">
          {/* KPI Summary Strip */}
          <div className="grid grid-cols-2 gap-3 sm:grid-cols-5">
            <div className="rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3">
              <p className="text-[11px] text-[#94A3B8]">Tổng đầu việc</p>
              <p className="wms-tabular mt-1 text-xl font-bold text-[#F1F5F9]">
                {summary.total.toLocaleString('en-US')}
              </p>
            </div>
            <div className="rounded-xl border border-[#10B981]/30 bg-[#10B981]/10 p-3">
              <p className="text-[11px] text-[#6EE7B7]">Hoàn thành đúng hạn</p>
              <p className="wms-tabular mt-1 text-xl font-bold text-[#10B981]">
                {summary.on_time_count.toLocaleString('en-US')}
              </p>
            </div>
            <div className="rounded-xl border border-[#F59E0B]/30 bg-[#F59E0B]/10 p-3">
              <p className="text-[11px] text-[#FCD34D]">Hoàn thành chậm</p>
              <p className="wms-tabular mt-1 text-xl font-bold text-[#F59E0B]">
                {summary.completed_late_count.toLocaleString('en-US')}
              </p>
            </div>
            <div className="rounded-xl border border-[#3B82F6]/30 bg-[#3B82F6]/10 p-3">
              <p className="text-[11px] text-[#93C5FD]">Đang thực hiện</p>
              <p className="wms-tabular mt-1 text-xl font-bold text-[#60A5FA]">
                {summary.in_progress_count.toLocaleString('en-US')}
              </p>
            </div>
            <div className="rounded-xl border border-[#EF4444]/35 bg-[#EF4444]/10 p-3">
              <p className="text-[11px] text-[#FCA5A5]">Quá hạn chưa xong</p>
              <p className="wms-tabular mt-1 text-xl font-bold text-[#EF4444]">
                {summary.overdue_count.toLocaleString('en-US')}
              </p>
            </div>
          </div>

          {/* Governance Banner */}
          <div
            className={`flex items-start gap-2.5 rounded-xl border px-4 py-2.5 text-xs ${
              isAdmin
                ? 'border-[#A855F7]/35 bg-[#A855F7]/10 text-[#E9D5FF]'
                : 'border-[#3B82F6]/35 bg-[#3B82F6]/10 text-[#BFDBFE]'
            }`}
          >
            {isAdmin ? (
              <ShieldCheck className="mt-0.5 h-4 w-4 shrink-0 text-[#C084FC]" />
            ) : (
              <Lock className="mt-0.5 h-4 w-4 shrink-0 text-[#60A5FA]" />
            )}
            <span>
              {isAdmin ? (
                <>
                  <strong>Chế độ Quản trị viên:</strong> Giám sát toàn bộ công việc hàng ngày của từng nhân sự kho theo ngày, hạn hoàn thành và tiến độ. Quản trị viên có toàn quyền chỉnh sửa hoặc mở khóa các bản ghi đã chốt.
                </>
              ) : (
                <>
                  <strong>Quy định chốt công việc:</strong> Nhân sự cập nhật công việc thực hiện theo ngày. Ngay sau khi bấm <strong>Lưu &amp; Chốt</strong>, công việc sẽ tự động khóa và không thể tự chỉnh sửa lại (chỉ Quản trị viên được phép sửa).
                </>
              )}
            </span>
          </div>

          {/* Admin Per-Staff KPI Overview (click card to filter) */}
          {isAdmin && staffStats.length > 0 && (
            <div className="rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3.5">
              <div className="mb-2.5 flex flex-wrap items-center justify-between gap-2">
                <div className="flex items-center gap-2 text-xs font-semibold text-[#F1F5F9]">
                  <Users className="h-4 w-4 text-[#A855F7]" />
                  <span>Tổng hợp tiến độ theo từng nhân sự ({staffStats.length})</span>
                </div>
                {filterStaffId && (
                  <Button size="sm" variant="ghost" onClick={() => setFilterStaffId('')}>
                    Hiện tất cả nhân sự
                  </Button>
                )}
              </div>
              <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-4">
                {staffStats.map((st) => {
                  const selected = filterStaffId === st.user_id;
                  return (
                    <button
                      key={st.user_id}
                      type="button"
                      onClick={() => setFilterStaffId(selected ? '' : st.user_id)}
                      className={`rounded-lg border p-2.5 text-left transition-colors ${
                        selected
                          ? 'border-[#3B82F6] bg-[#1D4ED8]/20'
                          : 'border-[#1E2D4A] bg-[#090F1C] hover:border-[#3B82F6]/50'
                      }`}
                    >
                      <div className="flex items-center justify-between gap-2">
                        <span className="truncate text-xs font-semibold text-[#F1F5F9]">
                          {st.full_name}
                        </span>
                        <Badge variant={st.overdue_count > 0 ? 'danger' : 'info'}>
                          {st.total} việc
                        </Badge>
                      </div>
                      <div className="mt-1.5 flex flex-wrap gap-2 text-[10px]">
                        <span className="text-[#10B981]">Đúng hạn: {st.on_time_count}</span>
                        <span className="text-[#F59E0B]">Chậm: {st.completed_late_count}</span>
                        <span className="text-[#60A5FA]">Đang làm: {st.in_progress_count}</span>
                        <span className="text-[#EF4444]">Quá hạn: {st.overdue_count}</span>
                      </div>
                    </button>
                  );
                })}
              </div>
            </div>
          )}

          {/* Filters (Ngày / Tuần / Tháng + Khoảng ngày + Nhân sự + Tiến độ) */}
          <div className="space-y-3 rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3.5">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div className="flex flex-wrap items-center gap-1.5">
                <span className="mr-1 text-[11px] font-medium text-[#94A3B8]">Kỳ báo cáo:</span>
                {(
                  [
                    { id: 'today', label: 'Hôm nay' },
                    { id: 'week', label: 'Tuần này' },
                    { id: 'month', label: 'Tháng này' },
                    { id: 'all', label: 'Tất cả' },
                  ] as const
                ).map((p) => (
                  <Button
                    key={p.id}
                    size="sm"
                    variant={datePreset === p.id ? 'primary' : 'secondary'}
                    onClick={() => applyDatePreset(p.id)}
                  >
                    {p.label}
                  </Button>
                ))}
              </div>
              <div className="flex flex-wrap items-center gap-2">
                <Input
                  type="date"
                  value={filterFromDate}
                  onChange={(e) => {
                    setFilterFromDate(e.target.value);
                    setDatePreset('custom');
                  }}
                  aria-label="Từ ngày"
                  title="Từ ngày"
                />
                <span className="text-xs text-[#64748B]">→</span>
                <Input
                  type="date"
                  value={filterToDate}
                  onChange={(e) => {
                    setFilterToDate(e.target.value);
                    setDatePreset('custom');
                  }}
                  aria-label="Đến ngày"
                  title="Đến ngày"
                />
              </div>
            </div>

            <div className="grid gap-3 md:grid-cols-12">
              {isAdmin && (
                <div className="md:col-span-4">
                  <Select
                    value={filterStaffId}
                    onChange={(e) => setFilterStaffId(e.target.value)}
                    options={[
                      { value: '', label: 'Nhân sự: Tất cả' },
                      ...staffOptions.map((s) => ({
                        value: s.user_id,
                        label: `${s.full_name} (${s.username})`,
                      })),
                    ]}
                  />
                </div>
              )}

              <div className={isAdmin ? 'md:col-span-4' : 'md:col-span-5'}>
                <Select
                  value={filterScheduleStatus}
                  onChange={(e) => setFilterScheduleStatus(e.target.value)}
                  options={SCHEDULE_STATUS_FILTER_OPTIONS}
                />
              </div>

              <div className={isAdmin ? 'md:col-span-4' : 'md:col-span-7'}>
                <Input
                  value={taskSearchText}
                  onChange={(e) => setTaskSearchText(e.target.value)}
                  leftIcon={<Search className="h-3.5 w-3.5" />}
                  placeholder="Tìm nội dung công việc, kết quả..."
                />
              </div>
            </div>
          </div>

          {/* Desktop Daily Tasks Table */}
          <div className="hidden overflow-x-clip rounded-xl border border-[#1E2D4A] bg-[#111B2E] md:block">
            <div ref={dailyTableRef} className="overflow-x-auto rounded-t-xl">
              <table className="w-full min-w-[960px] text-left text-xs">
                <thead className="border-b border-[#1E2D4A] bg-[#090F1C] text-[11px] uppercase text-[#94A3B8]">
                  <tr>
                    <th className="px-3.5 py-3">Ngày</th>
                    {isAdmin && <th className="px-3.5 py-3">Nhân sự</th>}
                    <th className="px-3.5 py-3">Nội dung công việc</th>
                    <th className="px-3.5 py-3">Kho / Xưởng</th>
                    <th className="px-3.5 py-3">Hạn hoàn thành</th>
                    <th className="px-3.5 py-3">Tiến độ</th>
                    <th className="px-3.5 py-3">Kết quả thực hiện</th>
                    <th className="px-3.5 py-3">Chốt khóa</th>
                    <th className="px-3.5 py-3 text-right">Thao tác</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#1E2D4A]/60">
                  {tasks.length === 0 ? (
                    <tr>
                      <td
                        colSpan={isAdmin ? 9 : 8}
                        className="px-4 py-12 text-center text-[#94A3B8]"
                      >
                        {tasksLoading ? (
                          'Đang tải danh sách công việc hàng ngày...'
                        ) : (
                          <div className="space-y-2">
                            <p>Chưa có đầu việc nào được ghi nhận theo bộ lọc hiện tại.</p>
                            <Button
                              size="sm"
                              onClick={openCreateTaskModal}
                              icon={<Plus className="h-3.5 w-3.5" />}
                            >
                              {isAdmin ? 'Giao việc / Ghi nhận ngay' : 'Ghi nhận công việc đầu tiên'}
                            </Button>
                          </div>
                        )}
                      </td>
                    </tr>
                  ) : (
                    tasks.map((task) => {
                      const sched = scheduleStatusMeta(task.schedule_status);
                      const canEditThisTask = isAdmin || !task.is_locked;
                      return (
                        <tr key={task.task_id} className="hover:bg-[#16223A]">
                          <td className="wms-tabular whitespace-nowrap px-3.5 py-3 font-semibold text-[#F1F5F9]">
                            {formatOrderDate(task.work_date)}
                          </td>
                          {isAdmin && (
                            <td className="whitespace-nowrap px-3.5 py-3">
                              <p className="font-medium text-[#F1F5F9]">
                                {task.assigned_full_name}
                              </p>
                              <p className="text-[10px] text-[#64748B]">
                                {task.assigned_username}
                              </p>
                            </td>
                          )}
                          <td className="max-w-[300px] px-3.5 py-3">
                            <p className="font-semibold text-[#F1F5F9]">{task.title}</p>
                            {task.description && (
                              <p className="mt-0.5 whitespace-pre-wrap break-words text-[11px] text-[#94A3B8]">
                                {task.description}
                              </p>
                            )}
                          </td>
                          <td className="whitespace-nowrap px-3.5 py-3">
                            <div className="flex flex-wrap items-center gap-1">
                              {warehouseScopeBadge(task.warehouse_scope)}
                              {task.workshop_code && (
                                <Badge variant="neutral">{task.workshop_code}</Badge>
                              )}
                            </div>
                          </td>
                          <td className="wms-tabular whitespace-nowrap px-3.5 py-3 text-[11px]">
                            <p className="text-[#CBD5E1]">
                              {task.deadline ? formatDateTime(task.deadline) : 'Không đặt hạn'}
                            </p>
                            {task.completed_at && (
                              <p className="mt-0.5 text-[10px] text-[#10B981]">
                                Xong: {formatDateTime(task.completed_at)}
                              </p>
                            )}
                          </td>
                          <td className="whitespace-nowrap px-3.5 py-3">
                            <Badge variant={sched.variant}>
                              {task.schedule_status === 'OVERDUE' ? (
                                <AlertTriangle className="h-3 w-3" />
                              ) : task.schedule_status === 'ON_TIME' ? (
                                <CheckCircle2 className="h-3 w-3" />
                              ) : (
                                <Clock className="h-3 w-3" />
                              )}
                              {sched.label}
                            </Badge>
                          </td>
                          <td className="max-w-[220px] px-3.5 py-3">
                            <p className="whitespace-pre-wrap break-words text-[11px] text-[#CBD5E1]">
                              {task.result_note || '—'}
                            </p>
                          </td>
                          <td className="whitespace-nowrap px-3.5 py-3">
                            {task.is_locked ? (
                              <Badge
                                variant="neutral"
                                title="Đã khóa chốt sau khi lưu — chỉ Quản trị viên mới được phép chỉnh sửa"
                              >
                                <Lock className="h-3 w-3 text-[#F59E0B]" />
                                Đã khóa
                              </Badge>
                            ) : (
                              <Badge variant="success">
                                <Unlock className="h-3 w-3" />
                                Đang mở
                              </Badge>
                            )}
                          </td>
                          <td className="whitespace-nowrap px-3.5 py-3 text-right">
                            {canEditThisTask ? (
                              <div className="inline-flex flex-wrap items-center justify-end gap-1.5">
                                {task.status !== 'COMPLETED' && (
                                  <Button
                                    size="sm"
                                    variant="primary"
                                    loading={quickCompletingId === task.task_id}
                                    onClick={() => void handleQuickCompleteTask(task)}
                                    icon={<CheckCircle2 className="h-3 w-3" />}
                                    title="Xác nhận hoàn thành & tự động khóa chốt"
                                  >
                                    Hoàn thành &amp; Chốt
                                  </Button>
                                )}
                                <Button
                                  size="sm"
                                  variant="secondary"
                                  onClick={() => openEditTaskModal(task)}
                                  icon={<Edit3 className="h-3 w-3" />}
                                >
                                  {isAdmin ? 'Sửa / Mở khóa' : 'Cập nhật'}
                                </Button>
                                {isAdmin && (
                                  <Button
                                    size="sm"
                                    variant="danger"
                                    onClick={() => {
                                      setDeleteTarget(task);
                                      setDeleteReason('');
                                    }}
                                    icon={<Trash2 className="h-3 w-3" />}
                                    title="Xóa đầu việc này (chỉ Quản trị viên)"
                                  />
                                )}
                              </div>
                            ) : (
                              <span
                                className="inline-flex items-center gap-1 text-[11px] text-[#64748B]"
                                title="Chỉ Quản trị viên được chỉnh sửa sau khi đã lưu chốt"
                              >
                                <Lock className="h-3 w-3" />
                                Chỉ Quản trị sửa
                              </span>
                            )}
                          </td>
                        </tr>
                      );
                    })
                  )}
                </tbody>
              </table>
            </div>
            <HorizontalScrollBar
              scrollContainerRef={dailyTableRef}
              label="Trượt ngang bảng công việc hàng ngày"
            />
          </div>

          {/* Mobile Daily Task Cards */}
          <div className="divide-y divide-[#1E2D4A] overflow-hidden rounded-xl border border-[#1E2D4A] bg-[#111B2E] md:hidden">
            {tasks.length === 0 ? (
              <div className="p-6 text-center text-xs text-[#94A3B8]">
                {tasksLoading ? 'Đang tải...' : 'Chưa có công việc nào được ghi nhận.'}
              </div>
            ) : (
              tasks.map((task) => {
                const sched = scheduleStatusMeta(task.schedule_status);
                const canEditThisTask = isAdmin || !task.is_locked;
                return (
                  <div key={task.task_id} className="space-y-2 p-3.5 text-xs">
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <span className="wms-tabular font-semibold text-[#60A5FA]">
                        {formatOrderDate(task.work_date)}
                        {isAdmin ? ` • ${task.assigned_full_name}` : ''}
                      </span>
                      <Badge variant={sched.variant}>{sched.label}</Badge>
                    </div>
                    <p className="font-semibold text-[#F1F5F9]">{task.title}</p>
                    {task.description && (
                      <p className="text-[11px] text-[#94A3B8]">{task.description}</p>
                    )}
                    <div className="flex flex-wrap items-center gap-2 text-[11px] text-[#94A3B8]">
                      {warehouseScopeBadge(task.warehouse_scope)}
                      {task.workshop_code && <Badge variant="neutral">{task.workshop_code}</Badge>}
                      <span>Hạn: {task.deadline ? formatDateTime(task.deadline) : '—'}</span>
                    </div>
                    {task.result_note && (
                      <p className="text-[11px] text-[#CBD5E1]">Kết quả: {task.result_note}</p>
                    )}
                    <div className="flex items-center justify-between pt-1">
                      {task.is_locked ? (
                        <Badge variant="neutral">
                          <Lock className="h-3 w-3 text-[#F59E0B]" /> Đã khóa chốt
                        </Badge>
                      ) : (
                        <Badge variant="success">
                          <Unlock className="h-3 w-3" /> Đang mở
                        </Badge>
                      )}
                      {canEditThisTask && (
                        <Button
                          size="sm"
                          variant="secondary"
                          onClick={() => openEditTaskModal(task)}
                          icon={<Edit3 className="h-3 w-3" />}
                        >
                          {isAdmin ? 'Sửa / Mở khóa' : 'Cập nhật'}
                        </Button>
                      )}
                    </div>
                  </div>
                );
              })
            )}
          </div>
        </div>
      )}

      {/* ================================================================= */}
      {/* TAB 2: PERSONAL ORDERS CREATED BY CURRENT USER                    */}
      {/* ================================================================= */}
      {activeTab === 'my_orders' && (
        <div className="space-y-4">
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
            {hiddenAutoScanCount > 0 && (
              <label className="inline-flex cursor-pointer items-center gap-2 rounded-lg border border-[#1E2D4A] bg-[#090F1C] px-3 py-2 text-xs text-[#CBD5E1]">
                <input
                  type="checkbox"
                  checked={includeAutoScanOrders}
                  onChange={(e) => setIncludeAutoScanOrders(e.target.checked)}
                  className="h-3.5 w-3.5 accent-[#3B82F6]"
                />
                <span>
                  Hiển thị cả đơn quét tự động dưới Min ({hiddenAutoScanCount})
                </span>
              </label>
            )}
            <span className="text-xs text-[#94A3B8]">
              Đang hiển thị:{' '}
              <strong className="wms-tabular text-[#F1F5F9]">{visibleOrders.length}</strong> đơn
            </span>
          </div>

          {/* Desktop Orders Table */}
          <div className="hidden overflow-x-clip rounded-xl border border-[#1E2D4A] bg-[#111B2E] md:block">
            <div ref={ordersTableRef} className="overflow-x-auto rounded-t-xl">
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
                  {visibleOrders.length === 0 ? (
                    <tr>
                      <td colSpan={9} className="px-4 py-10 text-center text-[#94A3B8]">
                        {ordersLoading
                          ? 'Đang tải danh sách đơn đặt hàng của bạn...'
                          : hiddenAutoScanCount > 0 && !includeAutoScanOrders
                            ? `Bạn chưa tạo đơn thủ công nào (${hiddenAutoScanCount} đơn quét tự động dưới Min đang được ẩn gọn — sang mục "Đơn đặt hàng vật tư" để xử lý tập trung).`
                            : 'Bạn chưa tạo đơn đặt hàng nào.'}
                      </td>
                    </tr>
                  ) : (
                    visibleOrders.map((order) => (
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
                            onClick={() => openEditOrderModal(order)}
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
            <HorizontalScrollBar
              scrollContainerRef={ordersTableRef}
              label="Trượt ngang danh sách đơn"
            />
          </div>
        </div>
      )}

      {/* ================================================================= */}
      {/* MODAL: CREATE / EDIT DAILY TASK                                   */}
      {/* ================================================================= */}
      <Modal
        open={Boolean(taskModalMode)}
        onClose={() => {
          setTaskModalMode(null);
          setEditingTask(null);
        }}
        title={
          taskModalMode === 'create'
            ? isAdmin
              ? 'Giao việc / Ghi nhận công việc nhân sự'
              : 'Ghi nhận công việc thực hiện trong ngày'
            : `Chỉnh sửa công việc #${editingTask?.task_id ?? ''}`
        }
        subtitle={
          isAdmin
            ? 'Ghi nhận hoặc điều chỉnh công việc, hạn hoàn thành và trạng thái khóa chốt.'
            : 'Vui lòng kiểm tra kỹ nội dung trước khi bấm Lưu — bản ghi sẽ tự động khóa chốt sau khi lưu.'
        }
        maxWidthClass="max-w-2xl"
      >
        <form onSubmit={handleSaveTask} className="space-y-3.5">
          <div className="grid gap-3 sm:grid-cols-2">
            <Input
              label="Ngày thực hiện *"
              type="date"
              value={formWorkDate}
              onChange={(e) => setFormWorkDate(e.target.value)}
              required
            />

            {isAdmin ? (
              <Select
                label="Nhân sự thực hiện *"
                value={formAssignedUserId}
                onChange={(e) => setFormAssignedUserId(e.target.value)}
                options={staffOptions.map((s) => ({
                  value: s.user_id,
                  label: `${s.full_name} (${s.username})`,
                }))}
              />
            ) : (
              <div className="space-y-1">
                <span className="block text-xs font-medium text-[#94A3B8]">Nhân sự thực hiện</span>
                <div className="flex h-9 items-center gap-2 rounded-lg border border-[#1E2D4A] bg-[#090F1C] px-3 text-xs text-[#F1F5F9]">
                  <Users className="h-3.5 w-3.5 text-[#3B82F6]" />
                  <span>{user?.full_name || user?.username}</span>
                </div>
              </div>
            )}
          </div>

          <Input
            label="Tiêu đề / Tên công việc *"
            value={formTitle}
            onChange={(e) => setFormTitle(e.target.value)}
            placeholder="vd: Kiểm kê tồn kho khu vực giá kệ H2, đối chiếu phiếu xuất xưởng BS..."
            required
          />

          <div className="grid gap-3 sm:grid-cols-3">
            <Select
              label="Phạm vi kho"
              value={formWarehouse}
              onChange={(e) => setFormWarehouse(e.target.value as WarehouseFilter)}
              options={[
                { value: 'ALL', label: 'Cả 2 kho (H1 & H2)' },
                { value: 'H1', label: 'Kho H1 (HTMV1)' },
                { value: 'H2', label: 'Kho H2 (HTMV2)' },
              ]}
            />
            <Select
              label="Phân xưởng liên quan"
              value={formWorkshop}
              onChange={(e) => setFormWorkshop(e.target.value)}
              options={WORKSHOP_OPTIONS}
            />
            <Input
              label="Hạn hoàn thành (Deadline)"
              type="datetime-local"
              value={formDeadline}
              onChange={(e) => setFormDeadline(e.target.value)}
            />
          </div>

          <Select
            label="Trạng thái thực hiện *"
            value={formStatus}
            onChange={(e) => setFormStatus(e.target.value as 'IN_PROGRESS' | 'COMPLETED')}
            options={[
              { value: 'IN_PROGRESS', label: 'Đang thực hiện' },
              { value: 'COMPLETED', label: 'Đã hoàn thành' },
            ]}
          />

          <div className="space-y-1">
            <label className="block text-xs font-medium text-[#94A3B8]">
              Chi tiết nội dung công việc
            </label>
            <textarea
              rows={3}
              value={formDescription}
              onChange={(e) => setFormDescription(e.target.value)}
              placeholder="Mô tả hạng mục vật tư, vị trí kiểm kê, đầu việc thực hiện..."
              className="w-full rounded-lg border border-[#1E2D4A] bg-[#090F1C] px-3 py-2 text-xs text-[#F1F5F9] placeholder-[#64748B] focus:border-[#3B82F6] focus:outline-none"
            />
          </div>

          <div className="space-y-1">
            <label className="block text-xs font-medium text-[#94A3B8]">
              Kết quả thực hiện / Ghi chú bàn giao
            </label>
            <textarea
              rows={2}
              value={formResultNote}
              onChange={(e) => setFormResultNote(e.target.value)}
              placeholder="Ghi rõ số lượng đã xử lý, vướng mắc hoặc kết quả bàn giao..."
              className="w-full rounded-lg border border-[#1E2D4A] bg-[#090F1C] px-3 py-2 text-xs text-[#F1F5F9] placeholder-[#64748B] focus:border-[#3B82F6] focus:outline-none"
            />
          </div>

          {isAdmin && taskModalMode === 'edit' && (
            <label className="flex cursor-pointer items-center gap-2 rounded-lg border border-[#A855F7]/35 bg-[#A855F7]/10 px-3 py-2 text-xs text-[#E9D5FF]">
              <input
                type="checkbox"
                checked={!formIsLocked}
                onChange={(e) => setFormIsLocked(!e.target.checked)}
                className="h-3.5 w-3.5 accent-[#A855F7]"
              />
              <span>
                Mở khóa tạm thời để nhân sự được phép tự cập nhật bổ sung vào đầu việc này
              </span>
            </label>
          )}

          {!isAdmin && (
            <div className="flex items-start gap-2 rounded-lg border border-[#F59E0B]/40 bg-[#F59E0B]/10 px-3 py-2 text-[11px] text-[#FCD34D]">
              <Lock className="mt-0.5 h-3.5 w-3.5 shrink-0" />
              <span>
                Sau khi bấm <strong>Lưu &amp; Chốt</strong>, công việc này sẽ tự động khóa. Bạn sẽ không thể tự chỉnh sửa lại (chỉ Quản trị viên có quyền mở khóa/sửa).
              </span>
            </div>
          )}

          <div className="flex justify-end gap-2 border-t border-[#1E2D4A] pt-3">
            <Button
              variant="secondary"
              onClick={() => {
                setTaskModalMode(null);
                setEditingTask(null);
              }}
            >
              Hủy
            </Button>
            <Button type="submit" loading={savingTask}>
              {taskModalMode === 'create' ? 'Lưu & Chốt công việc' : 'Lưu thay đổi'}
            </Button>
          </div>
        </form>
      </Modal>

      {/* ================================================================= */}
      {/* MODAL: EDIT ORDER                                                 */}
      {/* ================================================================= */}
      <Modal
        open={Boolean(editingOrder)}
        onClose={() => setEditingOrder(null)}
        title={
          editingOrder
            ? `Cập nhật đơn #${editingOrder.order_id} — ${editingOrder.ma_vat_tu}`
            : ''
        }
        maxWidthClass="max-w-lg"
      >
        {editingOrder && (
          <form onSubmit={handleSaveOrder} className="space-y-3">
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
                  Khi chuyển sang <strong>Đã nhận hàng</strong>, hệ thống tự động ghi{' '}
                  <strong>Ngày nhận</strong> và cộng tồn kho vào{' '}
                  <strong>Kho {editingOrder.kho_yeu_cau}</strong>.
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
              <Button type="submit" loading={savingOrder}>
                Lưu
              </Button>
            </div>
          </form>
        )}
      </Modal>

      {/* Modal Xác nhận xóa đầu việc (Chỉ Admin) */}
      <Modal
        open={Boolean(deleteTarget)}
        onClose={() => setDeleteTarget(null)}
        title="Xóa công việc hàng ngày"
        subtitle={deleteTarget ? `${deleteTarget.assigned_full_name} • ${deleteTarget.work_date}` : ''}
      >
        {deleteTarget && (
          <form onSubmit={handleConfirmDeleteTask} className="space-y-3">
            <div className="rounded-lg border border-[#EF4444]/40 bg-[#EF4444]/10 p-3 text-xs text-[#FECACA]">
              Bạn chắc chắn muốn xóa đầu việc <strong>“{deleteTarget.title}”</strong>? Thao tác này sẽ được ghi nhận vào <strong>Nhật ký thao tác</strong>.
            </div>
            <Input
              label="Lý do xóa (tùy chọn)"
              value={deleteReason}
              onChange={(e) => setDeleteReason(e.target.value)}
              placeholder="vd: Giao trùng đầu việc, nhập nhầm ngày..."
            />
            <div className="flex justify-end gap-2 pt-2">
              <Button variant="secondary" onClick={() => setDeleteTarget(null)}>
                Hủy
              </Button>
              <Button
                type="submit"
                variant="danger"
                loading={deletingTask}
                icon={<Trash2 className="h-3.5 w-3.5" />}
              >
                Xác nhận xóa
              </Button>
            </div>
          </form>
        )}
      </Modal>
    </div>
  );
}
