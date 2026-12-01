import {
  memo,
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type FormEvent,
} from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import {
  flexRender,
  getCoreRowModel,
  getSortedRowModel,
  useReactTable,
  type ColumnDef,
  type Row,
  type SortingState,
} from '@tanstack/react-table';
import { useVirtualizer } from '@tanstack/react-virtual';
import {
  AlertTriangle,
  ArrowUpDown,
  ChevronLeft,
  ChevronRight,
  Clock,
  Edit3,
  Info,
  Lock,
  RefreshCw,
  Search,
  ShoppingCart,
} from 'lucide-react';
import { wmsApi } from '../api/wmsApi';
import { Badge } from '../components/ui/Badge';
import { HorizontalScrollBar } from '../components/ui/HorizontalScrollBar';
import { Button } from '../components/ui/Button';
import { CodeCell } from '../components/ui/CodeCell';
import { Input, Select } from '../components/ui/Input';
import { Modal } from '../components/ui/Modal';
import { useToast } from '../components/ui/Toast';
import { useAuth } from '../contexts/AuthContext';
import type {
  PriorityLevel,
  SparePartOverviewDto,
  TableDensity,
  TheKhoTongRowDto,
  WarehouseCode,
  WarehouseStockUpdateResponse,
} from '../types/wms';
import { formatDateTime, formatQty, toNumber } from '../utils/format';

interface InventoryRow extends SparePartOverviewDto {
  h1_vi_tri: string | null;
  h1_muc_dich: string | null;
  h1_nguoi_dat: string | null;
  h1_nhom: string | null;
  h1_phan_loai: string | null;
  h1_thoi_gian_nhap: string | null;
  h2_vi_tri: string | null;
  h2_muc_dich: string | null;
  h2_nguoi_dat: string | null;
  h2_nhom: string | null;
  h2_md: string | null;
  h2_phan_loai: string | null;
  h2_thoi_gian_nhap: string | null;
}

interface BelowMinBannerState {
  ma_vat_tu: string;
  ten_vat_tu: string;
  don_vi: string;
  kho_yeu_cau: WarehouseCode;
  tong_ton_kho: number;
  min_qty: number;
  suggested_order_qty: number;
}

const PAGE_SIZE_OPTIONS = [
  { value: '25', label: '25 dòng / trang' },
  { value: '50', label: '50 dòng / trang' },
  { value: '100', label: '100 dòng / trang' },
  { value: '150', label: '150 dòng / trang' },
  { value: '200', label: '200 dòng / trang' },
];

function isAbortError(err: unknown): boolean {
  return err instanceof DOMException && err.name === 'AbortError';
}

function renderCellText(val: string | null | undefined, maxWidthClass = 'max-w-[150px]') {
  if (!val) {
    return <span className="text-[#475569]">—</span>;
  }
  return (
    <span className={`block truncate text-[#CBD5E1] ${maxWidthClass}`} title={val}>
      {val}
    </span>
  );
}

/* ==================== MEMOIZED TABLE ROW & MOBILE CARD ==================== */

interface InventoryDesktopRowProps {
  row: Row<InventoryRow>;
  cellPad: string;
  virtualIndex: number;
  measureElement: (node: HTMLTableRowElement | null) => void;
}

const InventoryDesktopRow = memo(function InventoryDesktopRow({
  row,
  cellPad,
  virtualIndex,
  measureElement,
}: InventoryDesktopRowProps) {
  return (
    <tr
      data-index={virtualIndex}
      ref={measureElement}
      className="transition-colors hover:bg-[#16223A]"
    >
      {row.getVisibleCells().map((cell, idx) => {
        const stickyCellClass =
          idx === 0
            ? 'sticky left-0 z-10 bg-[#111B2E] shadow-[2px_0_6px_rgba(0,0,0,0.3)]'
            : idx === 1
              ? 'sticky left-[170px] z-10 bg-[#111B2E] shadow-[2px_0_6px_rgba(0,0,0,0.3)]'
              : '';
        return (
          <td
            key={cell.id}
            className={`border-r border-[#1E2D4A]/40 align-top text-[#F1F5F9] ${cellPad} ${stickyCellClass}`}
          >
            {flexRender(cell.column.columnDef.cell, cell.getContext())}
          </td>
        );
      })}
    </tr>
  );
});

interface InventoryMobileCardProps {
  item: InventoryRow;
  h2First: boolean;
  isEngineer: boolean;
  canEditH1: boolean;
  canEditH2: boolean;
  onEditStock: (item: InventoryRow, warehouse: WarehouseCode) => void;
}

const InventoryMobileCard = memo(function InventoryMobileCard({
  item,
  h2First,
  isEngineer,
  canEditH1,
  canEditH2,
  onEditStock,
}: InventoryMobileCardProps) {
  const rowCanEditH1 = isEngineer ? false : (item.can_edit_h1 ?? canEditH1);
  const rowCanEditH2 = isEngineer ? false : (item.can_edit_h2 ?? canEditH2);
  const h1Card = (
    <div key="h1" className="rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-2 text-[11px]">
      <div className="flex items-center justify-between">
        <span className="text-[#94A3B8]">Tồn Kho H1</span>
        <span className="wms-tabular font-bold text-[#3B82F6]">
          {formatQty(item.ton_kho_h1)}
        </span>
      </div>
      <p className="mt-1 truncate text-[10px] text-[#94A3B8]">
        Vị trí: <span className="text-[#F1F5F9]">{item.h1_vi_tri || '—'}</span> • PL:{' '}
        <span className="text-[#F1F5F9]">{item.h1_phan_loai || '—'}</span>
      </p>
      <p className="truncate text-[10px] text-[#64748B]">
        Người đặt: {item.h1_nguoi_dat || '—'} • Nhóm: {item.h1_nhom || '—'}
      </p>
      <div className="mt-1.5">
        {rowCanEditH1 ? (
          <Button
            size="sm"
            variant="secondary"
            className="h-7 w-full text-[11px]"
            onClick={() => onEditStock(item, 'H1')}
            icon={<Edit3 className="h-3 w-3" />}
          >
            Sửa H1
          </Button>
        ) : (
          <Badge variant="neutral" className="w-full justify-center">
            <Lock className="h-3 w-3" /> Chỉ xem
          </Badge>
        )}
      </div>
    </div>
  );
  const h2Card = (
    <div key="h2" className="rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-2 text-[11px]">
      <div className="flex items-center justify-between">
        <span className="text-[#94A3B8]">Tồn Kho H2</span>
        <span className="wms-tabular font-bold text-[#14B8A6]">
          {formatQty(item.ton_kho_h2)}
        </span>
      </div>
      <p className="mt-1 truncate text-[10px] text-[#94A3B8]">
        Vị trí: <span className="text-[#F1F5F9]">{item.h2_vi_tri || '—'}</span> • MĐ:{' '}
        <span className="text-[#F1F5F9]">{item.h2_md || '—'}</span>
      </p>
      <p className="truncate text-[10px] text-[#64748B]">
        PL: {item.h2_phan_loai || '—'} • Nhóm: {item.h2_nhom || '—'}
      </p>
      <div className="mt-1.5">
        {rowCanEditH2 ? (
          <Button
            size="sm"
            variant="secondary"
            className="h-7 w-full text-[11px]"
            onClick={() => onEditStock(item, 'H2')}
            icon={<Edit3 className="h-3 w-3" />}
          >
            Sửa H2
          </Button>
        ) : (
          <Badge variant="neutral" className="w-full justify-center">
            <Lock className="h-3 w-3" /> Chỉ xem
          </Badge>
        )}
      </div>
    </div>
  );

  return (
    <div className="space-y-2.5 p-3.5">
      <div className="flex items-start justify-between gap-2">
        <CodeCell rawCode={item.ma_vat_tu} />
        {item.is_below_min ? (
          <Badge variant="danger">Dưới Min ({formatQty(item.chenh_lech_min)})</Badge>
        ) : (
          <Badge variant="success">Đủ tồn</Badge>
        )}
      </div>
      <p className="whitespace-pre-wrap break-words text-xs font-medium text-[#F1F5F9]">
        {item.ten_vat_tu} <span className="text-[#94A3B8]">({item.don_vi})</span>
      </p>
      {item.dac_diem_ky_thuat && (
        <p className="whitespace-pre-wrap break-words text-[11px] leading-snug text-[#CBD5E1]">
          <span className="text-[#64748B]">TSKT:</span> {item.dac_diem_ky_thuat}
        </p>
      )}
      <div className="grid grid-cols-2 gap-2">
        {h2First ? (
          <>
            {h2Card}
            {h1Card}
          </>
        ) : (
          <>
            {h1Card}
            {h2Card}
          </>
        )}
      </div>
      <div className="flex items-center justify-between rounded bg-[#090F1C] px-2.5 py-1.5 text-[11px] text-[#94A3B8]">
        <span>
          Tổng: <strong className="text-[#F1F5F9]">{formatQty(item.tong_ton_kho)}</strong>
        </span>
        <span>
          Min: <strong className="text-[#F59E0B]">{formatQty(item.min_qty)}</strong>
        </span>
        <span>
          Max: <strong>{formatQty(item.max_qty)}</strong>
        </span>
      </div>
    </div>
  );
});

interface InventoryTableSectionProps {
  data: InventoryRow[];
  columns: ColumnDef<InventoryRow, unknown>[];
  loading: boolean;
  density: TableDensity;
  h2First: boolean;
  page: number;
  pageSize: number;
  total: number;
  loadDurationMs: number | null;
  isEngineer: boolean;
  canEditH1: boolean;
  canEditH2: boolean;
  onPageChange: (nextPage: number) => void;
  onPageSizeChange: (nextSize: number) => void;
  onEditStock: (item: InventoryRow, warehouse: WarehouseCode) => void;
}

const InventoryTableSection = memo(function InventoryTableSection({
  data,
  columns,
  loading,
  density,
  h2First,
  page,
  pageSize,
  total,
  loadDurationMs,
  isEngineer,
  canEditH1,
  canEditH2,
  onPageChange,
  onPageSizeChange,
  onEditStock,
}: InventoryTableSectionProps) {
  const tableContainerRef = useRef<HTMLDivElement>(null);
  const [sorting, setSorting] = useState<SortingState>([]);

  const table = useReactTable({
    data,
    columns,
    state: { sorting },
    onSortingChange: setSorting,
    getCoreRowModel: getCoreRowModel(),
    getSortedRowModel: getSortedRowModel(),
    getRowId: (row) => row.ma_vat_tu,
  });

  const { rows } = table.getRowModel();
  const rowHeight = density === 'compact' ? 62 : 76;
  const cellPad = density === 'compact' ? 'px-3 py-2' : 'px-3.5 py-3';

  const rowVirtualizer = useVirtualizer({
    count: rows.length,
    getScrollElement: () => tableContainerRef.current,
    estimateSize: () => rowHeight,
    overscan: 10,
  });

  const virtualRows = rowVirtualizer.getVirtualItems();
  const totalSize = rowVirtualizer.getTotalSize();
  const paddingTop = virtualRows.length > 0 ? virtualRows[0].start : 0;
  const paddingBottom =
    virtualRows.length > 0 ? totalSize - virtualRows[virtualRows.length - 1].end : 0;

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  return (
    <div className="overflow-x-clip rounded-xl border border-[#1E2D4A] bg-[#111B2E] shadow-card">
      {/* Desktop & Tablet Virtualized Table */}
      <div
        ref={tableContainerRef}
        className="hidden h-[calc(100vh-290px)] min-h-[560px] overflow-auto rounded-t-xl md:block"
      >
        <table className="w-full min-w-[920px] border-collapse text-left text-xs">
          <thead className="sticky top-0 z-20 bg-[#090F1C] text-[11px] uppercase tracking-wider text-[#94A3B8]">
            {table.getHeaderGroups().map((hg) => (
              <tr key={hg.id} className="border-b border-[#1E2D4A]">
                {hg.headers.map((header, idx) => {
                  const canSort = header.column.getCanSort();
                  const stickyClass =
                    idx === 0
                      ? 'sticky left-0 z-30 bg-[#090F1C] shadow-[2px_0_6px_rgba(0,0,0,0.35)]'
                      : idx === 1
                        ? 'sticky left-[170px] z-30 bg-[#090F1C] shadow-[2px_0_6px_rgba(0,0,0,0.35)]'
                        : '';
                  return (
                    <th
                      key={header.id}
                      style={{ width: header.getSize(), minWidth: idx === 0 ? 170 : undefined }}
                      className={`whitespace-nowrap border-r border-[#1E2D4A]/60 font-semibold ${cellPad} ${stickyClass}`}
                    >
                      {header.isPlaceholder ? null : canSort ? (
                        <button
                          type="button"
                          onClick={header.column.getToggleSortingHandler()}
                          className="inline-flex items-center gap-1 hover:text-[#F1F5F9]"
                        >
                          {flexRender(header.column.columnDef.header, header.getContext())}
                          <ArrowUpDown className="h-3 w-3 opacity-60" />
                        </button>
                      ) : (
                        flexRender(header.column.columnDef.header, header.getContext())
                      )}
                    </th>
                  );
                })}
              </tr>
            ))}
          </thead>
          <tbody className="divide-y divide-[#1E2D4A]/60">
            {loading && rows.length === 0 ? (
              <tr>
                <td colSpan={columns.length} className="px-4 py-12 text-center text-sm text-[#94A3B8]">
                  Đang tải dữ liệu tồn kho H1 &amp; H2...
                </td>
              </tr>
            ) : rows.length === 0 ? (
              <tr>
                <td colSpan={columns.length} className="px-4 py-12 text-center text-sm text-[#94A3B8]">
                  Không có dữ liệu tồn kho phù hợp.
                </td>
              </tr>
            ) : (
              <>
                {paddingTop > 0 && (
                  <tr>
                    <td style={{ height: `${paddingTop}px` }} colSpan={columns.length} />
                  </tr>
                )}
                {virtualRows.map((virtualRow) => {
                  const row = rows[virtualRow.index];
                  return (
                    <InventoryDesktopRow
                      key={row.id}
                      row={row}
                      cellPad={cellPad}
                      virtualIndex={virtualRow.index}
                      measureElement={rowVirtualizer.measureElement}
                    />
                  );
                })}
                {paddingBottom > 0 && (
                  <tr>
                    <td style={{ height: `${paddingBottom}px` }} colSpan={columns.length} />
                  </tr>
                )}
              </>
            )}
          </tbody>
        </table>
      </div>

      {/* Sticky Horizontal Scroll Bar */}
      <HorizontalScrollBar scrollContainerRef={tableContainerRef} label="Trượt ngang cột kho H1 / H2" />

      {/* Mobile Card View (<768px) */}
      <div className="divide-y divide-[#1E2D4A] md:hidden">
        {loading && data.length === 0 ? (
          <div className="p-6 text-center text-sm text-[#94A3B8]">Đang tải dữ liệu...</div>
        ) : data.length === 0 ? (
          <div className="p-6 text-center text-sm text-[#94A3B8]">
            Không có dữ liệu tồn kho phù hợp.
          </div>
        ) : (
          data.map((item) => (
            <InventoryMobileCard
              key={item.ma_vat_tu}
              item={item}
              h2First={h2First}
              isEngineer={isEngineer}
              canEditH1={canEditH1}
              canEditH2={canEditH2}
              onEditStock={onEditStock}
            />
          ))
        )}
      </div>

      {/* Pagination Footer with 25/50/100/200 dropdown, total count & load timing */}
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-b-xl border-t border-[#1E2D4A] bg-[#090F1C] px-4 py-2.5 text-xs text-[#94A3B8]">
        <div className="flex flex-wrap items-center gap-3">
          <span className="wms-tabular">
            Trang <strong className="text-[#F1F5F9]">{page}</strong> / {totalPages} • Tổng{' '}
            <strong className="text-[#F1F5F9]">{total.toLocaleString('en-US')}</strong> sản phẩm
          </span>
          {loadDurationMs !== null && (
            <span className="inline-flex items-center gap-1 rounded bg-[#111B2E] px-2 py-0.5 font-mono text-[11px] text-[#14B8A6]">
              <Clock className="h-3 w-3" />
              {loadDurationMs} ms
            </span>
          )}
          {loading && <span className="text-[11px] text-[#3B82F6]">Đang đồng bộ...</span>}
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <div className="w-36">
            <Select
              value={String(pageSize)}
              onChange={(e) => onPageSizeChange(Number(e.target.value))}
              options={PAGE_SIZE_OPTIONS}
              aria-label="Số dòng mỗi trang"
            />
          </div>
          <Button
            variant="secondary"
            size="sm"
            disabled={page <= 1 || loading}
            onClick={() => onPageChange(page - 1)}
            icon={<ChevronLeft className="h-3.5 w-3.5" />}
          >
            Trước
          </Button>
          <Button
            variant="secondary"
            size="sm"
            disabled={page >= totalPages || loading}
            onClick={() => onPageChange(page + 1)}
          >
            Sau
            <ChevronRight className="h-3.5 w-3.5" />
          </Button>
        </div>
      </div>
    </div>
  );
});

/* ==================== MAIN PAGE COMPONENT ==================== */

export function InventoryPage() {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const {
    user,
    tableDensity,
    selectedWarehouse,
    globalRefreshNonce,
    canEditH1: authCanEditH1,
    canEditH2: authCanEditH2,
    refreshDashboardSummary,
  } = useAuth();
  const { pushToast } = useToast();

  const initialQ = searchParams.get('q') ?? '';
  const initialBelowMin = searchParams.get('below_min') === 'true';

  const [searchText, setSearchText] = useState(initialQ);
  const [debouncedQ, setDebouncedQ] = useState(initialQ);
  const [workshopFilter, setWorkshopFilter] = useState('');
  const [belowMinOnly, setBelowMinOnly] = useState(initialBelowMin);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(50);
  const [reloadNonce, setReloadNonce] = useState(0);

  const [items, setItems] = useState<InventoryRow[]>([]);
  const [total, setTotal] = useState(0);
  const [loadDurationMs, setLoadDurationMs] = useState<number | null>(null);
  const [apiCanEditH1, setApiCanEditH1] = useState<boolean | undefined>(undefined);
  const [apiCanEditH2, setApiCanEditH2] = useState<boolean | undefined>(undefined);
  const [loading, setLoading] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  // Stock & Metadata Edit Modal
  const [editTarget, setEditTarget] = useState<{
    item: InventoryRow;
    warehouse: WarehouseCode;
  } | null>(null);
  const [editQty, setEditQty] = useState('');
  const [editViTri, setEditViTri] = useState('');
  const [editPhanLoai, setEditPhanLoai] = useState('');
  const [editMd, setEditMd] = useState('');
  const [editReason, setEditReason] = useState('');
  const [savingStock, setSavingStock] = useState(false);

  // Post-save Below-Min Warning Banner + Quick Order Modal
  const [belowMinBanner, setBelowMinBanner] = useState<BelowMinBannerState | null>(null);
  const [showQuickOrderModal, setShowQuickOrderModal] = useState(false);
  const [orderWh, setOrderWh] = useState<WarehouseCode>('H2');
  const [orderQty, setOrderQty] = useState('');
  const [orderPriority, setOrderPriority] = useState<PriorityLevel>(2);
  const [orderPurpose, setOrderPurpose] = useState('');
  const [orderWorkshop, setOrderWorkshop] = useState('');
  const [creatingOrder, setCreatingOrder] = useState(false);

  const isEngineer = user?.role === 'ENGINEER';
  const canEditH1 = isEngineer ? false : (apiCanEditH1 ?? authCanEditH1);
  const canEditH2 = isEngineer ? false : (apiCanEditH2 ?? authCanEditH2);

  useEffect(() => {
    const pQ = searchParams.get('q') ?? '';
    const pBm = searchParams.get('below_min') === 'true';
    setSearchText(pQ);
    setDebouncedQ(pQ);
    setBelowMinOnly(pBm);
    setPage(1);
  }, [searchParams]);

  // Debounce searchText 250ms
  useEffect(() => {
    const trimmed = searchText.trim();
    if (trimmed === debouncedQ) return;
    const timer = window.setTimeout(() => {
      setDebouncedQ(trimmed);
      setPage(1);
    }, 250);
    return () => window.clearTimeout(timer);
  }, [searchText, debouncedQ]);

  // Reset to page 1 when global warehouse filter changes
  useEffect(() => {
    setPage(1);
  }, [selectedWarehouse]);

  // Fetch Overview + The Kho Tong with AbortController & safe pageSize=200 support
  useEffect(() => {
    const controller = new AbortController();
    let active = true;

    const fetchInventory = async () => {
      setLoading(true);
      setErrorMsg(null);
      const startedAt = performance.now();
      try {
        const hasSubsetFilter = Boolean(workshopFilter || belowMinOnly);
        let overviewRes: Awaited<ReturnType<typeof wmsApi.getOverview>>;
        let theKhoFirstRes: Awaited<ReturnType<typeof wmsApi.getTheKhoTong>> | null = null;
        const theKhoMap = new Map<string, TheKhoTongRowDto>();

        if (hasSubsetFilter) {
          // Targeted 2-step fetch: get exact filtered codes first, then fetch ONLY those codes by PK in 1 call (zero waterfall!)
          overviewRes = await wmsApi.getOverview(
            {
              q: debouncedQ || undefined,
              workshop: workshopFilter || undefined,
              below_min_only: belowMinOnly,
              warehouse: selectedWarehouse,
              page,
              page_size: pageSize,
            },
            controller.signal,
          );
          if (!active || controller.signal.aborted) return;

          const exactCodes = overviewRes.items.map((o) => o.ma_vat_tu);
          if (exactCodes.length > 0) {
            theKhoFirstRes = await wmsApi
              .getTheKhoTong(
                { codes: exactCodes, page: 1, page_size: exactCodes.length },
                controller.signal,
              )
              .catch((err) => {
                if (controller.signal.aborted || isAbortError(err)) throw err;
                return null;
              });
            if (!active || controller.signal.aborted) return;
            theKhoFirstRes?.items.forEach((row) => theKhoMap.set(row.ma_vat_tu, row));
          }
        } else {
          [overviewRes, theKhoFirstRes] = await Promise.all([
            wmsApi.getOverview(
              {
                q: debouncedQ || undefined,
                warehouse: selectedWarehouse,
                page,
                page_size: pageSize,
              },
              controller.signal,
            ),
            wmsApi
              .getTheKhoTong(
                {
                  q: debouncedQ || undefined,
                  warehouse: selectedWarehouse,
                  page,
                  page_size: pageSize,
                },
                controller.signal,
              )
              .catch((err) => {
                if (controller.signal.aborted || isAbortError(err)) throw err;
                return null;
              }),
          ]);

          if (!active || controller.signal.aborted) return;
          theKhoFirstRes?.items.forEach((row) => theKhoMap.set(row.ma_vat_tu, row));

          // At most 1 targeted PK call if any codes were missed due to boundary difference
          const missingCodes = overviewRes.items
            .map((o) => o.ma_vat_tu)
            .filter((code) => !theKhoMap.has(code));
          if (missingCodes.length > 0) {
            const extra = await wmsApi
              .getTheKhoTong(
                { codes: missingCodes, page: 1, page_size: missingCodes.length },
                controller.signal,
              )
              .catch(() => null);
            if (!active || controller.signal.aborted) return;
            extra?.items.forEach((row) => theKhoMap.set(row.ma_vat_tu, row));
          }
        }

        const merged: InventoryRow[] = overviewRes.items.map((ov) => {
          const tk = theKhoMap.get(ov.ma_vat_tu);
          return {
            ...ov,
            h1_vi_tri: tk?.h1_vi_tri ?? null,
            h1_muc_dich: tk?.h1_muc_dich ?? null,
            h1_nguoi_dat: tk?.h1_nguoi_dat ?? null,
            h1_nhom: tk?.h1_nhom ?? null,
            h1_phan_loai: tk?.h1_phan_loai ?? null,
            h1_thoi_gian_nhap: tk?.h1_thoi_gian_nhap ?? null,
            h2_vi_tri: tk?.h2_vi_tri ?? null,
            h2_muc_dich: tk?.h2_muc_dich ?? null,
            h2_nguoi_dat: tk?.h2_nguoi_dat ?? null,
            h2_nhom: tk?.h2_nhom ?? null,
            h2_md: tk?.h2_md ?? null,
            h2_phan_loai: tk?.h2_phan_loai ?? null,
            h2_thoi_gian_nhap: tk?.h2_thoi_gian_nhap ?? null,
          };
        });

        setItems(merged);
        setTotal(overviewRes.total);
        setLoadDurationMs(Math.max(1, Math.round(performance.now() - startedAt)));

        const resolvedEditH1 =
          typeof overviewRes.can_edit_h1 === 'boolean'
            ? overviewRes.can_edit_h1
            : theKhoFirstRes?.can_edit_h1;
        const resolvedEditH2 =
          typeof overviewRes.can_edit_h2 === 'boolean'
            ? overviewRes.can_edit_h2
            : theKhoFirstRes?.can_edit_h2;
        if (typeof resolvedEditH1 === 'boolean') setApiCanEditH1(resolvedEditH1);
        if (typeof resolvedEditH2 === 'boolean') setApiCanEditH2(resolvedEditH2);
      } catch (err) {
        if (!active || controller.signal.aborted || isAbortError(err)) return;
        setErrorMsg(
          err instanceof Error
            ? err.message
            : 'Lỗi tải dữ liệu tồn kho. Vui lòng thử lại.',
        );
        setItems([]);
        setTotal(0);
      } finally {
        if (active && !controller.signal.aborted) {
          setLoading(false);
        }
      }
    };

    void fetchInventory();
    return () => {
      active = false;
      controller.abort();
    };
  }, [
    debouncedQ,
    workshopFilter,
    belowMinOnly,
    selectedWarehouse,
    page,
    pageSize,
    reloadNonce,
    globalRefreshNonce,
  ]);

  const triggerReload = useCallback(
    (notify = false) => {
      setReloadNonce((n) => n + 1);
      void refreshDashboardSummary();
      if (notify) {
        pushToast('info', 'Đã làm mới dữ liệu tồn kho');
      }
    },
    [pushToast, refreshDashboardSummary],
  );

  const handlePageSizeChange = useCallback((nextSize: number) => {
    setPageSize(nextSize);
    setPage(1);
  }, []);

  const openStockModal = useCallback((item: InventoryRow, warehouse: WarehouseCode) => {
    setEditTarget({ item, warehouse });
    setEditQty(String(toNumber(warehouse === 'H1' ? item.ton_kho_h1 : item.ton_kho_h2, 0)));
    if (warehouse === 'H1') {
      setEditViTri(item.h1_vi_tri ?? '');
      setEditPhanLoai(item.h1_phan_loai ?? '');
      setEditMd('');
    } else {
      setEditViTri(item.h2_vi_tri ?? '');
      setEditPhanLoai(item.h2_phan_loai ?? '');
      setEditMd(item.h2_md ?? '');
    }
    setEditReason('');
  }, []);

  const editQtyNum = Number(editQty);
  const stockQtyError =
    !Number.isFinite(editQtyNum) || editQtyNum < 0 ? 'Số lượng tồn kho phải >= 0.' : null;

  const handleSaveStock = async (e: FormEvent) => {
    e.preventDefault();
    if (!editTarget || stockQtyError) return;
    setSavingStock(true);
    const { item, warehouse } = editTarget;
    try {
      const resp: WarehouseStockUpdateResponse =
        warehouse === 'H1'
          ? await wmsApi.updateWarehouseH1(item.ma_vat_tu, {
              ton_kho_h1: editQtyNum,
              vi_tri: editViTri.trim() || null,
              phan_loai: editPhanLoai.trim() || null,
              reason: editReason.trim() || undefined,
            })
          : await wmsApi.updateWarehouseH2(item.ma_vat_tu, {
              ton_kho_h2: editQtyNum,
              vi_tri: editViTri.trim() || null,
              md: editMd.trim() || null,
              phan_loai: editPhanLoai.trim() || null,
              reason: editReason.trim() || undefined,
            });

      pushToast(
        'success',
        `Đã cập nhật Kho ${warehouse} cho ${item.ma_vat_tu}`,
        `Tồn mới: ${formatQty(editQtyNum)} ${item.don_vi}${editViTri.trim() ? ` • Vị trí: ${editViTri.trim()}` : ''}`,
      );

      const h1Val = toNumber(
        resp.ton_kho_h1,
        warehouse === 'H1' ? editQtyNum : toNumber(item.ton_kho_h1, 0),
      );
      const h2Val = toNumber(
        resp.ton_kho_h2,
        warehouse === 'H2' ? editQtyNum : toNumber(item.ton_kho_h2, 0),
      );
      const minVal = toNumber(resp.min_qty, toNumber(item.min_qty, 0));
      const tongTon = toNumber(resp.tong_ton_kho, h1Val + h2Val);
      const isBelow =
        typeof resp.is_below_min === 'boolean' ? resp.is_below_min : tongTon < minVal;
      const suggested = toNumber(resp.suggested_order_qty, Math.max(0, minVal - tongTon));

      if (isBelow) {
        setBelowMinBanner({
          ma_vat_tu: item.ma_vat_tu,
          ten_vat_tu: item.ten_vat_tu,
          don_vi: item.don_vi,
          kho_yeu_cau: warehouse,
          tong_ton_kho: tongTon,
          min_qty: minVal,
          suggested_order_qty: suggested,
        });
      } else if (belowMinBanner?.ma_vat_tu === item.ma_vat_tu) {
        setBelowMinBanner(null);
      }

      setEditTarget(null);
      triggerReload();
      await refreshDashboardSummary();
    } catch (err) {
      pushToast(
        'error',
        `Không thể cập nhật Kho ${warehouse}`,
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setSavingStock(false);
    }
  };

  const openQuickOrder = (banner: BelowMinBannerState) => {
    setOrderWh(banner.kho_yeu_cau);
    setOrderQty(String(banner.suggested_order_qty > 0 ? banner.suggested_order_qty : 1));
    setOrderPriority(2);
    setOrderPurpose(`Bổ sung tồn kho dưới Min cho ${banner.ma_vat_tu}`);
    setOrderWorkshop('');
    setShowQuickOrderModal(true);
  };

  const handleCreateQuickOrder = async (e: FormEvent) => {
    e.preventDefault();
    if (!belowMinBanner) return;
    const qty = Number(orderQty);
    if (!Number.isFinite(qty) || qty <= 0) return;
    setCreatingOrder(true);
    try {
      await wmsApi.createOrder({
        order_type: 'BELOW_MIN',
        ma_vat_tu: belowMinBanner.ma_vat_tu,
        kho_yeu_cau: orderWh,
        sl_can_dat: qty,
        muc_do_uu_tien: orderPriority,
        muc_dich_su_dung: orderPurpose.trim() || null,
        xuong_yeu_cau: orderWorkshop.trim() || null,
      });
      pushToast(
        'success',
        `Đã tạo đơn dưới Min (${orderWh}) cho ${belowMinBanner.ma_vat_tu}`,
        `SL cần đặt: ${formatQty(qty)}`,
      );
      setShowQuickOrderModal(false);
      await refreshDashboardSummary();
    } catch (err) {
      pushToast(
        'error',
        'Tạo đơn đặt hàng thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setCreatingOrder(false);
    }
  };

  const columns = useMemo<ColumnDef<InventoryRow, unknown>[]>(() => {
    const h1Cols: ColumnDef<InventoryRow, unknown>[] = [
      {
        accessorKey: 'ton_kho_h1',
        header: 'Tồn kho H1',
        size: 175,
        cell: ({ row }) => {
          const rowCanEditH1 = isEngineer ? false : (row.original.can_edit_h1 ?? canEditH1);
          return (
            <div className="flex items-center justify-between gap-2">
              <span className="wms-tabular text-sm font-bold text-[#3B82F6]">
                {formatQty(row.original.ton_kho_h1)}
              </span>
              {rowCanEditH1 ? (
                <Button
                  size="sm"
                  variant="secondary"
                  className="h-7 shrink-0 whitespace-nowrap px-2 text-[11px]"
                  onClick={(e) => {
                    e.stopPropagation();
                    openStockModal(row.original, 'H1');
                  }}
                  icon={<Edit3 className="h-3 w-3 shrink-0" />}
                >
                  Sửa H1
                </Button>
              ) : (
                <Badge variant="neutral" title="Kho H1 chỉ được xem">
                  <Lock className="h-3 w-3" />
                  Chỉ xem
                </Badge>
              )}
            </div>
          );
        },
      },
      {
        accessorKey: 'h1_vi_tri',
        header: 'H1 • Vị trí',
        size: 120,
        cell: ({ row }) => renderCellText(row.original.h1_vi_tri, 'max-w-[110px]'),
      },
      {
        accessorKey: 'h1_phan_loai',
        header: 'H1 • Phân loại',
        size: 125,
        cell: ({ row }) => renderCellText(row.original.h1_phan_loai, 'max-w-[115px]'),
      },
      {
        accessorKey: 'h1_muc_dich',
        header: 'H1 • Mục đích',
        size: 150,
        cell: ({ row }) => renderCellText(row.original.h1_muc_dich, 'max-w-[140px]'),
      },
      {
        accessorKey: 'h1_nguoi_dat',
        header: 'H1 • Người đặt',
        size: 130,
        cell: ({ row }) => renderCellText(row.original.h1_nguoi_dat, 'max-w-[120px]'),
      },
      {
        accessorKey: 'h1_nhom',
        header: 'H1 • Nhóm',
        size: 100,
        cell: ({ row }) => renderCellText(row.original.h1_nhom, 'max-w-[90px]'),
      },
      {
        accessorKey: 'h1_thoi_gian_nhap',
        header: 'H1 • TG nhập',
        size: 145,
        cell: ({ row }) => (
          <span className="wms-tabular text-[11px] text-[#94A3B8]">
            {formatDateTime(row.original.h1_thoi_gian_nhap)}
          </span>
        ),
      },
    ];

    const h2Cols: ColumnDef<InventoryRow, unknown>[] = [
      {
        accessorKey: 'ton_kho_h2',
        header: 'Tồn kho H2',
        size: 175,
        cell: ({ row }) => {
          const rowCanEditH2 = isEngineer ? false : (row.original.can_edit_h2 ?? canEditH2);
          return (
            <div className="flex items-center justify-between gap-2">
              <span className="wms-tabular text-sm font-bold text-[#14B8A6]">
                {formatQty(row.original.ton_kho_h2)}
              </span>
              {rowCanEditH2 ? (
                <Button
                  size="sm"
                  variant="secondary"
                  className="h-7 shrink-0 whitespace-nowrap px-2 text-[11px]"
                  onClick={(e) => {
                    e.stopPropagation();
                    openStockModal(row.original, 'H2');
                  }}
                  icon={<Edit3 className="h-3 w-3 shrink-0" />}
                >
                  Sửa H2
                </Button>
              ) : (
                <Badge variant="neutral" title="Kho H2 chỉ được xem">
                  <Lock className="h-3 w-3" />
                  Chỉ xem
                </Badge>
              )}
            </div>
          );
        },
      },
      {
        accessorKey: 'h2_vi_tri',
        header: 'H2 • Vị trí',
        size: 120,
        cell: ({ row }) => renderCellText(row.original.h2_vi_tri, 'max-w-[110px]'),
      },
      {
        accessorKey: 'h2_md',
        header: 'H2 • MĐ',
        size: 105,
        cell: ({ row }) => renderCellText(row.original.h2_md, 'max-w-[95px]'),
      },
      {
        accessorKey: 'h2_phan_loai',
        header: 'H2 • Phân loại',
        size: 125,
        cell: ({ row }) => renderCellText(row.original.h2_phan_loai, 'max-w-[115px]'),
      },
      {
        accessorKey: 'h2_muc_dich',
        header: 'H2 • Mục đích',
        size: 150,
        cell: ({ row }) => renderCellText(row.original.h2_muc_dich, 'max-w-[140px]'),
      },
      {
        accessorKey: 'h2_nguoi_dat',
        header: 'H2 • Người đặt',
        size: 130,
        cell: ({ row }) => renderCellText(row.original.h2_nguoi_dat, 'max-w-[120px]'),
      },
      {
        accessorKey: 'h2_nhom',
        header: 'H2 • Nhóm',
        size: 100,
        cell: ({ row }) => renderCellText(row.original.h2_nhom, 'max-w-[90px]'),
      },
      {
        accessorKey: 'h2_thoi_gian_nhap',
        header: 'H2 • TG nhập',
        size: 145,
        cell: ({ row }) => (
          <span className="wms-tabular text-[11px] text-[#94A3B8]">
            {formatDateTime(row.original.h2_thoi_gian_nhap)}
          </span>
        ),
      },
    ];

    const warehouseOrderedCols =
      selectedWarehouse === 'H2' ? [...h2Cols, ...h1Cols] : [...h1Cols, ...h2Cols];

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
              {row.original.danh_sach_xuong ? ` • Xưởng: ${row.original.danh_sach_xuong}` : ''}
            </p>
          </div>
        ),
      },
      {
        accessorKey: 'dac_diem_ky_thuat',
        header: 'Thông số kỹ thuật',
        size: 280,
        cell: ({ row }) => (
          <div className="min-w-[240px] max-w-[360px] whitespace-pre-wrap break-words leading-snug text-[#CBD5E1]">
            {row.original.dac_diem_ky_thuat || <span className="text-[#475569]">—</span>}
          </div>
        ),
      },
      ...warehouseOrderedCols,
      {
        accessorKey: 'tong_ton_kho',
        header: 'Tổng tồn (H1+H2)',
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
        size: 145,
        cell: ({ row }) => {
          const diff = toNumber(row.original.chenh_lech_min, 0);
          return row.original.is_below_min ? (
            <Badge variant="danger">
              <AlertTriangle className="h-3 w-3" />
              {formatQty(diff)} (Dưới Min)
            </Badge>
          ) : (
            <Badge variant="success">+{formatQty(diff)}</Badge>
          );
        },
      },
      {
        accessorKey: 'suggested_order_qty',
        header: 'SL gợi ý đặt',
        size: 110,
        cell: ({ row }) => {
          const qty = toNumber(row.original.suggested_order_qty, 0);
          return qty > 0 ? (
            <span className="wms-tabular font-bold text-[#EF4444]">{formatQty(qty)}</span>
          ) : (
            <span className="wms-tabular text-[#64748B]">0</span>
          );
        },
      },
      {
        accessorKey: 'updated_at',
        header: 'Ngày cập nhật',
        size: 155,
        cell: ({ row }) => (
          <span className="wms-tabular text-[11px] text-[#CBD5E1]">
            {formatDateTime(row.original.updated_at)}
          </span>
        ),
      },
    ];
  }, [canEditH1, canEditH2, isEngineer, openStockModal, selectedWarehouse]);

  return (
    <div className="space-y-4">
      {/* Page Title */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-xl font-bold text-[#F1F5F9]">
            Tồn kho H1 &amp; H2
          </h1>
          <p className="mt-0.5 text-xs text-[#94A3B8]">
            Theo dõi và cập nhật tồn kho, vị trí, phân loại Kho H1 &amp; Kho H2 cùng định mức Min/Max.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <Badge variant={canEditH1 ? 'info' : 'neutral'}>
            {!canEditH1 && <Lock className="h-3 w-3" />}
            Kho H1: {canEditH1 ? 'Được phép sửa' : 'Chỉ xem'}
          </Badge>
          <Badge variant={canEditH2 ? 'teal' : 'neutral'}>
            {!canEditH2 && <Lock className="h-3 w-3" />}
            Kho H2: {canEditH2 ? 'Được phép sửa' : 'Chỉ xem'}
          </Badge>
        </div>
      </div>

      {/* Engineer Read-Only Notice */}
      {isEngineer && (
        <div className="flex items-start gap-2.5 rounded-xl border border-[#6366F1]/40 bg-[#6366F1]/10 p-3 text-xs text-[#CBD5E1]">
          <Lock className="mt-0.5 h-4 w-4 shrink-0 text-[#818CF8]" />
          <div>
            <span className="font-semibold text-[#F1F5F9]">
              Tài khoản Kỹ sư — Chỉ xem Tồn kho H1 &amp; H2:
            </span>{' '}
            Bạn có thể tra cứu tồn kho &amp; vị trí ở cả hai kho; để yêu cầu mua vật tư kỹ thuật có ngày cần, vui lòng sang màn hình Đơn hàng.
          </div>
        </div>
      )}

      {/* Post-save Below Min Alert Banner */}
      {belowMinBanner && (
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-[#EF4444]/60 bg-[#EF4444]/15 p-4 text-xs text-[#EF4444]">
          <div className="flex items-start gap-2.5">
            <AlertTriangle className="mt-0.5 h-5 w-5 shrink-0" />
            <div>
              <p className="text-sm font-bold">
                CẢNH BÁO DƯỚI NGƯỠNG MIN: {belowMinBanner.ma_vat_tu} ({belowMinBanner.ten_vat_tu})
              </p>
              <p className="mt-1 text-[#F1F5F9]/90">
                Tổng tồn hiện tại (H1+H2):{' '}
                <strong className="wms-tabular text-[#EF4444]">
                  {formatQty(belowMinBanner.tong_ton_kho)} {belowMinBanner.don_vi}
                </strong>{' '}
                &lt; Min:{' '}
                <strong className="wms-tabular text-[#F59E0B]">
                  {formatQty(belowMinBanner.min_qty)}
                </strong>
                {' • '}SL gợi ý cần đặt:{' '}
                <strong className="wms-tabular text-[#10B981]">
                  {formatQty(belowMinBanner.suggested_order_qty)} {belowMinBanner.don_vi}
                </strong>
              </p>
            </div>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            <Button
              size="sm"
              variant="danger"
              onClick={() => openQuickOrder(belowMinBanner)}
              icon={<ShoppingCart className="h-3.5 w-3.5" />}
            >
              Tạo đơn đặt hàng ngay
            </Button>
            <Button size="sm" variant="secondary" onClick={() => navigate('/orders')}>
              Sang Đơn hàng
            </Button>
          </div>
        </div>
      )}

      {/* Filter Bar */}
      <div className="grid gap-3 rounded-xl border border-[#1E2D4A] bg-[#111B2E] p-3.5 md:grid-cols-12">
        <div className="md:col-span-6">
          <form
            onSubmit={(e) => {
              e.preventDefault();
              const trimmed = searchText.trim();
              setDebouncedQ(trimmed);
              setPage(1);
              const next: Record<string, string> = {};
              if (trimmed) next.q = trimmed;
              if (belowMinOnly) next.below_min = 'true';
              setSearchParams(next);
            }}
            className="flex gap-2"
          >
            <Input
              value={searchText}
              onChange={(e) => setSearchText(e.target.value)}
              leftIcon={<Search className="h-3.5 w-3.5" />}
              placeholder="Tìm Mã VT, Tên VT, Thông số kỹ thuật, Vị trí H1/H2..."
            />
            <Button type="submit" size="md">
              Tìm
            </Button>
          </form>
        </div>

        <div className="md:col-span-3">
          <Select
            value={workshopFilter}
            onChange={(e) => {
              setWorkshopFilter(e.target.value);
              setPage(1);
            }}
            options={[
              { value: '', label: 'Xưởng: Tất cả (6)' },
              { value: 'BS', label: 'BS — Xưởng Hàn' },
              { value: 'PS', label: 'PS — Xưởng Sơn' },
              { value: 'ASS', label: 'ASS — Xưởng Lắp ráp' },
              { value: 'QC', label: 'QC — Xưởng Kiểm định' },
              { value: 'ME', label: 'ME — Xưởng Bảo trì' },
              { value: 'ES', label: 'ES — Xưởng Cơ điện' },
            ]}
          />
        </div>

        <div className="flex items-center md:col-span-2">
          <label className="flex cursor-pointer items-center gap-2 rounded-lg border border-[#1E2D4A] bg-[#090F1C] px-3 py-2 text-xs text-[#F1F5F9]">
            <input
              type="checkbox"
              checked={belowMinOnly}
              onChange={(e) => {
                setBelowMinOnly(e.target.checked);
                setPage(1);
              }}
              className="h-3.5 w-3.5 accent-[#EF4444]"
            />
            <span>Chỉ dưới Min</span>
          </label>
        </div>

        <div className="flex items-center justify-end md:col-span-1">
          <Button
            variant="ghost"
            size="sm"
            disabled={loading}
            onClick={() => triggerReload(true)}
            icon={<RefreshCw className={`h-3.5 w-3.5 ${loading ? 'animate-spin text-[#3B82F6]' : ''}`} />}
            title="Làm mới dữ liệu tồn kho"
          />
        </div>
      </div>

      {errorMsg && (
        <div className="rounded-xl border border-[#EF4444]/40 bg-[#EF4444]/10 p-3 text-xs text-[#EF4444]">
          {errorMsg}
        </div>
      )}

      {/* Memoized & Virtualized Inventory Table */}
      <InventoryTableSection
        data={items}
        columns={columns}
        loading={loading}
        density={tableDensity}
        h2First={selectedWarehouse === 'H2'}
        page={page}
        pageSize={pageSize}
        total={total}
        loadDurationMs={loadDurationMs}
        isEngineer={isEngineer}
        canEditH1={canEditH1}
        canEditH2={canEditH2}
        onPageChange={setPage}
        onPageSizeChange={handlePageSizeChange}
        onEditStock={openStockModal}
      />

      {/* Modal cập nhật Tồn kho & Nội dung H1 / H2 */}
      <Modal
        open={Boolean(editTarget)}
        onClose={() => setEditTarget(null)}
        title={
          editTarget ? `Cập nhật Kho ${editTarget.warehouse} — ${editTarget.item.ma_vat_tu}` : ''
        }
        subtitle={editTarget ? editTarget.item.ten_vat_tu : ''}
      >
        {editTarget && (
          <form onSubmit={handleSaveStock} className="space-y-3">
            <div className="grid grid-cols-3 gap-2 rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-3 text-xs">
              <div>
                <p className="text-[10px] text-[#64748B]">Tồn H1 hiện tại</p>
                <p className="wms-tabular font-semibold text-[#3B82F6]">
                  {formatQty(editTarget.item.ton_kho_h1)}
                </p>
              </div>
              <div>
                <p className="text-[10px] text-[#64748B]">Tồn H2 hiện tại</p>
                <p className="wms-tabular font-semibold text-[#14B8A6]">
                  {formatQty(editTarget.item.ton_kho_h2)}
                </p>
              </div>
              <div>
                <p className="text-[10px] text-[#64748B]">Định mức Min</p>
                <p className="wms-tabular font-semibold text-[#F59E0B]">
                  {formatQty(editTarget.item.min_qty)}
                </p>
              </div>
            </div>

            <Input
              label={`Số lượng tồn kho ${editTarget.warehouse} mới (${editTarget.item.don_vi})`}
              type="number"
              step="0.0001"
              min="0"
              value={editQty}
              onChange={(e) => setEditQty(e.target.value)}
              error={stockQtyError ?? undefined}
              required
            />

            <div
              className={
                editTarget.warehouse === 'H2'
                  ? 'grid gap-3 sm:grid-cols-3'
                  : 'grid gap-3 sm:grid-cols-2'
              }
            >
              <Input
                label="Vị trí"
                value={editViTri}
                onChange={(e) => setEditViTri(e.target.value)}
                placeholder="vd: Kệ A2-03"
              />
              {editTarget.warehouse === 'H2' && (
                <Input
                  label="Mục đích (MĐ)"
                  value={editMd}
                  onChange={(e) => setEditMd(e.target.value)}
                  placeholder="vd: MĐ1 / Dự phòng"
                />
              )}
              <Input
                label="Phân loại"
                value={editPhanLoai}
                onChange={(e) => setEditPhanLoai(e.target.value)}
                placeholder="vd: Tiêu hao / Linh kiện"
              />
            </div>

            {/* Auto-synced fields read-only preview */}
            <div className="rounded-lg border border-[#3B82F6]/30 bg-[#090F1C] p-3 text-xs">
              <div className="mb-2 flex items-start gap-2 text-[11px] text-[#94A3B8]">
                <Info className="mt-0.5 h-3.5 w-3.5 shrink-0 text-[#3B82F6]" />
                <span>
                  Các cột <strong className="text-[#F1F5F9]">Mục đích, Người đặt, Nhóm, Thời gian nhập</strong>{' '}
                  <strong className="text-[#3B82F6]">tự đồng bộ từ đơn hàng khi đã nhận hàng</strong>.
                </span>
              </div>
              <div className="grid grid-cols-2 gap-2 text-[11px]">
                <div>
                  <span className="text-[#64748B]">Mục đích:</span>{' '}
                  <span className="text-[#CBD5E1]">
                    {(editTarget.warehouse === 'H1'
                      ? editTarget.item.h1_muc_dich
                      : editTarget.item.h2_muc_dich) || '—'}
                  </span>
                </div>
                <div>
                  <span className="text-[#64748B]">Người đặt:</span>{' '}
                  <span className="text-[#CBD5E1]">
                    {(editTarget.warehouse === 'H1'
                      ? editTarget.item.h1_nguoi_dat
                      : editTarget.item.h2_nguoi_dat) || '—'}
                  </span>
                </div>
                <div>
                  <span className="text-[#64748B]">Nhóm:</span>{' '}
                  <span className="text-[#CBD5E1]">
                    {(editTarget.warehouse === 'H1'
                      ? editTarget.item.h1_nhom
                      : editTarget.item.h2_nhom) || '—'}
                  </span>
                </div>
                <div>
                  <span className="text-[#64748B]">Thời gian nhập:</span>{' '}
                  <span className="wms-tabular text-[#CBD5E1]">
                    {formatDateTime(
                      editTarget.warehouse === 'H1'
                        ? editTarget.item.h1_thoi_gian_nhap
                        : editTarget.item.h2_thoi_gian_nhap,
                    )}
                  </span>
                </div>
              </div>
            </div>

            <Input
              label="Lý do cập nhật"
              value={editReason}
              onChange={(e) => setEditReason(e.target.value)}
              placeholder="vd: Kiểm kê thực tế định kỳ & cập nhật vị trí kệ"
            />

            <div className="flex justify-end gap-2 pt-2">
              <Button variant="secondary" onClick={() => setEditTarget(null)}>
                Hủy
              </Button>
              <Button type="submit" loading={savingStock} disabled={Boolean(stockQtyError)}>
                Lưu Kho {editTarget.warehouse}
              </Button>
            </div>
          </form>
        )}
      </Modal>

      {/* Modal Tạo đơn đặt hàng ngay từ banner dưới Min */}
      <Modal
        open={showQuickOrderModal && Boolean(belowMinBanner)}
        onClose={() => setShowQuickOrderModal(false)}
        title="Tạo đơn bổ sung dưới Min"
        subtitle={
          belowMinBanner
            ? `Vật tư ${belowMinBanner.ma_vat_tu} — ${belowMinBanner.ten_vat_tu}`
            : ''
        }
      >
        <form onSubmit={handleCreateQuickOrder} className="space-y-3">
          <div className="grid grid-cols-3 gap-3">
            <Select
              label="Kho yêu cầu"
              value={orderWh}
              onChange={(e) => setOrderWh(e.target.value as WarehouseCode)}
              options={[
                { value: 'H1', label: 'Kho 1 (H1)' },
                { value: 'H2', label: 'Kho 2 (H2)' },
              ]}
            />
            <Input
              label="Số lượng cần đặt"
              type="number"
              step="0.0001"
              min="0.0001"
              value={orderQty}
              onChange={(e) => setOrderQty(e.target.value)}
              required
            />
            <Select
              label="Mức ưu tiên"
              value={String(orderPriority)}
              onChange={(e) => setOrderPriority(Number(e.target.value) as PriorityLevel)}
              options={[
                { value: '1', label: '1 — Khẩn cấp' },
                { value: '2', label: '2 — Bình thường' },
                { value: '3', label: '3 — Thấp' },
              ]}
            />
          </div>
          <Input
            label="Người đặt"
            value={user?.full_name || user?.username || ''}
            disabled
          />
          <Input
            label="Mục đích sử dụng"
            value={orderPurpose}
            onChange={(e) => setOrderPurpose(e.target.value)}
            placeholder="Nhập mục đích sử dụng..."
          />
          <Input
            label="Xưởng yêu cầu"
            value={orderWorkshop}
            onChange={(e) => setOrderWorkshop(e.target.value)}
            placeholder="vd: BS, PS, ASS, QC, ME..."
          />
          <div className="flex justify-end gap-2 pt-2">
            <Button variant="secondary" onClick={() => setShowQuickOrderModal(false)}>
              Hủy
            </Button>
            <Button
              type="submit"
              loading={creatingOrder}
              icon={<ShoppingCart className="h-3.5 w-3.5" />}
            >
              Xác nhận tạo đơn
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
}
