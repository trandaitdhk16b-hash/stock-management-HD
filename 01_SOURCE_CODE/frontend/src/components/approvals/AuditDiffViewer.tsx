import { useState } from 'react';
import { ArrowRight, ChevronDown, ChevronUp, PlusCircle, ShieldCheck } from 'lucide-react';
import { Badge, type BadgeVariant } from '../ui/Badge';
import type { AuditLogDto } from '../../types/wms';

export const AUDIT_ACTION_FILTER_OPTIONS = [
  { value: '', label: 'Tất cả loại thao tác' },
  { value: 'ASSIGN_PENDING_CODE', label: 'Gắn mã vật tư mới' },
  { value: 'RESOLVE_DUPLICATE_GROUP', label: 'Gộp / Đồng bộ mã trùng' },
  { value: 'RESOLVE_PENDING_MINMAX', label: 'Bổ sung Min/Max & lưu kho' },
  { value: 'CREATE_MATERIAL', label: 'Thêm vật tư mới' },
  { value: 'UPDATE_MATERIAL', label: 'Cập nhật thông tin vật tư' },
  { value: 'UPDATE_WAREHOUSE_H1', label: 'Cập nhật tồn Kho H1' },
  { value: 'UPDATE_WAREHOUSE_H2', label: 'Cập nhật tồn Kho H2' },
  { value: 'UPDATE_MIN_MAX', label: 'Cập nhật định mức Min/Max' },
  { value: 'UPDATE_WORKSHOP_USAGE', label: 'Cập nhật phân bổ xưởng' },
  { value: 'IMPORT_EXCEL_EXECUTE', label: 'Nhập dữ liệu bảng kê kho' },
  { value: 'CREATE_ORDER', label: 'Tạo đơn đặt hàng' },
  { value: 'UPDATE_ORDER', label: 'Cập nhật tình trạng đơn' },
  { value: 'CREATE_DAILY_TASK', label: 'Ghi nhận công việc hàng ngày' },
  { value: 'UPDATE_DAILY_TASK', label: 'Chỉnh sửa công việc hàng ngày' },
  { value: 'DELETE_DAILY_TASK', label: 'Xóa công việc hàng ngày' },
  { value: 'CANCEL_PENDING_CODE', label: 'Hủy mục chờ gắn mã' },
];

const ACTION_META: Record<string, { label: string; variant: BadgeVariant }> = {
  ASSIGN_PENDING_CODE: { label: 'Gắn mã mới', variant: 'success' },
  RESOLVE_DUPLICATE_GROUP: { label: 'Gộp / Đồng bộ mã trùng', variant: 'purple' },
  RESOLVE_PENDING_MINMAX: { label: 'Bổ sung Min/Max', variant: 'teal' },
  CANCEL_PENDING_MINMAX: { label: 'Hủy mục chờ Min/Max', variant: 'danger' },
  CREATE_MATERIAL: { label: 'Thêm vật tư mới', variant: 'success' },
  UPDATE_MATERIAL: { label: 'Cập nhật thông tin VT', variant: 'info' },
  UPDATE_WAREHOUSE_H1: { label: 'Cập nhật tồn Kho H1', variant: 'info' },
  UPDATE_WAREHOUSE_H2: { label: 'Cập nhật tồn Kho H2', variant: 'info' },
  UPDATE_MIN_MAX: { label: 'Cập nhật Min / Max', variant: 'warning' },
  UPDATE_WORKSHOP_USAGE: { label: 'Phân bổ xưởng', variant: 'info' },
  UPDATE_MATERIAL_WORKSHOPS: { label: 'Phân bổ xưởng', variant: 'info' },
  IMPORT_EXCEL_EXECUTE: { label: 'Nhập bảng kê kho', variant: 'purple' },
  CREATE_ORDER: { label: 'Tạo đơn đặt hàng', variant: 'warning' },
  UPDATE_ORDER: { label: 'Cập nhật đơn hàng', variant: 'info' },
  SCAN_BELOW_MIN_ORDERS: { label: 'Quét vật tư dưới Min', variant: 'warning' },
  CREATE_DAILY_TASK: { label: 'Ghi nhận công việc', variant: 'success' },
  UPDATE_DAILY_TASK: { label: 'Chỉnh sửa công việc', variant: 'info' },
  DELETE_DAILY_TASK: { label: 'Xóa công việc', variant: 'danger' },
  CANCEL_PENDING_CODE: { label: 'Hủy chờ gắn mã', variant: 'danger' },
  RESET_CORE_DATA: { label: 'Làm sạch dữ liệu kho', variant: 'danger' },
  CREATE_WORKSHOP: { label: 'Thêm phân xưởng', variant: 'success' },
  UPDATE_WORKSHOP: { label: 'Cập nhật phân xưởng', variant: 'info' },
};

const TABLE_LABELS: Record<string, string> = {
  materials: 'Danh mục vật tư',
  warehouse_h1_stock: 'Tồn Kho H1',
  warehouse_h2_stock: 'Tồn Kho H2',
  material_min_max: 'Định mức Min/Max',
  material_workshop_usage: 'Phân bổ xưởng',
  material_plant_profiles: 'Hồ sơ dự phòng H1/H2',
  duplicate_material_queue: 'Đối soát mã trùng',
  pending_code_materials: 'Vật tư chờ gắn mã',
  pending_minmax_materials: 'Bổ sung Min / Max',
  import_batches: 'Đợt nhập dữ liệu kho',
  orders: 'Đơn đặt hàng',
  staff_daily_tasks: 'Công việc hàng ngày',
  workshops: 'Phân xưởng',
  users: 'Tài khoản',
  devices: 'Thiết bị',
};

const FIELD_LABELS: Record<string, string> = {
  ma_vat_tu: 'Mã vật tư',
  assigned_ma_vat_tu: 'Mã vật tư chính thức',
  target_ma_vat_tu: 'Mã vật tư sau gộp',
  ten_vat_tu: 'Tên vật tư',
  dac_diem_ky_thuat: 'Thông số kỹ thuật',
  nha_san_xuat: 'Nhà sản xuất',
  don_vi: 'Đơn vị tính',
  tong_thiet_bi_su_dung: 'Tổng TB sử dụng',
  min_qty: 'Định mức Min',
  max_qty: 'Định mức Max',
  ton_kho_h1: 'Tồn Kho H1',
  ton_kho_h2: 'Tồn Kho H2',
  vi_tri: 'Vị trí kho',
  vi_tri_h1: 'Vị trí H1',
  vi_tri_h2: 'Vị trí H2',
  nguoi_dat: 'Người đặt',
  nguoi_dat_h1: 'Người đặt H1',
  nguoi_dat_h2: 'Người đặt H2',
  muc_dich: 'Mục đích sử dụng',
  muc_dich_h1: 'Mục đích H1',
  muc_dich_h2: 'Mục đích H2',
  nhom: 'Nhóm vật tư',
  phan_loai: 'Phân loại',
  md: 'MĐ',
  xuong_su_dung: 'Xưởng sử dụng',
  kho_spare: 'Phạm vi kho',
  trang_thai: 'Trạng thái',
  status: 'Trạng thái',
  phuong_an_gop: 'Phương án xử lý',
  so_dong_da_xu_ly: 'Số mục đã gộp',
  so_dong_trung_chon: 'Số mục chọn gộp',
  ghi_chu: 'Ghi chú',
  note: 'Ghi chú',
  tinh_trang_xu_ly: 'Tình trạng đơn',
  sl_can_dat: 'SL cần đặt',
  muc_do_uu_tien: 'Mức độ ưu tiên',
  ngay_can: 'Ngày cần',
  kho_yeu_cau: 'Kho yêu cầu',
  file_name: 'Chứng từ nhập',
  total_rows: 'Tổng số mục',
  clean_rows: 'Thêm mới',
  auto_updated_rows: 'Đã cập nhật',
  duplicate_rows: 'Mã trùng',
  pending_code_rows: 'Chờ gắn mã',
  work_date: 'Ngày thực hiện',
  ngay_lam_viec: 'Ngày thực hiện',
  assigned_to: 'Nhân sự phụ trách',
  nhan_su: 'Nhân sự phụ trách',
  title: 'Nội dung công việc',
  noi_dung: 'Nội dung công việc',
  description: 'Chi tiết thực hiện',
  warehouse_scope: 'Phạm vi kho',
  kho: 'Phạm vi kho',
  workshop_code: 'Phân xưởng',
  phan_xuong: 'Phân xưởng',
  deadline: 'Hạn hoàn thành',
  han_hoan_thanh: 'Hạn hoàn thành',
  result_note: 'Kết quả thực hiện',
  ket_qua: 'Kết quả thực hiện',
  is_locked: 'Trạng thái khóa chốt',
  da_khoa: 'Trạng thái khóa chốt',
  completed_at: 'Thời điểm hoàn thành',
};

const HIDDEN_TECHNICAL_KEYS = new Set([
  'updated_by_user_id',
  'created_by_user_id',
  'actor_user_id',
  'assigned_user_id',
  'password_hash',
  'updated_at',
  'created_at',
  'last_order_id',
  'issue_type',
  'raw_ma_vat_tu',
  'pending_id',
  'queue_ids',
  'batch_id',
  'source_row_number',
  'conflict_type',
  'existing_ma_vat_tu',
  'resolution_status',
  'resolution_action',
  'resolved_count',
  'normalized_codes',
  'updated_codes',
  'task_id',
  'order_id',
  'user_id',
  'device_id',
]);

const PRIORITY_KEYS = [
  'ma_vat_tu',
  'ten_vat_tu',
  'dac_diem_ky_thuat',
  'don_vi',
  'nha_san_xuat',
  'ton_kho_h1',
  'ton_kho_h2',
  'min_qty',
  'max_qty',
  'xuong_su_dung',
  'kho_spare',
  'vi_tri_h1',
  'vi_tri_h2',
  'vi_tri',
  'nguoi_dat_h1',
  'nguoi_dat_h2',
  'muc_dich_h1',
  'muc_dich_h2',
  'phuong_an_gop',
  'so_dong_da_xu_ly',
  'trang_thai',
];

function toRecord(val: unknown): Record<string, unknown> | null {
  if (!val) return null;
  if (typeof val === 'string') {
    try {
      const parsed = JSON.parse(val);
      if (parsed && typeof parsed === 'object' && !Array.isArray(parsed)) {
        return parsed as Record<string, unknown>;
      }
    } catch {
      return null;
    }
    return null;
  }
  if (typeof val === 'object' && !Array.isArray(val)) {
    return val as Record<string, unknown>;
  }
  return null;
}

function formatAuditValue(val: unknown): string {
  if (val === null || val === undefined || val === '') return '(Trống)';
  if (typeof val === 'number') {
    return Number.isInteger(val)
      ? val.toLocaleString('en-US')
      : Number(val.toFixed(4)).toLocaleString('en-US');
  }
  if (typeof val === 'boolean') return val ? 'Có' : 'Không';
  if (Array.isArray(val)) {
    if (val.length === 0) return '(Trống)';
    return val
      .map((item) =>
        typeof item === 'object' && item !== null ? JSON.stringify(item) : String(item),
      )
      .join(', ');
  }
  if (typeof val === 'object') {
    return JSON.stringify(val);
  }
  const s = String(val).trim();
  if (s === 'MERGE_SUM') return 'Gộp & Cộng dồn tồn kho';
  if (s === 'MERGE_OVERWRITE') return 'Gộp & Ghi đè';
  if (s === 'ASSIGN_NEW_CODE') return 'Tách & Cấp mã mới';
  if (s === 'IGNORE') return 'Bỏ qua';
  if (s === 'ASSIGNED_TO_DB') return 'Đã lưu vào kho';
  if (s === 'MOVED_TO_DUPLICATE') return 'Chuyển đối soát trùng';
  if (s === 'PENDING') return 'Chờ xử lý';
  if (s === 'RESOLVED') return 'Đã xử lý';
  if (s === 'CANCELLED') return 'Đã hủy';
  if (s === 'IN_PROGRESS') return 'Đang thực hiện';
  if (s === 'COMPLETED') return 'Đã hoàn thành';
  if (s === 'PLACEHOLDER_CODE') return 'Chờ cấp mã mới';
  if (s === 'EMPTY_CODE') return 'Chưa có mã';
  if (s === 'AMBIGUOUS_CODE') return 'Mã chưa rõ ràng';
  if (s === 'ALL') return 'Tất cả kho (H1 & H2)';
  if (s === 'H1') return 'Kho H1';
  if (s === 'H2') return 'Kho H2';
  return s || '(Trống)';
}

function valuesEqual(a: unknown, b: unknown): boolean {
  const norm = (v: unknown): string => {
    if (v === null || v === undefined || v === '') return '';
    if (typeof v === 'number') return String(Number(v.toFixed(4)));
    if (typeof v === 'string') {
      const trimmed = v.trim();
      if (trimmed !== '' && !Number.isNaN(Number(trimmed))) {
        return String(Number(Number(trimmed).toFixed(4)));
      }
      return trimmed;
    }
    return JSON.stringify(v);
  };
  return norm(a) === norm(b);
}

export function getAuditActionBadge(actionCode: string) {
  const meta = ACTION_META[actionCode] ?? { label: actionCode, variant: 'neutral' as BadgeVariant };
  return <Badge variant={meta.variant}>{meta.label}</Badge>;
}

export function getAuditTableLabel(tableName: string): string {
  return TABLE_LABELS[tableName] ?? tableName;
}

interface DiffEntry {
  key: string;
  label: string;
  beforeText: string;
  afterText: string;
  changed: boolean;
}

export function AuditDiffCell({ audit }: { audit: AuditLogDto }) {
  const [expanded, setExpanded] = useState(false);

  const beforeObj = toRecord(audit.before_data_json);
  const afterObj = toRecord(audit.after_data_json);

  if (!beforeObj && !afterObj) {
    return <span className="text-[11px] text-[#64748B]">Không có dữ liệu chi tiết</span>;
  }

  const allKeys = Array.from(
    new Set([...Object.keys(beforeObj ?? {}), ...Object.keys(afterObj ?? {})]),
  )
    .filter((k) => !HIDDEN_TECHNICAL_KEYS.has(k))
    .sort((a, b) => {
      const ia = PRIORITY_KEYS.indexOf(a);
      const ib = PRIORITY_KEYS.indexOf(b);
      if (ia >= 0 && ib >= 0) return ia - ib;
      if (ia >= 0) return -1;
      if (ib >= 0) return 1;
      return a.localeCompare(b);
    });

  const entries: DiffEntry[] = allKeys.map((key) => {
    const bVal = beforeObj ? beforeObj[key] : undefined;
    const aVal = afterObj ? afterObj[key] : undefined;
    return {
      key,
      label: FIELD_LABELS[key] ?? key,
      beforeText: formatAuditValue(bVal),
      afterText: formatAuditValue(aVal),
      changed: !valuesEqual(bVal, aVal),
    };
  });

  const isBrandNew = !beforeObj && Boolean(afterObj);
  const changedEntries = entries.filter((e) => e.changed);
  const visibleSummary = isBrandNew
    ? entries.filter((e) => e.afterText !== '(Trống)').slice(0, 6)
    : changedEntries.slice(0, 6);

  return (
    <div className="min-w-[280px] max-w-[540px] space-y-2">
      {/* Smart summary badges */}
      {isBrandNew ? (
        <div className="space-y-1.5">
          <div className="inline-flex items-center gap-1 rounded bg-[#10B981]/15 px-1.5 py-0.5 text-[10px] font-semibold text-[#10B981]">
            <PlusCircle className="h-3 w-3" />
            Tạo mới dữ liệu
          </div>
          <div className="flex flex-wrap gap-1.5">
            {visibleSummary.map((item) => (
              <span
                key={item.key}
                className="inline-flex items-center gap-1 rounded-md border border-[#10B981]/30 bg-[#090F1C] px-2 py-0.5 text-[11px]"
              >
                <span className="text-[#94A3B8]">{item.label}:</span>
                <strong className="font-medium text-[#10B981]">{item.afterText}</strong>
              </span>
            ))}
          </div>
        </div>
      ) : changedEntries.length === 0 ? (
        <span className="text-[11px] italic text-[#94A3B8]">
          Xác nhận giữ nguyên dữ liệu (không đổi giá trị trường nào)
        </span>
      ) : (
        <div className="flex flex-wrap gap-1.5">
          {visibleSummary.map((item) => (
            <div
              key={item.key}
              className="inline-flex flex-wrap items-center gap-1 rounded-md border border-[#1E2D4A] bg-[#090F1C] px-2 py-1 text-[11px]"
            >
              <span className="font-medium text-[#94A3B8]">{item.label}:</span>
              <span className="rounded bg-[#EF4444]/15 px-1 text-[#FCA5A5] line-through">
                {item.beforeText}
              </span>
              <ArrowRight className="h-3 w-3 shrink-0 text-[#64748B]" />
              <span className="rounded bg-[#10B981]/15 px-1 font-semibold text-[#34D399]">
                {item.afterText}
              </span>
            </div>
          ))}
          {changedEntries.length > visibleSummary.length && (
            <span className="self-center text-[10px] font-medium text-[#60A5FA]">
              +{changedEntries.length - visibleSummary.length} thay đổi khác
            </span>
          )}
        </div>
      )}

      {/* Expandable full Before / After comparison table */}
      {entries.length > 0 && (
        <div>
          <button
            type="button"
            onClick={() => setExpanded((prev) => !prev)}
            className="inline-flex items-center gap-1 text-[11px] font-medium text-[#60A5FA] hover:text-[#93C5FD]"
          >
            {expanded ? (
              <>
                <ChevronUp className="h-3.5 w-3.5" />
                Thu gọn đối chiếu Trước / Sau
              </>
            ) : (
              <>
                <ChevronDown className="h-3.5 w-3.5" />
                Xem đầy đủ Trước / Sau ({entries.length} trường)
              </>
            )}
          </button>

          {expanded && (
            <div className="mt-2 overflow-hidden rounded-lg border border-[#1E2D4A] bg-[#090F1C]">
              <table className="w-full text-left text-[11px]">
                <thead className="border-b border-[#1E2D4A] bg-[#0F172A] text-[10px] uppercase text-[#94A3B8]">
                  <tr>
                    <th className="px-2.5 py-1.5">Trường thông tin</th>
                    <th className="px-2.5 py-1.5">Trước thay đổi</th>
                    <th className="px-2.5 py-1.5">Sau thay đổi</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#1E2D4A]/50">
                  {entries.map((e) => (
                    <tr
                      key={e.key}
                      className={e.changed ? 'bg-[#3B82F6]/10' : 'opacity-75'}
                    >
                      <td className="whitespace-nowrap px-2.5 py-1.5 font-medium text-[#CBD5E1]">
                        {e.label}
                      </td>
                      <td
                        className={`px-2.5 py-1.5 break-words ${
                          e.changed ? 'text-[#FCA5A5]' : 'text-[#94A3B8]'
                        }`}
                      >
                        {e.beforeText}
                      </td>
                      <td
                        className={`px-2.5 py-1.5 break-words ${
                          e.changed ? 'font-semibold text-[#34D399]' : 'text-[#CBD5E1]'
                        }`}
                      >
                        {e.afterText}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}
    </div>
  );
}

export function AuditReadOnlyBanner() {
  return (
    <div className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-[#10B981]/30 bg-[#10B981]/10 px-4 py-2.5 text-xs text-[#A7F3D0]">
      <div className="flex items-center gap-2">
        <ShieldCheck className="h-4 w-4 shrink-0 text-[#34D399]" />
        <span>
          <strong>Chế độ giám sát bất biến (Chỉ xem):</strong> Lưu toàn bộ lịch sử Trước → Sau khi gắn mã mới, gộp/đồng bộ mã trùng, cập nhật tồn kho H1/H2, Min/Max và phân bổ xưởng. Không thể chỉnh sửa hay xóa lịch sử.
        </span>
      </div>
    </div>
  );
}
