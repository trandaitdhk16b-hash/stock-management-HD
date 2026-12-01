import { Factory, Lock } from 'lucide-react';
import { Input, Select } from '../ui/Input';
import type { MaterialUpsertOverridePayload } from '../../types/wms';

export const ALL_WORKSHOP_CODES = ['BS', 'PS', 'ASS', 'QC', 'ME', 'ES'] as const;

export interface MaterialFormDraft {
  ten_vat_tu: string;
  don_vi: string;
  nha_san_xuat: string;
  dac_diem_ky_thuat: string;
  tong_thiet_bi_su_dung: string;
  target_plant: 'H1' | 'H2' | 'BOTH';
  ton_kho_h1: string;
  ton_kho_h2: string;
  min_qty: string;
  max_qty: string;
  vi_tri: string;
  nguoi_dat: string;
  muc_dich: string;
  workshops: string[];
  ghi_chu: string;
}

export function parseWorkshopList(raw?: string | null): string[] {
  if (!raw) return [];
  const set = new Set<string>();
  raw
    .split(/[,;/|+]+/)
    .map((s) => s.trim().toUpperCase())
    .filter(Boolean)
    .forEach((token) => {
      if (token === 'ASS+QC' || token === 'ASS_QC') {
        set.add('ASS');
        set.add('QC');
      } else if ((ALL_WORKSHOP_CODES as readonly string[]).includes(token)) {
        set.add(token);
      }
    });
  return Array.from(set);
}

export function validateMaterialDraft(draft: MaterialFormDraft): string | null {
  const checkNonNeg = (raw: string): number | null | 'ERR' => {
    const t = raw.trim();
    if (t === '') return null;
    const n = Number(t);
    if (!Number.isFinite(n) || n < 0) return 'ERR';
    return n;
  };

  const h1 = checkNonNeg(draft.ton_kho_h1);
  if (h1 === 'ERR') return 'Số lượng tồn / nhập Kho H1 phải là số >= 0.';
  const h2 = checkNonNeg(draft.ton_kho_h2);
  if (h2 === 'ERR') return 'Số lượng tồn / nhập Kho H2 phải là số >= 0.';
  const minQ = checkNonNeg(draft.min_qty);
  if (minQ === 'ERR') return 'Định mức Min phải là số >= 0.';
  const maxQ = checkNonNeg(draft.max_qty);
  if (maxQ === 'ERR') return 'Định mức Max phải là số >= 0.';
  if (minQ !== null && maxQ !== null && maxQ < minQ) {
    return `Định mức Max (${maxQ}) phải lớn hơn hoặc bằng Min (${minQ}).`;
  }
  return null;
}

export function draftToOverridePayload(draft: MaterialFormDraft): MaterialUpsertOverridePayload {
  const parseNum = (raw: string): number | null => {
    const t = raw.trim();
    if (t === '') return null;
    const n = Number(t);
    return Number.isFinite(n) ? n : null;
  };

  return {
    ten_vat_tu: draft.ten_vat_tu.trim() || null,
    don_vi: draft.don_vi.trim() || null,
    nha_san_xuat: draft.nha_san_xuat.trim() || null,
    dac_diem_ky_thuat: draft.dac_diem_ky_thuat.trim() || null,
    tong_thiet_bi_su_dung: draft.tong_thiet_bi_su_dung.trim() || null,
    target_plant: draft.target_plant,
    ton_kho_h1: parseNum(draft.ton_kho_h1),
    ton_kho_h2: parseNum(draft.ton_kho_h2),
    min_qty: parseNum(draft.min_qty),
    max_qty: parseNum(draft.max_qty),
    vi_tri: draft.vi_tri.trim() || null,
    nguoi_dat: draft.nguoi_dat.trim() || null,
    muc_dich: draft.muc_dich.trim() || null,
    xuong_su_dung: draft.workshops.length > 0 ? draft.workshops.join(', ') : null,
    ghi_chu: draft.ghi_chu.trim() || null,
  };
}

interface MaterialOverrideFieldsProps {
  mode: 'assign' | 'merge';
  lockedCode?: string;
  draft: MaterialFormDraft;
  onChange: (next: MaterialFormDraft) => void;
  validationError: string | null;
}

export function MaterialOverrideFields({
  mode,
  lockedCode,
  draft,
  onChange,
  validationError,
}: MaterialOverrideFieldsProps) {
  const setField = <K extends keyof MaterialFormDraft>(key: K, value: MaterialFormDraft[K]) => {
    onChange({ ...draft, [key]: value });
  };

  const toggleWorkshop = (ws: string) => {
    const exists = draft.workshops.includes(ws);
    const next = exists
      ? draft.workshops.filter((w) => w !== ws)
      : [...draft.workshops, ws];
    setField('workshops', next);
  };

  return (
    <div className="space-y-3 rounded-xl border border-[#1E2D4A] bg-[#090F1C] p-3.5">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[#1E2D4A] pb-2">
        <div className="flex items-center gap-2 text-xs font-semibold text-[#F1F5F9]">
          <Factory className="h-3.5 w-3.5 text-[#3B82F6]" />
          <span>
            {mode === 'assign'
              ? 'Thông số kỹ thuật, tồn kho nhập, Min/Max & phân bổ (đẩy thẳng vào kho)'
              : 'Thông tin đầy đủ sẽ lưu vào bộ nhớ (đã điền sẵn — sửa nếu cần hoặc bấm Lưu ngay)'}
          </span>
        </div>
        {mode === 'merge' && lockedCode && (
          <span className="inline-flex items-center gap-1 rounded border border-[#3B82F6]/40 bg-[#3B82F6]/15 px-2 py-0.5 font-mono text-[11px] font-semibold text-[#60A5FA]">
            <Lock className="h-3 w-3" />
            Mã cố định: {lockedCode}
          </span>
        )}
      </div>

      {/* Row 1: Tên, ĐVT, Nhà SX */}
      <div className="grid gap-2.5 sm:grid-cols-12">
        <div className="sm:col-span-6">
          <Input
            label="Tên vật tư"
            value={draft.ten_vat_tu}
            onChange={(e) => setField('ten_vat_tu', e.target.value)}
            placeholder="Nhập tên vật tư..."
          />
        </div>
        <div className="sm:col-span-3">
          <Input
            label="Đơn vị tính"
            value={draft.don_vi}
            onChange={(e) => setField('don_vi', e.target.value)}
            placeholder="Chiếc, Cái, Mét..."
          />
        </div>
        <div className="sm:col-span-3">
          <Input
            label="Hãng / Nhà SX"
            value={draft.nha_san_xuat}
            onChange={(e) => setField('nha_san_xuat', e.target.value)}
            placeholder="SMC, Omron, LS..."
          />
        </div>
      </div>

      {/* Row 2: Thông số kỹ thuật (full multiline) */}
      <div>
        <label className="mb-1 block text-xs font-medium text-[#CBD5E1]">
          Thông số kỹ thuật
        </label>
        <textarea
          rows={2}
          value={draft.dac_diem_ky_thuat}
          onChange={(e) => setField('dac_diem_ky_thuat', e.target.value)}
          placeholder="Nhập đầy đủ thông số kỹ thuật, kích thước, model, điện áp..."
          className="w-full rounded-lg border border-[#1E2D4A] bg-[#111B2E] px-3 py-2 text-xs text-[#F1F5F9] placeholder-[#64748B] focus:border-[#3B82F6] focus:outline-none"
        />
      </div>

      {/* Row 3: Kho áp dụng + SL thực tế H1 / H2 + Min / Max */}
      <div className="grid gap-2.5 sm:grid-cols-12">
        <div className="sm:col-span-4">
          <Select
            label="Kho áp dụng (H1 / H2)"
            value={draft.target_plant}
            onChange={(e) => setField('target_plant', e.target.value as 'H1' | 'H2' | 'BOTH')}
            options={[
              { value: 'H1', label: 'Kho H1 (HTMV1)' },
              { value: 'H2', label: 'Kho H2 (HTMV2)' },
              { value: 'BOTH', label: 'Cả 2 kho (H1 & H2)' },
            ]}
          />
        </div>
        <div className="sm:col-span-4">
          <Input
            label={mode === 'assign' ? 'SL thực tế nhập Kho H1' : 'Số lượng / Tồn Kho H1'}
            type="number"
            step="any"
            min="0"
            value={draft.ton_kho_h1}
            onChange={(e) => setField('ton_kho_h1', e.target.value)}
            placeholder="0"
          />
        </div>
        <div className="sm:col-span-4">
          <Input
            label={mode === 'assign' ? 'SL thực tế nhập Kho H2' : 'Số lượng / Tồn Kho H2'}
            type="number"
            step="any"
            min="0"
            value={draft.ton_kho_h2}
            onChange={(e) => setField('ton_kho_h2', e.target.value)}
            placeholder="0"
          />
        </div>
      </div>

      <div className="grid gap-2.5 sm:grid-cols-12">
        <div className="sm:col-span-3">
          <Input
            label="Định mức Min"
            type="number"
            step="any"
            min="0"
            value={draft.min_qty}
            onChange={(e) => setField('min_qty', e.target.value)}
            placeholder="0"
          />
        </div>
        <div className="sm:col-span-3">
          <Input
            label="Định mức Max"
            type="number"
            step="any"
            min="0"
            value={draft.max_qty}
            onChange={(e) => setField('max_qty', e.target.value)}
            placeholder="0"
          />
        </div>
        <div className="sm:col-span-3">
          <Input
            label="Tên người đặt"
            value={draft.nguoi_dat}
            onChange={(e) => setField('nguoi_dat', e.target.value)}
            placeholder="Tên người yêu cầu..."
          />
        </div>
        <div className="sm:col-span-3">
          <Input
            label="Vị trí lưu kho"
            value={draft.vi_tri}
            onChange={(e) => setField('vi_tri', e.target.value)}
            placeholder="Kệ / Ô / Vị trí..."
          />
        </div>
      </div>

      {/* Row 4: Mục đích sử dụng + Tổng thiết bị */}
      <div className="grid gap-2.5 sm:grid-cols-12">
        <div className="sm:col-span-7">
          <Input
            label="Mục đích sử dụng"
            value={draft.muc_dich}
            onChange={(e) => setField('muc_dich', e.target.value)}
            placeholder="Dự phòng sửa chữa, bảo dưỡng định kỳ..."
          />
        </div>
        <div className="sm:col-span-5">
          <Input
            label="Tổng thiết bị sử dụng"
            value={draft.tong_thiet_bi_su_dung}
            onChange={(e) => setField('tong_thiet_bi_su_dung', e.target.value)}
            placeholder="vd: 12 thiết bị / Robot hàn..."
          />
        </div>
      </div>

      {/* Row 5: Chọn nhanh 6 phân xưởng */}
      <div>
        <label className="mb-1.5 block text-xs font-medium text-[#CBD5E1]">
          Xưởng sử dụng (chọn 1 hoặc nhiều xưởng)
        </label>
        <div className="flex flex-wrap gap-1.5">
          {ALL_WORKSHOP_CODES.map((ws) => {
            const active = draft.workshops.includes(ws);
            return (
              <button
                key={ws}
                type="button"
                onClick={() => toggleWorkshop(ws)}
                className={`rounded-lg border px-2.5 py-1 text-xs font-semibold transition-colors ${
                  active
                    ? 'border-[#3B82F6] bg-[#3B82F6]/20 text-[#93C5FD]'
                    : 'border-[#1E2D4A] bg-[#111B2E] text-[#94A3B8] hover:border-[#2A3F66] hover:text-[#F1F5F9]'
                }`}
              >
                {ws}
              </button>
            );
          })}
        </div>
      </div>

      {validationError && (
        <div className="rounded-lg border border-[#EF4444]/40 bg-[#EF4444]/10 px-3 py-2 text-xs text-[#FCA5A5]">
          {validationError}
        </div>
      )}
    </div>
  );
}
