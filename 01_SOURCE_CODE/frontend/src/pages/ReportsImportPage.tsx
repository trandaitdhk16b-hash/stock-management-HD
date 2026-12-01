import { useCallback, useEffect, useMemo, useRef, useState, type ChangeEvent } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import type { ColumnDef } from '@tanstack/react-table';
import {
  AlertTriangle,
  ArrowLeft,
  ArrowRight,
  Check,
  CheckCircle2,
  ChevronLeft,
  ChevronRight,
  Clock,
  Download,
  Eye,
  FileSpreadsheet,
  FileUp,
  History,
  Layers,
  Lock,
  Maximize2,
  Minimize2,
  RefreshCw,
  ScanSearch,
  Search,
  ShieldAlert,
  ShieldCheck,
  ShoppingCart,
  SlidersHorizontal,
  Trash2,
  X,
} from 'lucide-react';
import { triggerBlobDownload } from '../api/client';
import { wmsApi } from '../api/wmsApi';
import { Badge, type BadgeVariant } from '../components/ui/Badge';
import { Button } from '../components/ui/Button';
import { CodeCell } from '../components/ui/CodeCell';
import { DataTable } from '../components/ui/DataTable';
import { HorizontalScrollBar } from '../components/ui/HorizontalScrollBar';
import { Input, Select } from '../components/ui/Input';
import { Modal } from '../components/ui/Modal';
import { useToast } from '../components/ui/Toast';
import { useAuth } from '../contexts/AuthContext';
import type {
  DetectedColumnMapping,
  ExcelColumnInfo,
  ImportBatchDto,
  ImportExecuteResponse,
  ImportPreviewResponse,
  ImportSimulationResponse,
  ImportSimulationRowDto,
  MissingFieldInfo,
  PurchaseOrderPreviewResponse,
  PurchaseOrderPurpose,
  SparePartOverviewDto,
  TheKhoTongRowDto,
} from '../types/wms';
import { formatDateTime, formatQty } from '../utils/format';

type ReportTab = 'smart_import' | 'the_kho_tong' | 'below_min';
type ImportWizardStep = 1 | 2 | 3;
type DemoSubTab = 'clean_new' | 'auto_update' | 'duplicates' | 'pending_codes';
type MapperGroupFilter = 'all' | 'core' | 'warehouse' | 'workshops' | 'attention';

interface SystemFieldSpec {
  field_key: string;
  field_label: string;
  group: 'required' | 'recommended' | 'warehouse' | 'workshops';
  isCoreRequired?: boolean;
}

const SYSTEM_IMPORT_FIELDS: SystemFieldSpec[] = [
  // Nhóm Bắt buộc / Cốt lõi
  { field_key: 'ma_vat_tu', field_label: 'Mã vật tư', group: 'required', isCoreRequired: true },
  { field_key: 'ten_vat_tu', field_label: 'Tên vật tư', group: 'required', isCoreRequired: true },
  { field_key: 'ton_kho_h1', field_label: 'Tồn kho H1', group: 'required', isCoreRequired: true },
  { field_key: 'ton_kho_h2', field_label: 'Tồn kho H2', group: 'required', isCoreRequired: true },
  // Nhóm Khuyến nghị / Thông tin chung
  { field_key: 'don_vi', field_label: 'Đơn vị tính', group: 'recommended' },
  { field_key: 'dac_diem_ky_thuat', field_label: 'Thông số kỹ thuật', group: 'recommended' },
  { field_key: 'nha_san_xuat', field_label: 'Nhà sản xuất', group: 'recommended' },
  { field_key: 'min_qty', field_label: 'Định mức Min', group: 'recommended' },
  { field_key: 'max_qty', field_label: 'Định mức Max', group: 'recommended' },
  { field_key: 'muc_do_uu_tien', field_label: 'Mức độ ưu tiên (1-2-3)', group: 'recommended' },
  { field_key: 'su_dung_2025', field_label: 'Sử dụng năm 2025', group: 'recommended' },
  { field_key: 'su_dung_2026', field_label: 'Sử dụng năm 2026', group: 'recommended' },
  { field_key: 'sl_thuc_te_tong', field_label: 'Tổng SL thực tế trên chuyền', group: 'recommended' },
  { field_key: 'tong_thiet_bi_su_dung', field_label: 'Tổng thiết bị sử dụng', group: 'recommended' },
  { field_key: 'stt', field_label: 'STT', group: 'recommended' },
  // Nhóm Mở rộng Kho H1 / H2
  { field_key: 'h1_vi_tri', field_label: 'H1 - Vị trí', group: 'warehouse' },
  { field_key: 'h1_phan_loai', field_label: 'H1 - Phân loại', group: 'warehouse' },
  { field_key: 'h1_muc_dich', field_label: 'H1 - Mục đích', group: 'warehouse' },
  { field_key: 'h1_nguoi_dat', field_label: 'H1 - Người đặt', group: 'warehouse' },
  { field_key: 'h1_nhom', field_label: 'H1 - Nhóm', group: 'warehouse' },
  { field_key: 'h1_thoi_gian_nhap', field_label: 'H1 - Thời gian nhập', group: 'warehouse' },
  { field_key: 'h2_vi_tri', field_label: 'H2 - Vị trí', group: 'warehouse' },
  { field_key: 'h2_md', field_label: 'H2 - MĐ', group: 'warehouse' },
  { field_key: 'h2_phan_loai', field_label: 'H2 - Phân loại', group: 'warehouse' },
  { field_key: 'h2_muc_dich', field_label: 'H2 - Mục đích', group: 'warehouse' },
  { field_key: 'h2_nguoi_dat', field_label: 'H2 - Người đặt', group: 'warehouse' },
  { field_key: 'h2_nhom', field_label: 'H2 - Nhóm', group: 'warehouse' },
  { field_key: 'h2_thoi_gian_nhap', field_label: 'H2 - Thời gian nhập', group: 'warehouse' },
  // Nhóm Xưởng sử dụng (Thiết bị & SL thực tế 6 xưởng độc lập: BS, PS, ASS, QC, ME, ES)
  { field_key: 'tb_bs', field_label: 'Thiết bị sử dụng - BS', group: 'workshops' },
  { field_key: 'tb_ps', field_label: 'Thiết bị sử dụng - PS', group: 'workshops' },
  { field_key: 'tb_ass', field_label: 'Thiết bị sử dụng - ASS', group: 'workshops' },
  { field_key: 'tb_qc', field_label: 'Thiết bị sử dụng - QC', group: 'workshops' },
  { field_key: 'tb_me', field_label: 'Thiết bị sử dụng - ME', group: 'workshops' },
  { field_key: 'tb_es', field_label: 'Thiết bị sử dụng - ES', group: 'workshops' },
  { field_key: 'tt_bs', field_label: 'SL thực tế - BS', group: 'workshops' },
  { field_key: 'tt_ps', field_label: 'SL thực tế - PS', group: 'workshops' },
  { field_key: 'tt_ass', field_label: 'SL thực tế - ASS', group: 'workshops' },
  { field_key: 'tt_qc', field_label: 'SL thực tế - QC', group: 'workshops' },
  { field_key: 'tt_me', field_label: 'SL thực tế - ME', group: 'workshops' },
  { field_key: 'tt_es', field_label: 'SL thực tế - ES', group: 'workshops' },
];

const MAPPER_GROUP_TITLES: Record<SystemFieldSpec['group'], string> = {
  required: 'Nhóm Bắt buộc / Cốt lõi (Mã VT, Tên VT, Tồn kho H1/H2)',
  recommended: 'Nhóm Khuyến nghị & Định mức (ĐVT, Thông số KT, NSX, Min/Max, Ưu tiên, 2025/2026)',
  warehouse: 'Nhóm Mở rộng Thẻ kho H1 & H2 (Vị trí, Phân loại, MĐ, Mục đích...)',
  workshops: 'Nhóm Phân bổ Xưởng sử dụng (BS, PS, ASS, QC, ME, ES)',
};

const SOURCE_TYPE_OPTIONS = [
  { value: 'AUTO', label: 'Tự động nhận diện' },
  { value: 'SPARE_H1', label: 'Spare H1 — Vật tư dự phòng HTMV1' },
  { value: 'SPARE_H2', label: 'Spare H2 — Vật tư dự phòng HTMV2' },
  { value: 'SPARE_PARTS', label: 'Danh mục Phụ tùng / Tổng hợp' },
  { value: 'THE_KHO_TONG', label: 'Thẻ kho tổng H1 & H2' },
  { value: 'THE_KHO_H1', label: 'Thẻ kho riêng Kho H1' },
  { value: 'THE_KHO_H2', label: 'Thẻ kho riêng Kho H2' },
];

function sourceTypeLabel(sourceType: string | null | undefined): string {
  switch ((sourceType || '').toUpperCase()) {
    case 'AUTO':
      return 'Tự động nhận diện';
    case 'SPARE_H1':
      return 'Vật tư dự phòng Kho H1';
    case 'SPARE_H2':
      return 'Vật tư dự phòng Kho H2';
    case 'SPARE_PARTS':
      return 'Danh mục vật tư dự phòng';
    case 'THE_KHO_TONG':
      return 'Thẻ kho tổng H1 & H2';
    case 'THE_KHO_H1':
      return 'Thẻ kho H1';
    case 'THE_KHO_H2':
      return 'Thẻ kho H2';
    default:
      return sourceType || '—';
  }
}

function batchStatusLabel(status: string | null | undefined): string {
  const upper = (status || '').toUpperCase();
  if (upper.includes('DONE') || upper.includes('SUCCESS') || upper.includes('COMPLETED')) {
    return 'Hoàn tất';
  }
  if (upper.includes('PARTIAL') || upper.includes('WARNING')) {
    return 'Hoàn tất (có lưu ý)';
  }
  if (upper.includes('PENDING') || upper.includes('RUNNING')) {
    return 'Đang xử lý';
  }
  if (upper.includes('FAIL') || upper.includes('ERROR')) {
    return 'Thất bại';
  }
  return status || '—';
}

function formatExcelColumnOption(col: ExcelColumnInfo): string {
  const header = col.header_text?.trim() ? `"${col.header_text.trim()}"` : '"(Trống)"';
  const samples = (col.sample_values ?? [])
    .map((s) => String(s ?? '').trim())
    .filter(Boolean)
    .slice(0, 3)
    .map((s) => (s.length > 26 ? `${s.slice(0, 26)}…` : s));
  const samplePart = samples.length > 0 ? ` (VD: ${samples.join(', ')})` : '';
  return `Cột ${col.excel_col} — ${header}${samplePart}`;
}

function simulationCategoryBadge(category: string): { variant: BadgeVariant; label: string } {
  const upper = (category || '').toUpperCase();
  if (upper.includes('DUPLICATE_IN_FILE')) return { variant: 'purple', label: 'Trùng trong file' };
  if (upper.includes('CONFLICT_WITH_DB')) return { variant: 'danger', label: 'Khác thông tin hiện có' };
  if (upper.includes('PLACEHOLDER_CODE')) return { variant: 'warning', label: 'Mã mới / Chờ cấp' };
  if (upper.includes('EMPTY_CODE')) return { variant: 'danger', label: 'Ô mã trống' };
  if (upper.includes('AMBIGUOUS_CODE')) return { variant: 'purple', label: 'Mã chưa rõ ràng' };
  if (upper.includes('AUTO_UPDATE')) return { variant: 'info', label: 'Tự cập nhật' };
  if (upper.includes('CLEAN')) return { variant: 'success', label: 'Nạp mới' };
  return { variant: 'neutral', label: category || '—' };
}

function renderNullableQty(val: number | null | undefined, colorClass = 'text-[#CBD5E1]') {
  if (val === null || val === undefined) {
    return <span className="text-[#475569]">—</span>;
  }
  return <span className={`wms-tabular font-semibold ${colorClass}`}>{formatQty(val)}</span>;
}

function renderOptText(val: string | null | undefined, maxClass = 'max-w-[140px]') {
  if (!val) return <span className="text-[#475569]">—</span>;
  return (
    <span className={`block truncate text-[#CBD5E1] ${maxClass}`} title={val}>
      {val}
    </span>
  );
}

function isAbortError(err: unknown): boolean {
  return err instanceof Error && err.name === 'AbortError';
}

function formatConfidencePct(confidence: number): string {
  if (!Number.isFinite(confidence)) return '0%';
  const pct = confidence <= 1 ? confidence * 100 : confidence;
  return `${Math.round(pct)}%`;
}

function matchedByBadge(matchedBy: string): { variant: BadgeVariant; label: string } {
  const upper = matchedBy.toUpperCase();
  if (upper.includes('KEY_TRACKING')) return { variant: 'teal', label: 'Theo mã cột' };
  if (upper.includes('MANUAL')) return { variant: 'purple', label: 'Người dùng nối tay' };
  if (upper.includes('FUZZY')) return { variant: 'warning', label: 'Gợi ý gần đúng' };
  if (upper.includes('TEXT')) return { variant: 'info', label: 'Theo tiêu đề' };
  return { variant: 'neutral', label: matchedBy };
}

function batchStatusBadge(status: string): BadgeVariant {
  const upper = status.toUpperCase();
  if (upper.includes('DONE') || upper.includes('SUCCESS') || upper.includes('COMPLETED')) {
    return 'success';
  }
  if (upper.includes('PARTIAL') || upper.includes('WARNING') || upper.includes('PENDING')) {
    return 'warning';
  }
  if (upper.includes('FAIL') || upper.includes('ERROR')) return 'danger';
  return 'info';
}

function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
}

interface FragmentGroupRowsProps {
  groupTitle: string;
  fields: SystemFieldSpec[];
  detectedColumnMap: Record<string, DetectedColumnMapping>;
  missingFieldMap: Record<string, MissingFieldInfo>;
  lowConfidenceMap: Record<string, DetectedColumnMapping>;
  columnOverrides: Record<string, string>;
  allExcelColumns: ExcelColumnInfo[];
  onChangeMapping: (fieldKey: string, excelCol: string) => void;
}

function FragmentGroupRows({
  groupTitle,
  fields,
  detectedColumnMap,
  missingFieldMap,
  lowConfidenceMap,
  columnOverrides,
  allExcelColumns,
  onChangeMapping,
}: FragmentGroupRowsProps) {
  return (
    <>
      <tr className="bg-[#0B1324]">
        <td
          colSpan={4}
          className="px-3 py-1.5 text-[11px] font-bold uppercase tracking-wider text-[#93C5FD]"
        >
          {groupTitle}
        </td>
      </tr>
      {fields.map((field) => {
        const detected = detectedColumnMap[field.field_key];
        const missing = missingFieldMap[field.field_key];
        const lowConf = lowConfidenceMap[field.field_key];
        const hasOverride = Object.prototype.hasOwnProperty.call(columnOverrides, field.field_key);
        const selectedCol = hasOverride
          ? columnOverrides[field.field_key]
          : (detected?.excel_col ?? '');

        const isStillMissing = Boolean(missing && !selectedCol);
        const isLowConfAttention = Boolean(lowConf && !hasOverride);
        const isManuallyMapped = Boolean(hasOverride && selectedCol);

        const rowClass = isStillMissing
          ? 'border-l-4 border-l-[#EF4444] bg-[#EF4444]/10 hover:bg-[#EF4444]/15'
          : isLowConfAttention
            ? 'border-l-4 border-l-[#F59E0B] bg-[#F59E0B]/10 hover:bg-[#F59E0B]/15'
            : isManuallyMapped
              ? 'border-l-4 border-l-[#A855F7] bg-[#A855F7]/5 hover:bg-[#16223A]/70'
              : 'hover:bg-[#16223A]/60';

        const selectBorderClass = isStillMissing
          ? 'border-[#EF4444] bg-[#1F0E16] text-[#FECACA] focus:border-[#EF4444]'
          : isLowConfAttention
            ? 'border-[#F59E0B] bg-[#1E190C] text-[#FDE68A] focus:border-[#F59E0B]'
            : isManuallyMapped
              ? 'border-[#A855F7]/70 bg-[#090F1C] text-[#E9D5FF] focus:border-[#A855F7]'
              : 'border-[#1E2D4A] bg-[#090F1C] text-[#F1F5F9] focus:border-[#3B82F6]';

        const matchBadge = detected ? matchedByBadge(detected.matched_by) : null;
        const selectedExcelInfo = selectedCol
          ? allExcelColumns.find((c) => c.excel_col.toUpperCase() === selectedCol.toUpperCase())
          : undefined;

        return (
          <tr key={field.field_key} className={rowClass}>
            <td className="px-3 py-2 align-top">
              <div className="flex flex-wrap items-center gap-1.5">
                <span className="font-medium text-[#F1F5F9]">{field.field_label}</span>
                {(field.isCoreRequired || missing) && (
                  <span className="rounded bg-[#EF4444]/20 px-1 py-0.5 text-[10px] font-semibold text-[#FCA5A5]">
                    Bắt buộc
                  </span>
                )}
              </div>
              {missing && (
                <p
                  className={`mt-1 text-[11px] leading-snug ${
                    isStillMissing ? 'font-medium text-[#FCA5A5]' : 'text-[#6EE7B7]'
                  }`}
                >
                  {isStillMissing
                    ? `⚠ ${missing.reason}`
                    : `✓ Đã nối thủ công sang Cột ${selectedCol}`}
                </p>
              )}
              {isLowConfAttention && !missing && (
                <p className="mt-1 text-[11px] text-[#FCD34D]">
                  ⚠ Độ tin cậy thấp — vui lòng kiểm tra mẫu dữ liệu cột {detected?.excel_col}
                </p>
              )}
            </td>

            <td className="px-3 py-2 align-top">
              {isStillMissing ? (
                <Badge variant="danger">Thiếu bắt buộc</Badge>
              ) : isManuallyMapped ? (
                <Badge variant="purple">Người dùng nối tay</Badge>
              ) : isLowConfAttention ? (
                <Badge variant="warning">Độ tin cậy thấp</Badge>
              ) : matchBadge && selectedCol ? (
                <Badge variant={matchBadge.variant}>{matchBadge.label}</Badge>
              ) : (
                <Badge variant="neutral">Không dùng</Badge>
              )}
            </td>

            <td className="wms-tabular px-3 py-2 text-right align-top font-semibold">
              {isStillMissing ? (
                <span className="text-[#EF4444]">0%</span>
              ) : isManuallyMapped ? (
                <span className="text-[#C084FC]">100%</span>
              ) : detected && selectedCol ? (
                <span className={isLowConfAttention ? 'text-[#F59E0B]' : 'text-[#10B981]'}>
                  {formatConfidencePct(detected.confidence)}
                </span>
              ) : (
                <span className="text-[#475569]">—</span>
              )}
            </td>

            <td className="px-3 py-2 align-top">
              <select
                value={selectedCol}
                onChange={(e) => onChangeMapping(field.field_key, e.target.value)}
                aria-label={`Chọn cột Excel cho ${field.field_label}`}
                className={`h-8 w-full rounded-md border px-2.5 text-xs focus:outline-none ${selectBorderClass}`}
              >
                <option value="">-- Không dùng / Chưa nối --</option>
                {allExcelColumns.map((col) => (
                  <option key={`${field.field_key}-${col.excel_col}`} value={col.excel_col}>
                    {formatExcelColumnOption(col)}
                  </option>
                ))}
                {selectedCol &&
                  !allExcelColumns.some(
                    (c) => c.excel_col.toUpperCase() === selectedCol.toUpperCase(),
                  ) && (
                    <option value={selectedCol}>
                      Cột {selectedCol} — (Đang gán thủ công)
                    </option>
                  )}
              </select>
              {selectedExcelInfo && selectedExcelInfo.sample_values.length > 0 && (
                <p className="mt-1 truncate text-[11px] text-[#94A3B8]">
                  Mẫu dữ liệu:{' '}
                  <span className="font-mono text-[#CBD5E1]">
                    {selectedExcelInfo.sample_values.slice(0, 3).join('  |  ')}
                  </span>
                </p>
              )}
            </td>
          </tr>
        );
      })}
    </>
  );
}

export function ReportsImportPage() {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const {
    tableDensity,
    isAdmin,
    selectedWarehouse,
    globalRefreshNonce,
    refreshDashboardSummary,
  } = useAuth();
  const { pushToast } = useToast();

  const initialTabParam = searchParams.get('tab');
  const initialTab: ReportTab =
    initialTabParam === 'the_kho_tong' || initialTabParam === 'below_min'
      ? initialTabParam
      : 'smart_import';

  const [activeTab, setActiveTab] = useState<ReportTab>(initialTab);

  const handleTabChange = (tab: ReportTab) => {
    setActiveTab(tab);
    setSearchParams({ tab }, { replace: true });
  };

  // ==================== TAB 1: SMART EXCEL IMPORT 3-STEP SAFE WIZARD & RESET DB ====================
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const [wizardStep, setWizardStep] = useState<ImportWizardStep>(1);
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [sourceType, setSourceType] = useState<string>('AUTO');
  const [columnOverrides, setColumnOverrides] = useState<Record<string, string>>({});
  const [mapperGroupFilter, setMapperGroupFilter] = useState<MapperGroupFilter>('all');
  const [resetBeforeImport, setResetBeforeImport] = useState(false);

  const [previewLoading, setPreviewLoading] = useState(false);
  const [previewError, setPreviewError] = useState<string | null>(null);
  const [previewResult, setPreviewResult] = useState<ImportPreviewResponse | null>(null);

  const [simulationLoading, setSimulationLoading] = useState(false);
  const [simulationError, setSimulationError] = useState<string | null>(null);
  const [simulationResult, setSimulationResult] = useState<ImportSimulationResponse | null>(null);
  const [demoSubTab, setDemoSubTab] = useState<DemoSubTab>('clean_new');
  const [demoRowLimit, setDemoRowLimit] = useState<number>(50);
  const [demoSearchQuery, setDemoSearchQuery] = useState('');
  const [demoTableExpanded, setDemoTableExpanded] = useState(false);
  const demoTableScrollRef = useRef<HTMLDivElement>(null);
  const step1SampleTableRef = useRef<HTMLDivElement>(null);
  const [userApprovedChecked, setUserApprovedChecked] = useState(false);

  const [executeLoading, setExecuteLoading] = useState(false);
  const [executeError, setExecuteError] = useState<string | null>(null);
  const [executeResult, setExecuteResult] = useState<ImportExecuteResponse | null>(null);

  // Import batches history
  const [batchPage, setBatchPage] = useState(1);
  const batchPageSize = 10;
  const [batches, setBatches] = useState<ImportBatchDto[]>([]);
  const [batchesTotal, setBatchesTotal] = useState(0);
  const [batchesLoading, setBatchesLoading] = useState(false);
  const [batchesError, setBatchesError] = useState<string | null>(null);

  // Reset DB Modal (ADMIN only)
  const [resetModalOpen, setResetModalOpen] = useState(false);
  const [resetConfirmCode, setResetConfirmCode] = useState('');
  const [resetReason, setResetReason] = useState('');
  const [resetLoading, setResetLoading] = useState(false);

  // ==================== TAB 2: THẺ KHO TỔNG H1+H2 (v_the_kho_tong) ====================
  const theKhoTableRef = useRef<HTMLDivElement>(null);
  const [tkSearchText, setTkSearchText] = useState('');
  const [tkAppliedQ, setTkAppliedQ] = useState('');
  const [tkPage, setTkPage] = useState(1);
  const [tkPageSize, setTkPageSize] = useState(50);
  const [tkItems, setTkItems] = useState<TheKhoTongRowDto[]>([]);
  const [tkTotal, setTkTotal] = useState(0);
  const [tkLoading, setTkLoading] = useState(false);
  const [tkError, setTkError] = useState<string | null>(null);
  const [tkReloadTick, setTkReloadTick] = useState(0);
  const [exportWarehouseScope, setExportWarehouseScope] = useState<'ALL' | 'H1' | 'H2'>('ALL');
  const [exportingXlsx, setExportingXlsx] = useState(false);

  // ==================== TAB 3: VẬT TƯ DƯỚI MIN ====================
  const [bmSearchText, setBmSearchText] = useState('');
  const [bmAppliedQ, setBmAppliedQ] = useState('');
  const [workshopFilter, setWorkshopFilter] = useState('');
  const [bmPage, setBmPage] = useState(1);
  const [bmPageSize] = useState(50);
  const [bmItems, setBmItems] = useState<SparePartOverviewDto[]>([]);
  const [bmTotal, setBmTotal] = useState(0);
  const [bmLoading, setBmLoading] = useState(false);
  const [bmError, setBmError] = useState<string | null>(null);
  const [bmReloadTick, setBmReloadTick] = useState(0);
  const [poPurpose, setPoPurpose] = useState<PurchaseOrderPurpose>('NONE');
  const [poPreviewH1, setPoPreviewH1] = useState<PurchaseOrderPreviewResponse | null>(null);
  const [poPreviewH2, setPoPreviewH2] = useState<PurchaseOrderPreviewResponse | null>(null);
  const [exportingPoPlant, setExportingPoPlant] = useState<'H1' | 'H2' | null>(null);

  // Sync URL ?tab=... changes
  useEffect(() => {
    const param = searchParams.get('tab');
    if (param === 'smart_import' || param === 'the_kho_tong' || param === 'below_min') {
      setActiveTab(param);
    }
  }, [searchParams]);

  // Keep export warehouse scope synced with global Header warehouse toggle
  useEffect(() => {
    setExportWarehouseScope(selectedWarehouse);
  }, [selectedWarehouse]);

  // Load import batches
  const loadImportBatches = useCallback(async (pageToLoad = batchPage) => {
    setBatchesLoading(true);
    setBatchesError(null);
    try {
      const res = await wmsApi.getImportBatches(pageToLoad, batchPageSize);
      setBatches(res.items);
      setBatchesTotal(res.total);
    } catch (err) {
      setBatchesError(
        err instanceof Error
          ? err.message
          : 'Không tải được lịch sử các đợt Import.',
      );
      setBatches([]);
      setBatchesTotal(0);
    } finally {
      setBatchesLoading(false);
    }
  }, [batchPage]);

  useEffect(() => {
    if (activeTab === 'smart_import') {
      void loadImportBatches(batchPage);
    }
  }, [activeTab, batchPage, loadImportBatches]);

  // Debounce 250ms for Tab 2 (Thẻ kho tổng)
  useEffect(() => {
    const timer = window.setTimeout(() => {
      const trimmed = tkSearchText.trim();
      setTkAppliedQ((prev) => {
        if (prev !== trimmed) {
          setTkPage(1);
        }
        return trimmed;
      });
    }, 250);
    return () => window.clearTimeout(timer);
  }, [tkSearchText]);

  // Fetch Tab 2 with AbortController
  useEffect(() => {
    if (activeTab !== 'the_kho_tong') return;
    const controller = new AbortController();
    setTkLoading(true);
    setTkError(null);

    wmsApi
      .getTheKhoTong(
        {
          q: tkAppliedQ || undefined,
          warehouse: selectedWarehouse,
          page: tkPage,
          page_size: tkPageSize,
        },
        controller.signal,
      )
      .then((res) => {
        if (controller.signal.aborted) return;
        setTkItems(res.items);
        setTkTotal(res.total);
      })
      .catch((err) => {
        if (controller.signal.aborted || isAbortError(err)) return;
        setTkError(
          err instanceof Error
            ? err.message
            : 'Không tải được dữ liệu Thẻ kho tổng.',
        );
        setTkItems([]);
        setTkTotal(0);
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setTkLoading(false);
        }
      });

    return () => controller.abort();
  }, [activeTab, tkAppliedQ, selectedWarehouse, tkPage, tkPageSize, tkReloadTick, globalRefreshNonce]);

  // Debounce 250ms for Tab 3 (Vật tư dưới Min)
  useEffect(() => {
    const timer = window.setTimeout(() => {
      const trimmed = bmSearchText.trim();
      setBmAppliedQ((prev) => {
        if (prev !== trimmed) {
          setBmPage(1);
        }
        return trimmed;
      });
    }, 250);
    return () => window.clearTimeout(timer);
  }, [bmSearchText]);

  // Fetch Tab 3 with AbortController
  useEffect(() => {
    if (activeTab !== 'below_min') return;
    const controller = new AbortController();
    setBmLoading(true);
    setBmError(null);

    wmsApi
      .getOverview(
        {
          q: bmAppliedQ || undefined,
          workshop: workshopFilter || undefined,
          below_min_only: true,
          warehouse: selectedWarehouse,
          page: bmPage,
          page_size: bmPageSize,
        },
        controller.signal,
      )
      .then((res) => {
        if (controller.signal.aborted) return;
        setBmItems(res.items);
        setBmTotal(res.total);
      })
      .catch((err) => {
        if (controller.signal.aborted || isAbortError(err)) return;
        setBmError(
          err instanceof Error
            ? err.message
            : 'Không tải được danh sách vật tư dưới Min.',
        );
        setBmItems([]);
        setBmTotal(0);
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setBmLoading(false);
        }
      });

    return () => controller.abort();
  }, [
    activeTab,
    bmAppliedQ,
    workshopFilter,
    selectedWarehouse,
    bmPage,
    bmPageSize,
    bmReloadTick,
    globalRefreshNonce,
  ]);

  // Fetch H1 & H2 Purchase Order (< Min) preview counts when on Tab 3
  useEffect(() => {
    if (activeTab !== 'below_min') return;
    const controller = new AbortController();
    Promise.all([
      wmsApi.getPurchaseOrderPreview({ plant: 'H1', q: bmAppliedQ || undefined }, controller.signal),
      wmsApi.getPurchaseOrderPreview({ plant: 'H2', q: bmAppliedQ || undefined }, controller.signal),
    ])
      .then(([resH1, resH2]) => {
        if (controller.signal.aborted) return;
        setPoPreviewH1(resH1);
        setPoPreviewH2(resH2);
      })
      .catch(() => {
        // Non-blocking: overview below-min table still works independently
      });

    return () => controller.abort();
  }, [activeTab, bmAppliedQ, bmReloadTick]);

  // ==================== SMART IMPORT 3-STEP SAFE HANDLERS ====================
  const cleanColumnOverrides = useMemo(() => {
    const cleaned: Record<string, string> = {};
    Object.entries(columnOverrides).forEach(([k, v]) => {
      const val = v.trim().toUpperCase();
      if (val) cleaned[k] = val;
    });
    return cleaned;
  }, [columnOverrides]);

  const detectedColumnMap = useMemo(() => {
    const map: Record<string, DetectedColumnMapping> = {};
    previewResult?.detected_columns.forEach((col) => {
      map[col.field_key] = col;
    });
    return map;
  }, [previewResult]);

  const missingFieldMap = useMemo(() => {
    const map: Record<string, MissingFieldInfo> = {};
    (previewResult?.missing_required_fields ?? []).forEach((m) => {
      map[m.field_key] = m;
    });
    return map;
  }, [previewResult]);

  const lowConfidenceMap = useMemo(() => {
    const map: Record<string, DetectedColumnMapping> = {};
    (previewResult?.low_confidence_fields ?? []).forEach((col) => {
      map[col.field_key] = col;
    });
    return map;
  }, [previewResult]);

  const allExcelColumns = useMemo<ExcelColumnInfo[]>(() => {
    if (previewResult?.all_excel_columns && previewResult.all_excel_columns.length > 0) {
      return previewResult.all_excel_columns;
    }
    if (!previewResult) return [];
    const byCol = new Map<string, ExcelColumnInfo>();
    previewResult.detected_columns.forEach((c) => {
      if (!byCol.has(c.excel_col)) {
        byCol.set(c.excel_col, {
          excel_col: c.excel_col,
          col_index: c.col_index,
          header_text: c.header_text,
          sample_values: [],
        });
      }
    });
    return Array.from(byCol.values()).sort((a, b) => a.col_index - b.col_index);
  }, [previewResult]);

  const missingRequiredList = useMemo(
    () => previewResult?.missing_required_fields ?? [],
    [previewResult],
  );

  const lowConfidenceList = useMemo(
    () => previewResult?.low_confidence_fields ?? [],
    [previewResult],
  );

  const unresolvedMissingFields = useMemo(
    () =>
      missingRequiredList.filter((m) => {
        const overridden = columnOverrides[m.field_key];
        return !overridden || !overridden.trim();
      }),
    [missingRequiredList, columnOverrides],
  );

  const hasMissingRequired = missingRequiredList.length > 0;
  const hasOnlyLowConfidence = !hasMissingRequired && lowConfidenceList.length > 0;

  const canProceedToSimulation = useMemo(() => {
    if (!selectedFile || !previewResult) return false;
    return unresolvedMissingFields.length === 0;
  }, [selectedFile, previewResult, unresolvedMissingFields]);

  // Include confirmed low-confidence mappings explicitly so Backend records them as user-confirmed (MANUAL_OVERRIDE)
  const effectiveMappingPayload = useMemo(() => {
    const merged: Record<string, string> = { ...cleanColumnOverrides };
    for (const col of lowConfidenceList) {
      if (!merged[col.field_key] && col.excel_col) {
        merged[col.field_key] = col.excel_col;
      }
    }
    return Object.keys(merged).length > 0 ? merged : undefined;
  }, [cleanColumnOverrides, lowConfidenceList]);

  const invalidateStep2AndStep3 = useCallback(() => {
    setSimulationResult(null);
    setSimulationError(null);
    setUserApprovedChecked(false);
    setExecuteResult(null);
    setExecuteError(null);
    setWizardStep(1);
  }, []);

  const handleColumnDropdownChange = (fieldKey: string, excelCol: string) => {
    const normalized = excelCol.trim().toUpperCase();
    const detectedCol = detectedColumnMap[fieldKey]?.excel_col ?? '';
    setColumnOverrides((prev) => {
      const next = { ...prev };
      if (!normalized && !detectedCol) {
        delete next[fieldKey];
      } else if (normalized === detectedCol && !missingFieldMap[fieldKey]) {
        delete next[fieldKey];
      } else {
        next[fieldKey] = normalized;
      }
      return next;
    });
    // Bất kỳ thay đổi nào ở Dropdown nối cột đều lập tức vô hiệu hóa Demo Bước 2
    invalidateStep2AndStep3();
  };

  const handleFilePicked = (file: File | null) => {
    setSelectedFile(file);
    setPreviewResult(null);
    setPreviewError(null);
    setColumnOverrides({});
    setMapperGroupFilter('all');
    invalidateStep2AndStep3();
  };

  const handleFileInputChange = (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0] ?? null;
    handleFilePicked(file);
  };

  const handleResetWizardForNewFile = () => {
    handleFilePicked(null);
    setResetBeforeImport(false);
    if (fileInputRef.current) fileInputRef.current.value = '';
  };

  const handlePreviewImport = async () => {
    if (!selectedFile) {
      pushToast('warning', 'Chưa chọn file Excel', 'Vui lòng chọn file .xlsx trước khi phân tích.');
      return;
    }
    setPreviewLoading(true);
    setPreviewError(null);
    setSimulationError(null);
    setExecuteError(null);
    try {
      const res = await wmsApi.previewExcelImport(
        selectedFile,
        sourceType,
        effectiveMappingPayload,
      );
      setPreviewResult(res);
      setSimulationResult(null);
      setUserApprovedChecked(false);
      setExecuteResult(null);
      setWizardStep(1);

      const missingCount = res.missing_required_fields?.length ?? 0;
      const lowConfCount = res.low_confidence_fields?.length ?? 0;
      if (missingCount > 0) {
        pushToast(
          'warning',
          'Cần nối cột bắt buộc trước khi xem Demo',
          `Còn thiếu ${missingCount} cột bắt buộc trên Sheet "${res.sheet_name}". Vui lòng chọn cột tương ứng từ danh sách Excel.`,
        );
      } else if (lowConfCount > 0) {
        pushToast(
          'info',
          'Đã đủ cột bắt buộc — cần kiểm tra nhanh các cột viền vàng',
          `Có ${lowConfCount} cột độ tin cậy dưới 85% trên Sheet "${res.sheet_name}". Nếu thấy đã khớp đúng, bạn có thể bấm "Tiếp tục → Xem Demo Bước 2" ngay.`,
        );
      } else {
        pushToast(
          'success',
          'Nhận diện cột chuẩn thành công',
          `Mẫu ${sourceTypeLabel(res.detected_source_type)} • Sheet "${res.sheet_name}" • ${res.detected_columns.length} cột khớp. Bạn có thể sang Bước 2 xem Demo ngay.`,
        );
      }
    } catch (err) {
      const msg =
        err instanceof Error
          ? err.message
          : 'Không thể phân tích file Excel. Vui lòng kiểm tra lại file.';
      setPreviewError(msg);
      pushToast('error', 'Lỗi phân tích file Excel', msg);
    } finally {
      setPreviewLoading(false);
    }
  };

  const handleSimulateImport = async () => {
    if (!selectedFile || !previewResult) {
      pushToast('warning', 'Chưa phân tích file', 'Vui lòng hoàn tất Bước 1 trước khi chạy Demo.');
      return;
    }
    if (!canProceedToSimulation) {
      pushToast(
        'warning',
        'Thiếu cột bắt buộc',
        'Vui lòng nối đầy đủ các cột bắt buộc đang báo đỏ trước khi chạy Demo mô phỏng.',
      );
      return;
    }

    setSimulationLoading(true);
    setSimulationError(null);
    setExecuteError(null);
    setUserApprovedChecked(false);
    try {
      const effectiveSourceType =
        sourceType !== 'AUTO' ? sourceType : previewResult.detected_source_type || undefined;
      const res = await wmsApi.simulateExcelImport(selectedFile, {
        sourceType: effectiveSourceType,
        columnMapping: effectiveMappingPayload,
        resetBeforeImport: isAdmin && resetBeforeImport,
      });
      setSimulationResult(res);
      setExecuteResult(null);

      // Sync latest tracking metadata back into previewResult if missing/low-confidence changed
      setPreviewResult((prev) =>
        prev
          ? {
              ...prev,
              detected_source_type: res.detected_source_type,
              sheet_name: res.sheet_name,
              tracking_status: res.tracking_status,
              preview_token: res.preview_token,
              detected_columns: res.detected_columns,
              all_excel_columns:
                res.all_excel_columns.length > 0
                  ? res.all_excel_columns
                  : prev.all_excel_columns,
              missing_required_fields: res.missing_required_fields,
              low_confidence_fields: res.low_confidence_fields,
              unmapped_headers: res.unmapped_headers,
            }
          : prev,
      );

      // Chọn sẵn sub-tab có dữ liệu đầu tiên
      if (res.sample_clean_new.length > 0 || res.clean_new_count > 0) {
        setDemoSubTab('clean_new');
      } else if (res.sample_auto_update.length > 0 || res.auto_update_count > 0) {
        setDemoSubTab('auto_update');
      } else if (
        res.sample_duplicates.length > 0 ||
        res.duplicate_in_file_count + res.conflict_with_db_count > 0
      ) {
        setDemoSubTab('duplicates');
      } else if (res.sample_pending_codes.length > 0 || res.pending_code_count > 0) {
        setDemoSubTab('pending_codes');
      } else {
        setDemoSubTab('clean_new');
      }

      if (res.tracking_status === 'NEEDS_COLUMN_MAPPING' || !res.can_approve) {
        setWizardStep(1);
        pushToast(
          'warning',
          'Chưa đủ điều kiện phê duyệt Demo',
          `Vẫn còn ${res.missing_required_fields.length} cột bắt buộc chưa hợp lệ. Vui lòng kiểm tra lại nối cột ở Bước 1.`,
        );
      } else {
        setWizardStep(2);
        pushToast(
          'info',
          'Đã tạo bản Demo mô phỏng (Chưa ghi dữ liệu)',
          `Dự kiến đọc ${res.total_rows.toLocaleString('en-US')} dòng • Mới: ${res.clean_new_count.toLocaleString('en-US')} • Cập nhật: ${res.auto_update_count.toLocaleString('en-US')} • Trùng: ${(res.duplicate_in_file_count + res.conflict_with_db_count).toLocaleString('en-US')} • Chờ mã: ${res.pending_code_count.toLocaleString('en-US')}.`,
        );
      }
    } catch (err) {
      const msg =
        err instanceof Error
          ? err.message
          : 'Chạy Demo mô phỏng thất bại.';
      setSimulationError(msg);
      pushToast('error', 'Lỗi chạy Demo mô phỏng', msg);
    } finally {
      setSimulationLoading(false);
    }
  };

  const handleExecuteImport = async () => {
    if (!selectedFile || !simulationResult) {
      pushToast(
        'warning',
        'Chưa có bản Demo hợp lệ',
        'Bắt buộc chạy Demo mô phỏng ở Bước 2 trước khi duyệt lưu vào hệ thống.',
      );
      return;
    }
    if (!simulationResult.can_approve || !simulationResult.preview_token) {
      pushToast(
        'error',
        'Bị chặn Import an toàn',
        'Bản Demo hiện tại chưa đủ điều kiện duyệt. Vui lòng chạy lại Demo mô phỏng ở Bước 2.',
      );
      return;
    }
    if (!userApprovedChecked) {
      pushToast(
        'warning',
        'Chưa tích xác nhận duyệt',
        'Vui lòng tích vào ô xác nhận đã kiểm tra ánh xạ cột và dữ liệu Demo trước khi lưu.',
      );
      return;
    }

    setExecuteLoading(true);
    setExecuteError(null);
    try {
      const effectiveSourceType =
        sourceType !== 'AUTO' ? sourceType : simulationResult.detected_source_type || undefined;
      const res = await wmsApi.executeExcelImport(selectedFile, {
        sourceType: effectiveSourceType,
        columnMapping: effectiveMappingPayload,
        resetBeforeImport: isAdmin && resetBeforeImport,
        previewToken: simulationResult.preview_token,
        userApproved: true,
      });
      setExecuteResult(res);
      setWizardStep(3);
      pushToast(
        'success',
        `Đã duyệt & hoàn tất đợt nhập #${res.batch_id}`,
        `Đọc ${res.total_rows.toLocaleString('en-US')} dòng • Nạp mới ${res.clean_rows.toLocaleString('en-US')} • Cập nhật ${res.auto_updated_rows.toLocaleString('en-US')} • Trùng ${res.duplicate_rows.toLocaleString('en-US')} • Chờ gắn mã ${res.pending_code_rows.toLocaleString('en-US')}.`,
      );
      setBatchPage(1);
      await Promise.all([refreshDashboardSummary(), loadImportBatches(1)]);
    } catch (err) {
      const msg =
        err instanceof Error
          ? err.message
          : 'Thực thi Import thất bại.';
      setExecuteError(msg);
      pushToast('error', 'Lỗi duyệt & lưu dữ liệu', msg);
    } finally {
      setExecuteLoading(false);
    }
  };

  const handleConfirmResetDb = async () => {
    if (!isAdmin) return;
    if (resetConfirmCode.trim() !== 'RESET_DATA') {
      pushToast('warning', 'Sai mã xác nhận', 'Vui lòng gõ chính xác RESET_DATA để xác nhận.');
      return;
    }
    if (!resetReason.trim()) {
      pushToast('warning', 'Thiếu lý do', 'Bắt buộc nhập lý do xóa sạch dữ liệu cũ.');
      return;
    }
    setResetLoading(true);
    try {
      const res = await wmsApi.resetCoreData('RESET_DATA', resetReason.trim());
      pushToast(
        'success',
        'Đã xóa sạch dữ liệu cũ (Reset DB)',
        res.message || 'Toàn bộ danh mục vật tư, tồn kho H1/H2, danh sách trùng & chờ gắn mã đã được làm sạch.',
      );
      setResetModalOpen(false);
      setResetConfirmCode('');
      setResetReason('');
      setPreviewResult(null);
      invalidateStep2AndStep3();
      setBatchPage(1);
      await Promise.all([refreshDashboardSummary(), loadImportBatches(1)]);
    } catch (err) {
      const msg =
        err instanceof Error
          ? err.message
          : 'Không thể xóa sạch dữ liệu cũ.';
      pushToast('error', 'Reset DB thất bại', msg);
    } finally {
      setResetLoading(false);
    }
  };

  // ==================== EXECUTIVE EXCEL (.XLSX) EXPORTS ====================
  const handleExportTheKhoTongXlsx = async () => {
    setExportingXlsx(true);
    try {
      const { blob, filename } = await wmsApi.exportTheKhoTongXlsx({
        q: tkAppliedQ || undefined,
        warehouse: exportWarehouseScope,
      });
      triggerBlobDownload(blob, filename);
      const scopeLabel =
        exportWarehouseScope === 'H1'
          ? 'Kho H1 (HTMV1)'
          : exportWarehouseScope === 'H2'
            ? 'Kho H2 (HTMV2)'
            : 'Tổng H1 & H2';
      pushToast(
        'success',
        `Đã xuất Excel Thẻ kho ${scopeLabel}`,
        `File ${filename} đã kèm định mức Min/Max, trạng thái tồn kho tô màu, SL đang đặt hàng và công thức tổng hợp.`,
      );
    } catch (err) {
      pushToast(
        'error',
        'Xuất Excel Thẻ kho tổng thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setExportingXlsx(false);
    }
  };

  const handleExportBelowMinXlsx = async () => {
    setExportingXlsx(true);
    try {
      const { blob, filename } = await wmsApi.exportBelowMinXlsx({
        q: bmAppliedQ || undefined,
        workshop: workshopFilter || undefined,
        warehouse: selectedWarehouse,
      });
      triggerBlobDownload(blob, filename);
      const scopeLabel =
        selectedWarehouse === 'H1'
          ? 'Kho H1 (HTMV1)'
          : selectedWarehouse === 'H2'
            ? 'Kho H2 (HTMV2)'
            : 'Tổng H1 & H2';
      pushToast(
        'success',
        `Đã xuất file Excel Vật tư dưới Min — ${scopeLabel}`,
        `File ${filename} đã trình bày chuẩn theo phạm vi kho đang chọn kèm công thức tổng hợp.`,
      );
    } catch (err) {
      pushToast(
        'error',
        'Xuất Excel Vật tư dưới Min thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setExportingXlsx(false);
    }
  };

  const handleExportPurchaseOrderXlsx = async (plant: 'H1' | 'H2') => {
    setExportingPoPlant(plant);
    try {
      const { blob, filename } = await wmsApi.exportPurchaseOrderXlsx({
        plant,
        purpose: poPurpose,
        q: bmAppliedQ || undefined,
      });
      triggerBlobDownload(blob, filename);
      const plantLabel = plant === 'H1' ? 'HTMV1 (H1)' : 'HTMV2 (H2)';
      const purposeNote =
        poPurpose !== 'NONE'
          ? ` • Cột mục đích: ${poPurpose}`
          : ' • Cột O–S để trống (chưa chọn mục đích)';
      pushToast(
        'success',
        `Đã xuất Mẫu đơn hàng ${plantLabel}`,
        `File ${filename} đã phân nhóm theo Mức độ ưu tiên 1-2-3 theo công thức (Tồn + Đang mua) < Min${purposeNote}.`,
      );
    } catch (err) {
      pushToast(
        'error',
        `Xuất Mẫu đơn hàng ${plant} thất bại`,
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setExportingPoPlant(null);
    }
  };

  // ==================== SAMPLE ROW COLUMNS ====================
  const sampleRowColumns = useMemo(() => {
    if (!previewResult || previewResult.sample_rows.length === 0) return [];
    const keys = new Set<string>();
    previewResult.sample_rows.slice(0, 5).forEach((row) => {
      Object.keys(row).forEach((k) => keys.add(k));
    });
    return Array.from(keys);
  }, [previewResult]);

  const fieldLabelLookup = useMemo(() => {
    const map: Record<string, string> = {};
    SYSTEM_IMPORT_FIELDS.forEach((f) => {
      map[f.field_key] = f.field_label;
    });
    previewResult?.detected_columns.forEach((col) => {
      map[col.field_key] = col.field_label;
    });
    return map;
  }, [previewResult]);

  // Nhóm trường hiển thị trong Interactive Column Mapper (Bước 1)
  const mapperFieldsByGroup = useMemo(() => {
    const groups: Array<{
      groupKey: SystemFieldSpec['group'];
      title: string;
      fields: SystemFieldSpec[];
    }> = [];
    const order: SystemFieldSpec['group'][] = ['required', 'recommended', 'warehouse', 'workshops'];

    // Bổ sung trường lạ nếu backend trả về field_key chưa có trong danh sách tĩnh
    const knownKeys = new Set(SYSTEM_IMPORT_FIELDS.map((f) => f.field_key));
    const extraFields: SystemFieldSpec[] = [];
    (previewResult?.missing_required_fields ?? []).forEach((m) => {
      if (!knownKeys.has(m.field_key)) {
        knownKeys.add(m.field_key);
        extraFields.push({
          field_key: m.field_key,
          field_label: m.field_label || m.field_key,
          group: 'required',
          isCoreRequired: true,
        });
      }
    });
    (previewResult?.detected_columns ?? []).forEach((c) => {
      if (!knownKeys.has(c.field_key)) {
        knownKeys.add(c.field_key);
        extraFields.push({
          field_key: c.field_key,
          field_label: c.field_label || c.field_key,
          group: 'recommended',
        });
      }
    });
    const allFields = [...SYSTEM_IMPORT_FIELDS, ...extraFields];

    order.forEach((groupKey) => {
      if (mapperGroupFilter === 'core' && groupKey !== 'required' && groupKey !== 'recommended') {
        return;
      }
      if (mapperGroupFilter === 'warehouse' && groupKey !== 'warehouse') return;
      if (mapperGroupFilter === 'workshops' && groupKey !== 'workshops') return;

      const fields = allFields.filter((f) => {
        if (f.group !== groupKey) return false;
        if (mapperGroupFilter === 'attention') {
          return Boolean(missingFieldMap[f.field_key] || lowConfidenceMap[f.field_key]);
        }
        return true;
      });
      if (fields.length > 0) {
        groups.push({
          groupKey,
          title: MAPPER_GROUP_TITLES[groupKey],
          fields,
        });
      }
    });

    return groups;
  }, [previewResult, mapperGroupFilter, missingFieldMap, lowConfidenceMap]);

  const attentionFieldsCount = useMemo(() => {
    const keys = new Set<string>();
    (previewResult?.missing_required_fields ?? []).forEach((m) => keys.add(m.field_key));
    (previewResult?.low_confidence_fields ?? []).forEach((c) => keys.add(c.field_key));
    return keys.size;
  }, [previewResult]);

  const activeDemoRows = useMemo<ImportSimulationRowDto[]>(() => {
    if (!simulationResult) return [];
    if (demoSubTab === 'clean_new') return simulationResult.sample_clean_new;
    if (demoSubTab === 'auto_update') return simulationResult.sample_auto_update;
    if (demoSubTab === 'duplicates') return simulationResult.sample_duplicates;
    return simulationResult.sample_pending_codes;
  }, [simulationResult, demoSubTab]);

  const activeDemoBucketTotal = useMemo(() => {
    if (!simulationResult) return 0;
    if (demoSubTab === 'clean_new') return simulationResult.clean_new_count;
    if (demoSubTab === 'auto_update') return simulationResult.auto_update_count;
    if (demoSubTab === 'duplicates') {
      return simulationResult.duplicate_in_file_count + simulationResult.conflict_with_db_count;
    }
    return simulationResult.pending_code_count;
  }, [simulationResult, demoSubTab]);

  const filteredDemoRows = useMemo<ImportSimulationRowDto[]>(() => {
    const q = demoSearchQuery.trim().toLowerCase();
    if (!q) return activeDemoRows;
    return activeDemoRows.filter((row) =>
      [
        row.normalized_ma_vat_tu,
        row.raw_ma_vat_tu,
        row.ten_vat_tu,
        row.dac_diem_ky_thuat,
        row.nha_san_xuat,
        row.workshop_summary,
        row.detail_note,
        String(row.source_row_number),
      ]
        .filter(Boolean)
        .some((v) => String(v).toLowerCase().includes(q)),
    );
  }, [activeDemoRows, demoSearchQuery]);

  const visibleDemoRows = useMemo(
    () => filteredDemoRows.slice(0, demoRowLimit),
    [filteredDemoRows, demoRowLimit],
  );

  // ==================== BELOW MIN COLUMNS ====================
  const belowMinColumns = useMemo<ColumnDef<SparePartOverviewDto, unknown>[]>(() => {
    const h1Col: ColumnDef<SparePartOverviewDto, unknown> = {
      accessorKey: 'ton_kho_h1',
      header: 'Tồn H1',
      size: 90,
      cell: ({ row }) => (
        <span className="wms-tabular text-[#3B82F6]">{formatQty(row.original.ton_kho_h1)}</span>
      ),
    };
    const h2Col: ColumnDef<SparePartOverviewDto, unknown> = {
      accessorKey: 'ton_kho_h2',
      header: 'Tồn H2',
      size: 90,
      cell: ({ row }) => (
        <span className="wms-tabular text-[#14B8A6]">{formatQty(row.original.ton_kho_h2)}</span>
      ),
    };
    const stockCols = selectedWarehouse === 'H2' ? [h2Col, h1Col] : [h1Col, h2Col];

    return [
      {
        accessorKey: 'ma_vat_tu',
        header: 'Mã vật tư',
        size: 170,
        cell: ({ row }) => <CodeCell rawCode={row.original.ma_vat_tu} />,
      },
      {
        accessorKey: 'ten_vat_tu',
        header: 'Tên vật tư / ĐVT',
        size: 240,
        cell: ({ row }) => (
          <div className="min-w-[200px] max-w-[280px]">
            <p className="whitespace-pre-wrap break-words font-medium leading-snug text-[#F1F5F9]">
              {row.original.ten_vat_tu}
            </p>
            <p className="mt-0.5 text-[11px] text-[#94A3B8]">
              ĐVT: {row.original.don_vi}
              {row.original.nha_san_xuat ? ` • ${row.original.nha_san_xuat}` : ''}
            </p>
          </div>
        ),
      },
      {
        accessorKey: 'dac_diem_ky_thuat',
        header: 'Thông số kỹ thuật',
        size: 280,
        cell: ({ row }) => (
          <div className="min-w-[230px] max-w-[360px] whitespace-pre-wrap break-words leading-snug text-[#CBD5E1]">
            {row.original.dac_diem_ky_thuat || <span className="text-[#475569]">—</span>}
          </div>
        ),
      },
      {
        accessorKey: 'danh_sach_xuong',
        header: 'Xưởng sử dụng',
        size: 130,
        cell: ({ row }) => (
          <div className="flex items-center gap-1.5">
            <Badge variant="info">{row.original.so_xuong_su_dung}</Badge>
            <span className="font-mono text-[11px] text-[#94A3B8]">
              {row.original.danh_sach_xuong || '—'}
            </span>
          </div>
        ),
      },
      ...stockCols,
      {
        accessorKey: 'tong_ton_kho',
        header: selectedWarehouse === 'H2' ? 'Tổng tồn (H2+H1)' : 'Tổng tồn (H1+H2)',
        size: 120,
        cell: ({ row }) => (
          <span className="wms-tabular font-bold text-[#F1F5F9]">
            {formatQty(row.original.tong_ton_kho)}
          </span>
        ),
      },
      {
        accessorKey: 'min_qty',
        header: 'Min',
        size: 85,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#F59E0B]">{formatQty(row.original.min_qty)}</span>
        ),
      },
      {
        accessorKey: 'max_qty',
        header: 'Max',
        size: 85,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#94A3B8]">{formatQty(row.original.max_qty)}</span>
        ),
      },
      {
        accessorKey: 'chenh_lech_min',
        header: 'Chênh lệch Min',
        size: 135,
        cell: ({ row }) => (
          <Badge variant="danger">
            <AlertTriangle className="h-3 w-3" />
            {formatQty(row.original.chenh_lech_min)}
          </Badge>
        ),
      },
      {
        accessorKey: 'suggested_order_qty',
        header: 'SL gợi ý đặt',
        size: 120,
        cell: ({ row }) => (
          <span className="wms-tabular font-bold text-[#10B981]">
            {formatQty(row.original.suggested_order_qty)}
          </span>
        ),
      },
    ];
  }, [selectedWarehouse]);

  const renderBelowMinMobileCard = useCallback(
    (item: SparePartOverviewDto) => (
      <div className="space-y-2">
        <div className="flex items-start justify-between gap-2">
          <CodeCell rawCode={item.ma_vat_tu} />
          <Badge variant="danger">Thiếu {formatQty(item.suggested_order_qty)}</Badge>
        </div>
        <p className="text-xs font-medium text-[#F1F5F9]">{item.ten_vat_tu}</p>
        <div className="grid grid-cols-3 gap-2 rounded bg-[#090F1C] p-2 text-[11px]">
          <div>
            <span className="text-[#64748B]">H1 + H2</span>
            <p className="wms-tabular font-semibold text-[#F1F5F9]">
              {formatQty(item.tong_ton_kho)}
            </p>
          </div>
          <div>
            <span className="text-[#64748B]">Min</span>
            <p className="wms-tabular text-[#F59E0B]">{formatQty(item.min_qty)}</p>
          </div>
          <div>
            <span className="text-[#64748B]">SL gợi ý</span>
            <p className="wms-tabular font-bold text-[#10B981]">
              {formatQty(item.suggested_order_qty)}
            </p>
          </div>
        </div>
      </div>
    ),
    [],
  );

  const tkTotalPages = Math.max(1, Math.ceil(tkTotal / tkPageSize));
  const batchTotalPages = Math.max(1, Math.ceil(batchesTotal / batchPageSize));
  const cellPad = tableDensity === 'compact' ? 'px-2.5 py-2' : 'px-3.5 py-3';

  return (
    <div className="min-w-0 space-y-4">
      {/* Page Header */}
      <div className="flex min-w-0 flex-wrap items-start justify-between gap-3">
        <div className="min-w-0 flex-1">
          <h1 className="flex items-center gap-2 text-xl font-bold text-[#F1F5F9]">
            <FileSpreadsheet className="h-5 w-5 shrink-0 text-[#3B82F6]" />
            Nhập liệu kho &amp; Thẻ kho tổng
          </h1>
          <p className="mt-0.5 text-xs text-[#94A3B8]">
            Tiếp nhận bảng kê vật tư từ Excel theo quy trình 3 bước có kiểm duyệt, theo dõi Thẻ kho tổng H1 &amp; H2 và danh sách vật tư dưới định mức Min.
          </p>
        </div>

        <div className="flex shrink-0 flex-wrap items-center gap-2">
          {activeTab === 'smart_import' && isAdmin && (
            <Button
              size="sm"
              variant="danger"
              onClick={() => setResetModalOpen(true)}
              icon={<Trash2 className="h-3.5 w-3.5" />}
            >
              Làm sạch dữ liệu kho cũ
            </Button>
          )}
          {activeTab === 'the_kho_tong' && (
            <div className="flex flex-wrap items-center gap-1.5">
              <div className="w-36">
                <Select
                  value={exportWarehouseScope}
                  onChange={(e) => setExportWarehouseScope(e.target.value as 'ALL' | 'H1' | 'H2')}
                  aria-label="Phạm vi xuất Thẻ kho"
                  className="!h-8 !text-xs"
                  options={[
                    { value: 'ALL', label: 'Xuất: Tổng H1+H2' },
                    { value: 'H1', label: 'Xuất: Chỉ Kho H1' },
                    { value: 'H2', label: 'Xuất: Chỉ Kho H2' },
                  ]}
                />
              </div>
              <Button
                size="sm"
                variant="secondary"
                className="!border-[#10B981]/50 !bg-[#10B981]/15 !text-[#34D399] hover:!bg-[#10B981]/25"
                loading={exportingXlsx}
                disabled={tkTotal === 0}
                onClick={() => void handleExportTheKhoTongXlsx()}
                icon={<Download className="h-3.5 w-3.5" />}
              >
                Xuất Excel (.xlsx)
              </Button>
            </div>
          )}
          {activeTab === 'below_min' && (
            <Button
              size="sm"
              variant="secondary"
              className="!border-[#10B981]/50 !bg-[#10B981]/15 !text-[#34D399] hover:!bg-[#10B981]/25"
              loading={exportingXlsx}
              disabled={bmTotal === 0}
              onClick={() => void handleExportBelowMinXlsx()}
              icon={<Download className="h-3.5 w-3.5" />}
            >
              Xuất Excel Dưới Min (.xlsx)
            </Button>
          )}
          <Button
            size="sm"
            onClick={() => navigate('/orders')}
            icon={<ShoppingCart className="h-3.5 w-3.5" />}
          >
            Sang Đơn hàng vật tư
          </Button>
        </div>
      </div>

      {/* 3 Tabs Navigation */}
      <div className="flex min-w-0 flex-wrap items-center gap-2 border-b border-[#1E2D4A] pb-3">
        <Button
          size="sm"
          variant={activeTab === 'smart_import' ? 'primary' : 'secondary'}
          onClick={() => handleTabChange('smart_import')}
          icon={<FileUp className="h-3.5 w-3.5" />}
        >
          1. Nhập bảng kê Excel
          {batchesTotal > 0 && (
            <span className="ml-1 rounded bg-black/25 px-1.5 py-0.5 font-mono text-[10px]">
              {batchesTotal.toLocaleString('en-US')}
            </span>
          )}
        </Button>
        <Button
          size="sm"
          variant={activeTab === 'the_kho_tong' ? 'primary' : 'secondary'}
          onClick={() => handleTabChange('the_kho_tong')}
          icon={<Layers className="h-3.5 w-3.5" />}
        >
          2. Thẻ kho tổng H1 &amp; H2
          {tkTotal > 0 && (
            <span className="ml-1 rounded bg-black/25 px-1.5 py-0.5 font-mono text-[10px]">
              {tkTotal.toLocaleString('en-US')}
            </span>
          )}
        </Button>
        <Button
          size="sm"
          variant={activeTab === 'below_min' ? 'primary' : 'secondary'}
          onClick={() => handleTabChange('below_min')}
          icon={<AlertTriangle className="h-3.5 w-3.5" />}
        >
          3. Vật tư dưới Min
          {bmTotal > 0 && (
            <span className="ml-1 rounded bg-[#EF4444]/30 px-1.5 py-0.5 font-mono text-[10px] text-[#FCA5A5]">
              {bmTotal.toLocaleString('en-US')}
            </span>
          )}
        </Button>
      </div>

      {/* ==================== TAB 1: IMPORT EXCEL AN TOÀN 3 BƯỚC ==================== */}
      {activeTab === 'smart_import' && (
        <div className="space-y-4">
          {/* 3-Step Safe Import Stepper */}
          <div className="rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3.5 shadow-card">
            <div className="grid gap-2.5 md:grid-cols-3">
              {[
                {
                  step: 1 as ImportWizardStep,
                  title: 'Bước 1: Chọn file & Nối cột chuẩn',
                  subtitle: 'Tự động nhận diện cột • Kiểm tra & nối tay nếu thiếu',
                  unlocked: true,
                  done: Boolean(previewResult && !hasMissingRequired && (wizardStep > 1 || simulationResult)),
                },
                {
                  step: 2 as ImportWizardStep,
                  title: 'Bước 2: Xem Demo dữ liệu trước khi lưu',
                  subtitle: 'Mô phỏng phân loại 100% — Chưa ghi dữ liệu',
                  unlocked: Boolean(simulationResult),
                  done: Boolean(executeResult),
                },
                {
                  step: 3 as ImportWizardStep,
                  title: 'Bước 3: Duyệt & Lưu vào hệ thống',
                  subtitle: 'Chỉ lưu dữ liệu sau khi người dùng xác nhận duyệt',
                  unlocked: Boolean(executeResult),
                  done: Boolean(executeResult),
                },
              ].map((item) => {
                const isActive = wizardStep === item.step;
                const isDone = item.done && !isActive;
                return (
                  <button
                    key={item.step}
                    type="button"
                    disabled={!item.unlocked}
                    onClick={() => {
                      if (item.unlocked) setWizardStep(item.step);
                    }}
                    className={`flex items-start gap-3 rounded-lg border px-3 py-2.5 text-left transition-all ${
                      isActive
                        ? 'border-[#3B82F6] bg-[#3B82F6]/15 shadow-[0_0_0_1px_rgba(59,130,246,0.3)]'
                        : isDone
                          ? 'border-[#10B981]/40 bg-[#10B981]/10 hover:bg-[#10B981]/15'
                          : item.unlocked
                            ? 'border-[#1E2D4A] bg-[#090F1C] hover:border-[#334155]'
                            : 'cursor-not-allowed border-[#1E2D4A]/60 bg-[#090F1C]/60 opacity-60'
                    }`}
                  >
                    <span
                      className={`mt-0.5 flex h-6 w-6 shrink-0 items-center justify-center rounded-full text-xs font-bold ${
                        isActive
                          ? 'bg-[#3B82F6] text-white'
                          : isDone
                            ? 'bg-[#10B981] text-white'
                            : 'border border-[#334155] bg-[#111B2E] text-[#94A3B8]'
                      }`}
                    >
                      {isDone ? <Check className="h-3.5 w-3.5" /> : item.step}
                    </span>
                    <div className="min-w-0 flex-1">
                      <p
                        className={`text-xs font-semibold ${
                          isActive
                            ? 'text-[#F1F5F9]'
                            : isDone
                              ? 'text-[#6EE7B7]'
                              : 'text-[#CBD5E1]'
                        }`}
                      >
                        {item.title}
                      </p>
                      <p className="mt-0.5 text-[11px] text-[#94A3B8]">{item.subtitle}</p>
                    </div>
                    {!item.unlocked && (
                      <Lock className="mt-1 h-3.5 w-3.5 shrink-0 text-[#475569]" />
                    )}
                  </button>
                );
              })}
            </div>
          </div>

          {/* ==================== BƯỚC 1: CHỌN FILE & NỐI CỘT CHUẨN ==================== */}
          {wizardStep === 1 && (
            <div className="space-y-4">
              {/* File Upload & Template Selection */}
              <div className="rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-4 shadow-card">
                <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
                  <div>
                    <h2 className="flex items-center gap-2 text-sm font-semibold text-[#F1F5F9]">
                      <ScanSearch className="h-4 w-4 text-[#14B8A6]" />
                      Bước 1 — Chọn file Excel &amp; Kiểm tra khớp cột
                    </h2>
                    <p className="mt-0.5 text-xs text-[#94A3B8]">
                      Hệ thống tự động quét dòng tiêu đề nhiều tầng. Nếu chưa nhận diện đủ cột bắt buộc, hệ thống sẽ tạm giữ để bạn nối cột thủ công trước khi xem Demo.
                    </p>
                  </div>
                  {isAdmin && (
                    <Badge variant="danger" title="Chỉ Quản trị viên mới thấy chức năng xóa sạch dữ liệu cũ">
                      <ShieldAlert className="h-3 w-3" />
                      Quyền Quản trị viên: Cho phép Reset DB
                    </Badge>
                  )}
                </div>

                <div className="grid gap-3 md:grid-cols-12">
                  {/* File Dropzone / Picker */}
                  <div className="md:col-span-6">
                    <label className="mb-1 block text-xs font-medium text-[#94A3B8]">
                      File nguồn Excel (.xlsx)
                    </label>
                    <div
                      onDragOver={(e) => e.preventDefault()}
                      onDrop={(e) => {
                        e.preventDefault();
                        const dropped = e.dataTransfer.files?.[0] ?? null;
                        if (dropped) handleFilePicked(dropped);
                      }}
                      className="flex min-h-[44px] items-center justify-between gap-2 rounded-lg border border-dashed border-[#3B82F6]/50 bg-[#090F1C] px-3 py-2 text-xs transition-colors hover:border-[#3B82F6]"
                    >
                      <input
                        ref={fileInputRef}
                        type="file"
                        accept=".xlsx,.xlsm,.xls"
                        onChange={handleFileInputChange}
                        className="hidden"
                      />
                      {selectedFile ? (
                        <div className="flex min-w-0 flex-1 items-center gap-2">
                          <FileSpreadsheet className="h-4 w-4 shrink-0 text-[#10B981]" />
                          <div className="min-w-0 flex-1">
                            <p className="truncate font-medium text-[#F1F5F9]" title={selectedFile.name}>
                              {selectedFile.name}
                            </p>
                            <p className="text-[11px] text-[#94A3B8]">
                              {formatFileSize(selectedFile.size)}
                            </p>
                          </div>
                          <button
                            type="button"
                            onClick={() => {
                              handleFilePicked(null);
                              if (fileInputRef.current) fileInputRef.current.value = '';
                            }}
                            className="rounded p-1 text-[#94A3B8] hover:bg-[#16223A] hover:text-[#F1F5F9]"
                            title="Gỡ file đã chọn"
                          >
                            <X className="h-3.5 w-3.5" />
                          </button>
                        </div>
                      ) : (
                        <button
                          type="button"
                          onClick={() => fileInputRef.current?.click()}
                          className="flex w-full items-center gap-2 text-left text-[#94A3B8] hover:text-[#F1F5F9]"
                        >
                          <FileUp className="h-4 w-4 shrink-0 text-[#3B82F6]" />
                          <span>Kéo thả file .xlsx vào đây hoặc nhấn để chọn file...</span>
                        </button>
                      )}
                      {selectedFile && (
                        <Button
                          size="sm"
                          variant="ghost"
                          onClick={() => fileInputRef.current?.click()}
                        >
                          Đổi file
                        </Button>
                      )}
                    </div>
                  </div>

                  {/* Source Type Select */}
                  <div className="md:col-span-3">
                    <Select
                      label="Loại mẫu bảng tính"
                      value={sourceType}
                      onChange={(e) => {
                        setSourceType(e.target.value);
                        setPreviewResult(null);
                        setColumnOverrides({});
                        invalidateStep2AndStep3();
                      }}
                      options={SOURCE_TYPE_OPTIONS}
                    />
                  </div>

                  {/* Analyze Button */}
                  <div className="flex items-end md:col-span-3">
                    <Button
                      className="w-full"
                      variant="primary"
                      disabled={!selectedFile}
                      loading={previewLoading}
                      onClick={() => void handlePreviewImport()}
                      icon={<ScanSearch className="h-4 w-4" />}
                    >
                      Phân tích &amp; Kiểm tra khớp cột
                    </Button>
                  </div>
                </div>

                {previewError && (
                  <div className="mt-3 rounded-lg border border-[#EF4444]/40 bg-[#EF4444]/10 p-3 text-xs text-[#EF4444]">
                    {previewError}
                  </div>
                )}
              </div>

              {/* Preview Result + Interactive Column Mapper */}
              {previewResult && (
                <div className="space-y-4 rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-4 shadow-card">
                  {/* Summary Strip + Primary Next Step Action */}
                  <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[#1E2D4A] pb-3">
                    <div className="flex flex-wrap items-center gap-2">
                      <Badge
                        variant={
                          hasMissingRequired
                            ? 'danger'
                            : hasOnlyLowConfidence
                              ? 'warning'
                              : 'success'
                        }
                      >
                        {hasMissingRequired ? (
                          <>
                            <ShieldAlert className="h-3 w-3" />
                            Thiếu {missingRequiredList.length} cột bắt buộc
                          </>
                        ) : hasOnlyLowConfidence ? (
                          <>
                            <AlertTriangle className="h-3 w-3" />
                            Đủ cột bắt buộc (kiểm tra {lowConfidenceList.length} cột vàng)
                          </>
                        ) : (
                          <>
                            <ShieldCheck className="h-3 w-3" />
                            Sẵn sàng xem Demo
                          </>
                        )}
                      </Badge>
                      <Badge variant="info">{sourceTypeLabel(previewResult.detected_source_type)}</Badge>
                      <Badge variant="teal">Sheet: {previewResult.sheet_name}</Badge>
                      <Badge variant="neutral">
                        Dòng tiêu đề: {previewResult.header_rows.join(', ') || '—'}
                      </Badge>
                      <Badge variant="neutral">
                        Bắt đầu dữ liệu: Dòng {previewResult.data_start_row}
                      </Badge>
                      <Badge variant="neutral">
                        Ước tính: {previewResult.total_rows_estimated.toLocaleString('en-US')} dòng
                      </Badge>
                    </div>

                    <div className="flex flex-wrap items-center gap-2">
                      {Object.keys(columnOverrides).length > 0 && (
                        <>
                          <Button
                            size="sm"
                            variant="secondary"
                            loading={previewLoading}
                            onClick={() => void handlePreviewImport()}
                            icon={<RefreshCw className="h-3.5 w-3.5" />}
                          >
                            Kiểm tra lại ({Object.keys(cleanColumnOverrides).length})
                          </Button>
                          <Button
                            size="sm"
                            variant="ghost"
                            onClick={() => {
                              setColumnOverrides({});
                              invalidateStep2AndStep3();
                            }}
                          >
                            Khôi phục tự động
                          </Button>
                        </>
                      )}
                      <Button
                        size="sm"
                        variant="primary"
                        disabled={!canProceedToSimulation || previewLoading}
                        loading={simulationLoading}
                        onClick={() => void handleSimulateImport()}
                        icon={<Eye className="h-3.5 w-3.5" />}
                      >
                        {hasOnlyLowConfidence
                          ? 'Xác nhận cột đúng → Xem Demo Bước 2'
                          : 'Tiếp tục → Xem Demo Bước 2'}
                      </Button>
                    </div>
                  </div>

                  {/* RED BIG ALERT only when required fields are actually missing */}
                  {hasMissingRequired && (
                    <div className="rounded-xl border-2 border-[#EF4444]/70 bg-[#EF4444]/15 p-4 text-xs">
                      <div className="flex items-start gap-3">
                        <ShieldAlert className="mt-0.5 h-6 w-6 shrink-0 text-[#EF4444]" />
                        <div className="space-y-2">
                          <p className="text-sm font-bold text-[#FCA5A5]">
                            Chưa nhận diện đủ cột bắt buộc! Hệ thống đã tạm dừng — vui lòng nối chính xác các cột còn thiếu bên dưới dựa trên dữ liệu mẫu.
                          </p>
                          <ul className="list-disc space-y-1 pl-5 text-[#FECACA]">
                            {missingRequiredList.map((m) => {
                              const mappedNow = columnOverrides[m.field_key];
                              return (
                                <li key={m.field_key}>
                                  <strong>{m.field_label}</strong>: {m.reason}
                                  {mappedNow ? (
                                    <span className="ml-2 inline-flex items-center rounded bg-[#10B981]/25 px-1.5 py-0.5 font-mono text-[11px] font-semibold text-[#6EE7B7]">
                                      ✓ Đã chọn Cột {mappedNow}
                                    </span>
                                  ) : (
                                    <span className="ml-2 inline-flex items-center rounded bg-[#EF4444]/30 px-1.5 py-0.5 text-[11px] font-semibold text-[#FCA5A5]">
                                      Chưa nối
                                    </span>
                                  )}
                                </li>
                              );
                            })}
                          </ul>
                        </div>
                      </div>
                    </div>
                  )}

                  {/* Low Confidence Callout with clear next-step guidance */}
                  {lowConfidenceList.length > 0 && (
                    <div className="rounded-lg border border-[#F59E0B]/50 bg-[#F59E0B]/10 p-3 text-xs text-[#FDE68A]">
                      <p className="flex items-center gap-1.5 font-semibold text-[#F59E0B]">
                        <AlertTriangle className="h-4 w-4 shrink-0" />
                        Có {lowConfidenceList.length} cột độ tin cậy dưới 85% — kiểm tra nhanh viền vàng bên dưới; nếu đã đúng bạn bấm &ldquo;Xác nhận cột đúng → Xem Demo Bước 2&rdquo; để tiếp tục:
                      </p>
                      <div className="mt-1.5 flex flex-wrap gap-1.5">
                        {lowConfidenceList.map((col) => (
                          <Badge key={col.field_key} variant="warning">
                            {col.field_label} → Cột {col.excel_col} ({formatConfidencePct(col.confidence)})
                          </Badge>
                        ))}
                      </div>
                    </div>
                  )}

                  {/* General Parser Warnings */}
                  {previewResult.warnings.length > 0 && (
                    <div className="rounded-lg border border-[#F59E0B]/40 bg-[#F59E0B]/10 p-3 text-xs text-[#FCD34D]">
                      <p className="mb-1 flex items-center gap-1.5 font-semibold text-[#F59E0B]">
                        <AlertTriangle className="h-3.5 w-3.5" />
                        Cảnh báo phân tích ({previewResult.warnings.length})
                      </p>
                      <ul className="list-disc space-y-0.5 pl-5">
                        {previewResult.warnings.map((w, idx) => (
                          <li key={idx}>{w}</li>
                        ))}
                      </ul>
                    </div>
                  )}

                  {/* INTERACTIVE COLUMN MAPPER */}
                  <div className="space-y-2.5">
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <div>
                        <h3 className="flex items-center gap-1.5 text-xs font-semibold uppercase tracking-wider text-[#F1F5F9]">
                          <SlidersHorizontal className="h-3.5 w-3.5 text-[#3B82F6]" />
                          Bảng nối cột tương tác
                        </h3>
                        <p className="mt-0.5 text-[11px] text-[#94A3B8]">
                          Chọn cột trực tiếp từ {allExcelColumns.length} cột đọc được trong Excel (kèm tiêu đề gốc &amp; giá trị mẫu). Mọi thay đổi sẽ tự động đặt lại bản Demo Bước 2.
                        </p>
                      </div>

                      {/* Group Filter Pills */}
                      <div className="flex flex-wrap items-center gap-1.5">
                        {[
                          { key: 'all' as MapperGroupFilter, label: 'Tất cả trường' },
                          { key: 'core' as MapperGroupFilter, label: 'Bắt buộc & Khuyến nghị' },
                          { key: 'warehouse' as MapperGroupFilter, label: 'Kho H1 / H2' },
                          { key: 'workshops' as MapperGroupFilter, label: 'Xưởng BS..ME' },
                          ...(attentionFieldsCount > 0
                            ? [
                                {
                                  key: 'attention' as MapperGroupFilter,
                                  label: `Cần chú ý (${attentionFieldsCount})`,
                                },
                              ]
                            : []),
                        ].map((pill) => (
                          <button
                            key={pill.key}
                            type="button"
                            onClick={() => setMapperGroupFilter(pill.key)}
                            className={`rounded-md border px-2 py-1 text-[11px] font-medium transition-colors ${
                              mapperGroupFilter === pill.key
                                ? pill.key === 'attention'
                                  ? 'border-[#EF4444]/60 bg-[#EF4444]/20 text-[#FCA5A5]'
                                  : 'border-[#3B82F6] bg-[#3B82F6]/20 text-[#93C5FD]'
                                : 'border-[#1E2D4A] bg-[#090F1C] text-[#94A3B8] hover:text-[#F1F5F9]'
                            }`}
                          >
                            {pill.label}
                          </button>
                        ))}
                      </div>
                    </div>

                    <div className="overflow-x-auto rounded-lg border border-[#1E2D4A]">
                      <table className="w-full min-w-[920px] border-collapse text-left text-xs">
                        <thead className="bg-[#090F1C] text-[11px] uppercase tracking-wider text-[#94A3B8]">
                          <tr className="border-b border-[#1E2D4A]">
                            <th className="w-[240px] px-3 py-2 font-semibold">Trường dữ liệu</th>
                            <th className="w-[165px] px-3 py-2 font-semibold">Phương thức nhận diện</th>
                            <th className="w-[85px] px-3 py-2 text-right font-semibold">Tin cậy</th>
                            <th className="px-3 py-2 font-semibold">
                              Nối cột Excel (Chọn từ tiêu đề &amp; giá trị mẫu)
                            </th>
                          </tr>
                        </thead>
                        <tbody className="divide-y divide-[#1E2D4A]/60 bg-[#0D1628]">
                          {mapperFieldsByGroup.map((group) => (
                            <FragmentGroupRows
                              key={group.groupKey}
                              groupTitle={group.title}
                              fields={group.fields}
                              detectedColumnMap={detectedColumnMap}
                              missingFieldMap={missingFieldMap}
                              lowConfidenceMap={lowConfidenceMap}
                              columnOverrides={columnOverrides}
                              allExcelColumns={allExcelColumns}
                              onChangeMapping={handleColumnDropdownChange}
                            />
                          ))}
                        </tbody>
                      </table>
                    </div>
                  </div>

                  {/* Unmapped Headers */}
                  {previewResult.unmapped_headers.length > 0 && (
                    <div className="rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-3 text-xs">
                      <p className="mb-1.5 font-medium text-[#94A3B8]">
                        Cột Excel chưa được nối ({previewResult.unmapped_headers.length}):
                      </p>
                      <div className="flex flex-wrap gap-1.5">
                        {previewResult.unmapped_headers.map((h, i) => (
                          <Badge key={`${h}-${i}`} variant="neutral">
                            {h}
                          </Badge>
                        ))}
                      </div>
                    </div>
                  )}

                  {/* Sample Rows Preview (First 5 rows) */}
                  {previewResult.sample_rows.length > 0 && sampleRowColumns.length > 0 && (
                    <div>
                      <h3 className="mb-2 text-xs font-semibold uppercase tracking-wider text-[#CBD5E1]">
                        Xem nhanh {Math.min(5, previewResult.sample_rows.length)} dòng mẫu đọc được ở Bước 1
                      </h3>
                      <div className="overflow-x-clip rounded-lg border border-[#1E2D4A]">
                        <div ref={step1SampleTableRef} className="overflow-x-auto">
                          <table className="w-full min-w-[780px] border-collapse text-left text-xs">
                            <thead className="bg-[#090F1C] text-[11px] uppercase tracking-wider text-[#94A3B8]">
                              <tr className="border-b border-[#1E2D4A]">
                                <th className="w-10 px-2.5 py-2 font-semibold">#</th>
                                {sampleRowColumns.map((colKey) => (
                                  <th key={colKey} className="whitespace-nowrap px-2.5 py-2 font-semibold">
                                    {fieldLabelLookup[colKey] || colKey}
                                  </th>
                                ))}
                              </tr>
                            </thead>
                            <tbody className="divide-y divide-[#1E2D4A]/60 bg-[#0D1628]">
                              {previewResult.sample_rows.slice(0, 5).map((row, rowIdx) => (
                                <tr key={rowIdx} className="hover:bg-[#16223A]/60">
                                  <td className="wms-tabular px-2.5 py-2 text-[#64748B]">{rowIdx + 1}</td>
                                  {sampleRowColumns.map((colKey) => {
                                    const val = row[colKey];
                                    const isCodeCol = colKey.toLowerCase().includes('ma_vat_tu');
                                    return (
                                      <td
                                        key={colKey}
                                        className={`max-w-[260px] whitespace-nowrap px-2.5 py-2 ${
                                          isCodeCol ? 'font-mono font-semibold text-[#60A5FA]' : 'text-[#CBD5E1]'
                                        }`}
                                        title={val ?? ''}
                                      >
                                        {val !== null && val !== undefined && val !== '' ? (
                                          val
                                        ) : (
                                          <span className="text-[#475569]">—</span>
                                        )}
                                      </td>
                                    );
                                  })}
                                </tr>
                              ))}
                            </tbody>
                          </table>
                        </div>
                        <HorizontalScrollBar
                          scrollContainerRef={step1SampleTableRef}
                          label="Trượt ngang xem đủ cột mẫu"
                        />
                      </div>
                    </div>
                  )}

                  {/* Action Footer: Proceed to Step 2 Demo Simulation */}
                  <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-[#3B82F6]/35 bg-[#090F1C] p-3.5">
                    <div className="space-y-1.5">
                      <p className="text-xs font-semibold text-[#F1F5F9]">
                        Chuyển sang Bước 2 — Chạy Demo mô phỏng toàn bộ file (Chưa ghi dữ liệu)
                      </p>
                      {!canProceedToSimulation && (
                        <p className="flex items-center gap-1.5 text-xs font-medium text-[#FCA5A5]">
                          <Lock className="h-3.5 w-3.5 shrink-0 text-[#EF4444]" />
                          {unresolvedMissingFields.length > 0
                            ? `Đang khóa nút Demo vì còn thiếu cột bắt buộc: ${unresolvedMissingFields
                                .map((f) => f.field_label)
                                .join(', ')}.`
                            : 'Đang khóa nút Demo — vui lòng chọn cột nối phù hợp rồi kiểm tra lại.'}
                        </p>
                      )}
                      {isAdmin && (
                        <label className="flex cursor-pointer items-center gap-2 text-xs text-[#FCA5A5]">
                          <input
                            type="checkbox"
                            checked={resetBeforeImport}
                            onChange={(e) => {
                              setResetBeforeImport(e.target.checked);
                              setSimulationResult(null);
                              setUserApprovedChecked(false);
                            }}
                            className="h-4 w-4 rounded border-[#EF4444]/60 bg-[#111B2E] text-[#EF4444] focus:ring-[#EF4444]"
                          />
                          <span>
                            <strong>Mô phỏng &amp; Xóa dữ liệu cũ trước khi nạp</strong> (Chỉ Quản trị viên • Xóa sạch dữ liệu kho trước khi đẩy file này)
                          </span>
                        </label>
                      )}
                    </div>

                    <div className="flex flex-wrap items-center gap-2">
                      {Object.keys(cleanColumnOverrides).length > 0 && (
                        <Button
                          variant="secondary"
                          loading={previewLoading}
                          disabled={simulationLoading}
                          onClick={() => void handlePreviewImport()}
                          icon={<RefreshCw className="h-4 w-4" />}
                        >
                          Kiểm tra lại khớp cột
                        </Button>
                      )}
                      <Button
                        variant="primary"
                        disabled={!canProceedToSimulation || previewLoading}
                        loading={simulationLoading}
                        onClick={() => void handleSimulateImport()}
                        icon={<Eye className="h-4 w-4" />}
                      >
                        Tiếp tục → Chạy Demo mô phỏng (Chưa ghi dữ liệu)
                      </Button>
                    </div>
                  </div>

                  {simulationError && (
                    <div className="rounded-lg border border-[#EF4444]/40 bg-[#EF4444]/10 p-3 text-xs text-[#EF4444]">
                      {simulationError}
                    </div>
                  )}
                </div>
              )}
            </div>
          )}

          {/* ==================== BƯỚC 2: XEM DEMO MÔ PHỎNG — CHƯA GHI DỮ LIỆU ==================== */}
          {wizardStep === 2 && simulationResult && (
            <div className="space-y-4">
              {/* Top Prominent Demo Safety Banner */}
              <div className="rounded-xl border-2 border-[#3B82F6]/60 bg-gradient-to-r from-[#172554]/90 via-[#1E293B]/90 to-[#422006]/70 p-4 shadow-card">
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div className="flex items-start gap-3">
                    <div className="mt-0.5 flex h-9 w-9 shrink-0 items-center justify-center rounded-lg border border-[#F59E0B]/50 bg-[#F59E0B]/20 text-[#FBBF24]">
                      <Eye className="h-5 w-5" />
                    </div>
                    <div>
                      <div className="flex flex-wrap items-center gap-2">
                        <h2 className="text-sm font-bold tracking-wide text-[#FDE68A]">
                          CHẾ ĐỘ DEMO XEM TRƯỚC — CHƯA LƯU VÀO HỆ THỐNG
                        </h2>
                        <Badge variant="info">{sourceTypeLabel(simulationResult.detected_source_type)}</Badge>
                        <Badge variant="teal">Sheet: {simulationResult.sheet_name}</Badge>
                        {isAdmin && resetBeforeImport && (
                          <Badge variant="danger">
                            <ShieldAlert className="h-3 w-3" />
                            SẼ XÓA DỮ LIỆU CŨ KHI DUYỆT
                          </Badge>
                        )}
                      </div>
                      <p className="mt-1 text-xs text-[#CBD5E1]">
                        File: <strong className="text-[#F1F5F9]">{simulationResult.file_name}</strong> •
                        Hệ thống đã chạy thử phân loại trên toàn bộ dữ liệu mà <strong>chưa thay đổi dữ liệu trong kho</strong>.
                      </p>
                    </div>
                  </div>

                  <div className="rounded-lg border border-[#3B82F6]/40 bg-[#090F1C]/90 px-3 py-1.5 text-right">
                    <p className="text-[10px] uppercase tracking-wider text-[#94A3B8]">
                      Mã phiên duyệt
                    </p>
                    <p
                      className="max-w-[240px] truncate font-mono text-xs font-bold text-[#60A5FA]"
                      title={simulationResult.preview_token}
                    >
                      {simulationResult.preview_token || '—'}
                    </p>
                  </div>
                </div>
              </div>

              {/* Blocking alert if backend says !can_approve */}
              {(!simulationResult.can_approve ||
                simulationResult.tracking_status === 'NEEDS_COLUMN_MAPPING') && (
                <div className="rounded-xl border-2 border-[#EF4444]/70 bg-[#EF4444]/15 p-4 text-xs text-[#FCA5A5]">
                  <p className="flex items-center gap-2 text-sm font-bold text-[#EF4444]">
                    <ShieldAlert className="h-5 w-5 shrink-0" />
                    Bản Demo chưa đủ điều kiện phê duyệt lưu vào hệ thống!
                  </p>
                  <p className="mt-1">
                    Vui lòng quay lại Bước 1 để bổ sung nối cột còn thiếu và chạy lại Demo mô phỏng.
                  </p>
                </div>
              )}

              {/* 5 Exact Projected Stat Cards */}
              <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-5">
                <div className="rounded-xl border border-[#10B981]/35 bg-[#111B2E] p-3.5 shadow-card">
                  <p className="text-[11px] font-medium text-[#94A3B8]">1. Sẽ nạp mới</p>
                  <p className="wms-tabular mt-1 text-2xl font-bold text-[#10B981]">
                    {simulationResult.clean_new_count.toLocaleString('en-US')}
                  </p>
                  <p className="mt-0.5 text-[11px] text-[#64748B]">Thêm mới vào danh mục vật tư</p>
                </div>

                <div className="rounded-xl border border-[#3B82F6]/35 bg-[#111B2E] p-3.5 shadow-card">
                  <p className="text-[11px] font-medium text-[#94A3B8]">2. Sẽ tự cập nhật</p>
                  <p className="wms-tabular mt-1 text-2xl font-bold text-[#60A5FA]">
                    {simulationResult.auto_update_count.toLocaleString('en-US')}
                  </p>
                  <p className="mt-0.5 text-[11px] text-[#64748B]">Trùng mã, khớp thông tin chuẩn</p>
                </div>

                <div className="rounded-xl border border-[#A855F7]/35 bg-[#111B2E] p-3.5 shadow-card">
                  <p className="text-[11px] font-medium text-[#94A3B8]">3. Chuyển xử lý trùng</p>
                  <p className="wms-tabular mt-1 text-2xl font-bold text-[#C084FC]">
                    {(
                      simulationResult.duplicate_in_file_count +
                      simulationResult.conflict_with_db_count
                    ).toLocaleString('en-US')}
                  </p>
                  <p className="mt-0.5 text-[11px] text-[#94A3B8]">
                    Trùng file:{' '}
                    <strong className="text-[#C084FC]">
                      {simulationResult.duplicate_in_file_count.toLocaleString('en-US')}
                    </strong>{' '}
                    • Khác hiện có:{' '}
                    <strong className="text-[#FCA5A5]">
                      {simulationResult.conflict_with_db_count.toLocaleString('en-US')}
                    </strong>
                  </p>
                </div>

                <div className="rounded-xl border border-[#F59E0B]/35 bg-[#111B2E] p-3.5 shadow-card">
                  <p className="text-[11px] font-medium text-[#94A3B8]">4. Chuyển chờ gắn mã</p>
                  <p className="wms-tabular mt-1 text-2xl font-bold text-[#FBBF24]">
                    {simulationResult.pending_code_count.toLocaleString('en-US')}
                  </p>
                  <p className="mt-0.5 text-[11px] text-[#64748B]">Ô mã trống / Mã mới / Chưa rõ ràng</p>
                </div>

                <div className="rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3.5 shadow-card">
                  <p className="text-[11px] font-medium text-[#94A3B8]">5. Tổng dòng đọc</p>
                  <p className="wms-tabular mt-1 text-2xl font-bold text-[#F1F5F9]">
                    {simulationResult.total_rows.toLocaleString('en-US')}
                  </p>
                  <p className="mt-0.5 text-[11px] text-[#64748B]">Bảo toàn 100% dữ liệu nguồn</p>
                </div>
              </div>

              {/* Simulation Warnings */}
              {simulationResult.warnings.length > 0 && (
                <div className="rounded-lg border border-[#F59E0B]/40 bg-[#F59E0B]/10 p-3 text-xs text-[#FCD34D]">
                  <p className="mb-1 flex items-center gap-1.5 font-semibold text-[#F59E0B]">
                    <AlertTriangle className="h-3.5 w-3.5" />
                    Lưu ý từ bộ mô phỏng ({simulationResult.warnings.length})
                  </p>
                  <ul className="list-disc space-y-0.5 pl-5">
                    {simulationResult.warnings.map((w, idx) => (
                      <li key={idx}>{w}</li>
                    ))}
                  </ul>
                </div>
              )}

              {/* 4 Demo Sub-tabs Table Viewer */}
              <div className="overflow-x-clip rounded-xl border border-[#1E2D4A] bg-[#111B2E] shadow-card">
                <div className="space-y-2.5 border-b border-[#1E2D4A] bg-[#090F1C] px-3.5 py-3">
                  {/* Row 1: 4 Category Tabs + Row Count Selector */}
                  <div className="flex flex-wrap items-center justify-between gap-2.5">
                    <div className="flex flex-wrap items-center gap-1.5">
                      {[
                        {
                          key: 'clean_new' as DemoSubTab,
                          label: 'Sẽ nạp mới',
                          count: simulationResult.clean_new_count,
                          activeCls: 'border-[#10B981] bg-[#10B981]/20 text-[#6EE7B7]',
                        },
                        {
                          key: 'auto_update' as DemoSubTab,
                          label: 'Sẽ tự cập nhật',
                          count: simulationResult.auto_update_count,
                          activeCls: 'border-[#3B82F6] bg-[#3B82F6]/20 text-[#93C5FD]',
                        },
                        {
                          key: 'duplicates' as DemoSubTab,
                          label: 'Chuyển xử lý trùng',
                          count:
                            simulationResult.duplicate_in_file_count +
                            simulationResult.conflict_with_db_count,
                          activeCls: 'border-[#A855F7] bg-[#A855F7]/20 text-[#D8B4FE]',
                        },
                        {
                          key: 'pending_codes' as DemoSubTab,
                          label: 'Chuyển chờ gắn mã',
                          count: simulationResult.pending_code_count,
                          activeCls: 'border-[#F59E0B] bg-[#F59E0B]/20 text-[#FDE68A]',
                        },
                      ].map((tab) => {
                        const active = demoSubTab === tab.key;
                        return (
                          <button
                            key={tab.key}
                            type="button"
                            onClick={() => {
                              setDemoSubTab(tab.key);
                              setDemoSearchQuery('');
                            }}
                            className={`inline-flex items-center gap-1.5 rounded-lg border px-2.5 py-1.5 text-xs font-medium transition-colors ${
                              active
                                ? tab.activeCls
                                : 'border-[#1E2D4A] bg-[#111B2E] text-[#94A3B8] hover:text-[#F1F5F9]'
                            }`}
                          >
                            <span>{tab.label}</span>
                            <span className="wms-tabular rounded bg-black/30 px-1.5 py-0.5 font-mono text-[10px]">
                              {tab.count.toLocaleString('en-US')}
                            </span>
                          </button>
                        );
                      })}
                    </div>

                    {/* Row Limit Selector (50 / 100 / 150 / 200) + Expand Toggle */}
                    <div className="flex flex-wrap items-center gap-2">
                      <div className="flex items-center gap-1 rounded-lg border border-[#1E2D4A] bg-[#111B2E] p-0.5">
                        <span className="px-2 text-[11px] text-[#94A3B8]">Số dòng:</span>
                        {[50, 100, 150, 200].map((limit) => {
                          const active = demoRowLimit === limit;
                          return (
                            <button
                              key={limit}
                              type="button"
                              onClick={() => setDemoRowLimit(limit)}
                              className={`wms-tabular rounded-md px-2 py-1 text-[11px] font-semibold transition-colors ${
                                active
                                  ? 'bg-[#3B82F6] text-white shadow-sm'
                                  : 'text-[#94A3B8] hover:bg-[#16223A] hover:text-[#F1F5F9]'
                              }`}
                            >
                              {limit}
                            </button>
                          );
                        })}
                      </div>

                      <button
                        type="button"
                        onClick={() => setDemoTableExpanded((prev) => !prev)}
                        className="inline-flex items-center gap-1.5 rounded-lg border border-[#1E2D4A] bg-[#111B2E] px-2.5 py-1.5 text-[11px] font-medium text-[#CBD5E1] transition-colors hover:border-[#3B82F6]/60 hover:text-white"
                        title={
                          demoTableExpanded
                            ? 'Thu gọn bảng về khung cuộn cố định'
                            : 'Mở rộng bảng dài hết cỡ để xem nhiều dòng cùng lúc'
                        }
                      >
                        {demoTableExpanded ? (
                          <>
                            <Minimize2 className="h-3.5 w-3.5 text-[#60A5FA]" />
                            <span>Thu gọn khung</span>
                          </>
                        ) : (
                          <>
                            <Maximize2 className="h-3.5 w-3.5 text-[#60A5FA]" />
                            <span>Xem dài toàn bảng</span>
                          </>
                        )}
                      </button>
                    </div>
                  </div>

                  {/* Row 2: Quick Search + Live Display Info */}
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <div className="relative w-full max-w-sm">
                      <Search className="pointer-events-none absolute left-2.5 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-[#64748B]" />
                      <input
                        type="text"
                        value={demoSearchQuery}
                        onChange={(e) => setDemoSearchQuery(e.target.value)}
                        placeholder="Lọc nhanh Mã VT, Tên VT, Đặc điểm KT, Xưởng..."
                        className="h-8 w-full rounded-lg border border-[#1E2D4A] bg-[#111B2E] pl-8 pr-7 text-xs text-[#F1F5F9] placeholder-[#64748B] focus:border-[#3B82F6] focus:outline-none"
                      />
                      {demoSearchQuery && (
                        <button
                          type="button"
                          onClick={() => setDemoSearchQuery('')}
                          className="absolute right-2 top-1/2 -translate-y-1/2 text-[#64748B] hover:text-[#F1F5F9]"
                          aria-label="Xóa lọc"
                        >
                          <X className="h-3.5 w-3.5" />
                        </button>
                      )}
                    </div>

                    <span className="wms-tabular text-[11px] text-[#94A3B8]">
                      Đang hiển thị{' '}
                      <strong className="text-[#F1F5F9]">
                        {visibleDemoRows.length.toLocaleString('en-US')}
                      </strong>{' '}
                      / {filteredDemoRows.length.toLocaleString('en-US')} dòng mẫu
                      {activeDemoBucketTotal > activeDemoRows.length && (
                        <span>
                          {' '}
                          (tổng nhóm{' '}
                          <strong className="text-[#60A5FA]">
                            {activeDemoBucketTotal.toLocaleString('en-US')}
                          </strong>{' '}
                          dòng)
                        </span>
                      )}
                      {' • '}Dùng thanh trượt ngang bên dưới để xem đầy đủ Tên, Đặc điểm KT &amp; Xưởng
                    </span>
                  </div>
                </div>

                {/* Demo Table Content by Sub-tab */}
                <div
                  ref={demoTableScrollRef}
                  className={
                    demoTableExpanded
                      ? 'overflow-x-auto'
                      : 'max-h-[68vh] min-h-[520px] overflow-auto'
                  }
                >
                  {demoSubTab === 'clean_new' && (
                    <table className="w-full min-w-[1680px] border-collapse text-left text-xs">
                      <thead className="sticky top-0 z-20 bg-[#090F1C] text-[11px] uppercase tracking-wider text-[#94A3B8]">
                        <tr className="border-b border-[#1E2D4A]">
                          <th className="sticky left-0 z-30 w-[76px] whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#090F1C] px-3 py-2.5 font-semibold">
                            Dòng XL
                          </th>
                          <th className="sticky left-[76px] z-30 w-[180px] whitespace-nowrap border-r border-[#1E2D4A] bg-[#090F1C] px-3 py-2.5 font-semibold shadow-[2px_0_6px_rgba(0,0,0,0.35)]">
                            Mã vật tư
                          </th>
                          <th className="min-w-[320px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold">
                            Tên vật tư (đầy đủ)
                          </th>
                          <th className="min-w-[260px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold">
                            Thông số kỹ thuật
                          </th>
                          <th className="min-w-[140px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold">
                            Nhà SX
                          </th>
                          <th className="w-[85px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold">
                            ĐVT
                          </th>
                          <th className="min-w-[220px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold text-[#A78BFA]">
                            Phân bổ xưởng / Vị trí
                          </th>
                          <th className="w-[90px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 text-right font-semibold text-[#60A5FA]">
                            Tồn H1
                          </th>
                          <th className="w-[90px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 text-right font-semibold text-[#2DD4BF]">
                            Tồn H2
                          </th>
                          <th className="w-[115px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 text-right font-semibold text-[#F59E0B]">
                            Min / Max
                          </th>
                          <th className="min-w-[240px] whitespace-nowrap px-3 py-2.5 font-semibold">
                            Ghi chú
                          </th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-[#1E2D4A]/60 bg-[#0D1628]">
                        {visibleDemoRows.length === 0 ? (
                          <tr>
                            <td colSpan={11} className="px-4 py-10 text-center text-sm text-[#94A3B8]">
                              {demoSearchQuery
                                ? 'Không tìm thấy dòng nào khớp từ khóa lọc trong bảng Demo.'
                                : 'Không có dòng nào thuộc nhóm Sẽ nạp mới.'}
                            </td>
                          </tr>
                        ) : (
                          visibleDemoRows.map((row, idx) => {
                            const locInfo = [
                              row.h1_vi_tri ? `H1: ${row.h1_vi_tri}` : null,
                              row.h2_vi_tri ? `H2: ${row.h2_vi_tri}` : null,
                            ]
                              .filter(Boolean)
                              .join(' • ');
                            return (
                              <tr key={`new-${row.source_row_number}-${idx}`} className="group hover:bg-[#16223A]">
                                <td className="wms-tabular sticky left-0 z-10 whitespace-nowrap border-r border-[#1E2D4A]/50 bg-[#0D1628] px-3 py-2 font-mono text-[#94A3B8] group-hover:bg-[#16223A]">
                                  #{row.source_row_number}
                                </td>
                                <td className="sticky left-[76px] z-10 whitespace-nowrap border-r border-[#1E2D4A] bg-[#0D1628] px-3 py-2 shadow-[2px_0_6px_rgba(0,0,0,0.3)] group-hover:bg-[#16223A]">
                                  <CodeCell rawCode={row.normalized_ma_vat_tu || row.raw_ma_vat_tu || '—'} />
                                </td>
                                <td className="border-r border-[#1E2D4A]/40 px-3 py-2">
                                  <p className="whitespace-normal break-words font-medium text-[#F1F5F9]">
                                    {row.ten_vat_tu || '—'}
                                  </p>
                                </td>
                                <td className="border-r border-[#1E2D4A]/40 px-3 py-2 text-[#CBD5E1]">
                                  <p className="whitespace-normal break-words">
                                    {row.dac_diem_ky_thuat || <span className="text-[#475569]">—</span>}
                                  </p>
                                </td>
                                <td className="whitespace-nowrap border-r border-[#1E2D4A]/40 px-3 py-2 text-[#CBD5E1]">
                                  {row.nha_san_xuat || <span className="text-[#475569]">—</span>}
                                </td>
                                <td className="whitespace-nowrap border-r border-[#1E2D4A]/40 px-3 py-2 text-[#CBD5E1]">
                                  {row.don_vi || '—'}
                                </td>
                                <td className="border-r border-[#1E2D4A]/40 px-3 py-2 text-[11px] text-[#CBD5E1]">
                                  {row.workshop_summary ? (
                                    <p className="font-mono text-[#C4B5FD]">{row.workshop_summary}</p>
                                  ) : locInfo ? (
                                    <p className="text-[#93C5FD]">{locInfo}</p>
                                  ) : (
                                    <span className="text-[#475569]">—</span>
                                  )}
                                  {row.workshop_summary && locInfo && (
                                    <p className="mt-0.5 text-[10px] text-[#94A3B8]">{locInfo}</p>
                                  )}
                                </td>
                                <td className="whitespace-nowrap border-r border-[#1E2D4A]/40 px-3 py-2 text-right">
                                  {renderNullableQty(row.ton_kho_h1, 'text-[#60A5FA]')}
                                </td>
                                <td className="whitespace-nowrap border-r border-[#1E2D4A]/40 px-3 py-2 text-right">
                                  {renderNullableQty(row.ton_kho_h2, 'text-[#2DD4BF]')}
                                </td>
                                <td className="wms-tabular whitespace-nowrap border-r border-[#1E2D4A]/40 px-3 py-2 text-right text-[#CBD5E1]">
                                  {row.min_qty !== null || row.max_qty !== null ? (
                                    <span>
                                      <span className="text-[#F59E0B]">{row.min_qty ?? '—'}</span>
                                      <span className="text-[#475569]"> / </span>
                                      <span>{row.max_qty ?? '—'}</span>
                                    </span>
                                  ) : (
                                    <span className="text-[#475569]">—</span>
                                  )}
                                </td>
                                <td className="px-3 py-2 text-[11px] text-[#94A3B8]">
                                  {row.detail_note || 'Hợp lệ — sẽ tạo mới'}
                                </td>
                              </tr>
                            );
                          })
                        )}
                      </tbody>
                    </table>
                  )}

                  {demoSubTab === 'auto_update' && (
                    <table className="w-full min-w-[1560px] border-collapse text-left text-xs">
                      <thead className="sticky top-0 z-20 bg-[#090F1C] text-[11px] uppercase tracking-wider text-[#94A3B8]">
                        <tr className="border-b border-[#1E2D4A]">
                          <th className="sticky left-0 z-30 w-[76px] whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#090F1C] px-3 py-2.5 font-semibold">
                            Dòng XL
                          </th>
                          <th className="sticky left-[76px] z-30 w-[180px] whitespace-nowrap border-r border-[#1E2D4A] bg-[#090F1C] px-3 py-2.5 font-semibold shadow-[2px_0_6px_rgba(0,0,0,0.35)]">
                            Mã vật tư
                          </th>
                          <th className="min-w-[280px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold text-[#94A3B8]">
                            Hiện có trong kho
                          </th>
                          <th className="min-w-[300px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold text-[#60A5FA]">
                            Dữ liệu mới từ File Excel
                          </th>
                          <th className="min-w-[220px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold">
                            Thông số kỹ thuật
                          </th>
                          <th className="w-[95px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 text-right font-semibold text-[#60A5FA]">
                            Tồn H1 mới
                          </th>
                          <th className="w-[95px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 text-right font-semibold text-[#2DD4BF]">
                            Tồn H2 mới
                          </th>
                          <th className="min-w-[240px] whitespace-nowrap px-3 py-2.5 font-semibold">
                            Ghi chú cập nhật
                          </th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-[#1E2D4A]/60 bg-[#0D1628]">
                        {visibleDemoRows.length === 0 ? (
                          <tr>
                            <td colSpan={8} className="px-4 py-10 text-center text-sm text-[#94A3B8]">
                              {demoSearchQuery
                                ? 'Không tìm thấy dòng nào khớp từ khóa lọc.'
                                : 'Không có dòng nào thuộc nhóm Sẽ tự cập nhật.'}
                            </td>
                          </tr>
                        ) : (
                          visibleDemoRows.map((row, idx) => (
                            <tr key={`upd-${row.source_row_number}-${idx}`} className="group hover:bg-[#16223A]">
                              <td className="wms-tabular sticky left-0 z-10 whitespace-nowrap border-r border-[#1E2D4A]/50 bg-[#0D1628] px-3 py-2 font-mono text-[#94A3B8] group-hover:bg-[#16223A]">
                                #{row.source_row_number}
                              </td>
                              <td className="sticky left-[76px] z-10 whitespace-nowrap border-r border-[#1E2D4A] bg-[#0D1628] px-3 py-2 shadow-[2px_0_6px_rgba(0,0,0,0.3)] group-hover:bg-[#16223A]">
                                <CodeCell rawCode={row.normalized_ma_vat_tu || row.raw_ma_vat_tu || '—'} />
                              </td>
                              <td className="border-r border-[#1E2D4A]/40 px-3 py-2">
                                {row.existing_material ? (
                                  <div className="rounded border border-[#1E2D4A] bg-[#090F1C] px-2.5 py-1.5">
                                    <p className="whitespace-normal break-words font-medium text-[#CBD5E1]">
                                      {row.existing_material.ten_vat_tu}
                                    </p>
                                    <p className="text-[11px] text-[#64748B]">
                                      ĐVT: <strong className="text-[#94A3B8]">{row.existing_material.don_vi || '—'}</strong>
                                      {row.existing_material.nha_san_xuat
                                        ? ` • NSX: ${row.existing_material.nha_san_xuat}`
                                        : ''}
                                    </p>
                                  </div>
                                ) : (
                                  <span className="text-[#475569]">—</span>
                                )}
                              </td>
                              <td className="border-r border-[#1E2D4A]/40 px-3 py-2">
                                <div className="rounded border border-[#3B82F6]/30 bg-[#3B82F6]/10 px-2.5 py-1.5">
                                  <p className="whitespace-normal break-words font-medium text-[#F1F5F9]">
                                    {row.ten_vat_tu || '—'}
                                  </p>
                                  <p className="text-[11px] text-[#93C5FD]">
                                    ĐVT: <strong>{row.don_vi || '—'}</strong>
                                    {row.min_qty !== null || row.max_qty !== null
                                      ? ` • Min/Max: ${row.min_qty ?? '—'}/${row.max_qty ?? '—'}`
                                      : ''}
                                  </p>
                                </div>
                              </td>
                              <td className="border-r border-[#1E2D4A]/40 px-3 py-2 text-[#CBD5E1]">
                                {row.dac_diem_ky_thuat || <span className="text-[#475569]">—</span>}
                              </td>
                              <td className="whitespace-nowrap border-r border-[#1E2D4A]/40 px-3 py-2 text-right">
                                {renderNullableQty(row.ton_kho_h1, 'text-[#60A5FA]')}
                              </td>
                              <td className="whitespace-nowrap border-r border-[#1E2D4A]/40 px-3 py-2 text-right">
                                {renderNullableQty(row.ton_kho_h2, 'text-[#2DD4BF]')}
                              </td>
                              <td className="px-3 py-2 text-[11px] text-[#94A3B8]">
                                {row.detail_note || 'Khớp mã vật tư — tự động cập nhật tồn kho'}
                              </td>
                            </tr>
                          ))
                        )}
                      </tbody>
                    </table>
                  )}

                  {demoSubTab === 'duplicates' && (
                    <table className="w-full min-w-[1560px] border-collapse text-left text-xs">
                      <thead className="sticky top-0 z-20 bg-[#090F1C] text-[11px] uppercase tracking-wider text-[#94A3B8]">
                        <tr className="border-b border-[#1E2D4A]">
                          <th className="sticky left-0 z-30 w-[76px] whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#090F1C] px-3 py-2.5 font-semibold">
                            Dòng XL
                          </th>
                          <th className="sticky left-[76px] z-30 w-[180px] whitespace-nowrap border-r border-[#1E2D4A] bg-[#090F1C] px-3 py-2.5 font-semibold shadow-[2px_0_6px_rgba(0,0,0,0.35)]">
                            Mã vật tư
                          </th>
                          <th className="w-[165px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold">
                            Loại trùng
                          </th>
                          <th className="min-w-[290px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold">
                            Trong File Excel
                          </th>
                          <th className="min-w-[220px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold">
                            Thông số kỹ thuật
                          </th>
                          <th className="min-w-[250px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold">
                            Đang có trong kho
                          </th>
                          <th className="w-[115px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 text-right font-semibold">
                            Tồn H1 / H2
                          </th>
                          <th className="min-w-[260px] whitespace-nowrap px-3 py-2.5 font-semibold">
                            Chi tiết xung đột
                          </th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-[#1E2D4A]/60 bg-[#0D1628]">
                        {visibleDemoRows.length === 0 ? (
                          <tr>
                            <td colSpan={8} className="px-4 py-10 text-center text-sm text-[#94A3B8]">
                              {demoSearchQuery
                                ? 'Không tìm thấy dòng trùng nào khớp từ khóa lọc.'
                                : 'Tuyệt vời! Không có dòng nào bị trùng mã hoặc khác thông tin hiện có.'}
                            </td>
                          </tr>
                        ) : (
                          visibleDemoRows.map((row, idx) => {
                            const catBadge = simulationCategoryBadge(row.category);
                            return (
                              <tr key={`dup-${row.source_row_number}-${idx}`} className="group hover:bg-[#16223A]">
                                <td className="wms-tabular sticky left-0 z-10 whitespace-nowrap border-r border-[#1E2D4A]/50 bg-[#0D1628] px-3 py-2 font-mono text-[#94A3B8] group-hover:bg-[#16223A]">
                                  #{row.source_row_number}
                                </td>
                                <td className="sticky left-[76px] z-10 whitespace-nowrap border-r border-[#1E2D4A] bg-[#0D1628] px-3 py-2 shadow-[2px_0_6px_rgba(0,0,0,0.3)] group-hover:bg-[#16223A]">
                                  <CodeCell rawCode={row.normalized_ma_vat_tu || row.raw_ma_vat_tu || '—'} />
                                </td>
                                <td className="whitespace-nowrap border-r border-[#1E2D4A]/40 px-3 py-2">
                                  <Badge variant={catBadge.variant}>{catBadge.label}</Badge>
                                </td>
                                <td className="border-r border-[#1E2D4A]/40 px-3 py-2">
                                  <p className="whitespace-normal break-words font-medium text-[#F1F5F9]">
                                    {row.ten_vat_tu || '—'}
                                  </p>
                                  <p className="text-[11px] text-[#94A3B8]">
                                    ĐVT: {row.don_vi || '—'}
                                    {row.nha_san_xuat ? ` • NSX: ${row.nha_san_xuat}` : ''}
                                  </p>
                                </td>
                                <td className="border-r border-[#1E2D4A]/40 px-3 py-2 text-[#CBD5E1]">
                                  {row.dac_diem_ky_thuat || <span className="text-[#475569]">—</span>}
                                </td>
                                <td className="border-r border-[#1E2D4A]/40 px-3 py-2">
                                  {row.existing_material ? (
                                    <div>
                                      <p className="whitespace-normal break-words text-[#CBD5E1]">
                                        {row.existing_material.ten_vat_tu}
                                      </p>
                                      <p className="text-[11px] text-[#64748B]">
                                        ĐVT: {row.existing_material.don_vi || '—'}
                                      </p>
                                    </div>
                                  ) : (
                                    <span className="text-[11px] text-[#64748B]">Trùng lặp ngay trong file</span>
                                  )}
                                </td>
                                <td className="wms-tabular whitespace-nowrap border-r border-[#1E2D4A]/40 px-3 py-2 text-right">
                                  <span className="text-[#60A5FA]">
                                    {row.ton_kho_h1 !== null ? formatQty(row.ton_kho_h1) : '—'}
                                  </span>
                                  <span className="text-[#475569]"> / </span>
                                  <span className="text-[#2DD4BF]">
                                    {row.ton_kho_h2 !== null ? formatQty(row.ton_kho_h2) : '—'}
                                  </span>
                                </td>
                                <td className="px-3 py-2 text-[11px] text-[#FDE68A]">
                                  {row.detail_note || 'Sẽ chuyển sang mục Xử lý mã trùng để Quản lý duyệt'}
                                </td>
                              </tr>
                            );
                          })
                        )}
                      </tbody>
                    </table>
                  )}

                  {demoSubTab === 'pending_codes' && (
                    <table className="w-full min-w-[1520px] border-collapse text-left text-xs">
                      <thead className="sticky top-0 z-20 bg-[#090F1C] text-[11px] uppercase tracking-wider text-[#94A3B8]">
                        <tr className="border-b border-[#1E2D4A]">
                          <th className="sticky left-0 z-30 w-[76px] whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#090F1C] px-3 py-2.5 font-semibold">
                            Dòng XL
                          </th>
                          <th className="sticky left-[76px] z-30 w-[180px] whitespace-nowrap border-r border-[#1E2D4A] bg-[#090F1C] px-3 py-2.5 font-semibold shadow-[2px_0_6px_rgba(0,0,0,0.35)]">
                            Giá trị mã gốc
                          </th>
                          <th className="w-[165px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold">
                            Loại lỗi mã
                          </th>
                          <th className="min-w-[300px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold">
                            Tên vật tư / ĐVT / NSX
                          </th>
                          <th className="min-w-[240px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 font-semibold">
                            Thông số kỹ thuật
                          </th>
                          <th className="w-[90px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 text-right font-semibold text-[#60A5FA]">
                            Tồn H1
                          </th>
                          <th className="w-[90px] whitespace-nowrap border-r border-[#1E2D4A]/60 px-3 py-2.5 text-right font-semibold text-[#2DD4BF]">
                            Tồn H2
                          </th>
                          <th className="min-w-[240px] whitespace-nowrap px-3 py-2.5 font-semibold">
                            Chi tiết phân loại
                          </th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-[#1E2D4A]/60 bg-[#0D1628]">
                        {visibleDemoRows.length === 0 ? (
                          <tr>
                            <td colSpan={8} className="px-4 py-10 text-center text-sm text-[#94A3B8]">
                              {demoSearchQuery
                                ? 'Không tìm thấy dòng chờ gắn mã nào khớp từ khóa lọc.'
                                : 'Tuyệt vời! Không có dòng nào thiếu mã hoặc mã tạm cần chờ gắn mã.'}
                            </td>
                          </tr>
                        ) : (
                          visibleDemoRows.map((row, idx) => {
                            const catBadge = simulationCategoryBadge(row.category);
                            return (
                              <tr key={`pend-${row.source_row_number}-${idx}`} className="group hover:bg-[#16223A]">
                                <td className="wms-tabular sticky left-0 z-10 whitespace-nowrap border-r border-[#1E2D4A]/50 bg-[#0D1628] px-3 py-2 font-mono text-[#94A3B8] group-hover:bg-[#16223A]">
                                  #{row.source_row_number}
                                </td>
                                <td className="sticky left-[76px] z-10 whitespace-nowrap border-r border-[#1E2D4A] bg-[#0D1628] px-3 py-2 font-mono text-[#FBBF24] shadow-[2px_0_6px_rgba(0,0,0,0.3)] group-hover:bg-[#16223A]">
                                  {row.raw_ma_vat_tu?.trim() ? (
                                    row.raw_ma_vat_tu
                                  ) : (
                                    <span className="italic text-[#64748B]">(Trống)</span>
                                  )}
                                </td>
                                <td className="whitespace-nowrap border-r border-[#1E2D4A]/40 px-3 py-2">
                                  <Badge variant={catBadge.variant}>{catBadge.label}</Badge>
                                </td>
                                <td className="border-r border-[#1E2D4A]/40 px-3 py-2">
                                  <p className="whitespace-normal break-words font-medium text-[#F1F5F9]">
                                    {row.ten_vat_tu || '—'}
                                  </p>
                                  <p className="text-[11px] text-[#94A3B8]">
                                    ĐVT: {row.don_vi || '—'}
                                    {row.nha_san_xuat ? ` • NSX: ${row.nha_san_xuat}` : ''}
                                  </p>
                                </td>
                                <td className="border-r border-[#1E2D4A]/40 px-3 py-2 text-[#CBD5E1]">
                                  {row.dac_diem_ky_thuat || <span className="text-[#475569]">—</span>}
                                </td>
                                <td className="whitespace-nowrap border-r border-[#1E2D4A]/40 px-3 py-2 text-right">
                                  {renderNullableQty(row.ton_kho_h1, 'text-[#60A5FA]')}
                                </td>
                                <td className="whitespace-nowrap border-r border-[#1E2D4A]/40 px-3 py-2 text-right">
                                  {renderNullableQty(row.ton_kho_h2, 'text-[#2DD4BF]')}
                                </td>
                                <td className="px-3 py-2 text-[11px] text-[#FDE68A]">
                                  {row.detail_note || 'Sẽ chuyển sang mục Vật tư chờ gắn mã'}
                                </td>
                              </tr>
                            );
                          })
                        )}
                      </tbody>
                    </table>
                  )}
                </div>

                {/* Sticky Horizontal Scrollbar — Lăn trái/phải mượt mà tại mọi vị trí */}
                <HorizontalScrollBar
                  key={`demo-hsb-${demoSubTab}-${demoTableExpanded}`}
                  scrollContainerRef={demoTableScrollRef}
                  label="Trượt ngang xem đầy đủ thông tin mã"
                />
              </div>

              {/* Mandatory Approval Gate */}
              <div className="space-y-3 rounded-xl border-2 border-[#10B981]/40 bg-[#0B1B1A]/75 p-4 shadow-card">
                <div className="flex items-start gap-2.5">
                  <ShieldCheck className="mt-0.5 h-5 w-5 shrink-0 text-[#10B981]" />
                  <div>
                    <h3 className="text-sm font-bold text-[#F1F5F9]">
                      Xác nhận duyệt bắt buộc trước khi lưu vào hệ thống
                    </h3>
                    <p className="mt-0.5 text-xs text-[#94A3B8]">
                      Hệ thống chỉ mở khóa lưu dữ liệu khi bạn xác nhận đã kiểm tra ánh xạ cột ở Bước 1 và bảng Demo phân loại ở trên.
                    </p>
                  </div>
                </div>

                <label className="flex cursor-pointer items-start gap-2.5 rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-3 text-xs text-[#F1F5F9] transition-colors hover:border-[#10B981]/50">
                  <input
                    type="checkbox"
                    checked={userApprovedChecked}
                    disabled={!simulationResult.can_approve || executeLoading}
                    onChange={(e) => setUserApprovedChecked(e.target.checked)}
                    className="mt-0.5 h-4 w-4 rounded border-[#10B981]/60 bg-[#111B2E] text-[#10B981] focus:ring-[#10B981]"
                  />
                  <span className="leading-relaxed">
                    <strong>
                      Tôi đã kiểm tra kỹ ánh xạ cột và bảng Demo dữ liệu ở trên, đồng ý duyệt đẩy vào hệ thống.
                    </strong>
                  </span>
                </label>

                <div className="flex flex-wrap items-center justify-between gap-3 pt-1">
                  <Button
                    variant="secondary"
                    disabled={executeLoading}
                    onClick={() => {
                      setWizardStep(1);
                      setUserApprovedChecked(false);
                    }}
                    icon={<ArrowLeft className="h-4 w-4" />}
                  >
                    ← Quay lại sửa nối cột
                  </Button>

                  <Button
                    variant="primary"
                    className="!border-[#10B981] !bg-[#10B981] !text-white hover:!bg-[#059669]"
                    disabled={
                      !userApprovedChecked ||
                      !simulationResult.can_approve ||
                      !simulationResult.preview_token ||
                      executeLoading
                    }
                    loading={executeLoading}
                    onClick={() => void handleExecuteImport()}
                    icon={<ShieldCheck className="h-4 w-4" />}
                  >
                    Xác nhận Duyệt &amp; Lưu dữ liệu
                  </Button>
                </div>

                {executeError && (
                  <div className="rounded-lg border border-[#EF4444]/40 bg-[#EF4444]/10 p-3 text-xs text-[#EF4444]">
                    {executeError}
                  </div>
                )}
              </div>
            </div>
          )}

          {/* ==================== BƯỚC 3: KẾT QUẢ SAU KHI DUYỆT THÀNH CÔNG ==================== */}
          {wizardStep === 3 && executeResult && (
            <div className="space-y-4 rounded-xl border border-[#10B981]/50 bg-[#0B1E1A]/70 p-4 shadow-card">
              <div className="flex flex-wrap items-center justify-between gap-3">
                <div className="flex items-center gap-2.5">
                  <CheckCircle2 className="h-6 w-6 shrink-0 text-[#10B981]" />
                  <div>
                    <h3 className="text-base font-bold text-[#F1F5F9]">
                      Đã duyệt &amp; Hoàn tất đợt nhập #{executeResult.batch_id} — {executeResult.file_name}
                    </h3>
                    <p className="text-xs text-[#94A3B8]">
                      Mẫu: <strong className="text-[#CBD5E1]">{sourceTypeLabel(executeResult.source_type)}</strong> •
                      Sheet: <strong className="text-[#CBD5E1]">{executeResult.sheet_name}</strong> •
                      Trạng thái: <strong className="text-[#10B981]">{batchStatusLabel(executeResult.status)}</strong>
                    </p>
                  </div>
                </div>
                <div className="flex flex-wrap items-center gap-2">
                  <Button
                    size="sm"
                    variant="primary"
                    onClick={() => navigate('/catalog')}
                    icon={<ArrowRight className="h-3.5 w-3.5" />}
                  >
                    Xem danh mục vật tư
                  </Button>
                  <Button
                    size="sm"
                    variant="warning"
                    onClick={() => navigate('/approvals')}
                    icon={<ArrowRight className="h-3.5 w-3.5" />}
                  >
                    Xử lý mã trùng &amp; gắn mã
                  </Button>
                  <Button
                    size="sm"
                    variant="secondary"
                    onClick={handleResetWizardForNewFile}
                    icon={<FileUp className="h-3.5 w-3.5" />}
                  >
                    Import file mới
                  </Button>
                </div>
              </div>

              <div className="grid grid-cols-2 gap-2.5 sm:grid-cols-3 lg:grid-cols-6">
                <div className="rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-3">
                  <p className="text-[11px] text-[#94A3B8]">Tổng dòng đọc</p>
                  <p className="wms-tabular mt-1 text-lg font-bold text-[#F1F5F9]">
                    {executeResult.total_rows.toLocaleString('en-US')}
                  </p>
                </div>
                <div className="rounded-lg border border-[#10B981]/30 bg-[#090F1C] p-3">
                  <p className="text-[11px] text-[#94A3B8]">Nạp mới</p>
                  <p className="wms-tabular mt-1 text-lg font-bold text-[#10B981]">
                    {executeResult.clean_rows.toLocaleString('en-US')}
                  </p>
                </div>
                <div className="rounded-lg border border-[#3B82F6]/30 bg-[#090F1C] p-3">
                  <p className="text-[11px] text-[#94A3B8]">Tự cập nhật</p>
                  <p className="wms-tabular mt-1 text-lg font-bold text-[#60A5FA]">
                    {executeResult.auto_updated_rows.toLocaleString('en-US')}
                  </p>
                </div>
                <div className="rounded-lg border border-[#A855F7]/30 bg-[#090F1C] p-3">
                  <p className="text-[11px] text-[#94A3B8]">Chuyển xử lý trùng</p>
                  <p className="wms-tabular mt-1 text-lg font-bold text-[#C084FC]">
                    {executeResult.duplicate_rows.toLocaleString('en-US')}
                  </p>
                </div>
                <div className="rounded-lg border border-[#F59E0B]/30 bg-[#090F1C] p-3">
                  <p className="text-[11px] text-[#94A3B8]">Chuyển chờ gắn mã</p>
                  <p className="wms-tabular mt-1 text-lg font-bold text-[#FBBF24]">
                    {executeResult.pending_code_rows.toLocaleString('en-US')}
                  </p>
                </div>
                <div className="rounded-lg border border-[#14B8A6]/30 bg-[#090F1C] p-3">
                  <p className="flex items-center gap-1 text-[11px] text-[#94A3B8]">
                    <Clock className="h-3 w-3" /> Thời gian xử lý
                  </p>
                  <p className="wms-tabular mt-1 text-lg font-bold text-[#2DD4BF]">
                    {executeResult.duration_ms.toLocaleString('en-US')} ms
                  </p>
                </div>
              </div>

              {executeResult.warnings.length > 0 && (
                <div className="rounded-lg border border-[#F59E0B]/40 bg-[#F59E0B]/10 p-2.5 text-xs text-[#FCD34D]">
                  <p className="font-semibold text-[#F59E0B]">Lưu ý khi thực thi:</p>
                  <ul className="mt-1 list-disc space-y-0.5 pl-5">
                    {executeResult.warnings.map((w, idx) => (
                      <li key={idx}>{w}</li>
                    ))}
                  </ul>
                </div>
              )}
            </div>
          )}

          {/* Import Batches History Table */}
          <div className="overflow-hidden rounded-xl border border-[#1E2D4A] bg-[#111B2E] shadow-card">
            <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[#1E2D4A] px-4 py-3">
              <h2 className="flex items-center gap-2 text-sm font-semibold text-[#F1F5F9]">
                <History className="h-4 w-4 text-[#3B82F6]" />
                Lịch sử nhập dữ liệu kho
              </h2>
              <Button
                size="sm"
                variant="ghost"
                loading={batchesLoading}
                onClick={() => {
                  void loadImportBatches(batchPage);
                  void refreshDashboardSummary();
                  pushToast('info', 'Đã làm mới lịch sử nhập dữ liệu kho');
                }}
                icon={<RefreshCw className="h-3.5 w-3.5" />}
              >
                Làm mới
              </Button>
            </div>

            {batchesError && (
              <div className="m-3 rounded-lg border border-[#EF4444]/40 bg-[#EF4444]/10 p-3 text-xs text-[#EF4444]">
                {batchesError}
              </div>
            )}

            <div className="overflow-x-auto">
              <table className="w-full min-w-[960px] border-collapse text-left text-xs">
                <thead className="bg-[#090F1C] text-[11px] uppercase tracking-wider text-[#94A3B8]">
                  <tr className="border-b border-[#1E2D4A]">
                    <th className={`font-semibold ${cellPad}`}>Lần nhập</th>
                    <th className={`font-semibold ${cellPad}`}>Chứng từ / Bảng dữ liệu</th>
                    <th className={`font-semibold ${cellPad}`}>Phân loại dữ liệu</th>
                    <th className={`text-right font-semibold ${cellPad}`}>Tổng số mục</th>
                    <th className={`text-right font-semibold text-[#10B981] ${cellPad}`}>Thêm mới</th>
                    <th className={`text-right font-semibold text-[#60A5FA] ${cellPad}`}>Đã cập nhật</th>
                    <th className={`text-right font-semibold text-[#C084FC] ${cellPad}`}>Mã trùng</th>
                    <th className={`text-right font-semibold text-[#FBBF24] ${cellPad}`}>Chờ gắn mã</th>
                    <th className={`font-semibold ${cellPad}`}>Tình trạng</th>
                    <th className={`font-semibold ${cellPad}`}>Người thực hiện</th>
                    <th className={`font-semibold ${cellPad}`}>Ngày giờ thực hiện</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#1E2D4A]/60">
                  {batchesLoading ? (
                    <tr>
                      <td colSpan={11} className="px-4 py-8 text-center text-sm text-[#94A3B8]">
                        Đang tải lịch sử nhập dữ liệu kho...
                      </td>
                    </tr>
                  ) : batches.length === 0 ? (
                    <tr>
                      <td colSpan={11} className="px-4 py-8 text-center text-sm text-[#94A3B8]">
                        Chưa có đợt nhập dữ liệu kho nào được ghi nhận.
                      </td>
                    </tr>
                  ) : (
                    batches.map((b) => (
                      <tr key={b.batch_id} className="transition-colors hover:bg-[#16223A]">
                        <td className={`wms-tabular font-mono font-semibold text-[#60A5FA] ${cellPad}`}>
                          Lần {b.batch_id}
                        </td>
                        <td className={cellPad}>
                          <p className="max-w-[230px] truncate font-medium text-[#F1F5F9]" title={b.file_name}>
                            {b.file_name}
                          </p>
                          <p className="text-[11px] text-[#64748B]">
                            Bảng dữ liệu: {b.sheet_name || '—'}
                          </p>
                        </td>
                        <td className={cellPad}>
                          <Badge variant="info">{sourceTypeLabel(b.source_type)}</Badge>
                        </td>
                        <td className={`wms-tabular text-right font-semibold text-[#F1F5F9] ${cellPad}`}>
                          {b.total_rows.toLocaleString('en-US')}
                        </td>
                        <td className={`wms-tabular text-right font-semibold text-[#10B981] ${cellPad}`}>
                          {b.clean_rows.toLocaleString('en-US')}
                        </td>
                        <td className={`wms-tabular text-right font-semibold text-[#60A5FA] ${cellPad}`}>
                          {b.auto_updated_rows.toLocaleString('en-US')}
                        </td>
                        <td className={`wms-tabular text-right font-semibold text-[#C084FC] ${cellPad}`}>
                          {b.duplicate_rows.toLocaleString('en-US')}
                        </td>
                        <td className={`wms-tabular text-right font-semibold text-[#FBBF24] ${cellPad}`}>
                          {b.pending_code_rows.toLocaleString('en-US')}
                        </td>
                        <td className={cellPad}>
                          <Badge variant={batchStatusBadge(b.status)}>
                            {batchStatusLabel(b.status)}
                          </Badge>
                        </td>
                        <td className={`text-[#CBD5E1] ${cellPad}`}>{b.imported_by || '—'}</td>
                        <td className={`wms-tabular text-[11px] text-[#94A3B8] ${cellPad}`}>
                          {formatDateTime(b.created_at)}
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>

            <div className="flex flex-wrap items-center justify-between gap-2 border-t border-[#1E2D4A] bg-[#090F1C] px-4 py-2.5 text-xs text-[#94A3B8]">
              <span className="wms-tabular">
                Trang <strong className="text-[#F1F5F9]">{batchPage}</strong> / {batchTotalPages} •
                Tổng <strong className="text-[#F1F5F9]">{batchesTotal.toLocaleString('en-US')}</strong> đợt
              </span>
              <div className="flex items-center gap-1.5">
                <Button
                  variant="secondary"
                  size="sm"
                  disabled={batchPage <= 1 || batchesLoading}
                  onClick={() => setBatchPage((p) => Math.max(1, p - 1))}
                  icon={<ChevronLeft className="h-3.5 w-3.5" />}
                >
                  Trước
                </Button>
                <Button
                  variant="secondary"
                  size="sm"
                  disabled={batchPage >= batchTotalPages || batchesLoading}
                  onClick={() => setBatchPage((p) => p + 1)}
                >
                  Sau
                  <ChevronRight className="h-3.5 w-3.5" />
                </Button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* ==================== TAB 2: THẺ KHO TỔNG H1+H2 ==================== */}
      {activeTab === 'the_kho_tong' && (
        <div className="space-y-4">
          {batchesTotal === 1 && batches[0]?.file_name === 'DEMO_SPARE_H2_SAMPLE.xlsx' && (
            <div className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-[#F59E0B]/40 bg-[#F59E0B]/10 px-3.5 py-2.5 text-xs text-[#FCD34D]">
              <div className="flex items-start gap-2">
                <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0 text-[#F59E0B]" />
                <span>
                  Hệ thống hiện đang hiển thị <strong>20 dòng dữ liệu mẫu Demo</strong> (chưa phải tồn kho thực tế từ file Excel của nhà máy). Để số liệu xuất ra khớp 100% kho thực tế, vui lòng sang <strong>Tab 1 (Import Excel)</strong> → bấm <strong>Xóa sạch dữ liệu cũ (Reset DB)</strong> → Import file Excel thật của bạn.
                </span>
              </div>
              <Button
                size="sm"
                variant="warning"
                onClick={() => handleTabChange('smart_import')}
              >
                Sang Import file thật
              </Button>
            </div>
          )}

          {/* Filter Bar */}
          <div className="grid gap-3 rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3.5 md:grid-cols-12">
            <div className="md:col-span-7">
              <form
                onSubmit={(e) => {
                  e.preventDefault();
                  setTkAppliedQ(tkSearchText.trim());
                  setTkPage(1);
                }}
                className="flex gap-2"
              >
                <Input
                  value={tkSearchText}
                  onChange={(e) => setTkSearchText(e.target.value)}
                  leftIcon={<Search className="h-3.5 w-3.5" />}
                  placeholder="Tìm nhanh Mã VT, Tên VT, Thông số kỹ thuật, Vị trí, Người đặt, Nhóm..."
                />
                <Button type="submit" variant="secondary">
                  Tìm
                </Button>
              </form>
            </div>
            <div className="md:col-span-3">
              <Select
                value={String(tkPageSize)}
                onChange={(e) => {
                  setTkPageSize(Number(e.target.value));
                  setTkPage(1);
                }}
                options={[
                  { value: '25', label: '25 dòng / trang' },
                  { value: '50', label: '50 dòng / trang' },
                  { value: '100', label: '100 dòng / trang' },
                  { value: '150', label: '150 dòng / trang' },
                  { value: '200', label: '200 dòng / trang' },
                ]}
              />
            </div>
            <div className="flex items-center justify-end md:col-span-2">
              <Button
                size="sm"
                variant="ghost"
                loading={tkLoading}
                onClick={() => setTkReloadTick((t) => t + 1)}
                icon={<RefreshCw className="h-3.5 w-3.5" />}
              >
                Làm mới
              </Button>
            </div>
          </div>

          {tkError && (
            <div className="rounded-xl border border-[#EF4444]/40 bg-[#EF4444]/10 p-3 text-xs text-[#EF4444]">
              {tkError}
            </div>
          )}

          {/* Grouped Table (Tồn kho tháng 11 layout) */}
          <div className="overflow-x-clip rounded-xl border border-[#1E2D4A] bg-[#111B2E] shadow-card">
            {/* Desktop Grouped Header Table */}
            <div
              ref={theKhoTableRef}
              className="hidden h-[calc(100vh-300px)] min-h-[560px] overflow-auto rounded-t-xl md:block"
            >
              <table className="w-full min-w-[2350px] border-collapse text-left text-xs">
                <thead className="sticky top-0 z-20 text-[11px] uppercase tracking-wider">
                  {/* Group Header Row */}
                  <tr className="border-b border-[#1E2D4A]">
                    <th
                      colSpan={7}
                      className="border-r border-[#1E2D4A] bg-[#090F1C] px-3 py-2 text-center font-bold text-[#F1F5F9]"
                    >
                      THÔNG TIN VẬT TƯ &amp; TỒN KHO (H1 / H2)
                    </th>
                    <th
                      colSpan={6}
                      className="border-r border-[#1E2D4A] bg-[#172554] px-3 py-2 text-center font-bold text-[#93C5FD]"
                    >
                      CHI TIẾT KHO H1
                    </th>
                    <th
                      colSpan={7}
                      className="bg-[#134E4A] px-3 py-2 text-center font-bold text-[#5EEAD4]"
                    >
                      CHI TIẾT KHO H2
                    </th>
                  </tr>
                  {/* Column Header Row */}
                  <tr className="border-b border-[#1E2D4A] bg-[#090F1C] text-[#94A3B8]">
                    <th className={`sticky left-0 z-30 w-[56px] whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#090F1C] font-semibold ${cellPad}`}>
                      STT
                    </th>
                    <th className={`sticky left-[56px] z-30 min-w-[165px] whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#090F1C] font-semibold shadow-[2px_0_6px_rgba(0,0,0,0.35)] ${cellPad}`}>
                      Mã VT
                    </th>
                    <th className={`min-w-[220px] whitespace-nowrap border-r border-[#1E2D4A]/60 font-semibold ${cellPad}`}>
                      Tên VT
                    </th>
                    <th className={`min-w-[200px] whitespace-nowrap border-r border-[#1E2D4A]/60 font-semibold ${cellPad}`}>
                      Thông số kỹ thuật
                    </th>
                    <th className={`w-[75px] whitespace-nowrap border-r border-[#1E2D4A]/60 font-semibold ${cellPad}`}>
                      ĐVT
                    </th>
                    <th className={`w-[95px] whitespace-nowrap border-r border-[#1E2D4A]/60 text-right font-semibold ${selectedWarehouse === 'H2' ? 'text-[#2DD4BF]' : 'text-[#60A5FA]'} ${cellPad}`}>
                      {selectedWarehouse === 'H2' ? 'Tồn H2' : 'Tồn H1'}
                    </th>
                    <th className={`w-[95px] whitespace-nowrap border-r border-[#1E2D4A] text-right font-semibold ${selectedWarehouse === 'H2' ? 'text-[#60A5FA]' : 'text-[#2DD4BF]'} ${cellPad}`}>
                      {selectedWarehouse === 'H2' ? 'Tồn H1' : 'Tồn H2'}
                    </th>

                    {/* NỘI DUNG H1 (T-Y) */}
                    <th className={`whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#0F1B36] font-semibold text-[#93C5FD] ${cellPad}`}>
                      Vị trí (T)
                    </th>
                    <th className={`whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#0F1B36] font-semibold text-[#93C5FD] ${cellPad}`}>
                      Mục đích (U)
                    </th>
                    <th className={`whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#0F1B36] font-semibold text-[#93C5FD] ${cellPad}`}>
                      Người đặt (V)
                    </th>
                    <th className={`whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#0F1B36] font-semibold text-[#93C5FD] ${cellPad}`}>
                      Nhóm (W)
                    </th>
                    <th className={`whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#0F1B36] font-semibold text-[#93C5FD] ${cellPad}`}>
                      Phân loại (X)
                    </th>
                    <th className={`whitespace-nowrap border-r border-[#1E2D4A] bg-[#0F1B36] font-semibold text-[#93C5FD] ${cellPad}`}>
                      Thời gian nhập (Y)
                    </th>

                    {/* NỘI DUNG H2 (Z-AF) */}
                    <th className={`whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#0E2B2A] font-semibold text-[#5EEAD4] ${cellPad}`}>
                      Vị trí (Z)
                    </th>
                    <th className={`whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#0E2B2A] font-semibold text-[#5EEAD4] ${cellPad}`}>
                      Mục đích (AA)
                    </th>
                    <th className={`whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#0E2B2A] font-semibold text-[#5EEAD4] ${cellPad}`}>
                      Người đặt (AB)
                    </th>
                    <th className={`whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#0E2B2A] font-semibold text-[#5EEAD4] ${cellPad}`}>
                      Nhóm (AC)
                    </th>
                    <th className={`whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#0E2B2A] font-semibold text-[#5EEAD4] ${cellPad}`}>
                      MĐ (AD)
                    </th>
                    <th className={`whitespace-nowrap border-r border-[#1E2D4A]/60 bg-[#0E2B2A] font-semibold text-[#5EEAD4] ${cellPad}`}>
                      Phân loại (AE)
                    </th>
                    <th className={`whitespace-nowrap bg-[#0E2B2A] font-semibold text-[#5EEAD4] ${cellPad}`}>
                      Thời gian nhập (AF)
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#1E2D4A]/60">
                  {tkLoading ? (
                    <tr>
                      <td colSpan={20} className="px-4 py-12 text-center text-sm text-[#94A3B8]">
                        Đang tải dữ liệu Thẻ kho tổng...
                      </td>
                    </tr>
                  ) : tkItems.length === 0 ? (
                    <tr>
                      <td colSpan={20} className="px-4 py-12 text-center text-sm text-[#94A3B8]">
                        Không có dữ liệu Thẻ kho tổng phù hợp.
                      </td>
                    </tr>
                  ) : (
                    tkItems.map((row, idx) => (
                      <tr key={row.ma_vat_tu} className="transition-colors hover:bg-[#16223A]">
                        <td className={`wms-tabular sticky left-0 z-10 border-r border-[#1E2D4A]/40 bg-[#111B2E] text-[#94A3B8] ${cellPad}`}>
                          {row.stt ?? (tkPage - 1) * tkPageSize + idx + 1}
                        </td>
                        <td className={`sticky left-[56px] z-10 border-r border-[#1E2D4A]/40 bg-[#111B2E] shadow-[2px_0_6px_rgba(0,0,0,0.3)] ${cellPad}`}>
                          <CodeCell rawCode={row.ma_vat_tu} />
                        </td>
                        <td className={`border-r border-[#1E2D4A]/40 align-top font-medium text-[#F1F5F9] ${cellPad}`}>
                          <div className="min-w-[200px] max-w-[280px] whitespace-pre-wrap break-words leading-snug">
                            {row.ten_vat_tu}
                          </div>
                        </td>
                        <td className={`border-r border-[#1E2D4A]/40 align-top ${cellPad}`}>
                          <div className="min-w-[230px] max-w-[360px] whitespace-pre-wrap break-words leading-snug text-[#CBD5E1]">
                            {row.dac_diem_ky_thuat || <span className="text-[#475569]">—</span>}
                          </div>
                        </td>
                        <td className={`border-r border-[#1E2D4A]/40 align-top text-[#94A3B8] ${cellPad}`}>
                          {row.don_vi}
                        </td>
                        <td className={`wms-tabular border-r border-[#1E2D4A]/40 align-top text-right font-bold ${selectedWarehouse === 'H2' ? 'text-[#14B8A6]' : 'text-[#3B82F6]'} ${cellPad}`}>
                          {formatQty(selectedWarehouse === 'H2' ? row.ton_kho_h2 : row.ton_kho_h1)}
                        </td>
                        <td className={`wms-tabular border-r border-[#1E2D4A] align-top text-right font-bold ${selectedWarehouse === 'H2' ? 'text-[#3B82F6]' : 'text-[#14B8A6]'} ${cellPad}`}>
                          {formatQty(selectedWarehouse === 'H2' ? row.ton_kho_h1 : row.ton_kho_h2)}
                        </td>

                        {/* NỘI DUNG H1 */}
                        <td className={`border-r border-[#1E2D4A]/40 ${cellPad}`}>
                          {renderOptText(row.h1_vi_tri, 'max-w-[110px]')}
                        </td>
                        <td className={`border-r border-[#1E2D4A]/40 ${cellPad}`}>
                          {renderOptText(row.h1_muc_dich, 'max-w-[140px]')}
                        </td>
                        <td className={`border-r border-[#1E2D4A]/40 ${cellPad}`}>
                          {renderOptText(row.h1_nguoi_dat, 'max-w-[120px]')}
                        </td>
                        <td className={`border-r border-[#1E2D4A]/40 ${cellPad}`}>
                          {renderOptText(row.h1_nhom, 'max-w-[90px]')}
                        </td>
                        <td className={`border-r border-[#1E2D4A]/40 ${cellPad}`}>
                          {renderOptText(row.h1_phan_loai, 'max-w-[115px]')}
                        </td>
                        <td className={`wms-tabular border-r border-[#1E2D4A] text-[11px] text-[#94A3B8] ${cellPad}`}>
                          {formatDateTime(row.h1_thoi_gian_nhap)}
                        </td>

                        {/* NỘI DUNG H2 */}
                        <td className={`border-r border-[#1E2D4A]/40 ${cellPad}`}>
                          {renderOptText(row.h2_vi_tri, 'max-w-[110px]')}
                        </td>
                        <td className={`border-r border-[#1E2D4A]/40 ${cellPad}`}>
                          {renderOptText(row.h2_muc_dich, 'max-w-[140px]')}
                        </td>
                        <td className={`border-r border-[#1E2D4A]/40 ${cellPad}`}>
                          {renderOptText(row.h2_nguoi_dat, 'max-w-[120px]')}
                        </td>
                        <td className={`border-r border-[#1E2D4A]/40 ${cellPad}`}>
                          {renderOptText(row.h2_nhom, 'max-w-[90px]')}
                        </td>
                        <td className={`border-r border-[#1E2D4A]/40 ${cellPad}`}>
                          {renderOptText(row.h2_md, 'max-w-[90px]')}
                        </td>
                        <td className={`border-r border-[#1E2D4A]/40 ${cellPad}`}>
                          {renderOptText(row.h2_phan_loai, 'max-w-[115px]')}
                        </td>
                        <td className={`wms-tabular text-[11px] text-[#94A3B8] ${cellPad}`}>
                          {formatDateTime(row.h2_thoi_gian_nhap)}
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>

            {/* Sticky Horizontal Scroll Bar */}
            <HorizontalScrollBar
              scrollContainerRef={theKhoTableRef}
              label="Trượt ngang Thẻ kho tổng (20 cột H1 & H2)"
            />

            {/* Mobile Card View */}
            <div className="divide-y divide-[#1E2D4A] md:hidden">
              {tkLoading ? (
                <div className="p-6 text-center text-sm text-[#94A3B8]">Đang tải Thẻ kho tổng...</div>
              ) : tkItems.length === 0 ? (
                <div className="p-6 text-center text-sm text-[#94A3B8]">
                  Không có dữ liệu Thẻ kho tổng phù hợp.
                </div>
              ) : (
                tkItems.map((row) => (
                  <div key={row.ma_vat_tu} className="space-y-2 p-3.5 text-xs">
                    <div className="flex items-start justify-between gap-2">
                      <CodeCell rawCode={row.ma_vat_tu} />
                      <span className="text-[11px] text-[#94A3B8]">ĐVT: {row.don_vi}</span>
                    </div>
                    <p className="font-medium text-[#F1F5F9]">{row.ten_vat_tu}</p>
                    {row.dac_diem_ky_thuat && (
                      <p className="text-[11px] text-[#94A3B8]" title={row.dac_diem_ky_thuat}>
                        <span className="text-[#64748B]">TSKT:</span> {row.dac_diem_ky_thuat}
                      </p>
                    )}
                    <div className="grid grid-cols-2 gap-2 text-[11px]">
                      <div className="rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-2">
                        <p className="font-semibold text-[#60A5FA]">
                          H1 • Tồn: {formatQty(row.ton_kho_h1)}
                        </p>
                        <p className="text-[#94A3B8]">Vị trí: {row.h1_vi_tri || '—'}</p>
                        <p className="text-[#94A3B8]">Phân loại: {row.h1_phan_loai || '—'}</p>
                        <p className="text-[#94A3B8]">Mục đích: {row.h1_muc_dich || '—'}</p>
                        <p className="text-[#64748B]">
                          Người đặt: {row.h1_nguoi_dat || '—'} • Nhóm: {row.h1_nhom || '—'}
                        </p>
                      </div>
                      <div className="rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-2">
                        <p className="font-semibold text-[#2DD4BF]">
                          H2 • Tồn: {formatQty(row.ton_kho_h2)}
                        </p>
                        <p className="text-[#94A3B8]">
                          Vị trí: {row.h2_vi_tri || '—'} • MĐ: {row.h2_md || '—'}
                        </p>
                        <p className="text-[#94A3B8]">Phân loại: {row.h2_phan_loai || '—'}</p>
                        <p className="text-[#94A3B8]">Mục đích: {row.h2_muc_dich || '—'}</p>
                        <p className="text-[#64748B]">
                          Người đặt: {row.h2_nguoi_dat || '—'} • Nhóm: {row.h2_nhom || '—'}
                        </p>
                      </div>
                    </div>
                  </div>
                ))
              )}
            </div>

            {/* Pagination Footer */}
            <div className="flex flex-wrap items-center justify-between gap-2 rounded-b-xl border-t border-[#1E2D4A] bg-[#090F1C] px-4 py-2.5 text-xs text-[#94A3B8]">
              <span className="wms-tabular">
                Trang <strong className="text-[#F1F5F9]">{tkPage}</strong> / {tkTotalPages} • Tổng{' '}
                <strong className="text-[#F1F5F9]">{tkTotal.toLocaleString('en-US')}</strong> dòng
              </span>
              <div className="flex items-center gap-1.5">
                <Button
                  variant="secondary"
                  size="sm"
                  disabled={tkPage <= 1 || tkLoading}
                  onClick={() => setTkPage((p) => Math.max(1, p - 1))}
                  icon={<ChevronLeft className="h-3.5 w-3.5" />}
                >
                  Trước
                </Button>
                <Button
                  variant="secondary"
                  size="sm"
                  disabled={tkPage >= tkTotalPages || tkLoading}
                  onClick={() => setTkPage((p) => p + 1)}
                >
                  Sau
                  <ChevronRight className="h-3.5 w-3.5" />
                </Button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* ==================== TAB 3: VẬT TƯ DƯỚI MIN ==================== */}
      {activeTab === 'below_min' && (
        <div className="space-y-4">
          {/* Purchase Order H1 / H2 Official Export Panel (ME/QT.02-BM.18) */}
          <div className="rounded-xl border border-[#3B82F6]/35 bg-[#0F1B33] p-4">
            <div className="flex flex-wrap items-start justify-between gap-3">
              <div className="min-w-0 flex-1 space-y-1">
                <h2 className="flex items-center gap-2 text-sm font-semibold text-[#F1F5F9]">
                  <FileSpreadsheet className="h-4 w-4 text-[#38BDF8]" />
                  Xuất file Mẫu đơn hàng H1 / H2 (Biểu mẫu ME/QT.02-BM.18)
                </h2>
                <p className="text-xs text-[#94A3B8]">
                  Tự động lọc vật tư có <span className="font-mono text-[#E2E8F0]">(Tồn kho + Đang mua) &lt; Min</span> riêng theo từng nhà máy, phân nhóm theo <span className="font-semibold text-[#FBBF24]">Mức độ ưu tiên 1 – 2 – 3</span> và đặt tên file theo ngày xuất (<span className="font-mono text-[#38BDF8]">{poPreviewH1?.file_name ?? 'MEYCMHddMMyy - HTMV1.xlsx'}</span>).
                </p>
              </div>
              <div className="flex flex-wrap items-center gap-2">
                <div className="w-52">
                  <Select
                    value={poPurpose}
                    onChange={(e) => setPoPurpose(e.target.value as PurchaseOrderPurpose)}
                    aria-label="Mục đích phân bổ O–S (BD, SC, DP, CT, TH)"
                    className="!h-8 !text-xs"
                    options={[
                      { value: 'NONE', label: 'Cột O–S: Để trống (làm sau)' },
                      { value: 'BD', label: 'Cột O–S: BD (Bảo dưỡng)' },
                      { value: 'SC', label: 'Cột O–S: SC (Sửa chữa)' },
                      { value: 'DP', label: 'Cột O–S: DP (Dự phòng)' },
                      { value: 'CT', label: 'Cột O–S: CT (Cải tiến)' },
                      { value: 'TH', label: 'Cột O–S: TH (Tiêu hao)' },
                    ]}
                  />
                </div>
                <Button
                  size="sm"
                  variant="primary"
                  loading={exportingPoPlant === 'H1'}
                  disabled={exportingPoPlant !== null}
                  onClick={() => void handleExportPurchaseOrderXlsx('H1')}
                  icon={<Download className="h-3.5 w-3.5" />}
                >
                  Xuất Đơn hàng H1
                  {poPreviewH1 && (
                    <span className="ml-1.5 rounded bg-black/25 px-1.5 py-0.5 font-mono text-[10px]">
                      {poPreviewH1.total} mã
                    </span>
                  )}
                </Button>
                <Button
                  size="sm"
                  variant="secondary"
                  className="!border-[#14B8A6]/50 !bg-[#14B8A6]/15 !text-[#2DD4BF] hover:!bg-[#14B8A6]/25"
                  loading={exportingPoPlant === 'H2'}
                  disabled={exportingPoPlant !== null}
                  onClick={() => void handleExportPurchaseOrderXlsx('H2')}
                  icon={<Download className="h-3.5 w-3.5" />}
                >
                  Xuất Đơn hàng H2
                  {poPreviewH2 && (
                    <span className="ml-1.5 rounded bg-black/25 px-1.5 py-0.5 font-mono text-[10px]">
                      {poPreviewH2.total} mã
                    </span>
                  )}
                </Button>
              </div>
            </div>
            {(poPreviewH1 || poPreviewH2) && (
              <div className="mt-3 grid gap-2 border-t border-[#1E2D4A] pt-3 text-[11px] sm:grid-cols-2">
                <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg bg-[#090F1C] px-3 py-2">
                  <span className="font-semibold text-[#60A5FA]">
                    HTMV1 (H1): {poPreviewH1?.total ?? 0} vật tư dưới Min
                  </span>
                  <span className="text-[#94A3B8]">
                    Mức 1: <b className="text-[#F87171]">{poPreviewH1?.priority_1_count ?? 0}</b> • Mức 2:{' '}
                    <b className="text-[#FBBF24]">{poPreviewH1?.priority_2_count ?? 0}</b> • Mức 3:{' '}
                    <b className="text-[#94A3B8]">{poPreviewH1?.priority_3_count ?? 0}</b>
                  </span>
                </div>
                <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg bg-[#090F1C] px-3 py-2">
                  <span className="font-semibold text-[#2DD4BF]">
                    HTMV2 (H2): {poPreviewH2?.total ?? 0} vật tư dưới Min
                  </span>
                  <span className="text-[#94A3B8]">
                    Mức 1: <b className="text-[#F87171]">{poPreviewH2?.priority_1_count ?? 0}</b> • Mức 2:{' '}
                    <b className="text-[#FBBF24]">{poPreviewH2?.priority_2_count ?? 0}</b> • Mức 3:{' '}
                    <b className="text-[#94A3B8]">{poPreviewH2?.priority_3_count ?? 0}</b>
                  </span>
                </div>
              </div>
            )}
          </div>

          {/* Filters */}
          <div className="grid gap-3 rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3.5 md:grid-cols-12">
            <div className="md:col-span-6">
              <form
                onSubmit={(e) => {
                  e.preventDefault();
                  setBmAppliedQ(bmSearchText.trim());
                  setBmPage(1);
                }}
                className="flex gap-2"
              >
                <Input
                  value={bmSearchText}
                  onChange={(e) => setBmSearchText(e.target.value)}
                  leftIcon={<Search className="h-3.5 w-3.5" />}
                  placeholder="Tìm Mã vật tư hoặc Tên vật tư dưới Min..."
                />
                <Button type="submit" variant="secondary">
                  Lọc
                </Button>
              </form>
            </div>
            <div className="md:col-span-4">
              <Select
                value={workshopFilter}
                onChange={(e) => {
                  setWorkshopFilter(e.target.value);
                  setBmPage(1);
                }}
                options={[
                  { value: '', label: 'Xưởng: Tất cả (BS, PS, ASS, QC, ME, ES)' },
                  { value: 'BS', label: 'BS — Body Shop' },
                  { value: 'PS', label: 'PS — Paint Shop' },
                  { value: 'ASS', label: 'ASS — Assembly' },
                  { value: 'QC', label: 'QC — Quality Control' },
                  { value: 'ME', label: 'ME — Maintenance / ME' },
                  { value: 'ES', label: 'ES — Energy / Utilities (ES)' },
                ]}
              />
            </div>
            <div className="flex items-center justify-end md:col-span-2">
              <Button
                size="sm"
                variant="ghost"
                loading={bmLoading}
                onClick={() => setBmReloadTick((t) => t + 1)}
                icon={<RefreshCw className="h-3.5 w-3.5" />}
              >
                Làm mới
              </Button>
            </div>
          </div>

          {bmError && (
            <div className="rounded-xl border border-[#EF4444]/40 bg-[#EF4444]/10 p-3 text-xs text-[#EF4444]">
              {bmError}
            </div>
          )}

          <DataTable
            data={bmItems}
            columns={belowMinColumns}
            loading={bmLoading}
            density={tableDensity}
            page={bmPage}
            pageSize={bmPageSize}
            total={bmTotal}
            onPageChange={setBmPage}
            emptyMessage="Tuyệt vời! Hiện không có vật tư nào dưới ngưỡng Min."
            renderMobileCard={renderBelowMinMobileCard}
          />
        </div>
      )}

      {/* ==================== MODAL XÓA SẠCH DỮ LIỆU CŨ (RESET DB - ADMIN ONLY) ==================== */}
      <Modal
        open={resetModalOpen}
        onClose={() => {
          if (!resetLoading) setResetModalOpen(false);
        }}
        title="Xóa sạch dữ liệu kho (Reset DB)"
        subtitle="Thao tác quan trọng chỉ dành cho Quản trị viên — Hệ thống sẽ lưu vào nhật ký thao tác"
        footer={
          <>
            <Button
              variant="secondary"
              disabled={resetLoading}
              onClick={() => setResetModalOpen(false)}
            >
              Hủy
            </Button>
            <Button
              variant="danger"
              loading={resetLoading}
              disabled={resetConfirmCode.trim() !== 'RESET_DATA' || !resetReason.trim()}
              onClick={() => void handleConfirmResetDb()}
              icon={<Trash2 className="h-3.5 w-3.5" />}
            >
              Xác nhận Xóa sạch DB
            </Button>
          </>
        }
      >
        <div className="space-y-4 text-xs">
          <div className="rounded-lg border border-[#EF4444]/40 bg-[#EF4444]/10 p-3 text-[#FCA5A5]">
            <p className="flex items-center gap-1.5 font-semibold text-[#EF4444]">
              <ShieldAlert className="h-4 w-4 shrink-0" />
              Cảnh báo không thể hoàn tác!
            </p>
            <p className="mt-1 leading-relaxed">
              Thao tác này sẽ xóa toàn bộ dữ liệu Danh mục vật tư, Tồn kho H1/H2, Phân bổ xưởng,
              Đơn hàng vật tư, Danh sách mã trùng và Vật tư chờ gắn mã (giữ nguyên tài khoản,
              thiết bị, danh sách xưởng và nhật ký thao tác).
            </p>
          </div>

          <Input
            label="Gõ chính xác RESET_DATA để xác nhận"
            value={resetConfirmCode}
            onChange={(e) => setResetConfirmCode(e.target.value)}
            placeholder="RESET_DATA"
            autoComplete="off"
          />

          <div>
            <label className="mb-1 block text-xs font-medium text-[#94A3B8]">
              Lý do xóa sạch dữ liệu (Bắt buộc)
            </label>
            <textarea
              rows={3}
              value={resetReason}
              onChange={(e) => setResetReason(e.target.value)}
              placeholder="VD: Làm sạch dữ liệu mẫu trước khi nạp file kiểm kê tháng 11 chính thức..."
              className="w-full rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-2.5 text-sm text-[#F1F5F9] placeholder-[#64748B] focus:border-[#EF4444] focus:outline-none focus:ring-1 focus:ring-[#EF4444]/50"
            />
          </div>
        </div>
      </Modal>
    </div>
  );
}
