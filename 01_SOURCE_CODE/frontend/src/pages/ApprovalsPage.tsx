import { useEffect, useMemo, useRef, useState, type FormEvent } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import {
  AlertTriangle,
  ArrowRight,
  Ban,
  CheckCircle2,
  CopyCheck,
  Database,
  Download,
  ExternalLink,
  Gauge,
  GitMerge,
  History,
  Layers,
  Lock,
  RefreshCw,
  Search,
  Tag,
} from 'lucide-react';
import { triggerBlobDownload } from '../api/client';
import { wmsApi } from '../api/wmsApi';
import {
  AUDIT_ACTION_FILTER_OPTIONS,
  AuditDiffCell,
  AuditReadOnlyBanner,
  getAuditActionBadge,
  getAuditTableLabel,
} from '../components/approvals/AuditDiffViewer';
import {
  MaterialOverrideFields,
  draftToOverridePayload,
  parseWorkshopList,
  validateMaterialDraft,
  type MaterialFormDraft,
} from '../components/approvals/MaterialOverrideFields';
import { MissingMinMaxTab } from '../components/approvals/MissingMinMaxTab';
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
  ResolveDuplicateBulkPayload,
  ResolveDuplicateGroupPayload,
} from '../types/wms';
import { formatDateTime, formatQty } from '../utils/format';

type ApprovalSubTab = 'duplicates' | 'pending-codes' | 'missing-minmax' | 'audit';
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
  nguoi_dat: string | null;
  muc_dich: string | null;
  xuong_su_dung: string | null;
  ghi_chu: string | null;
}

interface DuplicateGroup {
  normalizedCode: string;
  rows: DuplicateMaterialQueueDto[];
  pendingRows: DuplicateMaterialQueueDto[];
  hasDuplicateInFile: boolean;
  hasConflictWithDb: boolean;
  existingMaterial: ExistingMaterialSnapshot | null;
  batchIds: number[];
  batchFiles: string[];
  groupTotalCount: number;
  groupPendingCount: number;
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

function toFiniteNumber(val: number | string | null | undefined): number | null {
  if (val === null || val === undefined || val === '') return null;
  const n = Number(val);
  return Number.isFinite(n) ? n : null;
}

function toNumStr(val: number | string | null | undefined): string {
  const n = toFiniteNumber(val);
  return n === null ? '' : String(Number(n.toFixed(4)));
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

  // Extract workshop summary from nested workshop_usages if xuong_su_dung string is missing
  let wsString = pickString(obj, ['xuong_su_dung', 'XuongSuDung']);
  if (!wsString && obj.workshop_usages && typeof obj.workshop_usages === 'object') {
    const wsEntries = Object.entries(obj.workshop_usages as Record<string, unknown>)
      .filter(([, v]) => {
        if (!v || typeof v !== 'object') return false;
        const r = v as Record<string, unknown>;
        return Number(r.thiet_bi_su_dung_qty ?? 0) > 0 || Number(r.sl_thuc_te_qty ?? 0) > 0;
      })
      .map(([k]) => k.toUpperCase());
    if (wsEntries.length > 0) wsString = wsEntries.join(', ');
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
    nguoi_dat: pickString(obj, ['spare_nguoi_dat', 'nguoi_dat', 'h1_nguoi_dat', 'h2_nguoi_dat', 'nguoi_yeu_cau']),
    muc_dich: pickString(obj, ['spare_muc_dich', 'muc_dich', 'h1_muc_dich', 'h2_muc_dich', 'muc_dich_su_dung']),
    xuong_su_dung: wsString,
    ghi_chu: pickString(obj, ['ghi_chu', 'GhiChu', 'note']),
  };
}

function inferPlantFromBatchMeta(
  sourceType?: string | null,
  fileName?: string | null,
  existing?: ExistingMaterialSnapshot | null,
): 'H1' | 'H2' | 'BOTH' {
  let hasH1 = Boolean(existing?.has_h1_profile);
  let hasH2 = Boolean(existing?.has_h2_profile);

  const st = (sourceType ?? '').toUpperCase();
  const fn = (fileName ?? '').toUpperCase();
  if (st === 'SPARE_H1') hasH1 = true;
  else if (st === 'SPARE_H2') hasH2 = true;
  else {
    const fnH1 = fn.includes('H1') || fn.includes('HTMV1');
    const fnH2 = fn.includes('H2') || fn.includes('HTMV2');
    if (fnH1) hasH1 = true;
    if (fnH2) hasH2 = true;
  }

  if (hasH1 && hasH2) return 'BOTH';
  if (hasH2) return 'H2';
  return 'H1';
}

function buildMergeDraft(
  group: DuplicateGroup,
  selectedIds: number[],
  preferredId: number | null,
  action: ResolutionAction,
): MaterialFormDraft {
  const chosenRows = group.pendingRows.filter((r) => selectedIds.includes(r.queue_id));
  const preferredRow =
    chosenRows.find((r) => r.queue_id === preferredId) ?? chosenRows[0] ?? group.rows[0];
  const p = parseRawPayload(preferredRow?.raw_payload_json);
  const ex = group.existingMaterial;

  let h1Val: number | null = toFiniteNumber(p.ton_kho_h1) ?? toFiniteNumber(ex?.ton_kho_h1);
  let h2Val: number | null = toFiniteNumber(p.ton_kho_h2) ?? toFiniteNumber(ex?.ton_kho_h2);

  if (action === 'MERGE_SUM') {
    let sumH1 = ex?.ton_kho_h1 != null ? Number(ex.ton_kho_h1) : 0;
    let sumH2 = ex?.ton_kho_h2 != null ? Number(ex.ton_kho_h2) : 0;
    let anyH1 = ex?.ton_kho_h1 != null;
    let anyH2 = ex?.ton_kho_h2 != null;
    for (const r of chosenRows) {
      const rp = parseRawPayload(r.raw_payload_json);
      const r1 = toFiniteNumber(rp.ton_kho_h1);
      const r2 = toFiniteNumber(rp.ton_kho_h2);
      if (r1 !== null) {
        sumH1 += Math.max(0, r1);
        anyH1 = true;
      }
      if (r2 !== null) {
        sumH2 += Math.max(0, r2);
        anyH2 = true;
      }
    }
    h1Val = anyH1 ? sumH1 : null;
    h2Val = anyH2 ? sumH2 : null;
  }

  const wsMerged = new Set<string>([
    ...parseWorkshopList(ex?.danh_sach_xuong),
    ...chosenRows.flatMap((r) => parseWorkshopList(parseRawPayload(r.raw_payload_json).xuong_su_dung)),
  ]);

  const targetPlant = inferPlantFromBatchMeta(
    preferredRow?.batch_source_type,
    preferredRow?.batch_file_name,
    ex,
  );

  return {
    ten_vat_tu: p.ten_vat_tu || ex?.ten_vat_tu || '',
    don_vi: p.don_vi || ex?.don_vi || 'Chiếc',
    nha_san_xuat: p.nha_san_xuat || ex?.nha_san_xuat || '',
    dac_diem_ky_thuat: p.dac_diem_ky_thuat || ex?.dac_diem_ky_thuat || '',
    tong_thiet_bi_su_dung: p.tong_thiet_bi_su_dung || '',
    target_plant: targetPlant,
    ton_kho_h1: toNumStr(h1Val),
    ton_kho_h2: toNumStr(h2Val),
    min_qty: toNumStr(toFiniteNumber(p.min_qty) ?? toFiniteNumber(ex?.min_qty)),
    max_qty: toNumStr(toFiniteNumber(p.max_qty) ?? toFiniteNumber(ex?.max_qty)),
    vi_tri: p.vi_tri || ex?.h1_vi_tri || ex?.h2_vi_tri || '',
    nguoi_dat: p.nguoi_dat || ex?.h1_nguoi_dat || ex?.h2_nguoi_dat || '',
    muc_dich: p.muc_dich || ex?.h1_muc_dich || ex?.h2_muc_dich || '',
    workshops: Array.from(wsMerged),
    ghi_chu: p.ghi_chu || '',
  };
}

function buildAssignDraft(row: PendingCodeMaterialDto): MaterialFormDraft {
  const p = parseRawPayload(row.raw_payload_json);
  const targetPlant = inferPlantFromBatchMeta(row.batch_source_type, row.batch_file_name, null);
  return {
    ten_vat_tu: p.ten_vat_tu || '',
    don_vi: p.don_vi || 'Chiếc',
    nha_san_xuat: p.nha_san_xuat || '',
    dac_diem_ky_thuat: p.dac_diem_ky_thuat || '',
    tong_thiet_bi_su_dung: p.tong_thiet_bi_su_dung || '',
    target_plant: targetPlant,
    ton_kho_h1: toNumStr(p.ton_kho_h1),
    ton_kho_h2: toNumStr(p.ton_kho_h2),
    min_qty: toNumStr(p.min_qty),
    max_qty: toNumStr(p.max_qty),
    vi_tri: p.vi_tri || '',
    nguoi_dat: p.nguoi_dat || '',
    muc_dich: p.muc_dich || '',
    workshops: parseWorkshopList(p.xuong_su_dung),
    ghi_chu: p.ghi_chu || '',
  };
}

function normalizeTabParam(raw: string | null): ApprovalSubTab {
  if (raw === 'pending-codes' || raw === 'pending_codes') return 'pending-codes';
  if (raw === 'missing-minmax' || raw === 'missing_minmax' || raw === 'minmax') return 'missing-minmax';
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
      'Gộp các dòng tích chọn vào mã chuẩn (khóa ô mã), tự tính cộng dồn tồn H1/H2 và đẩy đầy đủ vào bộ nhớ.',
    accent: 'border-[#10B981]/50 bg-[#10B981]/10',
  },
  {
    value: 'MERGE_OVERWRITE',
    title: 'Gộp & Ghi đè theo dòng chọn',
    description:
      'Lấy dòng ưu tiên (kèm thông số bạn duyệt) ghi đè chuẩn vào bộ nhớ và hồ sơ Spare H1/H2.',
    accent: 'border-[#3B82F6]/50 bg-[#3B82F6]/10',
  },
  {
    value: 'ASSIGN_NEW_CODE',
    title: 'Tách & Cấp mã mới',
    description:
      'Tách dòng đã tích thành 1 mã vật tư hoàn toàn mới và đẩy độc lập vào Danh mục vật tư.',
    accent: 'border-[#A855F7]/50 bg-[#A855F7]/10',
  },
  {
    value: 'IGNORE',
    title: 'Bỏ qua dòng đã tích',
    description:
      'Đánh dấu bỏ qua các dòng đang tích, không thay đổi dữ liệu hiện có trong kho.',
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

const EMPTY_DRAFT: MaterialFormDraft = {
  ten_vat_tu: '',
  don_vi: 'Chiếc',
  nha_san_xuat: '',
  dac_diem_ky_thuat: '',
  tong_thiet_bi_su_dung: '',
  target_plant: 'H1',
  ton_kho_h1: '',
  ton_kho_h2: '',
  min_qty: '',
  max_qty: '',
  vi_tri: '',
  nguoi_dat: '',
  muc_dich: '',
  workshops: [],
  ghi_chu: '',
};

export function ApprovalsPage() {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const {
    user,
    isManagerOrAdmin,
    selectedWarehouse,
    globalRefreshNonce,
    dashboardSummary,
    refreshDashboardSummary,
  } = useAuth();
  const [missingMinMaxCount, setMissingMinMaxCount] = useState(
    dashboardSummary?.pending_minmax_count ?? 0,
  );

  useEffect(() => {
    if (typeof dashboardSummary?.pending_minmax_count === 'number') {
      setMissingMinMaxCount(dashboardSummary.pending_minmax_count);
    }
  }, [dashboardSummary?.pending_minmax_count]);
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

  // Success banner with quick jump to Catalog to verify saved material immediately
  const [lastSyncedBanner, setLastSyncedBanner] = useState<{
    code: string;
    message: string;
  } | null>(null);

  // Tab 4: Audit Log date range filters (YYYY-MM-DD) & Excel export
  const [auditFromDate, setAuditFromDate] = useState('');
  const [auditToDate, setAuditToDate] = useState('');
  const [exportingAudit, setExportingAudit] = useState(false);

  const handleExportAuditXlsx = async () => {
    setExportingAudit(true);
    try {
      const { blob, filename } = await wmsApi.exportAuditLogsXlsx({
        action: actionFilter.trim() || undefined,
        q: debouncedQ || undefined,
        warehouse: selectedWarehouse,
        from_date: auditFromDate || undefined,
        to_date: auditToDate || undefined,
      });
      triggerBlobDownload(blob, filename);
      pushToast('success', 'Đã xuất Excel Nhật ký thao tác', `File: ${filename}`);
    } catch (err) {
      pushToast(
        'error',
        'Xuất Excel Nhật ký thao tác thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setExportingAudit(false);
    }
  };

  const applyAuditDatePreset = (preset: 'today' | '7days' | 'month' | 'clear') => {
    if (preset === 'clear') {
      setAuditFromDate('');
      setAuditToDate('');
      return;
    }
    const now = new Date();
    const fmt = (d: Date) =>
      `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
    const todayStr = fmt(now);
    if (preset === 'today') {
      setAuditFromDate(todayStr);
      setAuditToDate(todayStr);
    } else if (preset === '7days') {
      const start = new Date(now);
      start.setDate(start.getDate() - 6);
      setAuditFromDate(fmt(start));
      setAuditToDate(todayStr);
    } else {
      const start = new Date(now.getFullYear(), now.getMonth(), 1);
      setAuditFromDate(fmt(start));
      setAuditToDate(todayStr);
    }
  };

  // Tab 1: duplicate_material_queue state + inline row selection across cards
  const [dupStatusFilter, setDupStatusFilter] = useState<string>('PENDING');
  const [conflictTypeFilter, setConflictTypeFilter] = useState<string>('ALL');
  const [duplicates, setDuplicates] = useState<DuplicateMaterialQueueDto[]>([]);
  const [dupTotal, setDupTotal] = useState(0);
  const [dupPendingCount, setDupPendingCount] = useState(0);
  const [checkedQueueIds, setCheckedQueueIds] = useState<number[]>([]);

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

  // Modal 1: Resolve Duplicate Group (single group with full pre-filled form)
  const [resolveGroupTarget, setResolveGroupTarget] = useState<DuplicateGroup | null>(null);
  const [selectedQueueIds, setSelectedQueueIds] = useState<number[]>([]);
  const [resolutionAction, setResolutionAction] = useState<ResolutionAction>('MERGE_SUM');
  const [preferredQueueId, setPreferredQueueId] = useState<number | null>(null);
  const [targetMaVatTu, setTargetMaVatTu] = useState('');
  const [resolutionNote, setResolutionNote] = useState('');
  const [mergeDraft, setMergeDraft] = useState<MaterialFormDraft>(EMPTY_DRAFT);
  const [resolvingGroup, setResolvingGroup] = useState(false);

  // Modal 1B: Bulk Sync Modal (sync selected rows across groups OR ALL pending rows)
  const [bulkModalMode, setBulkModalMode] = useState<'selected' | 'all' | null>(null);
  const [bulkAction, setBulkAction] = useState<ResolveDuplicateBulkPayload['resolution_action']>('MERGE_SUM');
  const [bulkNote, setBulkNote] = useState('');
  const [resolvingBulk, setResolvingBulk] = useState(false);

  // Modal 2: Assign Pending Code (full pre-filled form)
  const [assignTarget, setAssignTarget] = useState<PendingCodeMaterialDto | null>(null);
  const [assignedMaVatTu, setAssignedMaVatTu] = useState('');
  const [assignNote, setAssignNote] = useState('');
  const [assignDraft, setAssignDraft] = useState<MaterialFormDraft>(EMPTY_DRAFT);
  const [assigning, setAssigning] = useState(false);

  // Modal 3: Cancel Pending Code
  const [cancelTarget, setCancelTarget] = useState<PendingCodeMaterialDto | null>(null);
  const [cancelNote, setCancelNote] = useState('');
  const [cancelling, setCancelling] = useState(false);

  useEffect(() => {
    const nextTab = normalizeTabParam(searchParams.get('tab'));
    setTab(nextTab);
  }, [searchParams]);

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

  // Load active tab data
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
              warehouse: selectedWarehouse,
            },
            controller.signal,
          );
          if (!active || controller.signal.aborted) return;
          setDuplicates(res.items ?? []);
          setDupTotal(res.total ?? res.items?.length ?? 0);
          setDupPendingCount(res.pending_count ?? 0);
          setCheckedQueueIds([]);
        } else if (tab === 'pending-codes') {
          const res = await wmsApi.getPendingCodes(
            {
              status: pendingStatusFilter === 'ALL' ? undefined : pendingStatusFilter,
              issue_type: issueTypeFilter === 'ALL' ? undefined : issueTypeFilter,
              q: debouncedQ || undefined,
              warehouse: selectedWarehouse,
            },
            controller.signal,
          );
          if (!active || controller.signal.aborted) return;
          setPendingCodes(res.items ?? []);
          setPendingTotal(res.total ?? res.items?.length ?? 0);
          setPendingActiveCount(res.pending_count ?? 0);
        } else if (tab === 'missing-minmax') {
          // Handled inside MissingMinMaxTab
          setLoading(false);
          return;
        } else {
          const res = await wmsApi.getAuditLogs({
            action: actionFilter.trim() || undefined,
            q: debouncedQ || undefined,
            warehouse: selectedWarehouse,
            from_date: auditFromDate || undefined,
            to_date: auditToDate || undefined,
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
            ? 'Không tải được hàng đợi đối soát mã trùng'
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
    auditFromDate,
    auditToDate,
    debouncedQ,
    selectedWarehouse,
    reloadNonce,
    globalRefreshNonce,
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
      const batchFiles = Array.from(
        new Set(rows.map((r) => r.batch_file_name).filter((x): x is string => Boolean(x))),
      );
      const groupTotalCount = Math.max(rows.length, ...rows.map((r) => r.group_total_count ?? 1));
      const groupPendingCount = Math.max(
        pendingRows.length,
        ...rows.map((r) => r.group_pending_count ?? 0),
      );
      groups.push({
        normalizedCode,
        rows,
        pendingRows,
        hasDuplicateInFile,
        hasConflictWithDb,
        existingMaterial,
        batchIds,
        batchFiles,
        groupTotalCount,
        groupPendingCount,
      });
    });

    return groups;
  }, [duplicates]);

  const allVisiblePendingIds = useMemo(
    () => duplicates.filter((r) => r.resolution_status === 'PENDING').map((r) => r.queue_id),
    [duplicates],
  );

  const toggleInlineRowCheck = (queueId: number) => {
    setCheckedQueueIds((prev) =>
      prev.includes(queueId) ? prev.filter((id) => id !== queueId) : [...prev, queueId],
    );
  };

  const toggleInlineGroupCheck = (group: DuplicateGroup) => {
    const gIds = group.pendingRows.map((r) => r.queue_id);
    const allChecked = gIds.length > 0 && gIds.every((id) => checkedQueueIds.includes(id));
    setCheckedQueueIds((prev) => {
      if (allChecked) {
        return prev.filter((id) => !gIds.includes(id));
      }
      return Array.from(new Set([...prev, ...gIds]));
    });
  };

  const toggleAllVisibleChecks = () => {
    const allChecked =
      allVisiblePendingIds.length > 0 &&
      allVisiblePendingIds.every((id) => checkedQueueIds.includes(id));
    setCheckedQueueIds(allChecked ? [] : allVisiblePendingIds);
  };

  const openResolveGroupModal = (group: DuplicateGroup, preselectedIds?: number[]) => {
    const groupPendingIds = group.pendingRows.map((r) => r.queue_id);
    const inlineForGroup = groupPendingIds.filter((id) => checkedQueueIds.includes(id));
    const initialIds =
      preselectedIds && preselectedIds.length > 0
        ? preselectedIds
        : inlineForGroup.length > 0
          ? inlineForGroup
          : groupPendingIds;
    const defaultAction: ResolutionAction =
      group.hasConflictWithDb && !group.hasDuplicateInFile ? 'MERGE_OVERWRITE' : 'MERGE_SUM';
    const initialPref = initialIds[0] ?? null;

    setResolveGroupTarget(group);
    setSelectedQueueIds(initialIds);
    setResolutionAction(defaultAction);
    setPreferredQueueId(initialPref);
    setTargetMaVatTu('');
    setResolutionNote('');
    setMergeDraft(buildMergeDraft(group, initialIds, initialPref, defaultAction));
  };

  const handleModalActionChange = (nextAction: ResolutionAction) => {
    setResolutionAction(nextAction);
    if (resolveGroupTarget && nextAction !== 'IGNORE') {
      setMergeDraft(buildMergeDraft(resolveGroupTarget, selectedQueueIds, preferredQueueId, nextAction));
    }
  };

  const handleModalPreferredChange = (nextPref: number | null) => {
    setPreferredQueueId(nextPref);
    if (resolveGroupTarget && resolutionAction !== 'IGNORE') {
      setMergeDraft(buildMergeDraft(resolveGroupTarget, selectedQueueIds, nextPref, resolutionAction));
    }
  };

  const toggleModalQueueSelection = (queueId: number) => {
    setSelectedQueueIds((prev) => {
      const next = prev.includes(queueId)
        ? prev.filter((id) => id !== queueId)
        : [...prev, queueId];
      const nextPref =
        preferredQueueId && next.includes(preferredQueueId) ? preferredQueueId : (next[0] ?? null);
      setPreferredQueueId(nextPref);
      if (resolveGroupTarget && next.length > 0 && resolutionAction !== 'IGNORE') {
        setMergeDraft(buildMergeDraft(resolveGroupTarget, next, nextPref, resolutionAction));
      }
      return next;
    });
  };

  const mergeValidationError = useMemo(
    () => (resolutionAction === 'IGNORE' ? null : validateMaterialDraft(mergeDraft)),
    [mergeDraft, resolutionAction],
  );

  const handleResolveGroupSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!resolveGroupTarget || selectedQueueIds.length === 0 || mergeValidationError) return;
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
      if (resolutionAction !== 'IGNORE') {
        payload.override_data = draftToOverridePayload(mergeDraft);
      }

      const res = await wmsApi.resolveDuplicateGroup(payload);
      const savedCode = res?.target_ma_vat_tu || resolveGroupTarget.normalizedCode;

      pushToast(
        resolutionAction === 'IGNORE' ? 'warning' : 'success',
        `Đã xử lý mã ${savedCode} (${selectedQueueIds.length} dòng) → ${resolutionActionLabel(resolutionAction)}`,
        resolutionAction === 'IGNORE'
          ? undefined
          : 'Đã cập nhật đồng bộ vào Danh mục vật tư, Tồn kho H1/H2, Min/Max và Hồ sơ Spare!',
      );
      if (resolutionAction !== 'IGNORE' && savedCode) {
        setLastSyncedBanner({
          code: savedCode,
          message: `Đã gộp & đồng bộ thành công mã ${savedCode} (${selectedQueueIds.length} dòng) vào bộ nhớ dữ liệu và Hồ sơ Spare.`,
        });
      }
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

  const handleBulkSyncSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!bulkModalMode) return;
    if (bulkModalMode === 'selected' && checkedQueueIds.length === 0) return;

    setResolvingBulk(true);
    try {
      const payload: ResolveDuplicateBulkPayload = {
        resolution_action: bulkAction,
        resolution_note: bulkNote.trim() || undefined,
        ...(bulkModalMode === 'all'
          ? { apply_all_pending: true }
          : { queue_ids: checkedQueueIds, apply_all_pending: false }),
      };
      const res = await wmsApi.resolveDuplicateBulk(payload);
      pushToast(
        'success',
        `Đã đồng bộ hàng loạt ${res.resolved_groups} mã (${res.resolved_rows} dòng) vào bộ nhớ!`,
        res.updated_codes.length > 0
          ? `Ví dụ mã đã cập nhật: ${res.updated_codes.slice(0, 5).join(', ')}`
          : undefined,
      );
      if (res.updated_codes.length > 0) {
        setLastSyncedBanner({
          code: res.updated_codes[0],
          message: `Đã đồng bộ thành công ${res.resolved_groups} nhóm mã (${res.resolved_rows} dòng) vào Danh mục vật tư & Hồ sơ Spare.`,
        });
      }
      setBulkModalMode(null);
      setBulkNote('');
      setCheckedQueueIds([]);
      setReloadNonce((n) => n + 1);
      await refreshDashboardSummary();
    } catch (err) {
      pushToast(
        'error',
        'Đồng bộ hàng loạt thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setResolvingBulk(false);
    }
  };

  const openAssignModal = (row: PendingCodeMaterialDto) => {
    setAssignTarget(row);
    setAssignedMaVatTu('');
    setAssignNote('');
    setAssignDraft(buildAssignDraft(row));
  };

  const assignValidationError = useMemo(() => validateMaterialDraft(assignDraft), [assignDraft]);

  const handleAssignPendingSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!assignTarget || !assignedMaVatTu.trim() || assignValidationError) return;
    setAssigning(true);
    try {
      const code = assignedMaVatTu.trim();
      const res = await wmsApi.assignPendingCode(assignTarget.pending_id, {
        assigned_ma_vat_tu: code,
        note: assignNote.trim() || undefined,
        override_data: draftToOverridePayload(assignDraft),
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
        const savedCode = res?.assigned_ma_vat_tu || code;
        pushToast(
          'success',
          `Đã gắn mã ${savedCode} & đẩy đầy đủ thông số + tồn kho vào bộ nhớ!`,
          `Phiếu #${assignTarget.pending_id} • Dòng Excel ${assignTarget.source_row_number}`,
        );
        setLastSyncedBanner({
          code: savedCode,
          message: `Đã gắn mã ${savedCode} kèm thông số kỹ thuật, tồn kho nhập, Min/Max và đẩy thẳng vào bộ nhớ dữ liệu.`,
        });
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
        return <Badge variant="warning">Chờ cấp mã mới</Badge>;
      case 'EMPTY_CODE':
        return <Badge variant="danger">Chưa có mã</Badge>;
      case 'AMBIGUOUS_CODE':
        return <Badge variant="purple">Mã chưa chuẩn</Badge>;
      default:
        return <Badge variant="neutral">{issueType}</Badge>;
    }
  };

  const renderStagingPlantBadge = (
    sourceType?: string | null,
    fileName?: string | null,
    existing?: ExistingMaterialSnapshot | null,
  ) => {
    const scope = inferPlantFromBatchMeta(sourceType, fileName, existing);
    if (scope === 'BOTH') return <Badge variant="purple">Kho H1 &amp; H2</Badge>;
    if (scope === 'H2') return <Badge variant="teal">Kho H2</Badge>;
    return <Badge variant="info">Kho H1</Badge>;
  };

  return (
    <div className="min-w-0 space-y-4">
      {/* Page Header */}
      <div className="flex min-w-0 flex-wrap items-start justify-between gap-3">
        <div className="min-w-0 flex-1">
          <h1 className="text-xl font-bold text-[#F1F5F9]">
            Xử lý mã trùng, Gắn mã &amp; Nhật ký
          </h1>
          <p className="mt-0.5 text-xs text-[#94A3B8]">
            Gộp / đồng bộ vật tư trùng theo dòng tích hoặc toàn bộ, gắn mã mới kèm đầy đủ thông số &amp; tồn kho, và giám sát lịch sử Trước → Sau.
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

      {/* Quick Verification Banner after Merge/Assign */}
      {lastSyncedBanner && (
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-[#10B981]/50 bg-[#10B981]/15 px-4 py-3 text-xs text-[#D1FAE5]">
          <div className="flex items-center gap-2">
            <CheckCircle2 className="h-4 w-4 shrink-0 text-[#34D399]" />
            <span>{lastSyncedBanner.message}</span>
          </div>
          <div className="flex items-center gap-2">
            <Button
              size="sm"
              variant="secondary"
              onClick={() => navigate(`/catalog?q=${encodeURIComponent(lastSyncedBanner.code)}`)}
              icon={<ExternalLink className="h-3.5 w-3.5" />}
            >
              Mở xem ngay mã {lastSyncedBanner.code} ở Tab Vật tư
            </Button>
            <button
              type="button"
              onClick={() => setLastSyncedBanner(null)}
              className="text-[11px] text-[#A7F3D0] hover:underline"
            >
              Đóng
            </button>
          </div>
        </div>
      )}

      {/* 3 Sub-Tabs Switcher */}
      <div className="flex min-w-0 flex-wrap items-center justify-between gap-2 border-b border-[#1E2D4A] pb-3">
        <div className="flex min-w-0 flex-wrap items-center gap-2">
          <Button
            size="sm"
            variant={tab === 'duplicates' ? 'primary' : 'secondary'}
            onClick={() => switchTab('duplicates')}
            icon={<CopyCheck className="h-3.5 w-3.5" />}
          >
            1. Xử lý mã trùng &amp; Đồng bộ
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
            variant={tab === 'missing-minmax' ? 'primary' : 'secondary'}
            onClick={() => switchTab('missing-minmax')}
            icon={<Gauge className="h-3.5 w-3.5" />}
          >
            3. Bổ sung Min / Max
            {missingMinMaxCount > 0 && (
              <span className="ml-1 rounded bg-[#090F1C]/60 px-1.5 py-0.5 font-mono text-[10px] text-[#60A5FA]">
                {missingMinMaxCount.toLocaleString('en-US')}
              </span>
            )}
          </Button>
          <Button
            size="sm"
            variant={tab === 'audit' ? 'primary' : 'secondary'}
            onClick={() => switchTab('audit')}
            icon={<History className="h-3.5 w-3.5" />}
          >
            4. Nhật ký thao tác
          </Button>
        </div>

        <Button
          size="sm"
          variant="ghost"
          className="shrink-0"
          loading={loading}
          onClick={() => {
            setReloadNonce((n) => n + 1);
            void refreshDashboardSummary();
            pushToast('info', 'Đã làm mới dữ liệu đối soát & nhật ký');
          }}
          icon={<RefreshCw className="h-3.5 w-3.5" />}
        >
          Làm mới
        </Button>
      </div>

      {/* Filter Bar (hidden on Tab 3 which has its own dedicated bar) */}
      {tab !== 'missing-minmax' && (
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
                    ? 'Tìm theo Mã VT, Tên vật tư, Thông số KT, Nhà SX...'
                    : tab === 'pending-codes'
                      ? 'Tìm theo mã tạm, Tên vật tư, Thông số KT...'
                      : 'Tìm theo Mã VT, Người thao tác, Trường thay đổi, Lý do...'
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
                  { value: 'DUPLICATE_IN_FILE', label: 'Trùng nhiều dòng trong file' },
                  { value: 'CONFLICT_WITH_DB', label: 'Trùng mã & khác thông tin hiện có' },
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
                  { value: 'ALL', label: 'Tình trạng mã: Tất cả' },
                  { value: 'PLACEHOLDER_CODE', label: 'Chờ cấp mã mới' },
                  { value: 'EMPTY_CODE', label: 'Chưa có mã vật tư' },
                  { value: 'AMBIGUOUS_CODE', label: 'Mã chưa chuẩn / cần rà soát' },
                ]}
              />
            </div>
          </>
        )}

        {tab === 'audit' && (
          <>
            <div className="min-w-0 md:col-span-3">
              <Select
                value={actionFilter}
                onChange={(e) => setActionFilter(e.target.value)}
                options={AUDIT_ACTION_FILTER_OPTIONS}
              />
            </div>
            <div className="min-w-0 md:col-span-2">
              <Input
                type="date"
                value={auditFromDate}
                onChange={(e) => setAuditFromDate(e.target.value)}
                aria-label="Nhật ký từ ngày"
                title="Từ ngày"
              />
            </div>
            <div className="min-w-0 md:col-span-2">
              <Input
                type="date"
                value={auditToDate}
                onChange={(e) => setAuditToDate(e.target.value)}
                aria-label="Nhật ký đến ngày"
                title="Đến ngày"
              />
            </div>
            <div className="flex flex-wrap items-center justify-between gap-2 md:col-span-12">
              <div className="flex flex-wrap items-center gap-1.5">
                <span className="text-[11px] text-[#64748B]">Chọn nhanh khoảng ngày:</span>
                <Button size="sm" variant="secondary" onClick={() => applyAuditDatePreset('today')}>
                  Hôm nay
                </Button>
                <Button size="sm" variant="secondary" onClick={() => applyAuditDatePreset('7days')}>
                  7 ngày qua
                </Button>
                <Button size="sm" variant="secondary" onClick={() => applyAuditDatePreset('month')}>
                  Tháng này
                </Button>
                {(auditFromDate || auditToDate) && (
                  <Button size="sm" variant="ghost" onClick={() => applyAuditDatePreset('clear')}>
                    Xóa lọc ngày
                  </Button>
                )}
              </div>
              <Button
                size="sm"
                variant="secondary"
                loading={exportingAudit}
                onClick={() => void handleExportAuditXlsx()}
                icon={<Download className="h-3.5 w-3.5" />}
                title="Xuất Excel Nhật ký thao tác theo bộ lọc hiện tại"
              >
                Xuất Excel Nhật ký
              </Button>
            </div>
          </>
        )}
      </div>
      )}

      {/* ===================================================================== */}
      {/* SUB-TAB 3: MISSING MIN/MAX MATERIALS (Mục 10)                         */}
      {/* ===================================================================== */}
      {tab === 'missing-minmax' && (
        <MissingMinMaxTab
          reloadNonce={reloadNonce}
          onPendingCountChange={setMissingMinMaxCount}
        />
      )}

      {/* ===================================================================== */}
      {/* SUB-TAB 1: DUPLICATE MATERIAL QUEUE & SYNC                            */}
      {/* ===================================================================== */}
      {tab === 'duplicates' && (
        <div className="min-w-0 space-y-3.5">
          {/* Bulk Sync & Summary Toolbar */}
          <div className="flex min-w-0 flex-wrap items-center justify-between gap-3 rounded-xl border border-[#1E2D4A] bg-[#090F1C] px-4 py-3 text-xs text-[#94A3B8]">
            <div className="flex min-w-0 flex-wrap items-center gap-3">
              {isManagerOrAdmin && allVisiblePendingIds.length > 0 && (
                <label className="inline-flex cursor-pointer items-center gap-2 rounded-lg border border-[#1E2D4A] bg-[#111B2E] px-2.5 py-1.5 text-xs font-medium text-[#F1F5F9]">
                  <input
                    type="checkbox"
                    checked={
                      allVisiblePendingIds.length > 0 &&
                      allVisiblePendingIds.every((id) => checkedQueueIds.includes(id))
                    }
                    onChange={toggleAllVisibleChecks}
                    className="h-3.5 w-3.5 accent-[#3B82F6]"
                  />
                  <span>
                    Chọn tất cả trang này ({checkedQueueIds.length}/{allVisiblePendingIds.length})
                  </span>
                </label>
              )}
              <span>
                Đang hiển thị{' '}
                <strong className="wms-tabular text-[#F1F5F9]">
                  {duplicateGroups.length.toLocaleString('en-US')}
                </strong>{' '}
                nhóm mã ({duplicates.length.toLocaleString('en-US')} /{' '}
                {dupTotal.toLocaleString('en-US')} dòng)
              </span>
              <Badge variant={dupPendingCount > 0 ? 'warning' : 'success'}>
                Chờ xử lý toàn hệ thống: {dupPendingCount.toLocaleString('en-US')} dòng
              </Badge>
            </div>

            {isManagerOrAdmin && dupPendingCount > 0 && (
              <div className="flex flex-wrap items-center gap-2">
                {checkedQueueIds.length > 0 && (
                  <Button
                    size="sm"
                    variant="secondary"
                    onClick={() => {
                      setBulkAction('MERGE_SUM');
                      setBulkNote('');
                      setBulkModalMode('selected');
                    }}
                    icon={<GitMerge className="h-3.5 w-3.5" />}
                  >
                    Đồng bộ dòng đã tích ({checkedQueueIds.length})
                  </Button>
                )}
                <Button
                  size="sm"
                  onClick={() => {
                    setBulkAction('MERGE_SUM');
                    setBulkNote('');
                    setBulkModalMode('all');
                  }}
                  icon={<Layers className="h-3.5 w-3.5" />}
                >
                  Đồng bộ tất cả ({dupPendingCount.toLocaleString('en-US')})
                </Button>
              </div>
            )}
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
              const groupPendingIds = group.pendingRows.map((r) => r.queue_id);
              const checkedInGroup = groupPendingIds.filter((id) => checkedQueueIds.includes(id));
              const allGroupChecked =
                groupPendingIds.length > 0 && checkedInGroup.length === groupPendingIds.length;
              const totalAppearances = group.groupTotalCount + (existing ? 1 : 0);

              return (
                <div
                  key={group.normalizedCode}
                  className="overflow-hidden rounded-xl border border-[#1E2D4A] bg-[#111B2E] shadow-card"
                >
                  {/* Group Card Header */}
                  <div className="flex min-w-0 flex-wrap items-center justify-between gap-3 border-b border-[#1E2D4A] bg-[#090F1C] px-4 py-3">
                    <div className="flex min-w-0 flex-wrap items-center gap-2">
                      <CodeCell rawCode={group.normalizedCode} />
                      <Badge variant="info">
                        Tổng {totalAppearances} bản ghi (
                        {existing
                          ? `1 trong kho + ${group.groupPendingCount} chờ gộp`
                          : `${group.groupPendingCount} dòng trùng chờ gộp`}
                        )
                      </Badge>
                      {group.hasDuplicateInFile && (
                        <Badge variant="warning" className="border-[#EF4444]/40 text-[#F59E0B]">
                          <AlertTriangle className="h-3 w-3 text-[#EF4444]" />
                          Trùng lặp nhiều mục
                        </Badge>
                      )}
                      {group.hasConflictWithDb && (
                        <Badge variant="purple">
                          <Database className="h-3 w-3" />
                          Khác thông tin đang lưu
                        </Badge>
                      )}
                      {renderStagingPlantBadge(
                        group.rows[0]?.batch_source_type,
                        group.rows[0]?.batch_file_name,
                        existing,
                      )}
                    </div>

                    <div className="flex shrink-0 items-center gap-2">
                      {group.pendingRows.length > 0 ? (
                        isManagerOrAdmin ? (
                          <Button
                            size="sm"
                            onClick={() => openResolveGroupModal(group)}
                            icon={<GitMerge className="h-3.5 w-3.5" />}
                          >
                            {checkedInGroup.length > 0
                              ? `Gộp / Đồng bộ ${checkedInGroup.length} dòng đã tích`
                              : `Gộp / Đồng bộ nhóm này (${group.pendingRows.length})`}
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
                  {existing && (
                    <div className="border-b border-[#1E2D4A] bg-[#A855F7]/5 px-4 py-3">
                      <p className="mb-2 flex items-center gap-1.5 text-[11px] font-semibold uppercase tracking-wide text-[#C084FC]">
                        <Database className="h-3.5 w-3.5" />
                        So sánh trực tiếp với bản ghi hiện có trong bộ nhớ
                      </p>
                      <div className="grid gap-3 md:grid-cols-2">
                        <div className="rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-3 text-xs">
                          <div className="mb-1.5 flex items-center justify-between gap-2">
                            <span className="font-semibold text-[#10B981]">
                              Bản ghi đang lưu trong kho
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
                            <div className="col-span-2">
                              <span className="text-[#64748B]">Thông số KT:</span>{' '}
                              <span className="text-[#CBD5E1]">
                                {existing.dac_diem_ky_thuat || '—'}
                              </span>
                            </div>
                            <div>
                              <span className="text-[#64748B]">Tồn H1 / H2:</span>{' '}
                              <strong className="wms-tabular text-[#3B82F6]">
                                {formatOptionalQty(existing.ton_kho_h1)}
                              </strong>{' '}
                              /{' '}
                              <strong className="wms-tabular text-[#14B8A6]">
                                {formatOptionalQty(existing.ton_kho_h2)}
                              </strong>
                            </div>
                            <div>
                              <span className="text-[#64748B]">Min / Max:</span>{' '}
                              <span className="wms-tabular text-[#F59E0B]">
                                {formatOptionalQty(existing.min_qty)} / {formatOptionalQty(existing.max_qty)}
                              </span>
                            </div>
                            <div>
                              <span className="text-[#64748B]">Đơn vị:</span>{' '}
                              <span className="text-[#F1F5F9]">{existing.don_vi || '—'}</span>
                            </div>
                            <div>
                              <span className="text-[#64748B]">Nhà SX:</span>{' '}
                              <span className="text-[#F1F5F9]">{existing.nha_san_xuat || '—'}</span>
                            </div>
                          </div>
                        </div>

                        <div className="rounded-lg border border-[#A855F7]/35 bg-[#090F1C] p-3 text-xs">
                          <div className="mb-1.5 flex items-center justify-between gap-2">
                            <span className="font-semibold text-[#C084FC]">
                              Dữ liệu đối soát mới tiếp nhận
                            </span>
                            <span className="font-mono text-[11px] text-[#F59E0B]">
                              {group.rows[0]?.normalized_ma_vat_tu || group.rows[0]?.raw_ma_vat_tu}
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
                            <div className="col-span-2">
                              <span className="text-[#64748B]">Thông số KT:</span>{' '}
                              <span className="text-[#CBD5E1]">
                                {firstParsed.dac_diem_ky_thuat || '—'}
                              </span>
                            </div>
                            <div>
                              <span className="text-[#64748B]">Tồn H1 / H2:</span>{' '}
                              <strong className="wms-tabular text-[#3B82F6]">
                                {formatOptionalQty(firstParsed.ton_kho_h1)}
                              </strong>{' '}
                              /{' '}
                              <strong className="wms-tabular text-[#14B8A6]">
                                {formatOptionalQty(firstParsed.ton_kho_h2)}
                              </strong>
                            </div>
                            <div>
                              <span className="text-[#64748B]">Min / Max:</span>{' '}
                              <span className="wms-tabular text-[#F59E0B]">
                                {formatOptionalQty(firstParsed.min_qty)} / {formatOptionalQty(firstParsed.max_qty)}
                              </span>
                            </div>
                            <div>
                              <span className="text-[#64748B]">Đơn vị:</span>{' '}
                              <span className="text-[#F1F5F9]">{firstParsed.don_vi || '—'}</span>
                            </div>
                            <div>
                              <span className="text-[#64748B]">Nhà SX:</span>{' '}
                              <span className="text-[#F1F5F9]">{firstParsed.nha_san_xuat || '—'}</span>
                            </div>
                          </div>
                        </div>
                      </div>
                    </div>
                  )}

                  {/* Group Rows Table with inline checkboxes */}
                  <div className="overflow-x-auto">
                    <table className="w-full text-left text-xs">
                      <thead className="border-b border-[#1E2D4A] bg-[#0C1426] text-[10px] uppercase text-[#94A3B8]">
                        <tr>
                          {isManagerOrAdmin && (
                            <th className="w-10 px-3 py-2 text-center">
                              {group.pendingRows.length > 0 && (
                                <input
                                  type="checkbox"
                                  checked={allGroupChecked}
                                  onChange={() => toggleInlineGroupCheck(group)}
                                  title="Tích chọn tất cả dòng chờ xử lý trong nhóm này"
                                  className="h-3.5 w-3.5 cursor-pointer accent-[#3B82F6]"
                                />
                              )}
                            </th>
                          )}
                          <th className="w-12 px-3 py-2 text-center">STT</th>
                          <th className="px-3.5 py-2">Phạm vi kho</th>
                          <th className="px-3.5 py-2">Mã vật tư đối soát</th>
                          <th className="px-3.5 py-2">Tên vật tư &amp; Thông số KT</th>
                          <th className="px-3.5 py-2">ĐVT</th>
                          <th className="px-3.5 py-2">Nhà SX</th>
                          <th className="px-3.5 py-2 text-right">Tồn H1</th>
                          <th className="px-3.5 py-2 text-right">Tồn H2</th>
                          <th className="px-3.5 py-2 text-right">Min / Max</th>
                          <th className="px-3.5 py-2">Trạng thái &amp; Kết quả</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-[#1E2D4A]/60">
                        {group.rows.map((row, rowIdx) => {
                          const p = parseRawPayload(row.raw_payload_json);
                          const isPending = row.resolution_status === 'PENDING';
                          const isChecked = checkedQueueIds.includes(row.queue_id);
                          const nameDiffers =
                            existing &&
                            p.ten_vat_tu &&
                            p.ten_vat_tu.trim().toLowerCase() !==
                              (existing.ten_vat_tu ?? '').trim().toLowerCase();
                          return (
                            <tr
                              key={row.queue_id}
                              className={
                                isChecked
                                  ? 'bg-[#3B82F6]/10 hover:bg-[#3B82F6]/15'
                                  : 'hover:bg-[#16223A]/70'
                              }
                            >
                              {isManagerOrAdmin && (
                                <td className="px-3 py-2.5 text-center">
                                  {isPending ? (
                                    <input
                                      type="checkbox"
                                      checked={isChecked}
                                      onChange={() => toggleInlineRowCheck(row.queue_id)}
                                      className="h-3.5 w-3.5 cursor-pointer accent-[#3B82F6]"
                                    />
                                  ) : (
                                    <span className="text-[#475569]">—</span>
                                  )}
                                </td>
                              )}
                              <td className="wms-tabular px-3 py-2.5 text-center text-[#94A3B8]">
                                {rowIdx + 1}
                              </td>
                              <td className="whitespace-nowrap px-3.5 py-2.5">
                                {renderStagingPlantBadge(row.batch_source_type, row.batch_file_name, existing)}
                              </td>
                              <td className="px-3.5 py-2.5 font-mono text-[11px] font-semibold text-[#F1F5F9]">
                                {row.normalized_ma_vat_tu || row.raw_ma_vat_tu}
                              </td>
                              <td className="max-w-[300px] px-3.5 py-2.5">
                                <p
                                  className={`whitespace-pre-wrap break-words font-medium ${
                                    nameDiffers ? 'text-[#F59E0B]' : 'text-[#F1F5F9]'
                                  }`}
                                >
                                  {p.ten_vat_tu || '—'}
                                </p>
                                {p.dac_diem_ky_thuat && (
                                  <p className="mt-0.5 whitespace-pre-wrap break-words text-[10px] text-[#94A3B8]">
                                    {p.dac_diem_ky_thuat}
                                  </p>
                                )}
                              </td>
                              <td className="px-3.5 py-2.5 text-[#CBD5E1]">{p.don_vi || '—'}</td>
                              <td className="px-3.5 py-2.5 text-[#94A3B8]">{p.nha_san_xuat || '—'}</td>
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
                                    <button
                                      type="button"
                                      onClick={() =>
                                        navigate(`/catalog?q=${encodeURIComponent(row.target_ma_vat_tu!)}`)
                                      }
                                      className="font-mono text-[10px] text-[#10B981] hover:underline"
                                    >
                                      → {row.target_ma_vat_tu}
                                    </button>
                                  )}
                                </div>
                                {row.resolution_note && (
                                  <p className="mt-0.5 text-[10px] text-[#94A3B8]">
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
              Gắn mã + nhập đủ thông số kỹ thuật, Min/Max, SL thực tế nhập, người đặt, mục đích, xưởng → đẩy thẳng vào kho
            </span>
          </div>

          {/* Desktop Table */}
          <div className="hidden overflow-x-clip rounded-xl border border-[#1E2D4A] bg-[#111B2E] md:block">
            <div ref={pendingTableRef} className="overflow-x-auto rounded-t-xl">
              <table className="w-full text-left text-xs">
                <thead className="border-b border-[#1E2D4A] bg-[#090F1C] text-[11px] uppercase text-[#94A3B8]">
                  <tr>
                    <th className="w-12 px-3 py-3 text-center">STT</th>
                    <th className="px-3.5 py-3">Phạm vi kho</th>
                    <th className="px-3.5 py-3">Tình trạng mã</th>
                    <th className="px-3.5 py-3">Tên vật tư &amp; Thông số kỹ thuật</th>
                    <th className="px-3.5 py-3">ĐVT</th>
                    <th className="px-3.5 py-3">Nhà SX</th>
                    <th className="px-3.5 py-3 text-right">Tồn H1</th>
                    <th className="px-3.5 py-3 text-right">Tồn H2</th>
                    <th className="px-3.5 py-3">Trạng thái</th>
                    <th className="px-3.5 py-3 text-right">Thao tác</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#1E2D4A]/60">
                  {pendingCodes.length === 0 ? (
                    <tr>
                      <td colSpan={10} className="px-4 py-10 text-center text-[#94A3B8]">
                        {loading
                          ? 'Đang tải danh sách vật tư chờ gắn mã...'
                          : 'Không có vật tư chờ gắn mã nào khớp bộ lọc.'}
                      </td>
                    </tr>
                  ) : (
                    pendingCodes.map((row, idx) => {
                      const p = parseRawPayload(row.raw_payload_json);
                      return (
                        <tr key={row.pending_id} className="hover:bg-[#16223A]">
                          <td className="wms-tabular px-3 py-2.5 text-center text-[#94A3B8]">
                            {idx + 1}
                          </td>
                          <td className="whitespace-nowrap px-3.5 py-2.5">
                            {renderStagingPlantBadge(row.batch_source_type, row.batch_file_name, null)}
                          </td>
                          <td className="whitespace-nowrap px-3.5 py-2.5">
                            {issueTypeBadge(row.issue_type)}
                          </td>
                          <td className="max-w-[340px] px-3.5 py-2.5">
                            <p className="whitespace-pre-wrap break-words font-medium text-[#F1F5F9]">
                              {p.ten_vat_tu || '—'}
                            </p>
                            {p.dac_diem_ky_thuat && (
                              <p className="mt-0.5 whitespace-pre-wrap break-words text-[11px] text-[#CBD5E1]">
                                {p.dac_diem_ky_thuat}
                              </p>
                            )}
                            {p.xuong_su_dung && (
                              <p className="mt-0.5 text-[11px] text-[#94A3B8]">
                                Xưởng sử dụng: {p.xuong_su_dung}
                              </p>
                            )}
                          </td>
                          <td className="whitespace-nowrap px-3.5 py-2.5 text-[#CBD5E1]">
                            {p.don_vi || '—'}
                          </td>
                          <td className="whitespace-nowrap px-3.5 py-2.5 text-[#94A3B8]">
                            {p.nha_san_xuat || '—'}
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
                              <button
                                type="button"
                                onClick={() =>
                                  navigate(`/catalog?q=${encodeURIComponent(row.assigned_ma_vat_tu!)}`)
                                }
                                className="mt-1 block font-mono text-[11px] font-semibold text-[#10B981] hover:underline"
                              >
                                → {row.assigned_ma_vat_tu}
                              </button>
                            )}
                            {row.note && (
                              <p className="mt-0.5 text-[10px] text-[#94A3B8]">{row.note}</p>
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
                                    Gắn mã &amp; Nhập thông số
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
            <HorizontalScrollBar
              scrollContainerRef={pendingTableRef}
              label="Trượt ngang bảng chờ gắn mã"
            />
          </div>

          {/* Mobile Card View (<768px) */}
          <div className="divide-y divide-[#1E2D4A] overflow-hidden rounded-xl border border-[#1E2D4A] bg-[#111B2E] md:hidden">
            {pendingCodes.length === 0 ? (
              <div className="p-6 text-center text-xs text-[#94A3B8]">
                {loading ? 'Đang tải...' : 'Không có vật tư chờ gắn mã.'}
              </div>
            ) : (
              pendingCodes.map((row, idx) => {
                const p = parseRawPayload(row.raw_payload_json);
                return (
                  <div key={row.pending_id} className="space-y-2 p-3.5 text-xs">
                    <div className="flex items-start justify-between gap-2">
                      <div className="flex flex-wrap items-center gap-1.5">
                        <span className="wms-tabular text-[11px] font-semibold text-[#94A3B8]">
                          #{idx + 1}
                        </span>
                        {renderStagingPlantBadge(row.batch_source_type, row.batch_file_name, null)}
                        {issueTypeBadge(row.issue_type)}
                      </div>
                      <Badge variant={pendingStatusVariant(row.status)}>
                        {pendingStatusLabel(row.status)}
                      </Badge>
                    </div>
                    <p className="font-medium text-[#F1F5F9]">
                      {p.ten_vat_tu || '—'} ({p.don_vi || '—'})
                    </p>
                    {p.dac_diem_ky_thuat && (
                      <p className="text-[11px] text-[#CBD5E1]">{p.dac_diem_ky_thuat}</p>
                    )}
                    <p className="wms-tabular text-[11px] text-[#94A3B8]">
                      Tồn H1:{' '}
                      <strong className="text-[#3B82F6]">{formatOptionalQty(p.ton_kho_h1)}</strong>{' '}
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
                            Gắn mã &amp; Nhập thông số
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
      {/* SUB-TAB 3: SMART READ-ONLY AUDIT LOGS (BEFORE -> AFTER DIFF)          */}
      {/* ===================================================================== */}
      {tab === 'audit' && (
        <div className="space-y-3">
          <AuditReadOnlyBanner />

          <div className="overflow-x-clip rounded-xl border border-[#1E2D4A] bg-[#111B2E]">
            <div ref={auditTableRef} className="overflow-x-auto rounded-t-xl">
              <table className="w-full text-left text-xs">
                <thead className="border-b border-[#1E2D4A] bg-[#090F1C] text-[11px] uppercase text-[#94A3B8]">
                  <tr>
                    <th className="px-3.5 py-3">Thời điểm &amp; Người thực hiện</th>
                    <th className="px-3.5 py-3">Đối tượng / Mã VT</th>
                    <th className="px-3.5 py-3">Hành động</th>
                    <th className="px-3.5 py-3">Chi tiết thay đổi (Trước → Sau)</th>
                    <th className="px-3.5 py-3">Lý do / Ghi chú</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#1E2D4A]/60">
                  {audits.length === 0 ? (
                    <tr>
                      <td colSpan={5} className="px-4 py-10 text-center text-[#94A3B8]">
                        {loading ? 'Đang tải nhật ký thao tác...' : 'Chưa có lịch sử thao tác nào khớp bộ lọc.'}
                      </td>
                    </tr>
                  ) : (
                    audits.map((a, idx) => (
                      <tr
                        key={a.id ?? a.audit_id ?? idx}
                        className="align-top hover:bg-[#16223A]/60"
                      >
                        <td className="whitespace-nowrap px-3.5 py-3">
                          <p className="wms-tabular text-[11px] font-medium text-[#CBD5E1]">
                            {formatDateTime(a.created_at)}
                          </p>
                          <div className="mt-1 flex items-center gap-1.5">
                            <span className="font-mono text-xs font-semibold text-[#F1F5F9]">
                              {a.actor_username}
                            </span>
                            {a.actor_role && <Badge variant="info">{a.actor_role}</Badge>}
                          </div>
                        </td>
                        <td className="px-3.5 py-3">
                          <p className="text-[11px] font-medium text-[#94A3B8]">
                            {getAuditTableLabel(a.entity_table)}
                          </p>
                          {a.entity_id ? (
                            a.entity_table === 'materials' ||
                            a.entity_table === 'warehouse_h1_stock' ||
                            a.entity_table === 'warehouse_h2_stock' ||
                            a.entity_table === 'material_min_max' ? (
                              <button
                                type="button"
                                onClick={() =>
                                  navigate(`/catalog?q=${encodeURIComponent(a.entity_id!)}`)
                                }
                                className="mt-0.5 font-mono text-xs font-semibold text-[#60A5FA] hover:underline"
                              >
                                {a.entity_id}
                              </button>
                            ) : (
                              <p className="mt-0.5 font-mono text-xs text-[#F1F5F9]">{a.entity_id}</p>
                            )
                          ) : (
                            <span className="text-[#64748B]">—</span>
                          )}
                        </td>
                        <td className="whitespace-nowrap px-3.5 py-3">
                          {getAuditActionBadge(a.action_code)}
                        </td>
                        <td className="px-3.5 py-3">
                          <AuditDiffCell audit={a} />
                        </td>
                        <td className="max-w-[220px] whitespace-pre-wrap break-words px-3.5 py-3 text-[#CBD5E1]">
                          {a.reason || '—'}
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
            <HorizontalScrollBar
              scrollContainerRef={auditTableRef}
              label="Trượt ngang Nhật ký thao tác"
            />
          </div>
        </div>
      )}

      {/* ===================================================================== */}
      {/* MODAL 1: RESOLVE DUPLICATE GROUP WITH FULL PRE-FILLED FORM            */}
      {/* ===================================================================== */}
      <Modal
        open={Boolean(resolveGroupTarget)}
        onClose={() => setResolveGroupTarget(null)}
        title={
          resolveGroupTarget
            ? `Gộp / Đồng bộ nhóm mã trùng: ${resolveGroupTarget.normalizedCode}`
            : ''
        }
        subtitle="Chọn các dòng muốn gộp, rà soát thông tin đã điền sẵn (sửa nếu cần hoặc bấm Lưu ngay)"
        maxWidthClass="max-w-4xl"
      >
        {resolveGroupTarget && (
          <form onSubmit={handleResolveGroupSubmit} className="space-y-4">
            {/* Step 1: Select pending rows */}
            <div className="space-y-1.5">
              <div className="flex items-center justify-between gap-2">
                <p className="text-xs font-semibold text-[#F1F5F9]">
                  1. Chọn các dòng trùng muốn gộp ({selectedQueueIds.length} /{' '}
                  {resolveGroupTarget.pendingRows.length} dòng)
                </p>
                <button
                  type="button"
                  onClick={() => {
                    const allIds = resolveGroupTarget.pendingRows.map((r) => r.queue_id);
                    const next = selectedQueueIds.length === allIds.length ? [] : allIds;
                    setSelectedQueueIds(next);
                    const nextPref = next[0] ?? null;
                    setPreferredQueueId(nextPref);
                    if (next.length > 0 && resolutionAction !== 'IGNORE') {
                      setMergeDraft(
                        buildMergeDraft(resolveGroupTarget, next, nextPref, resolutionAction),
                      );
                    }
                  }}
                  className="text-[11px] font-medium text-[#60A5FA] hover:underline"
                >
                  {selectedQueueIds.length === resolveGroupTarget.pendingRows.length
                    ? 'Bỏ chọn tất cả'
                    : 'Chọn tất cả dòng'}
                </button>
              </div>
              <div className="max-h-40 space-y-1.5 overflow-y-auto rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-2.5">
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
                          onChange={() => toggleModalQueueSelection(row.queue_id)}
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

            {/* Step 2: Resolution Action */}
            <div className="space-y-1.5">
              <p className="text-xs font-semibold text-[#F1F5F9]">2. Chọn phương án xử lý</p>
              <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-4">
                {RESOLUTION_ACTIONS.map((opt) => {
                  const active = resolutionAction === opt.value;
                  return (
                    <button
                      key={opt.value}
                      type="button"
                      onClick={() => handleModalActionChange(opt.value)}
                      className={`rounded-xl border p-2.5 text-left transition-all ${
                        active
                          ? `${opt.accent} ring-1 ring-[#3B82F6]`
                          : 'border-[#1E2D4A] bg-[#090F1C] hover:border-[#2A3F66]'
                      }`}
                    >
                      <p className="text-xs font-semibold text-[#F1F5F9]">{opt.title}</p>
                      <p className="mt-1 text-[10px] leading-relaxed text-[#94A3B8]">
                        {opt.description}
                      </p>
                    </button>
                  );
                })}
              </div>
            </div>

            {/* Optional preferred row selector when >1 row selected */}
            {(resolutionAction === 'MERGE_OVERWRITE' || resolutionAction === 'MERGE_SUM') &&
              selectedQueueIds.length > 1 && (
                <Select
                  label="Dòng mẫu dùng để điền sẵn thông tin"
                  value={preferredQueueId ? String(preferredQueueId) : ''}
                  onChange={(e) =>
                    handleModalPreferredChange(e.target.value ? Number(e.target.value) : null)
                  }
                  options={resolveGroupTarget.pendingRows
                    .filter((r) => selectedQueueIds.includes(r.queue_id))
                    .map((r) => {
                      const p = parseRawPayload(r.raw_payload_json);
                      return {
                        value: String(r.queue_id),
                        label: `#${r.queue_id} • R${r.source_row_number} • ${p.ten_vat_tu || '—'} • H1:${formatOptionalQty(p.ton_kho_h1)} / H2:${formatOptionalQty(p.ton_kho_h2)}`,
                      };
                    })}
                />
              )}

            {/* New code input ONLY for ASSIGN_NEW_CODE */}
            {resolutionAction === 'ASSIGN_NEW_CODE' && (
              <Input
                label="Mã vật tư mới chính thức *"
                value={targetMaVatTu}
                onChange={(e) => setTargetMaVatTu(e.target.value)}
                placeholder="vd: 01-18-1775-B"
                required
              />
            )}

            {/* Step 3: Full Pre-filled Material Form (Code locked on merge!) */}
            {resolutionAction !== 'IGNORE' && (
              <MaterialOverrideFields
                mode="merge"
                lockedCode={
                  resolutionAction === 'ASSIGN_NEW_CODE'
                    ? undefined
                    : resolveGroupTarget.normalizedCode
                }
                draft={mergeDraft}
                onChange={setMergeDraft}
                validationError={mergeValidationError}
              />
            )}

            {/* Resolution note */}
            <Input
              label="Ghi chú quyết định (lưu vào Nhật ký thao tác)"
              value={resolutionNote}
              onChange={(e) => setResolutionNote(e.target.value)}
              placeholder="vd: Đã đối chiếu kiểm kê thực tế và đồng bộ vào bộ nhớ..."
            />

            <div className="flex flex-wrap items-center justify-between gap-2 border-t border-[#1E2D4A] pt-3">
              <span className="text-[11px] text-[#94A3B8]">
                {resolutionAction === 'IGNORE'
                  ? 'Các dòng không tích sẽ giữ nguyên trạng thái Chờ xử lý.'
                  : 'Không cần sửa thêm nếu thông số đã đúng — bấm Lưu là đẩy thẳng vào bộ nhớ & Hồ sơ Spare.'}
              </span>
              <div className="flex items-center gap-2">
                <Button variant="secondary" onClick={() => setResolveGroupTarget(null)}>
                  Hủy
                </Button>
                <Button
                  type="submit"
                  loading={resolvingGroup}
                  disabled={
                    selectedQueueIds.length === 0 ||
                    Boolean(mergeValidationError) ||
                    (resolutionAction === 'ASSIGN_NEW_CODE' && !targetMaVatTu.trim()) ||
                    (resolutionAction === 'MERGE_OVERWRITE' && !preferredQueueId)
                  }
                  variant={resolutionAction === 'IGNORE' ? 'danger' : 'primary'}
                  icon={<GitMerge className="h-3.5 w-3.5" />}
                >
                  Lưu &amp; {resolutionActionLabel(resolutionAction)}
                </Button>
              </div>
            </div>
          </form>
        )}
      </Modal>

      {/* ===================================================================== */}
      {/* MODAL 1B: BULK SYNC (SELECTED ROWS OR ALL PENDING)                    */}
      {/* ===================================================================== */}
      <Modal
        open={Boolean(bulkModalMode)}
        onClose={() => setBulkModalMode(null)}
        title={
          bulkModalMode === 'all'
            ? `Đồng bộ TẤT CẢ mã trùng đang chờ (${dupPendingCount.toLocaleString('en-US')} dòng)`
            : `Đồng bộ hàng loạt các dòng đã tích (${checkedQueueIds.length} dòng)`
        }
        subtitle="Hệ thống tự gom theo từng mã vật tư, cập nhật đầy đủ vào bộ nhớ + Hồ sơ Spare và ghi Nhật ký Trước/Sau"
      >
        <form onSubmit={handleBulkSyncSubmit} className="space-y-3.5">
          <Select
            label="Chọn phương án đồng bộ áp dụng *"
            value={bulkAction}
            onChange={(e) =>
              setBulkAction(e.target.value as ResolveDuplicateBulkPayload['resolution_action'])
            }
            options={[
              { value: 'MERGE_SUM', label: 'Gộp & Cộng dồn tồn kho H1/H2 theo từng mã' },
              { value: 'MERGE_OVERWRITE', label: 'Gộp & Ghi đè thông tin theo dòng Excel mới' },
              { value: 'IGNORE', label: 'Bỏ qua toàn bộ các dòng đã chọn' },
            ]}
          />

          <Input
            label="Ghi chú đồng bộ hàng loạt"
            value={bulkNote}
            onChange={(e) => setBulkNote(e.target.value)}
            placeholder="vd: Đồng bộ toàn bộ danh mục Spare H2 sau kiểm tra..."
          />

          <div className="rounded-lg border border-[#3B82F6]/30 bg-[#3B82F6]/10 p-3 text-xs text-[#CBD5E1]">
            Mỗi mã vật tư sau khi đồng bộ sẽ xuất hiện ngay trong <strong>Danh mục vật tư</strong>,{' '}
            <strong>Tồn kho H1/H2</strong> và <strong>Hồ sơ Spare</strong>; toàn bộ thay đổi Trước → Sau đều được lưu lại tại Tab <strong>Nhật ký thao tác</strong>.
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <Button variant="secondary" onClick={() => setBulkModalMode(null)}>
              Hủy
            </Button>
            <Button
              type="submit"
              loading={resolvingBulk}
              variant={bulkAction === 'IGNORE' ? 'danger' : 'primary'}
              icon={<Layers className="h-3.5 w-3.5" />}
            >
              Xác nhận đồng bộ ngay
            </Button>
          </div>
        </form>
      </Modal>

      {/* ===================================================================== */}
      {/* MODAL 2: ASSIGN PENDING CODE WITH FULL FORM (ITEM 1)                  */}
      {/* ===================================================================== */}
      <Modal
        open={Boolean(assignTarget)}
        onClose={() => setAssignTarget(null)}
        title="Gắn mã vật tư chính thức & Nhập thông số kho"
        subtitle="Hoàn thiện thông số kỹ thuật, định mức Min/Max, số lượng thực tế nhập và lưu vào danh mục kho"
        maxWidthClass="max-w-4xl"
      >
        {assignTarget && (
          <form onSubmit={handleAssignPendingSubmit} className="space-y-3.5">
            <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-[#1E2D4A] bg-[#090F1C] px-3.5 py-2.5 text-xs">
              <div className="flex flex-wrap items-center gap-2">
                <span className="text-[#94A3B8]">Phạm vi kho tiếp nhận:</span>
                {renderStagingPlantBadge(
                  assignTarget.batch_source_type,
                  assignTarget.batch_file_name,
                  null,
                )}
              </div>
              {issueTypeBadge(assignTarget.issue_type)}
            </div>

            <Input
              label="Mã vật tư chính thức muốn gắn *"
              value={assignedMaVatTu}
              onChange={(e) => setAssignedMaVatTu(e.target.value)}
              placeholder="vd: 01-18-2045"
              required
            />

            <MaterialOverrideFields
              mode="assign"
              draft={assignDraft}
              onChange={setAssignDraft}
              validationError={assignValidationError}
            />

            <Input
              label="Ghi chú khi gắn mã (lưu vào Nhật ký thao tác)"
              value={assignNote}
              onChange={(e) => setAssignNote(e.target.value)}
              placeholder="vd: Đã xác nhận mã chuẩn, nhập kho thực tế và định mức Min/Max..."
            />

            <div className="flex flex-wrap items-center justify-between gap-2 border-t border-[#1E2D4A] pt-3">
              <span className="text-[11px] text-[#94A3B8]">
                Số lượng thực tế nhập sẽ đẩy thẳng vào tồn kho H1/H2 trong bộ nhớ dữ liệu.
              </span>
              <div className="flex items-center gap-2">
                <Button variant="secondary" onClick={() => setAssignTarget(null)}>
                  Đóng
                </Button>
                <Button
                  type="submit"
                  loading={assigning}
                  disabled={!assignedMaVatTu.trim() || Boolean(assignValidationError)}
                  icon={<Tag className="h-3.5 w-3.5" />}
                >
                  Gắn mã &amp; Lưu vào kho
                </Button>
              </div>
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
        title="Hủy vật tư chờ gắn mã"
        subtitle="Vật tư sẽ chuyển sang trạng thái Đã hủy và không lưu vào danh mục kho"
      >
        <form onSubmit={handleCancelPendingSubmit} className="space-y-3">
          <p className="text-xs text-[#94A3B8]">
            Dòng dữ liệu này sẽ được chuyển sang trạng thái{' '}
            <strong className="text-[#F1F5F9]">Đã hủy</strong> và không đẩy vào danh mục vật tư.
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
