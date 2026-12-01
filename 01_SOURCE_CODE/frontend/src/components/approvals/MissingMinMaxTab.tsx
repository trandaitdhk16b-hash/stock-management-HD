import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Ban,
  CheckCircle2,
  ChevronLeft,
  ChevronRight,
  Download,
  ExternalLink,
  Gauge,
  Layers,
  Lock,
  Save,
  Search,
} from 'lucide-react';
import { triggerBlobDownload } from '../../api/client';
import { wmsApi } from '../../api/wmsApi';
import { useAuth } from '../../contexts/AuthContext';
import type { PendingMinMaxMaterialDto } from '../../types/wms';
import { formatDateTime, formatQty } from '../../utils/format';
import { Badge } from '../ui/Badge';
import { Button } from '../ui/Button';
import { CodeCell } from '../ui/CodeCell';
import { HorizontalScrollBar } from '../ui/HorizontalScrollBar';
import { Input, Select } from '../ui/Input';
import { Modal } from '../ui/Modal';
import { useToast } from '../ui/Toast';

interface MissingMinMaxTabProps {
  reloadNonce: number;
  onPendingCountChange?: (count: number) => void;
}

interface InlineDraft {
  min: string;
  max: string;
}

export function MissingMinMaxTab({ reloadNonce, onPendingCountChange }: MissingMinMaxTabProps) {
  const navigate = useNavigate();
  const {
    user,
    isManagerOrAdmin,
    selectedWarehouse,
    globalRefreshNonce,
    refreshDashboardSummary,
  } = useAuth();
  const { pushToast } = useToast();

  const canEditMinMax =
    user?.role === 'ADMIN' || user?.role === 'MANAGER' || user?.role === 'STAFF';

  const [items, setItems] = useState<PendingMinMaxMaterialDto[]>([]);
  const [total, setTotal] = useState(0);
  const [pendingCount, setPendingCount] = useState(0);
  const [h1PendingCount, setH1PendingCount] = useState(0);
  const [h2PendingCount, setH2PendingCount] = useState(0);
  const [loading, setLoading] = useState(false);

  const [statusFilter, setStatusFilter] = useState('PENDING');
  const [searchText, setSearchText] = useState('');
  const [debouncedQ, setDebouncedQ] = useState('');
  const [page, setPage] = useState(1);
  const pageSize = 50;

  // Inline drafts keyed by minmax_id
  const [drafts, setDrafts] = useState<Record<number, InlineDraft>>({});
  const [checkedIds, setCheckedIds] = useState<number[]>([]);
  const [savingId, setSavingId] = useState<number | null>(null);
  const [bulkSaving, setBulkSaving] = useState(false);
  const [exportingXlsx, setExportingXlsx] = useState(false);

  // Bulk preset modal for checked rows
  const [showBulkModal, setShowBulkModal] = useState(false);
  const [bulkMinVal, setBulkMinVal] = useState('0');
  const [bulkMaxVal, setBulkMaxVal] = useState('0');
  const [bulkNote, setBulkNote] = useState('');

  // Success jump banner
  const [lastSavedBanner, setLastSavedBanner] = useState<{ code: string; message: string } | null>(
    null,
  );

  const tableRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const t = window.setTimeout(() => {
      setDebouncedQ(searchText.trim());
      setPage(1);
    }, 250);
    return () => window.clearTimeout(t);
  }, [searchText]);

  useEffect(() => {
    setPage(1);
  }, [selectedWarehouse, statusFilter]);

  const loadData = useCallback(
    async (signal?: AbortSignal) => {
      setLoading(true);
      try {
        const res = await wmsApi.getPendingMinMax(
          {
            status: statusFilter,
            warehouse: selectedWarehouse,
            q: debouncedQ || undefined,
            page,
            page_size: pageSize,
          },
          signal,
        );
        if (signal?.aborted) return;
        const rows = res.items ?? [];
        setItems(rows);
        setTotal(res.total ?? rows.length);
        setPendingCount(res.pending_count ?? 0);
        setH1PendingCount(res.h1_pending_count ?? 0);
        setH2PendingCount(res.h2_pending_count ?? 0);
        onPendingCountChange?.(res.pending_count ?? 0);
        setCheckedIds([]);
        setDrafts((prev) => {
          const next = { ...prev };
          for (const r of rows) {
            if (!next[r.minmax_id]) {
              next[r.minmax_id] = {
                min: r.existing_min_qty !== null && r.existing_min_qty !== undefined ? String(r.existing_min_qty) : '',
                max: r.existing_max_qty !== null && r.existing_max_qty !== undefined ? String(r.existing_max_qty) : '',
              };
            }
          }
          return next;
        });
      } catch (err) {
        if (signal?.aborted || (err instanceof Error && err.name === 'AbortError')) return;
        pushToast(
          'error',
          'Không tải được danh sách vật tư thiếu Min/Max',
          err instanceof Error ? err.message : undefined,
        );
      } finally {
        if (!signal?.aborted) {
          setLoading(false);
        }
      }
    },
    [statusFilter, selectedWarehouse, debouncedQ, page, onPendingCountChange, pushToast],
  );

  useEffect(() => {
    const controller = new AbortController();
    void loadData(controller.signal);
    return () => controller.abort();
  }, [loadData, reloadNonce, globalRefreshNonce]);

  const visiblePendingIds = useMemo(
    () => items.filter((i) => i.status === 'PENDING').map((i) => i.minmax_id),
    [items],
  );

  const updateDraft = (id: number, field: 'min' | 'max', value: string) => {
    setDrafts((prev) => ({
      ...prev,
      [id]: {
        min: field === 'min' ? value : (prev[id]?.min ?? ''),
        max: field === 'max' ? value : (prev[id]?.max ?? ''),
      },
    }));
  };

  const validateRowDraft = (id: number): { valid: boolean; min: number; max: number; error?: string } => {
    const d = drafts[id];
    if (!d || d.min.trim() === '' || d.max.trim() === '') {
      return { valid: false, min: 0, max: 0, error: 'Bắt buộc nhập cả Min và Max (nhập 0 nếu định mức bằng 0).' };
    }
    const minN = Number(d.min);
    const maxN = Number(d.max);
    if (!Number.isFinite(minN) || minN < 0) {
      return { valid: false, min: 0, max: 0, error: 'Min phải >= 0.' };
    }
    if (!Number.isFinite(maxN) || maxN < minN) {
      return { valid: false, min: minN, max: maxN, error: 'Max phải >= Min.' };
    }
    return { valid: true, min: minN, max: maxN };
  };

  const handleSaveSingle = async (row: PendingMinMaxMaterialDto) => {
    const check = validateRowDraft(row.minmax_id);
    if (!check.valid) {
      pushToast('warning', `Mã ${row.ma_vat_tu}: ${check.error}`);
      return;
    }
    setSavingId(row.minmax_id);
    try {
      await wmsApi.resolvePendingMinMax(row.minmax_id, {
        min_qty: check.min,
        max_qty: check.max,
      });
      pushToast(
        'success',
        `Đã lưu Min=${check.min} / Max=${check.max} cho mã ${row.ma_vat_tu}`,
        'Vật tư đã được cập nhật vào bộ nhớ dữ liệu kho & ghi Nhật ký.',
      );
      setLastSavedBanner({
        code: row.ma_vat_tu,
        message: `Đã bổ sung định mức Min=${check.min} / Max=${check.max} cho mã ${row.ma_vat_tu} và lưu vào bộ nhớ dữ liệu.`,
      });
      await Promise.all([loadData(), refreshDashboardSummary()]);
    } catch (err) {
      pushToast(
        'error',
        `Lưu Min/Max cho ${row.ma_vat_tu} thất bại`,
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setSavingId(null);
    }
  };

  const handleSaveBulkFilled = async () => {
    const payloadItems: Array<{ minmax_id: number; min_qty: number; max_qty: number }> = [];
    for (const id of visiblePendingIds) {
      const d = drafts[id];
      if (!d || d.min.trim() === '' || d.max.trim() === '') continue;
      const check = validateRowDraft(id);
      if (!check.valid) {
        const row = items.find((x) => x.minmax_id === id);
        pushToast('warning', `Mã ${row?.ma_vat_tu ?? id}: ${check.error}`);
        return;
      }
      payloadItems.push({ minmax_id: id, min_qty: check.min, max_qty: check.max });
    }
    if (payloadItems.length === 0) {
      pushToast('warning', 'Chưa có dòng nào được điền đủ cả Min và Max trên trang này.');
      return;
    }
    setBulkSaving(true);
    try {
      const res = await wmsApi.bulkResolvePendingMinMax({ items: payloadItems });
      pushToast(
        'success',
        `Đã lưu Min/Max cho ${res.resolved_count} vật tư vào bộ nhớ kho!`,
      );
      if (res.updated_codes.length > 0) {
        setLastSavedBanner({
          code: res.updated_codes[0],
          message: `Đã bổ sung định mức Min/Max cho ${res.resolved_count} vật tư và lưu vào bộ nhớ dữ liệu.`,
        });
      }
      await Promise.all([loadData(), refreshDashboardSummary()]);
    } catch (err) {
      pushToast(
        'error',
        'Lưu hàng loạt Min/Max thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setBulkSaving(false);
    }
  };

  const handleBulkPresetSubmit = async () => {
    const minN = Number(bulkMinVal);
    const maxN = Number(bulkMaxVal);
    if (!Number.isFinite(minN) || minN < 0 || !Number.isFinite(maxN) || maxN < minN) {
      pushToast('warning', 'Định mức không hợp lệ (yêu cầu Max >= Min >= 0).');
      return;
    }
    if (checkedIds.length === 0) return;

    setBulkSaving(true);
    try {
      const res = await wmsApi.bulkResolvePendingMinMax({
        items: checkedIds.map((id) => ({ minmax_id: id, min_qty: minN, max_qty: maxN })),
        note: bulkNote.trim() || null,
      });
      pushToast(
        'success',
        `Đã áp dụng Min=${minN} / Max=${maxN} cho ${res.resolved_count} vật tư đã chọn!`,
      );
      if (res.updated_codes.length > 0) {
        setLastSavedBanner({
          code: res.updated_codes[0],
          message: `Đã áp dụng định mức Min=${minN} / Max=${maxN} cho ${res.resolved_count} vật tư và đẩy vào bộ nhớ kho.`,
        });
      }
      setShowBulkModal(false);
      setBulkNote('');
      await Promise.all([loadData(), refreshDashboardSummary()]);
    } catch (err) {
      pushToast(
        'error',
        'Áp dụng hàng loạt thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setBulkSaving(false);
    }
  };

  const handleExportXlsx = async () => {
    setExportingXlsx(true);
    try {
      const { blob, filename } = await wmsApi.exportPendingMinMaxXlsx({
        q: debouncedQ || undefined,
        warehouse: selectedWarehouse,
      });
      triggerBlobDownload(blob, filename);
      const scopeLabel =
        selectedWarehouse === 'H1'
          ? 'Kho H1 (HTMV1)'
          : selectedWarehouse === 'H2'
            ? 'Kho H2 (HTMV2)'
            : 'Kho H1 & H2';
      pushToast(
        'success',
        `Đã xuất Excel danh sách Bổ sung Min/Max (${scopeLabel})`,
        `File: ${filename}`,
      );
    } catch (err) {
      pushToast(
        'error',
        'Xuất Excel danh sách Bổ sung Min/Max thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setExportingXlsx(false);
    }
  };

  const handleCancelRow = async (row: PendingMinMaxMaterialDto) => {
    setSavingId(row.minmax_id);
    try {
      await wmsApi.cancelPendingMinMax(row.minmax_id, 'Hủy mục chờ bổ sung Min/Max');
      pushToast('warning', `Đã hủy mục chờ Min/Max cho mã ${row.ma_vat_tu}`);
      await Promise.all([loadData(), refreshDashboardSummary()]);
    } catch (err) {
      pushToast('error', 'Không thể hủy mục này', err instanceof Error ? err.message : undefined);
    } finally {
      setSavingId(null);
    }
  };

  const filledCountOnPage = useMemo(() => {
    let cnt = 0;
    for (const id of visiblePendingIds) {
      const d = drafts[id];
      if (d && d.min.trim() !== '' && d.max.trim() !== '') cnt++;
    }
    return cnt;
  }, [visiblePendingIds, drafts]);

  const totalPages = Math.max(1, Math.ceil(total / pageSize));
  const showH2First = selectedWarehouse === 'H2';

  return (
    <div className="space-y-3">
      {lastSavedBanner && (
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-[#10B981]/50 bg-[#10B981]/15 px-4 py-2.5 text-xs text-[#D1FAE5]">
          <div className="flex items-center gap-2">
            <CheckCircle2 className="h-4 w-4 shrink-0 text-[#34D399]" />
            <span>{lastSavedBanner.message}</span>
          </div>
          <div className="flex items-center gap-2">
            <Button
              size="sm"
              variant="secondary"
              onClick={() => navigate(`/catalog?q=${encodeURIComponent(lastSavedBanner.code)}`)}
              icon={<ExternalLink className="h-3.5 w-3.5" />}
            >
              Xem mã {lastSavedBanner.code} ở Tab Vật tư
            </Button>
            <button
              type="button"
              onClick={() => setLastSavedBanner(null)}
              className="text-[11px] text-[#A7F3D0] hover:underline"
            >
              Đóng
            </button>
          </div>
        </div>
      )}

      {/* Filter Bar */}
      <div className="grid gap-3 rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3.5 md:grid-cols-12">
        <div className="md:col-span-6">
          <Input
            value={searchText}
            onChange={(e) => setSearchText(e.target.value)}
            leftIcon={<Search className="h-3.5 w-3.5" />}
            placeholder="Tìm theo Mã vật tư, Tên vật tư, Thông số KT, Nhà SX, Xưởng..."
          />
        </div>
        <div className="md:col-span-3">
          <Select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            options={[
              { value: 'PENDING', label: 'Trạng thái: Chờ bổ sung Min/Max' },
              { value: 'RESOLVED', label: 'Trạng thái: Đã bổ sung & lưu kho' },
              { value: 'CANCELLED', label: 'Trạng thái: Đã hủy' },
              { value: 'ALL', label: 'Trạng thái: Tất cả' },
            ]}
          />
        </div>
        <div className="flex flex-wrap items-center justify-end gap-2 md:col-span-3">
          <Button
            size="sm"
            variant="secondary"
            loading={exportingXlsx}
            onClick={() => void handleExportXlsx()}
            icon={<Download className="h-3.5 w-3.5" />}
            title="Xuất Excel danh sách vật tư chờ bổ sung Min/Max theo phạm vi kho đang chọn"
          >
            Xuất Excel
          </Button>
          {canEditMinMax && filledCountOnPage > 0 && (
            <Button
              size="sm"
              variant="primary"
              loading={bulkSaving}
              onClick={() => void handleSaveBulkFilled()}
              icon={<Save className="h-3.5 w-3.5" />}
            >
              Lưu {filledCountOnPage} dòng đã nhập
            </Button>
          )}
          {canEditMinMax && checkedIds.length > 0 && (
            <Button
              size="sm"
              variant="secondary"
              onClick={() => setShowBulkModal(true)}
              icon={<Layers className="h-3.5 w-3.5" />}
            >
              Áp dụng Min/Max ({checkedIds.length})
            </Button>
          )}
        </div>
      </div>

      {/* Summary Strip */}
      <div className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-[#1E2D4A] bg-[#090F1C] px-4 py-2.5 text-xs text-[#94A3B8]">
        <div className="flex flex-wrap items-center gap-2.5">
          <Badge variant={pendingCount > 0 ? 'info' : 'success'}>
            <Gauge className="h-3 w-3" />
            Chờ bổ sung: {pendingCount.toLocaleString('en-US')}
          </Badge>
          <span className="text-[11px]">
            Kho H1: <strong className="wms-tabular text-[#60A5FA]">{h1PendingCount.toLocaleString('en-US')}</strong> •
            Kho H2: <strong className="wms-tabular text-[#5EEAD4]">{h2PendingCount.toLocaleString('en-US')}</strong>
          </span>
        </div>
        <span className="text-[11px] text-[#64748B]">
          Chỉ đẩy các vật tư bị bỏ trống ô Min/Max (vật tư đã điền số hoặc 0 không nằm ở đây). Nhập đủ Min/Max rồi bấm Lưu để đẩy vào bộ nhớ.
        </span>
      </div>

      {/* Table */}
      <div className="overflow-x-clip rounded-xl border border-[#1E2D4A] bg-[#111B2E]">
        <div ref={tableRef} className="overflow-x-auto rounded-t-xl">
          <table className="w-full min-w-[1060px] text-left text-xs">
            <thead className="border-b border-[#1E2D4A] bg-[#090F1C] text-[11px] uppercase text-[#94A3B8]">
              <tr>
                {canEditMinMax && (
                  <th className="w-10 px-3 py-3 text-center">
                    {visiblePendingIds.length > 0 && (
                      <input
                        type="checkbox"
                        checked={
                          visiblePendingIds.length > 0 &&
                          visiblePendingIds.every((id) => checkedIds.includes(id))
                        }
                        onChange={() =>
                          setCheckedIds((prev) =>
                            visiblePendingIds.every((id) => prev.includes(id))
                              ? []
                              : visiblePendingIds,
                          )
                        }
                        className="h-3.5 w-3.5 cursor-pointer accent-[#3B82F6]"
                      />
                    )}
                  </th>
                )}
                <th className="w-12 px-3 py-3 text-center">STT</th>
                <th className="px-3 py-3">Kho</th>
                <th className="px-3 py-3">Mã vật tư</th>
                <th className="min-w-[280px] px-3 py-3">Tên vật tư &amp; Thông số kỹ thuật</th>
                <th className="px-3 py-3">ĐVT</th>
                {showH2First ? (
                  <>
                    <th className="px-3 py-3 text-right">Tồn H2</th>
                    <th className="px-3 py-3 text-right">Tồn H1</th>
                  </>
                ) : (
                  <>
                    <th className="px-3 py-3 text-right">Tồn H1</th>
                    <th className="px-3 py-3 text-right">Tồn H2</th>
                  </>
                )}
                <th className="w-28 px-3 py-3">Nhập Min *</th>
                <th className="w-28 px-3 py-3">Nhập Max *</th>
                <th className="px-3 py-3 text-right">Thao tác</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#1E2D4A]/60">
              {items.length === 0 ? (
                <tr>
                  <td colSpan={canEditMinMax ? 11 : 10} className="px-4 py-10 text-center text-[#94A3B8]">
                    {loading
                      ? 'Đang tải danh sách vật tư thiếu định mức Min/Max...'
                      : 'Không có vật tư nào cần bổ sung Min/Max theo bộ lọc hiện tại.'}
                  </td>
                </tr>
              ) : (
                items.map((row, idx) => {
                  const isPending = row.status === 'PENDING';
                  const isChecked = checkedIds.includes(row.minmax_id);
                  const d = drafts[row.minmax_id] ?? { min: '', max: '' };
                  return (
                    <tr
                      key={row.minmax_id}
                      className={isChecked ? 'bg-[#3B82F6]/10 hover:bg-[#3B82F6]/15' : 'hover:bg-[#16223A]'}
                    >
                      {canEditMinMax && (
                        <td className="px-3 py-2.5 text-center">
                          {isPending ? (
                            <input
                              type="checkbox"
                              checked={isChecked}
                              onChange={() =>
                                setCheckedIds((prev) =>
                                  prev.includes(row.minmax_id)
                                    ? prev.filter((x) => x !== row.minmax_id)
                                    : [...prev, row.minmax_id],
                                )
                              }
                              className="h-3.5 w-3.5 cursor-pointer accent-[#3B82F6]"
                            />
                          ) : (
                            <span className="text-[#475569]">—</span>
                          )}
                        </td>
                      )}
                      <td className="wms-tabular px-3 py-2.5 text-center text-[#94A3B8]">
                        {(page - 1) * pageSize + idx + 1}
                      </td>
                      <td className="whitespace-nowrap px-3 py-2.5">
                        <Badge
                          variant={
                            row.plant_code === 'H1'
                              ? 'info'
                              : row.plant_code === 'H2'
                                ? 'teal'
                                : 'purple'
                          }
                        >
                          {row.plant_code === 'BOTH' ? 'H1 & H2' : `Kho ${row.plant_code}`}
                        </Badge>
                      </td>
                      <td className="whitespace-nowrap px-3 py-2.5">
                        <CodeCell rawCode={row.ma_vat_tu} />
                      </td>
                      <td className="max-w-[360px] px-3 py-2.5">
                        <p className="whitespace-pre-wrap break-words font-medium text-[#F1F5F9]">
                          {row.ten_vat_tu}
                        </p>
                        {row.dac_diem_ky_thuat && (
                          <p className="mt-0.5 whitespace-pre-wrap break-words text-[11px] leading-snug text-[#CBD5E1]">
                            {row.dac_diem_ky_thuat}
                          </p>
                        )}
                        {(row.nha_san_xuat || row.xuong_su_dung) && (
                          <p className="mt-0.5 text-[10px] text-[#94A3B8]">
                            {row.nha_san_xuat ? `NSX: ${row.nha_san_xuat}` : ''}
                            {row.nha_san_xuat && row.xuong_su_dung ? ' • ' : ''}
                            {row.xuong_su_dung ? `Xưởng: ${row.xuong_su_dung}` : ''}
                          </p>
                        )}
                      </td>
                      <td className="whitespace-nowrap px-3 py-2.5 text-[#CBD5E1]">{row.don_vi}</td>
                      {showH2First ? (
                        <>
                          <td className="wms-tabular px-3 py-2.5 text-right font-semibold text-[#14B8A6]">
                            {formatQty(row.ton_kho_h2)}
                          </td>
                          <td className="wms-tabular px-3 py-2.5 text-right font-semibold text-[#3B82F6]">
                            {formatQty(row.ton_kho_h1)}
                          </td>
                        </>
                      ) : (
                        <>
                          <td className="wms-tabular px-3 py-2.5 text-right font-semibold text-[#3B82F6]">
                            {formatQty(row.ton_kho_h1)}
                          </td>
                          <td className="wms-tabular px-3 py-2.5 text-right font-semibold text-[#14B8A6]">
                            {formatQty(row.ton_kho_h2)}
                          </td>
                        </>
                      )}
                      <td className="px-3 py-2.5">
                        {isPending && canEditMinMax ? (
                          <input
                            type="number"
                            min="0"
                            step="any"
                            value={d.min}
                            onChange={(e) => updateDraft(row.minmax_id, 'min', e.target.value)}
                            placeholder="Trống"
                            className="h-8 w-24 rounded-md border border-[#1E2D4A] bg-[#090F1C] px-2 text-xs text-[#F59E0B] placeholder-[#475569] focus:border-[#3B82F6] focus:outline-none"
                          />
                        ) : (
                          <span className="wms-tabular font-semibold text-[#F59E0B]">
                            {row.resolved_min_qty !== null ? formatQty(row.resolved_min_qty) : '—'}
                          </span>
                        )}
                      </td>
                      <td className="px-3 py-2.5">
                        {isPending && canEditMinMax ? (
                          <input
                            type="number"
                            min="0"
                            step="any"
                            value={d.max}
                            onChange={(e) => updateDraft(row.minmax_id, 'max', e.target.value)}
                            placeholder="Trống"
                            className="h-8 w-24 rounded-md border border-[#1E2D4A] bg-[#090F1C] px-2 text-xs text-[#10B981] placeholder-[#475569] focus:border-[#3B82F6] focus:outline-none"
                          />
                        ) : (
                          <span className="wms-tabular font-semibold text-[#10B981]">
                            {row.resolved_max_qty !== null ? formatQty(row.resolved_max_qty) : '—'}
                          </span>
                        )}
                      </td>
                      <td className="whitespace-nowrap px-3 py-2.5 text-right">
                        {isPending ? (
                          canEditMinMax ? (
                            <div className="inline-flex items-center gap-1.5">
                              <Button
                                size="sm"
                                loading={savingId === row.minmax_id}
                                onClick={() => void handleSaveSingle(row)}
                                icon={<Save className="h-3 w-3" />}
                              >
                                Lưu vào kho
                              </Button>
                              {isManagerOrAdmin && (
                                <Button
                                  size="sm"
                                  variant="danger"
                                  disabled={savingId === row.minmax_id}
                                  onClick={() => void handleCancelRow(row)}
                                  icon={<Ban className="h-3 w-3" />}
                                  title="Hủy mục này"
                                />
                              )}
                            </div>
                          ) : (
                            <Badge variant="neutral">
                              <Lock className="h-3 w-3" /> Chỉ xem
                            </Badge>
                          )
                        ) : (
                          <div className="text-right">
                            <Badge variant={row.status === 'RESOLVED' ? 'success' : 'neutral'}>
                              {row.status === 'RESOLVED' ? 'Đã lưu kho' : 'Đã hủy'}
                            </Badge>
                            {row.resolved_at && (
                              <p className="mt-0.5 text-[10px] text-[#64748B]">
                                {row.resolved_by} • {formatDateTime(row.resolved_at)}
                              </p>
                            )}
                          </div>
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
          scrollContainerRef={tableRef}
          label="Trượt ngang bảng bổ sung Min/Max"
        />

        {/* Pagination */}
        <div className="flex flex-wrap items-center justify-between gap-2 border-t border-[#1E2D4A] bg-[#090F1C] px-4 py-2.5 text-xs text-[#94A3B8]">
          <span className="wms-tabular">
            Trang <strong className="text-[#F1F5F9]">{page}</strong> / {totalPages} • Tổng{' '}
            <strong className="text-[#F1F5F9]">{total.toLocaleString('en-US')}</strong> mục
          </span>
          <div className="flex items-center gap-1.5">
            <Button
              variant="secondary"
              size="sm"
              disabled={page <= 1 || loading}
              onClick={() => setPage((p) => Math.max(1, p - 1))}
              icon={<ChevronLeft className="h-3.5 w-3.5" />}
            >
              Trước
            </Button>
            <Button
              variant="secondary"
              size="sm"
              disabled={page >= totalPages || loading}
              onClick={() => setPage((p) => p + 1)}
            >
              Sau
              <ChevronRight className="h-3.5 w-3.5" />
            </Button>
          </div>
        </div>
      </div>

      {/* Bulk Preset Modal */}
      <Modal
        open={showBulkModal}
        onClose={() => setShowBulkModal(false)}
        title={`Áp dụng định mức Min/Max cho ${checkedIds.length} vật tư đã chọn`}
        subtitle="Nhập giá trị Min và Max (có thể nhập 0 nếu vật tư không yêu cầu dự trữ tối thiểu) để đẩy thẳng vào bộ nhớ dữ liệu"
      >
        <div className="space-y-3">
          <div className="grid grid-cols-2 gap-3">
            <Input
              label="Định mức Min *"
              type="number"
              min="0"
              step="any"
              value={bulkMinVal}
              onChange={(e) => setBulkMinVal(e.target.value)}
            />
            <Input
              label="Định mức Max *"
              type="number"
              min="0"
              step="any"
              value={bulkMaxVal}
              onChange={(e) => setBulkMaxVal(e.target.value)}
            />
          </div>
          <Input
            label="Ghi chú (lưu Nhật ký thao tác)"
            value={bulkNote}
            onChange={(e) => setBulkNote(e.target.value)}
            placeholder="vd: Rà soát định mức tối thiểu vật tư Kho H2..."
          />
          <div className="flex justify-end gap-2 pt-2">
            <Button variant="secondary" onClick={() => setShowBulkModal(false)}>
              Hủy
            </Button>
            <Button
              loading={bulkSaving}
              onClick={() => void handleBulkPresetSubmit()}
              icon={<Save className="h-3.5 w-3.5" />}
            >
              Lưu &amp; Đẩy vào kho
            </Button>
          </div>
        </div>
      </Modal>
    </div>
  );
}
