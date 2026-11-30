import { useEffect, useMemo, useRef, useState, type FormEvent } from 'react';
import { useSearchParams } from 'react-router-dom';
import {
  AlertTriangle,
  ArrowRight,
  Ban,
  CopyCheck,
  Database,
  GitMerge,
  History,
  Lock,
  RefreshCw,
  Search,
  Tag,
} from 'lucide-react';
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
  AuditLogDto,
  DuplicateMaterialQueueDto,
  ExistingMaterialSnapshot,
  PendingCodeMaterialDto,
  ResolveDuplicateGroupPayload,
} from '../types/wms';
import { formatDateTime, formatQty } from '../utils/format';

type ApprovalSubTab = 'duplicates' | 'pending-codes' | 'audit';
type ResolutionAction = ResolveDuplicateGroupPayload['resolution_action'];

interface ParsedPayload {
  ten_vat_tu: string | null;
  dac_diem_ky_thuat: string | null;
  nha_san_xuat: string | null;
  don_vi: string | null;
  ton_kho_h1: number | string | null;
  ton_kho_h2: number | string | null;
  min_qty: number | string | null;
  max_qty: number | string | null;
  tong_thiet_bi_su_dung: string | null;
  vi_tri: string | null;
}

interface DuplicateGroup {
  normalizedCode: string;
  rows: DuplicateMaterialQueueDto[];
  pendingRows: DuplicateMaterialQueueDto[];
  hasDuplicateInFile: boolean;
  hasConflictWithDb: boolean;
  existingMaterial: ExistingMaterialSnapshot | null;
  batchIds: number[];
}

function isAbortError(err: unknown): boolean {
  return err instanceof DOMException && err.name === 'AbortError';
}

function pickString(obj: Record<string, unknown>, keys: string[]): string | null {
  for (const key of keys) {
    const v = obj[key];
    if (typeof v === 'string' && v.trim()) return v.trim();
    if (typeof v === 'number' && Number.isFinite(v)) return String(v);
  }
  return null;
}

function pickNumeric(obj: Record<string, unknown>, keys: string[]): number | string | null {
  for (const key of keys) {
    const v = obj[key];
    if (typeof v === 'number' && Number.isFinite(v)) return v;
    if (typeof v === 'string' && v.trim() !== '') return v.trim();
  }
  return null;
}

function parseRawPayload(raw: string | Record<string, unknown> | null | undefined): ParsedPayload {
  let obj: Record<string, unknown> = {};
  if (raw && typeof raw === 'object') {
    obj = raw;
  } else if (typeof raw === 'string' && raw.trim()) {
    try {
      const parsed = JSON.parse(raw);
      if (parsed && typeof parsed === 'object') {
        obj = parsed as Record<string, unknown>;
      }
    } catch {
      obj = {};
    }
  }
  return {
    ten_vat_tu: pickString(obj, ['ten_vat_tu', 'TenVatTu', 'item_name', 'name']),
    dac_diem_ky_thuat: pickString(obj, ['dac_diem_ky_thuat', 'DacDiemKyThuat', 'spec']),
    nha_san_xuat: pickString(obj, ['nha_san_xuat', 'NhaSanXuat', 'manufacturer', 'nha_sx']),
    don_vi: pickString(obj, ['don_vi', 'DonVi', 'unit', 'dvt']),
    ton_kho_h1: pickNumeric(obj, ['ton_kho_h1', 'TonKhoH1', 'h1_stock']),
    ton_kho_h2: pickNumeric(obj, ['ton_kho_h2', 'TonKhoH2', 'h2_stock']),
    min_qty: pickNumeric(obj, ['min_qty', 'MinQty', 'min']),
    max_qty: pickNumeric(obj, ['max_qty', 'MaxQty', 'max']),
    tong_thiet_bi_su_dung: pickString(obj, ['tong_thiet_bi_su_dung', 'TongThietBiSuDung']),
    vi_tri: pickString(obj, ['vi_tri', 'h1_vi_tri', 'h2_vi_tri']),
  };
}

function normalizeTabParam(raw: string | null): ApprovalSubTab {
  if (raw === 'pending-codes' || raw === 'pending_codes') return 'pending-codes';
  if (raw === 'audit') return 'audit';
  return 'duplicates';
}

function formatOptionalQty(val: number | string | null | undefined): string {
  if (val === null || val === undefined || val === '') return '—';
  const num = Number(val);
  if (Number.isFinite(num)) return formatQty(num);
  return String(val);
}

const RESOLUTION_ACTIONS: {
  value: ResolutionAction;
  title: string;
  description: string;
  accent: string;
}[] = [
  {
    value: 'MERGE_SUM',
    title: 'Gộp & Cộng dồn tồn kho',
    description:
      'Gộp tất cả dòng chọn vào mã chuẩn, tự động cộng dồn tồn kho H1/H2 và số lượng phân bổ xưởng.',
    accent: 'border-[#10B981]/50 bg-[#10B981]/10',
  },
  {
    value: 'MERGE_OVERWRITE',
    title: 'Gộp & Ghi đè theo dòng chọn',
    description:
      'Chọn 1 dòng chuẩn để ghi đè thông tin định danh và tồn kho vào hệ thống; các dòng còn lại đánh dấu đã xử lý.',
    accent: 'border-[#3B82F6]/50 bg-[#3B82F6]/10',
  },
  {
    value: 'ASSIGN_NEW_CODE',
    title: 'Tách & Cấp mã mới',
    description:
      'Tách dòng đã chọn thành mã vật tư mới và đẩy độc lập vào danh mục vật tư.',
    accent: 'border-[#A855F7]/50 bg-[#A855F7]/10',
  },
  {
    value: 'IGNORE',
    title: 'Bỏ qua dòng này',
    description:
      'Đánh dấu đã bỏ qua, không thay đổi dữ liệu trong danh mục vật tư hay tồn kho hiện có.',
    accent: 'border-[#EF4444]/50 bg-[#EF4444]/10',
  },
];

function resolutionActionLabel(action: string | null | undefined): string {
  switch (action) {
    case 'MERGE_SUM':
      return 'Gộp & Cộng dồn tồn kho';
    case 'MERGE_OVERWRITE':
      return 'Gộp & Ghi đè theo dòng chọn';
    case 'ASSIGN_NEW_CODE':
      return 'Tách & Cấp mã mới';
    case 'IGNORE':
      return 'Bỏ qua dòng này';
    default:
      return action || '—';
  }
}

function dupStatusLabel(status: string): string {
  switch (status) {
    case 'PENDING':
      return 'Chờ xử lý';
    case 'RESOLVED':
      return 'Đã xử lý';
    case 'IGNORED':
      return 'Đã bỏ qua';
    default:
      return status;
  }
}

export function ApprovalsPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const { user, isManagerOrAdmin, refreshDashboardSummary } = useAuth();
  const { pushToast } = useToast();

  const canAssignPending =
    user?.role === 'ADMIN' || user?.role === 'MANAGER' || user?.role === 'STAFF';

  const [tab, setTab] = useState<ApprovalSubTab>(() =>
    normalizeTabParam(searchParams.get('tab')),
  );

  // Shared debounced search (250ms)
  const [searchText, setSearchText] = useState('');
  const [debouncedQ, setDebouncedQ] = useState('');
  const [reloadNonce, setReloadNonce] = useState(0);
  const [loading, setLoading] = useState(false);
  const pendingTableRef = useRef<HTMLDivElement>(null);
  const auditTableRef = useRef<HTMLDivElement>(null);

  // Tab 1: duplicate_material_queue state
  const [dupStatusFilter, setDupStatusFilter] = useState<string>('PENDING');
  const [conflictTypeFilter, setConflictTypeFilter] = useState<string>('ALL');
  const [duplicates, setDuplicates] = useState<DuplicateMaterialQueueDto[]>([]);
  const [dupTotal, setDupTotal] = useState(0);
  const [dupPendingCount, setDupPendingCount] = useState(0);

  // Tab 2: pending_code_materials state
  const [pendingStatusFilter, setPendingStatusFilter] = useState<string>('PENDING');
  const [issueTypeFilter, setIssueTypeFilter] = useState<string>('ALL');
  const [pendingCodes, setPendingCodes] = useState<PendingCodeMaterialDto[]>([]);
  const [pendingTotal, setPendingTotal] = useState(0);
  const [pendingActiveCount, setPendingActiveCount] = useState(0);
  const [movedToDupBanner, setMovedToDupBanner] = useState<string | null>(null);

  // Tab 3: audit_logs state
  const [actionFilter, setActionFilter] = useState('');
  const [audits, setAudits] = useState<AuditLogDto[]>([]);

  // Modal: Resolve Duplicate Group (ADMIN / MANAGER)
  const [resolveGroupTarget, setResolveGroupTarget] = useState<DuplicateGroup | null>(null);
  const [selectedQueueIds, setSelectedQueueIds] = useState<number[]>([]);
  const [resolutionAction, setResolutionAction] = useState<ResolutionAction>('MERGE_SUM');
  const [preferredQueueId, setPreferredQueueId] = useState<number | null>(null);
  const [targetMaVatTu, setTargetMaVatTu] = useState('');
  const [resolutionNote, setResolutionNote] = useState('');
  const [resolvingGroup, setResolvingGroup] = useState(false);

  // Modal: Assign Pending Code (ADMIN / MANAGER / STAFF)
  const [assignTarget, setAssignTarget] = useState<PendingCodeMaterialDto | null>(null);
  const [assignedMaVatTu, setAssignedMaVatTu] = useState('');
  const [assignNote, setAssignNote] = useState('');
  const [assigning, setAssigning] = useState(false);

  // Modal: Cancel Pending Code (ADMIN / MANAGER)
  const [cancelTarget, setCancelTarget] = useState<PendingCodeMaterialDto | null>(null);
  const [cancelNote, setCancelNote] = useState('');
  const [cancelling, setCancelling] = useState(false);

  // Sync tab when URL ?tab=... changes externally (e.g. clicking Dashboard KPI)
  useEffect(() => {
    const nextTab = normalizeTabParam(searchParams.get('tab'));
    setTab(nextTab);
  }, [searchParams]);

  // Debounce search query 250ms
  useEffect(() => {
    const timer = window.setTimeout(() => {
      setDebouncedQ(searchText.trim());
    }, 250);
    return () => window.clearTimeout(timer);
  }, [searchText]);

  const switchTab = (nextTab: ApprovalSubTab) => {
    setTab(nextTab);
    setSearchText('');
    setDebouncedQ('');
    setSearchParams({ tab: nextTab }, { replace: true });
  };

  // Load active tab data with AbortController
  useEffect(() => {
    const controller = new AbortController();
    let active = true;

    const fetchTabData = async () => {
      setLoading(true);
      try {
        if (tab === 'duplicates') {
          const res = await wmsApi.getDuplicates(
            {
              status: dupStatusFilter === 'ALL' ? undefined : dupStatusFilter,
              conflict_type: conflictTypeFilter === 'ALL' ? undefined : conflictTypeFilter,
              q: debouncedQ || undefined,
            },
            controller.signal,
          );
          if (!active || controller.signal.aborted) return;
          setDuplicates(res.items ?? []);
          setDupTotal(res.total ?? res.items?.length ?? 0);
          setDupPendingCount(res.pending_count ?? 0);
        } else if (tab === 'pending-codes') {
          const res = await wmsApi.getPendingCodes(
            {
              status: pendingStatusFilter === 'ALL' ? undefined : pendingStatusFilter,
              issue_type: issueTypeFilter === 'ALL' ? undefined : issueTypeFilter,
              q: debouncedQ || undefined,
            },
            controller.signal,
          );
          if (!active || controller.signal.aborted) return;
          setPendingCodes(res.items ?? []);
          setPendingTotal(res.total ?? res.items?.length ?? 0);
          setPendingActiveCount(res.pending_count ?? 0);
        } else {
          const res = await wmsApi.getAuditLogs({
            action: actionFilter.trim() || undefined,
            q: debouncedQ || undefined,
            page: 1,
            page_size: 100,
          });
          if (!active || controller.signal.aborted) return;
          setAudits(res.items ?? []);
        }
      } catch (err) {
        if (!active || controller.signal.aborted || isAbortError(err)) return;
        pushToast(
          'error',
          tab === 'duplicates'
            ? 'Không tải được hàng đợi xử lý mã trùng'
            : tab === 'pending-codes'
              ? 'Không tải được danh sách vật tư chờ gắn mã'
              : 'Không tải được nhật ký thao tác',
          err instanceof Error ? err.message : undefined,
        );
      } finally {
        if (active && !controller.signal.aborted) {
          setLoading(false);
        }
      }
    };

    void fetchTabData();
    return () => {
      active = false;
      controller.abort();
    };
  }, [
    tab,
    dupStatusFilter,
    conflictTypeFilter,
    pendingStatusFilter,
    issueTypeFilter,
    actionFilter,
    debouncedQ,
    reloadNonce,
    pushToast,
  ]);

  // Group duplicates by normalized_ma_vat_tu
  const duplicateGroups = useMemo<DuplicateGroup[]>(() => {
    const map = new Map<string, DuplicateMaterialQueueDto[]>();
    for (const row of duplicates) {
      const key = (row.normalized_ma_vat_tu || row.raw_ma_vat_tu || 'UNKNOWN').trim();
      const bucket = map.get(key);
      if (bucket) {
        bucket.push(row);
      } else {
        map.set(key, [row]);
      }
    }

    const groups: DuplicateGroup[] = [];
    map.forEach((rows, normalizedCode) => {
      const pendingRows = rows.filter((r) => r.resolution_status === 'PENDING');
      const hasDuplicateInFile = rows.some((r) => r.conflict_type === 'DUPLICATE_IN_FILE');
      const hasConflictWithDb = rows.some((r) => r.conflict_type === 'CONFLICT_WITH_DB');
      const existingMaterial = rows.find((r) => r.existing_material)?.existing_material ?? null;
      const batchIds = Array.from(new Set(rows.map((r) => r.batch_id)));
      groups.push({
        normalizedCode,
        rows,
        pendingRows,
        hasDuplicateInFile,
        hasConflictWithDb,
        existingMaterial,
        batchIds,
      });
    });

    return groups;
  }, [duplicates]);

  const openResolveGroupModal = (group: DuplicateGroup) => {
    const pendingIds = group.pendingRows.map((r) => r.queue_id);
    setResolveGroupTarget(group);
    setSelectedQueueIds(pendingIds);
    setResolutionAction(group.hasConflictWithDb && !group.hasDuplicateInFile ? 'MERGE_OVERWRITE' : 'MERGE_SUM');
    setPreferredQueueId(pendingIds[0] ?? null);
    setTargetMaVatTu('');
    setResolutionNote('');
  };

  const toggleQueueSelection = (queueId: number) => {
    setSelectedQueueIds((prev) => {
      const next = prev.includes(queueId)
        ? prev.filter((id) => id !== queueId)
        : [...prev, queueId];
      if (preferredQueueId && !next.includes(preferredQueueId)) {
        setPreferredQueueId(next[0] ?? null);
      } else if (!preferredQueueId && next.length > 0) {
        setPreferredQueueId(next[0]);
      }
      return next;
    });
  };

  const handleResolveGroupSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!resolveGroupTarget || selectedQueueIds.length === 0) return;
    if (resolutionAction === 'ASSIGN_NEW_CODE' && !targetMaVatTu.trim()) return;
    if (resolutionAction === 'MERGE_OVERWRITE' && !preferredQueueId) return;

    setResolvingGroup(true);
    try {
      const payload: ResolveDuplicateGroupPayload = {
        queue_ids: selectedQueueIds,
        resolution_action: resolutionAction,
        resolution_note: resolutionNote.trim() || undefined,
      };
      if (resolutionAction === 'ASSIGN_NEW_CODE') {
        payload.target_ma_vat_tu = targetMaVatTu.trim();
      }
      if (
        (resolutionAction === 'MERGE_OVERWRITE' || resolutionAction === 'MERGE_SUM') &&
        preferredQueueId
      ) {
        payload.preferred_queue_id = preferredQueueId;
      }

      await wmsApi.resolveDuplicateGroup(payload);
      pushToast(
        resolutionAction === 'IGNORE' ? 'warning' : 'success',
        `Đã xử lý nhóm mã ${resolveGroupTarget.normalizedCode} (${selectedQueueIds.length} dòng) → ${resolutionActionLabel(resolutionAction)}`,
      );
      setResolveGroupTarget(null);
      setReloadNonce((n) => n + 1);
      await refreshDashboardSummary();
    } catch (err) {
      pushToast(
        'error',
        'Xử lý gộp nhóm mã trùng thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setResolvingGroup(false);
    }
  };

  const openAssignModal = (row: PendingCodeMaterialDto) => {
    setAssignTarget(row);
    setAssignedMaVatTu('');
    setAssignNote('');
  };

  const handleAssignPendingSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!assignTarget || !assignedMaVatTu.trim()) return;
    setAssigning(true);
    try {
      const code = assignedMaVatTu.trim();
      const res = await wmsApi.assignPendingCode(assignTarget.pending_id, {
        assigned_ma_vat_tu: code,
        note: assignNote.trim() || undefined,
      });

      if (res?.status === 'MOVED_TO_DUPLICATE') {
        setMovedToDupBanner(
          `Phiếu #${assignTarget.pending_id} (Dòng Excel ${assignTarget.source_row_number}) sau khi gắn mã "${code}" phát hiện khác thông tin hiện có trong kho — hệ thống đã tự động chuyển sang mục "Xử lý mã trùng" để Quản lý đối soát & gộp!`,
        );
        pushToast(
          'warning',
          `Mã ${code} đã tự chuyển sang mục Xử lý mã trùng để Quản lý gộp!`,
          'Vật tư trùng mã nhưng khác thông tin với bản ghi đang có trong kho.',
        );
      } else {
        setMovedToDupBanner(null);
        pushToast(
          'success',
          `Đã gắn mã ${code} & đẩy vào kho thành công!`,
          `Phiếu #${assignTarget.pending_id} • Dòng Excel ${assignTarget.source_row_number}`,
        );
      }

      setAssignTarget(null);
      setReloadNonce((n) => n + 1);
      await refreshDashboardSummary();
    } catch (err) {
      pushToast(
        'error',
        'Gắn mã vật tư thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setAssigning(false);
    }
  };

  const handleCancelPendingSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!cancelTarget) return;
    setCancelling(true);
    try {
      await wmsApi.cancelPendingCode(cancelTarget.pending_id, cancelNote.trim() || undefined);
      pushToast(
        'warning',
        `Đã hủy vật tư chờ gắn mã #${cancelTarget.pending_id} (Dòng R${cancelTarget.source_row_number})`,
      );
      setCancelTarget(null);
      setCancelNote('');
      setReloadNonce((n) => n + 1);
      await refreshDashboardSummary();
    } catch (err) {
      pushToast(
        'error',
        'Không thể hủy dòng chờ gắn mã',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setCancelling(false);
    }
  };

  const dupStatusVariant = (status: string): BadgeVariant => {
    switch (status) {
      case 'RESOLVED':
        return 'success';
      case 'IGNORED':
        return 'neutral';
      case 'PENDING':
        return 'warning';
      default:
        return 'neutral';
    }
  };

  const pendingStatusVariant = (status: string): BadgeVariant => {
    switch (status) {
      case 'ASSIGNED_TO_DB':
        return 'success';
      case 'MOVED_TO_DUPLICATE':
        return 'purple';
      case 'CANCELLED':
        return 'neutral';
      case 'PENDING':
        return 'warning';
      default:
        return 'neutral';
    }
  };

  const pendingStatusLabel = (status: string): string => {
    switch (status) {
      case 'PENDING':
        return 'Chờ xử lý';
      case 'ASSIGNED_TO_DB':
        return 'Đã đẩy vào kho';
      case 'MOVED_TO_DUPLICATE':
        return 'Chuyển xử lý trùng';
      case 'CANCELLED':
        return 'Đã hủy';
      default:
        return status;
    }
  };

  const issueTypeBadge = (issueType: PendingCodeMaterialDto['issue_type']) => {
    switch (issueType) {
      case 'PLACEHOLDER_CODE':
        return <Badge variant="warning">Mã mới / Chờ cấp</Badge>;
      case 'EMPTY_CODE':
        return <Badge variant="danger">Ô mã trống</Badge>;
      case 'AMBIGUOUS_CODE':
        return <Badge variant="purple">Mã chưa rõ ràng</Badge>;
      default:
        return <Badge variant="neutral">{issueType}</Badge>;
    }
  };

  const renderJsonBlock = (data: unknown, colorClass: string) => {
    if (data === null || data === undefined || data === '') {
      return <span className="text-[#64748B]">—</span>;
    }
    const text = typeof data === 'string' ? data : JSON.stringify(data, null, 2);
    return (
      <pre
        className={`max-h-40 max-w-xs overflow-auto rounded bg-[#090F1C] p-2 font-mono text-[10px] ${colorClass}`}
      >
        {text}
      </pre>
    );
  };

  const assignTargetParsed = useMemo(
    () => (assignTarget ? parseRawPayload(assignTarget.raw_payload_json) : null),
    [assignTarget],
  );

  return (
    <div className="min-w-0 space-y-4">
      {/* Page Header */}
      <div className="flex min-w-0 flex-wrap items-start justify-between gap-3">
        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-2">
            <h1 className="text-xl font-bold text-[#F1F5F9]">
              Xử lý mã trùng, Gắn mã &amp; Nhật ký
            </h1>
          </div>
          <p className="mt-0.5 text-xs text-[#94A3B8]">
            Gộp các dòng vật tư trùng khi nhập Excel, gắn mã chính thức cho vật tư mới và theo dõi lịch sử thao tác.
          </p>
        </div>

        <div className="flex shrink-0 flex-wrap items-center gap-2">
          {tab === 'duplicates' && !isManagerOrAdmin && (
            <Badge variant="warning">
              <Lock className="h-3 w-3" />
              Chỉ Quản lý / Quản trị viên được gộp mã trùng
            </Badge>
          )}
          {tab === 'pending-codes' && !canAssignPending && (
            <Badge variant="warning">
              <Lock className="h-3 w-3" />
              Chỉ Nhân viên kho / Quản lý / Quản trị viên được gắn mã mới
            </Badge>
          )}
        </div>
      </div>

      {/* 3 Sub-Tabs Switcher */}
      <div className="flex min-w-0 flex-wrap items-center justify-between gap-2 border-b border-[#1E2D4A] pb-3">
        <div className="flex min-w-0 flex-wrap items-center gap-2">
          <Button
            size="sm"
            variant={tab === 'duplicates' ? 'primary' : 'secondary'}
            onClick={() => switchTab('duplicates')}
            icon={<CopyCheck className="h-3.5 w-3.5" />}
          >
            1. Xử lý mã trùng
            {dupPendingCount > 0 && (
              <span className="ml-1 rounded bg-[#090F1C]/60 px-1.5 py-0.5 font-mono text-[10px] text-[#F59E0B]">
                {dupPendingCount.toLocaleString('en-US')}
              </span>
            )}
          </Button>
          <Button
            size="sm"
            variant={tab === 'pending-codes' ? 'primary' : 'secondary'}
            onClick={() => switchTab('pending-codes')}
            icon={<Tag className="h-3.5 w-3.5" />}
          >
            2. Vật tư chờ gắn mã
            {pendingActiveCount > 0 && (
              <span className="ml-1 rounded bg-[#090F1C]/60 px-1.5 py-0.5 font-mono text-[10px] text-[#F59E0B]">
                {pendingActiveCount.toLocaleString('en-US')}
              </span>
            )}
          </Button>
          <Button
            size="sm"
            variant={tab === 'audit' ? 'primary' : 'secondary'}
            onClick={() => switchTab('audit')}
            icon={<History className="h-3.5 w-3.5" />}
          >
            3. Nhật ký thao tác
          </Button>
        </div>

        <Button
          size="sm"
          variant="ghost"
          className="shrink-0"
          loading={loading}
          onClick={() => setReloadNonce((n) => n + 1)}
          icon={<RefreshCw className="h-3.5 w-3.5" />}
        >
          Làm mới
        </Button>
      </div>

      {/* Filter Bar */}
      <div className="grid min-w-0 gap-3 rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3.5 md:grid-cols-12">
        <div className="min-w-0 md:col-span-5">
          <form
            onSubmit={(e) => {
              e.preventDefault();
              setDebouncedQ(searchText.trim());
            }}
            className="flex min-w-0 gap-2"
          >
            <div className="min-w-0 flex-1">
              <Input
                value={searchText}
                onChange={(e) => setSearchText(e.target.value)}
                leftIcon={<Search className="h-3.5 w-3.5" />}
                placeholder={
                  tab === 'duplicates'
                    ? 'Tìm theo Mã VT, Tên vật tư, Nhà sản xuất...'
                    : tab === 'pending-codes'
                      ? 'Tìm theo mã tạm, Tên vật tư, ghi chú...'
                      : 'Tìm theo người thao tác, đối tượng, lý do...'
                }
              />
            </div>
            <Button type="submit" variant="secondary" className="shrink-0">
              Lọc
            </Button>
          </form>
        </div>

        {tab === 'duplicates' && (
          <>
            <div className="min-w-0 md:col-span-3">
              <Select
                value={dupStatusFilter}
                onChange={(e) => setDupStatusFilter(e.target.value)}
                options={[
                  { value: 'PENDING', label: 'Trạng thái: Chờ xử lý' },
                  { value: 'RESOLVED', label: 'Trạng thái: Đã xử lý' },
                  { value: 'IGNORED', label: 'Trạng thái: Đã bỏ qua' },
                  { value: 'ALL', label: 'Trạng thái: Tất cả' },
                ]}
              />
            </div>
            <div className="min-w-0 md:col-span-4">
              <Select
                value={conflictTypeFilter}
                onChange={(e) => setConflictTypeFilter(e.target.value)}
                options={[
                  { value: 'ALL', label: 'Loại xung đột: Tất cả' },
                  { value: 'DUPLICATE_IN_FILE', label: 'Trùng trong file' },
                  { value: 'CONFLICT_WITH_DB', label: 'Khác thông tin hiện có' },
                ]}
              />
            </div>
          </>
        )}

        {tab === 'pending-codes' && (
          <>
            <div className="min-w-0 md:col-span-3">
              <Select
                value={pendingStatusFilter}
                onChange={(e) => setPendingStatusFilter(e.target.value)}
                options={[
                  { value: 'PENDING', label: 'Trạng thái: Chờ xử lý' },
                  { value: 'ASSIGNED_TO_DB', label: 'Trạng thái: Đã đẩy vào kho' },
                  { value: 'MOVED_TO_DUPLICATE', label: 'Trạng thái: Chuyển xử lý trùng' },
                  { value: 'CANCELLED', label: 'Trạng thái: Đã hủy' },
                  { value: 'ALL', label: 'Trạng thái: Tất cả' },
                ]}
              />
            </div>
            <div className="min-w-0 md:col-span-4">
              <Select
                value={issueTypeFilter}
                onChange={(e) => setIssueTypeFilter(e.target.value)}
                options={[
                  { value: 'ALL', label: 'Loại lỗi: Tất cả' },
                  { value: 'PLACEHOLDER_CODE', label: 'Mã mới / Chờ cấp' },
                  { value: 'EMPTY_CODE', label: 'Ô mã trống' },
                  { value: 'AMBIGUOUS_CODE', label: 'Mã chưa rõ ràng' },
                ]}
              />
            </div>
          </>
        )}

        {tab === 'audit' && (
          <div className="min-w-0 md:col-span-4">
            <Input
              value={actionFilter}
              onChange={(e) => setActionFilter(e.target.value)}
              placeholder="Lọc theo loại hành động..."
            />
          </div>
        )}
      </div>

      {/* ===================================================================== */}
      {/* SUB-TAB 1: DUPLICATE MATERIAL QUEUE                                   */}
      {/* ===================================================================== */}
      {tab === 'duplicates' && (
        <div className="min-w-0 space-y-3.5">
          {/* Summary strip */}
          <div className="flex min-w-0 flex-wrap items-center justify-between gap-2 rounded-xl border border-[#1E2D4A] bg-[#090F1C] px-4 py-2.5 text-xs text-[#94A3B8]">
            <div className="flex min-w-0 flex-wrap items-center gap-3">
              <span>
                Đang hiển thị{' '}
                <strong className="wms-tabular text-[#F1F5F9]">
                  {duplicateGroups.length.toLocaleString('en-US')}
                </strong>{' '}
                nhóm mã vật tư ({duplicates.length.toLocaleString('en-US')} /{' '}
                {dupTotal.toLocaleString('en-US')} dòng)
              </span>
              <Badge variant={dupPendingCount > 0 ? 'warning' : 'success'}>
                Chờ xử lý toàn hệ thống: {dupPendingCount.toLocaleString('en-US')} dòng
              </Badge>
            </div>
            <span className="min-w-0 text-[11px] text-[#64748B]">
              Gom nhóm theo mã vật tư chuẩn • Quyền duyệt: Quản lý / Quản trị viên
            </span>
          </div>

          {loading ? (
            <div className="rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-10 text-center text-xs text-[#94A3B8]">
              Đang tải danh sách vật tư trùng mã...
            </div>
          ) : duplicateGroups.length === 0 ? (
            <div className="rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-10 text-center text-xs text-[#94A3B8]">
              Không có nhóm mã trùng nào khớp bộ lọc hiện tại.
            </div>
          ) : (
            duplicateGroups.map((group) => {
              const firstParsed = parseRawPayload(group.rows[0]?.raw_payload_json);
              const existing = group.existingMaterial;
              return (
                <div
                  key={group.normalizedCode}
                  className="overflow-hidden rounded-xl border border-[#1E2D4A] bg-[#111B2E] shadow-card"
                >
                  {/* Group Card Header */}
                  <div className="flex min-w-0 flex-wrap items-center justify-between gap-3 border-b border-[#1E2D4A] bg-[#090F1C] px-4 py-3">
                    <div className="flex min-w-0 flex-wrap items-center gap-2">
                      <CodeCell rawCode={group.normalizedCode} />
                      <Badge variant="info">{group.rows.length} dòng</Badge>
                      {group.hasDuplicateInFile && (
                        <Badge variant="warning" className="border-[#EF4444]/40 text-[#F59E0B]">
                          <AlertTriangle className="h-3 w-3 text-[#EF4444]" />
                          Trùng trong file
                        </Badge>
                      )}
                      {group.hasConflictWithDb && (
                        <Badge variant="purple">
                          <Database className="h-3 w-3" />
                          Khác thông tin hiện có
                        </Badge>
                      )}
                      <span className="font-mono text-[11px] text-[#64748B]">
                        Đợt nhập: {group.batchIds.map((id) => `#${id}`).join(', ')}
                      </span>
                    </div>

                    <div className="flex shrink-0 items-center gap-2">
                      {group.pendingRows.length > 0 ? (
                        isManagerOrAdmin ? (
                          <Button
                            size="sm"
                            onClick={() => openResolveGroupModal(group)}
                            icon={<GitMerge className="h-3.5 w-3.5" />}
                          >
                            Xử lý gộp nhóm này ({group.pendingRows.length})
                          </Button>
                        ) : (
                          <Badge variant="neutral">
                            <Lock className="h-3 w-3" />
                            Chờ Quản lý duyệt ({group.pendingRows.length})
                          </Badge>
                        )
                      ) : (
                        <Badge variant="success">Đã xử lý toàn bộ nhóm</Badge>
                      )}
                    </div>
                  </div>

                  {/* Side-by-side comparison box for conflict with existing */}
                  {group.hasConflictWithDb && existing && (
                    <div className="border-b border-[#1E2D4A] bg-[#A855F7]/5 px-4 py-3">
                      <p className="mb-2 flex items-center gap-1.5 text-[11px] font-semibold uppercase tracking-wide text-[#C084FC]">
                        <Database className="h-3.5 w-3.5" />
                        So sánh song song với vật tư hiện có trong kho
                      </p>
                      <div className="grid gap-3 md:grid-cols-2">
                        <div className="rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-3 text-xs">
                          <div className="mb-1.5 flex items-center justify-between gap-2">
                            <span className="font-semibold text-[#10B981]">
                              Thông tin hiện tại trong kho
                            </span>
                            <span className="font-mono text-[11px] text-[#3B82F6]">
                              {existing.ma_vat_tu}
                            </span>
                          </div>
                          <div className="grid grid-cols-2 gap-x-3 gap-y-1 text-[11px]">
                            <div className="col-span-2">
                              <span className="text-[#64748B]">Tên VT:</span>{' '}
                              <span className="font-medium text-[#F1F5F9]">
                                {existing.ten_vat_tu || '—'}
                              </span>
                            </div>
                            <div>
                              <span className="text-[#64748B]">Đơn vị:</span>{' '}
                              <span className="text-[#F1F5F9]">{existing.don_vi || '—'}</span>
                            </div>
                            <div>
                              <span className="text-[#64748B]">Nhà SX:</span>{' '}
                              <span className="text-[#F1F5F9]">
                                {existing.nha_san_xuat || '—'}
                              </span>
                            </div>
                          </div>
                        </div>

                        <div className="rounded-lg border border-[#A855F7]/35 bg-[#090F1C] p-3 text-xs">
                          <div className="mb-1.5 flex items-center justify-between gap-2">
                            <span className="font-semibold text-[#C084FC]">
                              Dữ liệu Excel tải lên (Dòng {group.rows[0]?.source_row_number})
                            </span>
                            <span className="font-mono text-[11px] text-[#F59E0B]">
                              {group.rows[0]?.raw_ma_vat_tu}
                            </span>
                          </div>
                          <div className="grid grid-cols-2 gap-x-3 gap-y-1 text-[11px]">
                            <div className="col-span-2">
                              <span className="text-[#64748B]">Tên VT:</span>{' '}
                              <span
                                className={
                                  firstParsed.ten_vat_tu &&
                                  firstParsed.ten_vat_tu.trim().toLowerCase() !==
                                    (existing.ten_vat_tu ?? '').trim().toLowerCase()
                                    ? 'rounded bg-[#F59E0B]/20 px-1 font-semibold text-[#F59E0B]'
                                    : 'font-medium text-[#F1F5F9]'
                                }
                              >
                                {firstParsed.ten_vat_tu || '—'}
                              </span>
                            </div>
                            <div>
                              <span className="text-[#64748B]">Đơn vị:</span>{' '}
                              <span
                                className={
                                  firstParsed.don_vi &&
                                  firstParsed.don_vi.trim().toLowerCase() !==
                                    (existing.don_vi ?? '').trim().toLowerCase()
                                    ? 'rounded bg-[#F59E0B]/20 px-1 font-semibold text-[#F59E0B]'
                                    : 'text-[#F1F5F9]'
                                }
                              >
                                {firstParsed.don_vi || '—'}
                              </span>
                            </div>
                            <div>
                              <span className="text-[#64748B]">Nhà SX:</span>{' '}
                              <span
                                className={
                                  (firstParsed.nha_san_xuat ?? '').trim().toLowerCase() !==
                                  (existing.nha_san_xuat ?? '').trim().toLowerCase()
                                    ? 'rounded bg-[#F59E0B]/20 px-1 font-semibold text-[#F59E0B]'
                                    : 'text-[#F1F5F9]'
                                }
                              >
                                {firstParsed.nha_san_xuat || '—'}
                              </span>
                            </div>
                          </div>
                        </div>
                      </div>
                    </div>
                  )}

                  {/* Group Rows Table */}
                  <div className="overflow-x-auto">
                    <table className="w-full text-left text-xs">
                      <thead className="border-b border-[#1E2D4A] bg-[#0C1426] text-[10px] uppercase text-[#94A3B8]">
                        <tr>
                          <th className="px-3.5 py-2">Mã phiếu / Dòng</th>
                          <th className="px-3.5 py-2">Mã gốc Excel</th>
                          <th className="px-3.5 py-2">Tên vật tư</th>
                          <th className="px-3.5 py-2">ĐVT</th>
                          <th className="px-3.5 py-2">Nhà SX</th>
                          <th className="px-3.5 py-2 text-right">Tồn H1</th>
                          <th className="px-3.5 py-2 text-right">Tồn H2</th>
                          <th className="px-3.5 py-2 text-right">Min / Max</th>
                          <th className="px-3.5 py-2">Trạng thái &amp; Kết quả</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-[#1E2D4A]/60">
                        {group.rows.map((row) => {
                          const p = parseRawPayload(row.raw_payload_json);
                          const nameDiffers =
                            existing &&
                            p.ten_vat_tu &&
                            p.ten_vat_tu.trim().toLowerCase() !==
                              (existing.ten_vat_tu ?? '').trim().toLowerCase();
                          return (
                            <tr key={row.queue_id} className="hover:bg-[#16223A]/70">
                              <td className="wms-tabular whitespace-nowrap px-3.5 py-2.5">
                                <span className="font-mono text-[#64748B]">#{row.queue_id}</span>
                                <span className="ml-1.5 rounded bg-[#090F1C] px-1.5 py-0.5 font-mono text-[10px] text-[#3B82F6]">
                                  R{row.source_row_number}
                                </span>
                              </td>
                              <td className="px-3.5 py-2.5 font-mono text-[11px] text-[#F1F5F9]">
                                {row.raw_ma_vat_tu}
                              </td>
                              <td className="max-w-[240px] px-3.5 py-2.5">
                                <p
                                  className={`truncate font-medium ${
                                    nameDiffers ? 'text-[#F59E0B]' : 'text-[#F1F5F9]'
                                  }`}
                                  title={p.ten_vat_tu ?? ''}
                                >
                                  {p.ten_vat_tu || '—'}
                                </p>
                                {p.dac_diem_ky_thuat && (
                                  <p
                                    className="truncate text-[10px] text-[#64748B]"
                                    title={p.dac_diem_ky_thuat}
                                  >
                                    {p.dac_diem_ky_thuat}
                                  </p>
                                )}
                              </td>
                              <td className="px-3.5 py-2.5 text-[#CBD5E1]">{p.don_vi || '—'}</td>
                              <td className="max-w-[130px] truncate px-3.5 py-2.5 text-[#94A3B8]">
                                {p.nha_san_xuat || '—'}
                              </td>
                              <td className="wms-tabular px-3.5 py-2.5 text-right font-semibold text-[#3B82F6]">
                                {formatOptionalQty(p.ton_kho_h1)}
                              </td>
                              <td className="wms-tabular px-3.5 py-2.5 text-right font-semibold text-[#14B8A6]">
                                {formatOptionalQty(p.ton_kho_h2)}
                              </td>
                              <td className="wms-tabular whitespace-nowrap px-3.5 py-2.5 text-right text-[#F59E0B]">
                                {formatOptionalQty(p.min_qty)} / {formatOptionalQty(p.max_qty)}
                              </td>
                              <td className="px-3.5 py-2.5">
                                <div className="flex flex-wrap items-center gap-1">
                                  <Badge variant={dupStatusVariant(row.resolution_status)}>
                                    {dupStatusLabel(row.resolution_status)}
                                  </Badge>
                                  {row.resolution_action && (
                                    <Badge variant="info">
                                      {resolutionActionLabel(row.resolution_action)}
                                    </Badge>
                                  )}
                                  {row.target_ma_vat_tu && (
                                    <span className="font-mono text-[10px] text-[#10B981]">
                                      → {row.target_ma_vat_tu}
                                    </span>
                                  )}
                                </div>
                                {row.resolution_note && (
                                  <p
                                    className="mt-0.5 max-w-[200px] truncate text-[10px] text-[#94A3B8]"
                                    title={row.resolution_note}
                                  >
                                    Ghi chú: {row.resolution_note}
                                  </p>
                                )}
                                {row.resolved_by && (
                                  <p className="text-[10px] text-[#64748B]">
                                    {row.resolved_by} • {formatDateTime(row.resolved_at)}
                                  </p>
                                )}
                              </td>
                            </tr>
                          );
                        })}
                      </tbody>
                    </table>
                  </div>
                </div>
              );
            })
          )}
        </div>
      )}

      {/* ===================================================================== */}
      {/* SUB-TAB 2: PENDING CODE MATERIALS (pending_code_materials)            */}
      {/* ===================================================================== */}
      {tab === 'pending-codes' && (
        <div className="space-y-3">
          {movedToDupBanner && (
            <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-[#A855F7]/50 bg-[#A855F7]/15 p-3.5 text-xs text-[#E9D5FF]">
              <div className="flex items-start gap-2">
                <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0 text-[#C084FC]" />
                <span>{movedToDupBanner}</span>
              </div>
              <Button
                size="sm"
                variant="secondary"
                onClick={() => {
                  setMovedToDupBanner(null);
                  switchTab('duplicates');
                }}
                icon={<ArrowRight className="h-3.5 w-3.5" />}
              >
                Mở tab Xử lý mã trùng
              </Button>
            </div>
          )}

          {/* Summary Strip */}
          <div className="flex min-w-0 flex-wrap items-center justify-between gap-2 rounded-xl border border-[#1E2D4A] bg-[#090F1C] px-4 py-2.5 text-xs text-[#94A3B8]">
            <div className="flex min-w-0 flex-wrap items-center gap-3">
              <span>
                Đang hiển thị{' '}
                <strong className="wms-tabular text-[#F1F5F9]">
                  {pendingCodes.length.toLocaleString('en-US')}
                </strong>{' '}
                / {pendingTotal.toLocaleString('en-US')} vật tư chờ gắn mã
              </span>
              <Badge variant={pendingActiveCount > 0 ? 'warning' : 'success'}>
                Đang chờ gắn mã: {pendingActiveCount.toLocaleString('en-US')}
              </Badge>
            </div>
            <span className="min-w-0 text-[11px] text-[#64748B]">
              Nhân viên kho, Quản lý &amp; Quản trị viên được gắn mã và đẩy vào kho
            </span>
          </div>

          {/* Desktop Table */}
          <div className="hidden overflow-x-clip rounded-xl border border-[#1E2D4A] bg-[#111B2E] md:block">
            <div ref={pendingTableRef} className="overflow-x-auto rounded-t-xl">
              <table className="w-full text-left text-xs">
              <thead className="border-b border-[#1E2D4A] bg-[#090F1C] text-[11px] uppercase text-[#94A3B8]">
                <tr>
                  <th className="px-3.5 py-3">ID / Dòng Excel</th>
                  <th className="px-3.5 py-3">Mã gốc Excel</th>
                  <th className="px-3.5 py-3">Loại lỗi</th>
                  <th className="px-3.5 py-3">Tên vật tư / ĐVT</th>
                  <th className="px-3.5 py-3 text-right">Tồn H1</th>
                  <th className="px-3.5 py-3 text-right">Tồn H2</th>
                  <th className="px-3.5 py-3">Trạng thái</th>
                  <th className="px-3.5 py-3 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#1E2D4A]/60">
                {pendingCodes.length === 0 ? (
                  <tr>
                    <td colSpan={8} className="px-4 py-10 text-center text-[#94A3B8]">
                      {loading
                        ? 'Đang tải danh sách vật tư chờ gắn mã...'
                        : 'Không có vật tư chờ gắn mã nào khớp bộ lọc.'}
                    </td>
                  </tr>
                ) : (
                  pendingCodes.map((row) => {
                    const p = parseRawPayload(row.raw_payload_json);
                    const hasRawCode = Boolean(row.raw_ma_vat_tu && row.raw_ma_vat_tu.trim());
                    return (
                      <tr key={row.pending_id} className="hover:bg-[#16223A]">
                        <td className="wms-tabular whitespace-nowrap px-3.5 py-2.5">
                          <span className="font-mono text-[#64748B]">#{row.pending_id}</span>
                          <div className="mt-0.5 flex items-center gap-1.5">
                            <span className="rounded bg-[#090F1C] px-1.5 py-0.5 font-mono text-[10px] text-[#3B82F6]">
                              Dòng R{row.source_row_number}
                            </span>
                            <span className="font-mono text-[10px] text-[#64748B]">
                              B#{row.batch_id}
                            </span>
                          </div>
                        </td>
                        <td className="max-w-[200px] px-3.5 py-2.5">
                          {hasRawCode ? (
                            <span
                              className="inline-block max-w-[190px] truncate rounded border border-[#F59E0B]/35 bg-[#F59E0B]/10 px-2 py-0.5 font-mono text-[11px] font-medium text-[#F59E0B]"
                              title={row.raw_ma_vat_tu ?? ''}
                            >
                              {row.raw_ma_vat_tu}
                            </span>
                          ) : (
                            <span className="inline-block rounded border border-[#EF4444]/35 bg-[#EF4444]/10 px-2 py-0.5 font-mono text-[11px] italic text-[#EF4444]">
                              (Trống)
                            </span>
                          )}
                        </td>
                        <td className="px-3.5 py-2.5">{issueTypeBadge(row.issue_type)}</td>
                        <td className="max-w-[240px] px-3.5 py-2.5">
                          <p
                            className="truncate font-medium text-[#F1F5F9]"
                            title={p.ten_vat_tu ?? ''}
                          >
                            {p.ten_vat_tu || '—'}
                          </p>
                          <p className="truncate text-[11px] text-[#94A3B8]">
                            ĐVT: {p.don_vi || '—'}
                            {p.nha_san_xuat ? ` • ${p.nha_san_xuat}` : ''}
                          </p>
                        </td>
                        <td className="wms-tabular px-3.5 py-2.5 text-right font-semibold text-[#3B82F6]">
                          {formatOptionalQty(p.ton_kho_h1)}
                        </td>
                        <td className="wms-tabular px-3.5 py-2.5 text-right font-semibold text-[#14B8A6]">
                          {formatOptionalQty(p.ton_kho_h2)}
                        </td>
                        <td className="px-3.5 py-2.5">
                          <Badge variant={pendingStatusVariant(row.status)}>
                            {pendingStatusLabel(row.status)}
                          </Badge>
                          {row.assigned_ma_vat_tu && (
                            <p className="mt-1 font-mono text-[11px] font-semibold text-[#10B981]">
                              → {row.assigned_ma_vat_tu}
                            </p>
                          )}
                          {row.note && (
                            <p
                              className="mt-0.5 max-w-[180px] truncate text-[10px] text-[#94A3B8]"
                              title={row.note}
                            >
                              {row.note}
                            </p>
                          )}
                        </td>
                        <td className="px-3.5 py-2.5 text-right">
                          {row.status === 'PENDING' ? (
                            <div className="inline-flex flex-wrap justify-end gap-1.5">
                              {canAssignPending ? (
                                <Button
                                  size="sm"
                                  onClick={() => openAssignModal(row)}
                                  icon={<Tag className="h-3 w-3" />}
                                >
                                  Gắn mã &amp; Đẩy vào kho
                                </Button>
                              ) : (
                                <Badge variant="neutral">
                                  <Lock className="h-3 w-3" />
                                  Chỉ xem
                                </Badge>
                              )}
                              {isManagerOrAdmin && (
                                <Button
                                  size="sm"
                                  variant="danger"
                                  onClick={() => {
                                    setCancelTarget(row);
                                    setCancelNote('');
                                  }}
                                  icon={<Ban className="h-3 w-3" />}
                                >
                                  Hủy
                                </Button>
                              )}
                            </div>
                          ) : (
                            <span className="text-[11px] text-[#64748B]">
                              {row.assigned_by ? `${row.assigned_by}` : 'Đã chốt'}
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
            <HorizontalScrollBar scrollContainerRef={pendingTableRef} label="Trượt ngang bảng chờ gắn mã" />
          </div>

          {/* Mobile Card View (<768px) */}
          <div className="divide-y divide-[#1E2D4A] overflow-hidden rounded-xl border border-[#1E2D4A] bg-[#111B2E] md:hidden">
            {pendingCodes.length === 0 ? (
              <div className="p-6 text-center text-xs text-[#94A3B8]">
                {loading ? 'Đang tải...' : 'Không có vật tư chờ gắn mã.'}
              </div>
            ) : (
              pendingCodes.map((row) => {
                const p = parseRawPayload(row.raw_payload_json);
                return (
                  <div key={row.pending_id} className="space-y-2 p-3.5 text-xs">
                    <div className="flex items-start justify-between gap-2">
                      <div className="space-y-1">
                        <span className="font-mono text-[11px] text-[#3B82F6]">
                          #{row.pending_id} • Dòng R{row.source_row_number}
                        </span>
                        <div>{issueTypeBadge(row.issue_type)}</div>
                      </div>
                      <Badge variant={pendingStatusVariant(row.status)}>
                        {pendingStatusLabel(row.status)}
                      </Badge>
                    </div>
                    <p className="font-mono text-[11px] text-[#F59E0B]">
                      Mã gốc: {row.raw_ma_vat_tu?.trim() || '(Trống)'}
                    </p>
                    <p className="font-medium text-[#F1F5F9]">
                      {p.ten_vat_tu || '—'} ({p.don_vi || '—'})
                    </p>
                    <p className="wms-tabular text-[11px] text-[#94A3B8]">
                      Tồn H1: <strong className="text-[#3B82F6]">{formatOptionalQty(p.ton_kho_h1)}</strong>{' '}
                      • Tồn H2:{' '}
                      <strong className="text-[#14B8A6]">{formatOptionalQty(p.ton_kho_h2)}</strong>
                    </p>
                    {row.status === 'PENDING' && (
                      <div className="flex flex-wrap justify-end gap-2 pt-1">
                        {canAssignPending && (
                          <Button
                            size="sm"
                            onClick={() => openAssignModal(row)}
                            icon={<Tag className="h-3 w-3" />}
                          >
                            Gắn mã &amp; Đẩy vào kho
                          </Button>
                        )}
                        {isManagerOrAdmin && (
                          <Button
                            size="sm"
                            variant="danger"
                            onClick={() => {
                              setCancelTarget(row);
                              setCancelNote('');
                            }}
                          >
                            Hủy
                          </Button>
                        )}
                      </div>
                    )}
                  </div>
                );
              })
            )}
          </div>
        </div>
      )}

      {/* ===================================================================== */}
      {/* SUB-TAB 3: AUDIT LOGS                                                 */}
      {/* ===================================================================== */}
      {tab === 'audit' && (
        <div className="overflow-x-clip rounded-xl border border-[#1E2D4A] bg-[#111B2E]">
          <div ref={auditTableRef} className="overflow-x-auto rounded-t-xl">
            <table className="w-full text-left text-xs">
            <thead className="border-b border-[#1E2D4A] bg-[#090F1C] text-[11px] uppercase text-[#94A3B8]">
              <tr>
                <th className="px-3.5 py-3">Người thao tác</th>
                <th className="px-3.5 py-3">Thời điểm</th>
                <th className="px-3.5 py-3">Phân hệ / Đối tượng</th>
                <th className="px-3.5 py-3">Hành động</th>
                <th className="px-3.5 py-3">Dữ liệu trước</th>
                <th className="px-3.5 py-3">Dữ liệu sau</th>
                <th className="px-3.5 py-3">Lý do</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#1E2D4A]/60">
              {audits.length === 0 ? (
                <tr>
                  <td colSpan={7} className="px-4 py-10 text-center text-[#94A3B8]">
                    {loading ? 'Đang tải nhật ký thao tác...' : 'Chưa có lịch sử thao tác nào.'}
                  </td>
                </tr>
              ) : (
                audits.map((a, idx) => (
                  <tr
                    key={a.id ?? a.audit_id ?? idx}
                    className="align-top hover:bg-[#16223A]"
                  >
                    <td className="px-3.5 py-2.5">
                      <p className="font-mono font-semibold text-[#F1F5F9]">{a.actor_username}</p>
                      {a.actor_role && (
                        <Badge variant="info" className="mt-1">
                          {a.actor_role}
                        </Badge>
                      )}
                    </td>
                    <td className="wms-tabular whitespace-nowrap px-3.5 py-2.5 text-[#94A3B8]">
                      {formatDateTime(a.created_at)}
                    </td>
                    <td className="px-3.5 py-2.5">
                      <p className="font-mono text-[#3B82F6]">{a.entity_table}</p>
                      <p className="font-mono text-[11px] text-[#94A3B8]">{a.entity_id || '—'}</p>
                    </td>
                    <td className="px-3.5 py-2.5">
                      <Badge variant="purple">{a.action_code}</Badge>
                    </td>
                    <td className="px-3.5 py-2.5">
                      {renderJsonBlock(a.before_data_json, 'text-[#94A3B8]')}
                    </td>
                    <td className="px-3.5 py-2.5">
                      {renderJsonBlock(a.after_data_json, 'text-[#10B981]')}
                    </td>
                    <td className="px-3.5 py-2.5 text-[#F1F5F9]">{a.reason || '—'}</td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
          </div>
          <HorizontalScrollBar scrollContainerRef={auditTableRef} label="Trượt ngang Nhật ký thao tác" />
        </div>
      )}

      {/* ===================================================================== */}
      {/* MODAL 1: RESOLVE DUPLICATE GROUP (4 ACTIONS)                          */}
      {/* ===================================================================== */}
      <Modal
        open={Boolean(resolveGroupTarget)}
        onClose={() => setResolveGroupTarget(null)}
        title={
          resolveGroupTarget
            ? `Xử lý gộp nhóm mã trùng: ${resolveGroupTarget.normalizedCode}`
            : ''
        }
        subtitle="Chọn phương án gộp, tách mã mới hoặc bỏ qua cho các dòng đang chờ xử lý"
        maxWidthClass="max-w-2xl"
      >
        {resolveGroupTarget && (
          <form onSubmit={handleResolveGroupSubmit} className="space-y-4">
            {/* Step 1: Select pending rows in group */}
            <div className="space-y-1.5">
              <p className="text-xs font-semibold text-[#F1F5F9]">
                1. Chọn các dòng chờ xử lý áp dụng ({selectedQueueIds.length} /{' '}
                {resolveGroupTarget.pendingRows.length} dòng)
              </p>
              <div className="max-h-44 space-y-1.5 overflow-y-auto rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-2.5">
                {resolveGroupTarget.pendingRows.map((row) => {
                  const p = parseRawPayload(row.raw_payload_json);
                  const checked = selectedQueueIds.includes(row.queue_id);
                  return (
                    <label
                      key={row.queue_id}
                      className={`flex cursor-pointer items-center justify-between gap-2 rounded-lg border px-2.5 py-2 text-xs transition-colors ${
                        checked
                          ? 'border-[#3B82F6]/60 bg-[#16223A]'
                          : 'border-[#1E2D4A] bg-[#111B2E]/60 opacity-75'
                      }`}
                    >
                      <div className="flex min-w-0 items-center gap-2">
                        <input
                          type="checkbox"
                          checked={checked}
                          onChange={() => toggleQueueSelection(row.queue_id)}
                          className="h-3.5 w-3.5 accent-[#3B82F6]"
                        />
                        <span className="font-mono text-[11px] text-[#3B82F6]">
                          #{row.queue_id} (R{row.source_row_number})
                        </span>
                        <span className="truncate font-medium text-[#F1F5F9]">
                          {p.ten_vat_tu || '—'}
                        </span>
                        <span className="text-[11px] text-[#94A3B8]">({p.don_vi || '—'})</span>
                      </div>
                      <span className="wms-tabular shrink-0 text-[11px] text-[#94A3B8]">
                        H1: <strong className="text-[#3B82F6]">{formatOptionalQty(p.ton_kho_h1)}</strong>{' '}
                        | H2: <strong className="text-[#14B8A6]">{formatOptionalQty(p.ton_kho_h2)}</strong>
                      </span>
                    </label>
                  );
                })}
              </div>
            </div>

            {/* Step 2: Pick 1 of 4 resolution actions */}
            <div className="space-y-1.5">
              <p className="text-xs font-semibold text-[#F1F5F9]">
                2. Chọn phương án xử lý
              </p>
              <div className="grid gap-2 sm:grid-cols-2">
                {RESOLUTION_ACTIONS.map((opt) => {
                  const active = resolutionAction === opt.value;
                  return (
                    <button
                      key={opt.value}
                      type="button"
                      onClick={() => setResolutionAction(opt.value)}
                      className={`rounded-xl border p-3 text-left transition-all ${
                        active
                          ? `${opt.accent} ring-1 ring-[#3B82F6]`
                          : 'border-[#1E2D4A] bg-[#090F1C] hover:border-[#2A3F66]'
                      }`}
                    >
                      <p className="text-xs font-semibold text-[#F1F5F9]">{opt.title}</p>
                      <p className="mt-1 text-[11px] leading-relaxed text-[#94A3B8]">
                        {opt.description}
                      </p>
                    </button>
                  );
                })}
              </div>
            </div>

            {/* Conditional: preferred_queue_id */}
            {(resolutionAction === 'MERGE_OVERWRITE' || resolutionAction === 'MERGE_SUM') &&
              selectedQueueIds.length > 0 && (
                <Select
                  label={
                    resolutionAction === 'MERGE_OVERWRITE'
                      ? 'Dòng chuẩn để ghi đè *'
                      : 'Dòng ưu tiên lấy thông tin định danh (tùy chọn)'
                  }
                  value={preferredQueueId ? String(preferredQueueId) : ''}
                  onChange={(e) =>
                    setPreferredQueueId(e.target.value ? Number(e.target.value) : null)
                  }
                  options={resolveGroupTarget.pendingRows
                    .filter((r) => selectedQueueIds.includes(r.queue_id))
                    .map((r) => {
                      const p = parseRawPayload(r.raw_payload_json);
                      return {
                        value: String(r.queue_id),
                        label: `#${r.queue_id} • Dòng R${r.source_row_number} • ${p.ten_vat_tu || '—'} (${p.don_vi || '—'}) • H1:${formatOptionalQty(p.ton_kho_h1)} / H2:${formatOptionalQty(p.ton_kho_h2)}`,
                      };
                    })}
                />
              )}

            {/* Conditional: target_ma_vat_tu */}
            {resolutionAction === 'ASSIGN_NEW_CODE' && (
              <Input
                label="Mã vật tư mới chính thức *"
                value={targetMaVatTu}
                onChange={(e) => setTargetMaVatTu(e.target.value)}
                placeholder="vd: 01-18-1775-B"
                required
              />
            )}

            {/* Resolution note */}
            <Input
              label="Ghi chú quyết định"
              value={resolutionNote}
              onChange={(e) => setResolutionNote(e.target.value)}
              placeholder="vd: Đã đối chiếu kiểm kê thực tế, cộng dồn tồn kho 2 vị trí..."
            />

            <div className="flex justify-end gap-2 pt-2">
              <Button variant="secondary" onClick={() => setResolveGroupTarget(null)}>
                Hủy
              </Button>
              <Button
                type="submit"
                loading={resolvingGroup}
                disabled={
                  selectedQueueIds.length === 0 ||
                  (resolutionAction === 'ASSIGN_NEW_CODE' && !targetMaVatTu.trim()) ||
                  (resolutionAction === 'MERGE_OVERWRITE' && !preferredQueueId)
                }
                variant={resolutionAction === 'IGNORE' ? 'danger' : 'primary'}
                icon={<GitMerge className="h-3.5 w-3.5" />}
              >
                Xác nhận: {resolutionActionLabel(resolutionAction)}
              </Button>
            </div>
          </form>
        )}
      </Modal>

      {/* ===================================================================== */}
      {/* MODAL 2: ASSIGN PENDING CODE (ADMIN / MANAGER / STAFF)                */}
      {/* ===================================================================== */}
      <Modal
        open={Boolean(assignTarget)}
        onClose={() => setAssignTarget(null)}
        title={
          assignTarget
            ? `Gắn mã & Đẩy vào kho — Phiếu #${assignTarget.pending_id}`
            : ''
        }
        subtitle={
          assignTarget
            ? `Dòng Excel ${assignTarget.source_row_number} • Đợt nhập #${assignTarget.batch_id}`
            : ''
        }
      >
        {assignTarget && assignTargetParsed && (
          <form onSubmit={handleAssignPendingSubmit} className="space-y-3">
            <div className="space-y-1.5 rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-3 text-xs">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <span className="font-mono text-[#F59E0B]">
                  Mã gốc Excel: {assignTarget.raw_ma_vat_tu?.trim() || '(Trống)'}
                </span>
                {issueTypeBadge(assignTarget.issue_type)}
              </div>
              <p className="font-semibold text-[#F1F5F9]">
                {assignTargetParsed.ten_vat_tu || '—'}
              </p>
              <div className="grid grid-cols-3 gap-2 text-[11px] text-[#94A3B8]">
                <div>
                  ĐVT: <strong className="text-[#F1F5F9]">{assignTargetParsed.don_vi || '—'}</strong>
                </div>
                <div>
                  Tồn H1:{' '}
                  <strong className="wms-tabular text-[#3B82F6]">
                    {formatOptionalQty(assignTargetParsed.ton_kho_h1)}
                  </strong>
                </div>
                <div>
                  Tồn H2:{' '}
                  <strong className="wms-tabular text-[#14B8A6]">
                    {formatOptionalQty(assignTargetParsed.ton_kho_h2)}
                  </strong>
                </div>
              </div>
            </div>

            <Input
              label="Mã vật tư chính thức muốn gắn *"
              value={assignedMaVatTu}
              onChange={(e) => setAssignedMaVatTu(e.target.value)}
              placeholder="vd: 01-18-2045"
              required
            />

            <Input
              label="Ghi chú"
              value={assignNote}
              onChange={(e) => setAssignNote(e.target.value)}
              placeholder="vd: Đã xác nhận mã chuẩn theo phòng kỹ thuật"
            />

            <div className="rounded-lg border border-[#3B82F6]/30 bg-[#3B82F6]/10 p-2.5 text-[11px] text-[#CBD5E1]">
              Nếu mã mới gắn đã tồn tại trong kho và có khác biệt Tên VT / ĐVT / Nhà SX, hệ thống sẽ tự động chuyển sang mục{' '}
              <strong className="text-[#C084FC]">Xử lý mã trùng</strong> để Quản lý đối soát &amp; gộp.
            </div>

            <div className="flex justify-end gap-2 pt-2">
              <Button variant="secondary" onClick={() => setAssignTarget(null)}>
                Đóng
              </Button>
              <Button
                type="submit"
                loading={assigning}
                disabled={!assignedMaVatTu.trim()}
                icon={<Tag className="h-3.5 w-3.5" />}
              >
                Gắn mã &amp; Đẩy vào kho
              </Button>
            </div>
          </form>
        )}
      </Modal>

      {/* ===================================================================== */}
      {/* MODAL 3: CANCEL PENDING CODE (ADMIN / MANAGER)                        */}
      {/* ===================================================================== */}
      <Modal
        open={Boolean(cancelTarget)}
        onClose={() => setCancelTarget(null)}
        title={
          cancelTarget
            ? `Hủy vật tư chờ gắn mã #${cancelTarget.pending_id}`
            : ''
        }
        subtitle={
          cancelTarget
            ? `Dòng Excel ${cancelTarget.source_row_number} • Đợt nhập #${cancelTarget.batch_id}`
            : ''
        }
      >
        <form onSubmit={handleCancelPendingSubmit} className="space-y-3">
          <p className="text-xs text-[#94A3B8]">
            Dòng dữ liệu này sẽ được chuyển sang trạng thái <strong className="text-[#F1F5F9]">Đã hủy</strong> và không đẩy vào danh mục vật tư.
          </p>
          <Input
            label="Lý do hủy"
            value={cancelNote}
            onChange={(e) => setCancelNote(e.target.value)}
            placeholder="vd: Dòng thừa / vật tư ngừng sử dụng..."
          />
          <div className="flex justify-end gap-2 pt-2">
            <Button variant="secondary" onClick={() => setCancelTarget(null)}>
              Đóng
            </Button>
            <Button
              type="submit"
              variant="danger"
              loading={cancelling}
              icon={<Ban className="h-3.5 w-3.5" />}
            >
              Xác nhận hủy
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
}
