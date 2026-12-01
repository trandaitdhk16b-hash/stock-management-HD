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
  ExternalLink,
  Factory,
  Gauge,
  Info,
  PackagePlus,
  RefreshCw,
  Save,
  Search,
  ShoppingCart,
} from 'lucide-react';
import { wmsApi } from '../api/wmsApi';
import { Badge } from '../components/ui/Badge';
import { HorizontalScrollBar } from '../components/ui/HorizontalScrollBar';
import { Button } from '../components/ui/Button';
import { CodeCell } from '../components/ui/CodeCell';
import { Drawer } from '../components/ui/Drawer';
import { Input, Select } from '../components/ui/Input';
import { Modal } from '../components/ui/Modal';
import { useToast } from '../components/ui/Toast';
import { useAuth } from '../contexts/AuthContext';
import type {
  MaterialDetailDto,
  OrderDto,
  SparePartOverviewDto,
  TableDensity,
} from '../types/wms';
import { formatDateTime, formatQty, toNumber } from '../utils/format';
import {
  formatOrderDate,
  orderStatusClassName,
  orderStatusLabel,
  orderStatusVariant,
  orderTypeLabel,
  orderTypeVariant,
  priorityLabel,
  priorityVariant,
} from './OrdersPage';

export type CatalogPageMode = 'catalog' | 'search' | 'locations';

interface MaterialsCatalogPageProps {
  mode: CatalogPageMode;
}

const DEFAULT_WORKSHOPS = [
  { code: 'BS', name: 'Xưởng Hàn (BS)' },
  { code: 'PS', name: 'Xưởng Sơn (PS)' },
  { code: 'ASS', name: 'Xưởng Lắp ráp (ASS)' },
  { code: 'QC', name: 'Xưởng Kiểm định (QC)' },
  { code: 'ME', name: 'Xưởng Bảo trì (ME)' },
  { code: 'ES', name: 'Xưởng Cơ điện (ES)' },
];

const formatWorkshopCodeLabel = (code: string) => code;

const PAGE_SIZE_OPTIONS = [
  { value: '25', label: '25 dòng / trang' },
  { value: '50', label: '50 dòng / trang' },
  { value: '100', label: '100 dòng / trang' },
  { value: '150', label: '150 dòng / trang' },
  { value: '200', label: '200 dòng / trang' },
];

const MODE_META: Record<CatalogPageMode, { title: string; subtitle: string }> = {
  catalog: {
    title: 'Danh mục vật tư & Phân bổ xưởng',
    subtitle:
      'Quản lý thông tin vật tư, phân bổ 6 xưởng (BS, PS, ASS, QC, ME, ES), định mức Min/Max và tồn kho H1 & H2.',
  },
  search: {
    title: 'Tra cứu vật tư tổng hợp',
    subtitle:
      'Tra cứu nhanh theo Mã vật tư, Tên vật tư, Thông số kỹ thuật, Vị trí H1/H2, Xưởng sử dụng và trạng thái dưới Min.',
  },
  locations: {
    title: 'Phân bổ xưởng & Vị trí sử dụng vật tư',
    subtitle:
      'Theo dõi danh sách 6 xưởng (BS, PS, ASS, QC, ME, ES), thiết bị sử dụng và tổng SL thực tế trên từng vật tư.',
  },
};

interface WorkshopDraftRow {
  workshop_code: string;
  workshop_name: string;
  thiet_bi_su_dung_qty: string;
  sl_thuc_te_qty: string;
}

type DetailTab = 'general' | 'workshops' | 'minmax' | 'orders';

function isAbortError(err: unknown): boolean {
  return err instanceof DOMException && err.name === 'AbortError';
}

/* ==================== MEMOIZED TABLE ROW & MOBILE CARD ==================== */

interface CatalogDesktopRowProps {
  row: Row<SparePartOverviewDto>;
  cellPad: string;
  virtualIndex: number;
  measureElement: (node: HTMLTableRowElement | null) => void;
  onRowClick: (item: SparePartOverviewDto) => void;
}

const CatalogDesktopRow = memo(function CatalogDesktopRow({
  row,
  cellPad,
  virtualIndex,
  measureElement,
  onRowClick,
}: CatalogDesktopRowProps) {
  return (
    <tr
      data-index={virtualIndex}
      ref={measureElement}
      onClick={() => onRowClick(row.original)}
      className="cursor-pointer transition-colors hover:bg-[#16223A]"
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

interface CatalogMobileCardProps {
  item: SparePartOverviewDto;
  h2First: boolean;
  onRowClick: (item: SparePartOverviewDto) => void;
}

const CatalogMobileCard = memo(function CatalogMobileCard({
  item,
  h2First,
  onRowClick,
}: CatalogMobileCardProps) {
  const h1StockBox = (
    <div key="h1">
      <span className="text-[#64748B]">H1</span>
      <p className="wms-tabular font-semibold text-[#3B82F6]">{formatQty(item.ton_kho_h1)}</p>
    </div>
  );
  const h2StockBox = (
    <div key="h2">
      <span className="text-[#64748B]">H2</span>
      <p className="wms-tabular font-semibold text-[#14B8A6]">{formatQty(item.ton_kho_h2)}</p>
    </div>
  );
  return (
    <div
      onClick={() => onRowClick(item)}
      className="cursor-pointer space-y-2 p-3.5 active:bg-[#16223A]"
    >
      <div className="flex items-start justify-between gap-2">
        <CodeCell rawCode={item.ma_vat_tu} />
        {item.is_below_min ? (
          <Badge variant="danger">Dưới Min ({formatQty(item.chenh_lech_min)})</Badge>
        ) : (
          <Badge variant="success">Đủ tồn</Badge>
        )}
      </div>
      <p className="whitespace-pre-wrap break-words text-xs font-semibold text-[#F1F5F9]">
        {item.ten_vat_tu}
      </p>
      {item.dac_diem_ky_thuat && (
        <p className="whitespace-pre-wrap break-words text-[11px] leading-snug text-[#CBD5E1]">
          <span className="text-[#64748B]">TSKT:</span> {item.dac_diem_ky_thuat}
        </p>
      )}
      <p className="text-[11px] text-[#94A3B8]">
        ĐVT: {item.don_vi} • Xưởng ({item.so_xuong_su_dung}): {item.danh_sach_xuong || '—'}
      </p>
      <div className="grid grid-cols-4 gap-1.5 rounded-lg bg-[#090F1C] p-2 text-[11px]">
        {h2First ? (
          <>
            {h2StockBox}
            {h1StockBox}
          </>
        ) : (
          <>
            {h1StockBox}
            {h2StockBox}
          </>
        )}
        <div>
          <span className="text-[#64748B]">Min/Max</span>
          <p className="wms-tabular text-[#F59E0B]">
            {formatQty(item.min_qty)}/{formatQty(item.max_qty)}
          </p>
        </div>
        <div>
          <span className="text-[#64748B]">Gợi ý đặt</span>
          <p className="wms-tabular font-bold text-[#EF4444]">
            {formatQty(item.suggested_order_qty)}
          </p>
        </div>
      </div>
    </div>
  );
});

interface CatalogTableSectionProps {
  data: SparePartOverviewDto[];
  columns: ColumnDef<SparePartOverviewDto, unknown>[];
  loading: boolean;
  density: TableDensity;
  h2First: boolean;
  page: number;
  pageSize: number;
  total: number;
  loadDurationMs: number | null;
  onPageChange: (nextPage: number) => void;
  onPageSizeChange: (nextSize: number) => void;
  onRowClick: (row: SparePartOverviewDto) => void;
}

const CatalogTableSection = memo(function CatalogTableSection({
  data,
  columns,
  loading,
  density,
  h2First,
  page,
  pageSize,
  total,
  loadDurationMs,
  onPageChange,
  onPageSizeChange,
  onRowClick,
}: CatalogTableSectionProps) {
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
                  Đang tải dữ liệu danh mục vật tư...
                </td>
              </tr>
            ) : rows.length === 0 ? (
              <tr>
                <td colSpan={columns.length} className="px-4 py-12 text-center text-sm text-[#94A3B8]">
                  Không có vật tư nào khớp bộ lọc hiện tại.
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
                    <CatalogDesktopRow
                      key={row.id}
                      row={row}
                      cellPad={cellPad}
                      virtualIndex={virtualRow.index}
                      measureElement={rowVirtualizer.measureElement}
                      onRowClick={onRowClick}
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
      <HorizontalScrollBar scrollContainerRef={tableContainerRef} label="Trượt ngang xem phân bổ xưởng & tồn kho" />

      {/* Mobile Card View (<768px) */}
      <div className="divide-y divide-[#1E2D4A] md:hidden">
        {loading && data.length === 0 ? (
          <div className="p-6 text-center text-sm text-[#94A3B8]">Đang tải dữ liệu...</div>
        ) : data.length === 0 ? (
          <div className="p-6 text-center text-sm text-[#94A3B8]">
            Không có vật tư nào khớp bộ lọc hiện tại.
          </div>
        ) : (
          data.map((item) => (
            <CatalogMobileCard
              key={item.ma_vat_tu}
              item={item}
              h2First={h2First}
              onRowClick={onRowClick}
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

export function MaterialsCatalogPage({ mode }: MaterialsCatalogPageProps) {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const {
    tableDensity,
    isManagerOrAdmin,
    selectedWarehouse,
    globalRefreshNonce,
    refreshDashboardSummary,
  } = useAuth();
  const { pushToast } = useToast();

  const initialQ = searchParams.get('q') ?? '';
  const initialWorkshop = searchParams.get('workshop') ?? '';
  const initialBelowMin = searchParams.get('below_min') === 'true';

  const [searchText, setSearchText] = useState(initialQ);
  const [debouncedQ, setDebouncedQ] = useState(initialQ);
  const [workshopFilter, setWorkshopFilter] = useState(initialWorkshop);
  const [belowMinOnly, setBelowMinOnly] = useState(initialBelowMin);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(50);
  const [reloadNonce, setReloadNonce] = useState(0);

  const [items, setItems] = useState<SparePartOverviewDto[]>([]);
  const [total, setTotal] = useState(0);
  const [loadDurationMs, setLoadDurationMs] = useState<number | null>(null);
  const [loading, setLoading] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  // Create Material Modal
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [creating, setCreating] = useState(false);
  const [newMaVatTu, setNewMaVatTu] = useState('');
  const [newStt, setNewStt] = useState('');
  const [newTenVatTu, setNewTenVatTu] = useState('');
  const [newDacDiem, setNewDacDiem] = useState('');
  const [newNhaSx, setNewNhaSx] = useState('');
  const [newDonVi, setNewDonVi] = useState('Cái');
  const [newTongThietBi, setNewTongThietBi] = useState('');
  const [newMinQty, setNewMinQty] = useState('0');
  const [newMaxQty, setNewMaxQty] = useState('0');

  // Detail Drawer (4 Tabs)
  const [drawerCode, setDrawerCode] = useState<string | null>(null);
  const [detail, setDetail] = useState<MaterialDetailDto | null>(null);
  const [recentOrders, setRecentOrders] = useState<OrderDto[]>([]);
  const [loadingDetail, setLoadingDetail] = useState(false);
  const [detailTab, setDetailTab] = useState<DetailTab>('general');
  const [savingDetail, setSavingDetail] = useState(false);

  // Tab 1: General Info draft
  const [editTenVatTu, setEditTenVatTu] = useState('');
  const [editDacDiem, setEditDacDiem] = useState('');
  const [editNhaSx, setEditNhaSx] = useState('');
  const [editDonVi, setEditDonVi] = useState('');
  const [editTongThietBi, setEditTongThietBi] = useState('');
  const [editGeneralReason, setEditGeneralReason] = useState('');

  // Tab 2: 5 Workshops draft
  const [workshopDrafts, setWorkshopDrafts] = useState<WorkshopDraftRow[]>([]);

  // Tab 3: Min/Max draft
  const [editMinQty, setEditMinQty] = useState('0');
  const [editMaxQty, setEditMaxQty] = useState('0');
  const [editMinMaxReason, setEditMinMaxReason] = useState('');

  // Sync URL query params (when navigating from Dashboard KPIs or Workshop cards)
  useEffect(() => {
    const pQ = searchParams.get('q') ?? '';
    const pWs = searchParams.get('workshop') ?? '';
    const pBm = searchParams.get('below_min') === 'true';
    setSearchText(pQ);
    setDebouncedQ(pQ);
    setWorkshopFilter(pWs);
    setBelowMinOnly(pBm);
    setPage(1);
  }, [searchParams]);

  // Debounce searchText 250ms (prevents firing API on every keystroke)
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

  // Fetch Overview with AbortController + timing
  useEffect(() => {
    const controller = new AbortController();
    let active = true;

    const fetchOverview = async () => {
      setLoading(true);
      setErrorMsg(null);
      const startedAt = performance.now();
      try {
        const res = await wmsApi.getOverview(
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
        setItems(res.items);
        setTotal(res.total);
        setLoadDurationMs(Math.max(1, Math.round(performance.now() - startedAt)));
      } catch (err) {
        if (!active || controller.signal.aborted || isAbortError(err)) return;
        setErrorMsg(err instanceof Error ? err.message : 'Lỗi tải danh mục vật tư. Vui lòng thử lại.');
        setItems([]);
        setTotal(0);
      } finally {
        if (active && !controller.signal.aborted) {
          setLoading(false);
        }
      }
    };

    void fetchOverview();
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
        pushToast('info', 'Đã làm mới danh mục vật tư');
      }
    },
    [pushToast, refreshDashboardSummary],
  );

  const handlePageSizeChange = useCallback((nextSize: number) => {
    setPageSize(nextSize);
    setPage(1);
  }, []);

  const populateDetailDrafts = useCallback((d: MaterialDetailDto) => {
    setEditTenVatTu(d.ten_vat_tu ?? '');
    setEditDacDiem(d.dac_diem_ky_thuat ?? '');
    setEditNhaSx(d.nha_san_xuat ?? '');
    setEditDonVi(d.don_vi ?? '');
    setEditTongThietBi(d.tong_thiet_bi_su_dung ?? '');
    setEditGeneralReason('');

    const byCode = new Map(d.workshops.map((w) => [w.workshop_code.toUpperCase(), w]));
    const rows: WorkshopDraftRow[] = DEFAULT_WORKSHOPS.map((ws) => {
      const found = byCode.get(ws.code);
      return {
        workshop_code: ws.code,
        workshop_name: found?.workshop_name || ws.name,
        thiet_bi_su_dung_qty: String(toNumber(found?.thiet_bi_su_dung_qty, 0)),
        sl_thuc_te_qty: String(toNumber(found?.sl_thuc_te_qty, 0)),
      };
    });
    d.workshops.forEach((w) => {
      const code = w.workshop_code.toUpperCase();
      if (!DEFAULT_WORKSHOPS.some((dw) => dw.code === code)) {
        rows.push({
          workshop_code: w.workshop_code,
          workshop_name: w.workshop_name || w.workshop_code,
          thiet_bi_su_dung_qty: String(toNumber(w.thiet_bi_su_dung_qty, 0)),
          sl_thuc_te_qty: String(toNumber(w.sl_thuc_te_qty, 0)),
        });
      }
    });
    setWorkshopDrafts(rows);

    setEditMinQty(String(toNumber(d.min_qty, 0)));
    setEditMaxQty(String(toNumber(d.max_qty, 0)));
    setEditMinMaxReason('');
  }, []);

  const openMaterialDrawer = useCallback(
    async (row: SparePartOverviewDto) => {
      setDrawerCode(row.ma_vat_tu);
      setDetailTab('general');
      setRecentOrders([]);
      setLoadingDetail(true);
      try {
        const d = await wmsApi.getMaterialDetail(row.ma_vat_tu);
        setDetail(d);
        populateDetailDrafts(d);
        const embeddedOrders = (d as MaterialDetailDto & { recent_orders?: OrderDto[] })
          .recent_orders;
        if (Array.isArray(embeddedOrders)) {
          setRecentOrders(embeddedOrders);
        } else {
          try {
            const ordersRes = await wmsApi.getOrders({
              q: row.ma_vat_tu,
              page: 1,
              page_size: 15,
            });
            setRecentOrders(ordersRes.items.filter((o) => o.ma_vat_tu === row.ma_vat_tu));
          } catch {
            setRecentOrders([]);
          }
        }
      } catch (err) {
        pushToast(
          'error',
          `Không tải được chi tiết vật tư ${row.ma_vat_tu}`,
          err instanceof Error ? err.message : undefined,
        );
        const fallback: MaterialDetailDto = {
          ma_vat_tu: row.ma_vat_tu,
          stt: row.stt,
          ten_vat_tu: row.ten_vat_tu,
          dac_diem_ky_thuat: row.dac_diem_ky_thuat,
          nha_san_xuat: row.nha_san_xuat,
          don_vi: row.don_vi,
          tong_thiet_bi_su_dung: row.tong_thiet_bi_su_dung,
          min_qty: row.min_qty,
          max_qty: row.max_qty,
          ton_kho_h1: row.ton_kho_h1,
          ton_kho_h2: row.ton_kho_h2,
          tong_ton_kho: row.tong_ton_kho,
          chenh_lech_min: row.chenh_lech_min,
          is_below_min: row.is_below_min,
          suggested_order_qty: row.suggested_order_qty,
          workshops: [
            { workshop_code: 'BS', thiet_bi_su_dung_qty: row.thiet_bi_bs, sl_thuc_te_qty: row.thuc_te_bs },
            { workshop_code: 'PS', thiet_bi_su_dung_qty: row.thiet_bi_ps, sl_thuc_te_qty: row.thuc_te_ps },
            { workshop_code: 'ASS', thiet_bi_su_dung_qty: row.thiet_bi_ass, sl_thuc_te_qty: row.thuc_te_ass },
            { workshop_code: 'QC', thiet_bi_su_dung_qty: row.thiet_bi_qc, sl_thuc_te_qty: row.thuc_te_qc },
            { workshop_code: 'ME', thiet_bi_su_dung_qty: row.thiet_bi_me, sl_thuc_te_qty: row.thuc_te_me },
            { workshop_code: 'ES', thiet_bi_su_dung_qty: row.thiet_bi_es ?? 0, sl_thuc_te_qty: row.thuc_te_es ?? 0 },
          ],
        };
        setDetail(fallback);
        populateDetailDrafts(fallback);
      } finally {
        setLoadingDetail(false);
      }
    },
    [populateDetailDrafts, pushToast],
  );

  const handleRowClick = useCallback(
    (row: SparePartOverviewDto) => {
      void openMaterialDrawer(row);
    },
    [openMaterialDrawer],
  );

  // Create Material validation & submit (strictly distinguish empty vs explicit 0)
  const createMinNum = Number(newMinQty);
  const createMaxNum = Number(newMaxQty);
  const createMinMaxError =
    newMinQty.trim() === '' || newMaxQty.trim() === ''
      ? 'Bắt buộc nhập định mức Min và Max (nếu đặt bằng 0, vui lòng điền rõ số 0).'
      : !Number.isFinite(createMinNum) || createMinNum < 0
        ? 'Min phải >= 0.'
        : !Number.isFinite(createMaxNum) || createMaxNum < createMinNum
          ? 'Max phải >= Min.'
          : null;

  const handleCreateMaterial = async (e: FormEvent) => {
    e.preventDefault();
    if (createMinMaxError) return;
    setCreating(true);
    try {
      await wmsApi.createMaterial({
        ma_vat_tu: newMaVatTu.trim(),
        stt: newStt.trim() ? Number(newStt) : null,
        ten_vat_tu: newTenVatTu.trim(),
        dac_diem_ky_thuat: newDacDiem.trim() || null,
        nha_san_xuat: newNhaSx.trim() || null,
        don_vi: newDonVi.trim(),
        tong_thiet_bi_su_dung: newTongThietBi.trim() || null,
        min_qty: createMinNum,
        max_qty: createMaxNum,
      });
      pushToast('success', `Đã thêm vật tư mới ${newMaVatTu.trim()}`);
      setShowCreateModal(false);
      setNewMaVatTu('');
      setNewStt('');
      setNewTenVatTu('');
      setNewDacDiem('');
      setNewNhaSx('');
      setNewDonVi('Cái');
      setNewTongThietBi('');
      setNewMinQty('0');
      setNewMaxQty('0');
      triggerReload();
      await refreshDashboardSummary();
    } catch (err) {
      pushToast(
        'error',
        'Không thể thêm vật tư mới',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setCreating(false);
    }
  };

  // Tab 1 Save: PATCH /api/v1/materials/{ma_vat_tu}
  const handleSaveGeneral = async (e: FormEvent) => {
    e.preventDefault();
    if (!drawerCode) return;
    setSavingDetail(true);
    try {
      const updated = await wmsApi.updateMaterial(drawerCode, {
        ten_vat_tu: editTenVatTu.trim(),
        dac_diem_ky_thuat: editDacDiem.trim() || null,
        nha_san_xuat: editNhaSx.trim() || null,
        don_vi: editDonVi.trim(),
        tong_thiet_bi_su_dung: editTongThietBi.trim() || null,
        reason: editGeneralReason.trim() || undefined,
      });
      setDetail(updated);
      populateDetailDrafts(updated);
      pushToast('success', `Đã cập nhật thông tin chung ${drawerCode}`);
      triggerReload();
    } catch (err) {
      pushToast(
        'error',
        'Lưu thông tin chung thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setSavingDetail(false);
    }
  };

  // Tab 2 Live Validation: sl_thuc_te_qty <= thiet_bi_su_dung_qty
  const workshopErrors = useMemo(() => {
    const map: Record<string, string> = {};
    for (const row of workshopDrafts) {
      const alloc = Number(row.thiet_bi_su_dung_qty);
      const actual = Number(row.sl_thuc_te_qty);
      if (!Number.isFinite(alloc) || alloc < 0) {
        map[row.workshop_code] = 'Thiết bị sử dụng phải >= 0';
      } else if (!Number.isFinite(actual) || actual < 0) {
        map[row.workshop_code] = 'SL thực tế phải >= 0';
      } else if (actual > alloc) {
        map[row.workshop_code] =
          `Lỗi ràng buộc: SL thực tế (${actual}) vượt quá Thiết bị sử dụng (${alloc})!`;
      }
    }
    return map;
  }, [workshopDrafts]);

  const hasWorkshopErrors = Object.keys(workshopErrors).length > 0;

  const handleSaveWorkshops = async (e: FormEvent) => {
    e.preventDefault();
    if (!drawerCode || hasWorkshopErrors) return;
    setSavingDetail(true);
    try {
      const refreshed = await wmsApi.updateMaterialWorkshops(
        drawerCode,
        workshopDrafts.map((w) => ({
          workshop_code: w.workshop_code,
          thiet_bi_su_dung_qty: Number(w.thiet_bi_su_dung_qty),
          sl_thuc_te_qty: Number(w.sl_thuc_te_qty),
        })),
      );
      pushToast('success', `Đã lưu phân bổ xưởng cho ${drawerCode}`);
      setDetail(refreshed);
      populateDetailDrafts(refreshed);
      triggerReload();
      await refreshDashboardSummary();
    } catch (err) {
      pushToast(
        'error',
        'Lưu phân bổ xưởng thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setSavingDetail(false);
    }
  };

  // Tab 3 Live Validation: max_qty >= min_qty >= 0
  const editMinNum = Number(editMinQty);
  const editMaxNum = Number(editMaxQty);
  const minMaxError =
    !Number.isFinite(editMinNum) || editMinNum < 0
      ? 'Định mức Min phải >= 0.'
      : !Number.isFinite(editMaxNum) || editMaxNum < editMinNum
        ? `Định mức Max (${editMaxQty}) phải >= Min (${editMinQty}).`
        : null;

  const handleSaveMinMax = async (e: FormEvent) => {
    e.preventDefault();
    if (!drawerCode || minMaxError) return;
    setSavingDetail(true);
    try {
      await wmsApi.updateMaterialMinMax(drawerCode, {
        min_qty: editMinNum,
        max_qty: editMaxNum,
        reason: editMinMaxReason.trim() || undefined,
      });
      pushToast('success', `Đã cập nhật Min/Max cho ${drawerCode}`);
      const refreshed = await wmsApi.getMaterialDetail(drawerCode);
      setDetail(refreshed);
      populateDetailDrafts(refreshed);
      triggerReload();
      await refreshDashboardSummary();
    } catch (err) {
      pushToast(
        'error',
        'Cập nhật định mức Min/Max thất bại',
        err instanceof Error ? err.message : undefined,
      );
    } finally {
      setSavingDetail(false);
    }
  };

  const columns = useMemo<ColumnDef<SparePartOverviewDto, unknown>[]>(() => {
    const h1StockCol: ColumnDef<SparePartOverviewDto, unknown> = {
      accessorKey: 'ton_kho_h1',
      header: 'Tồn H1',
      size: 90,
      cell: ({ row }) => (
        <span className="wms-tabular font-semibold text-[#3B82F6]">
          {formatQty(row.original.ton_kho_h1)}
        </span>
      ),
    };
    const h2StockCol: ColumnDef<SparePartOverviewDto, unknown> = {
      accessorKey: 'ton_kho_h2',
      header: 'Tồn H2',
      size: 90,
      cell: ({ row }) => (
        <span className="wms-tabular font-semibold text-[#14B8A6]">
          {formatQty(row.original.ton_kho_h2)}
        </span>
      ),
    };
    const stockOrderCols =
      selectedWarehouse === 'H2' ? [h2StockCol, h1StockCol] : [h1StockCol, h2StockCol];

    return [
      {
        accessorKey: 'ma_vat_tu',
        header: 'Mã vật tư',
        size: 170,
        cell: ({ row }) => (
          <div className="flex items-center gap-1.5">
            {row.original.stt != null && (
              <span className="wms-tabular text-[10px] text-[#64748B]">#{row.original.stt}</span>
            )}
            <CodeCell rawCode={row.original.ma_vat_tu} />
          </div>
        ),
      },
      {
        accessorKey: 'ten_vat_tu',
        header: 'Tên vật tư',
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
        size: 290,
        cell: ({ row }) => (
          <div className="min-w-[240px] max-w-[380px] whitespace-pre-wrap break-words leading-snug text-[#CBD5E1]">
            {row.original.dac_diem_ky_thuat || <span className="text-[#475569]">—</span>}
          </div>
        ),
      },
      {
        accessorKey: 'nha_san_xuat',
        header: 'Nhà SX',
        size: 120,
        cell: ({ row }) => (
          <span className="whitespace-pre-wrap break-words text-[#94A3B8]">
            {row.original.nha_san_xuat || '—'}
          </span>
        ),
      },
      {
        accessorKey: 'don_vi',
        header: 'Đơn vị',
        size: 75,
        cell: ({ row }) => <span className="text-[#F1F5F9]">{row.original.don_vi}</span>,
      },
      {
        accessorKey: 'tong_thiet_bi_su_dung',
        header: 'Tổng TB sử dụng',
        size: 185,
        cell: ({ row }) => (
          <div className="min-w-[140px] max-w-[240px] whitespace-pre-wrap break-words leading-snug text-[#94A3B8]">
            {row.original.tong_thiet_bi_su_dung || '—'}
          </div>
        ),
      },
      {
        accessorKey: 'thiet_bi_bs',
        header: 'TB BS',
        size: 70,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#94A3B8]">{formatQty(row.original.thiet_bi_bs)}</span>
        ),
      },
      {
        accessorKey: 'thiet_bi_ps',
        header: 'TB PS',
        size: 70,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#94A3B8]">{formatQty(row.original.thiet_bi_ps)}</span>
        ),
      },
      {
        accessorKey: 'thiet_bi_ass',
        header: 'TB ASS',
        size: 70,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#94A3B8]">{formatQty(row.original.thiet_bi_ass)}</span>
        ),
      },
      {
        accessorKey: 'thiet_bi_qc',
        header: 'TB QC',
        size: 70,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#94A3B8]">{formatQty(row.original.thiet_bi_qc)}</span>
        ),
      },
      {
        accessorKey: 'thiet_bi_me',
        header: 'TB ME',
        size: 70,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#94A3B8]">{formatQty(row.original.thiet_bi_me)}</span>
        ),
      },
      {
        accessorKey: 'thiet_bi_es',
        header: 'TB ES',
        size: 70,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#94A3B8]">
            {formatQty(row.original.thiet_bi_es ?? 0)}
          </span>
        ),
      },
      {
        accessorKey: 'so_xuong_su_dung',
        header: 'Xưởng sử dụng',
        size: 145,
        cell: ({ row }) => (
          <div className="flex items-center gap-1.5">
            <Badge variant="info">{row.original.so_xuong_su_dung}</Badge>
            <span className="font-mono text-[11px] text-[#94A3B8]">
              {row.original.danh_sach_xuong || '—'}
            </span>
          </div>
        ),
      },
      {
        accessorKey: 'thuc_te_bs',
        header: 'TT BS',
        size: 70,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#14B8A6]">{formatQty(row.original.thuc_te_bs)}</span>
        ),
      },
      {
        accessorKey: 'thuc_te_ps',
        header: 'TT PS',
        size: 70,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#14B8A6]">{formatQty(row.original.thuc_te_ps)}</span>
        ),
      },
      {
        accessorKey: 'thuc_te_ass',
        header: 'TT ASS',
        size: 70,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#14B8A6]">{formatQty(row.original.thuc_te_ass)}</span>
        ),
      },
      {
        accessorKey: 'thuc_te_qc',
        header: 'TT QC',
        size: 70,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#14B8A6]">{formatQty(row.original.thuc_te_qc)}</span>
        ),
      },
      {
        accessorKey: 'thuc_te_me',
        header: 'TT ME',
        size: 70,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#14B8A6]">{formatQty(row.original.thuc_te_me)}</span>
        ),
      },
      {
        accessorKey: 'thuc_te_es',
        header: 'TT ES',
        size: 70,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#14B8A6]">
            {formatQty(row.original.thuc_te_es ?? 0)}
          </span>
        ),
      },
      {
        accessorKey: 'tong_sl_thuc_te',
        header: 'Tổng SL thực tế',
        size: 115,
        cell: ({ row }) => (
          <span className="wms-tabular font-semibold text-[#14B8A6]">
            {formatQty(row.original.tong_sl_thuc_te)}
          </span>
        ),
      },
      {
        accessorKey: 'min_qty',
        header: 'Min',
        size: 80,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#F59E0B]">{formatQty(row.original.min_qty)}</span>
        ),
      },
      {
        accessorKey: 'max_qty',
        header: 'Max',
        size: 80,
        cell: ({ row }) => (
          <span className="wms-tabular text-[#94A3B8]">{formatQty(row.original.max_qty)}</span>
        ),
      },
      ...stockOrderCols,
      {
        accessorKey: 'tong_ton_kho',
        header: 'Tổng tồn',
        size: 95,
        cell: ({ row }) => (
          <span className="wms-tabular font-bold text-[#F1F5F9]">
            {formatQty(row.original.tong_ton_kho)}
          </span>
        ),
      },
      {
        accessorKey: 'chenh_lech_min',
        header: 'Chênh lệch Min',
        size: 135,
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
        id: 'warehouse_scope',
        header: 'Kho quản lý',
        size: 110,
        enableSorting: false,
        cell: ({ row }) => {
          const h1 = Boolean(row.original.has_h1_scope);
          const h2 = Boolean(row.original.has_h2_scope);
          if (h1 && h2) return <Badge variant="purple">H1 &amp; H2</Badge>;
          if (h1) return <Badge variant="info">Kho H1</Badge>;
          if (h2) return <Badge variant="teal">Kho H2</Badge>;
          return <Badge variant="neutral">Chưa gán kho</Badge>;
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
  }, [selectedWarehouse]);

  const meta = MODE_META[mode];

  return (
    <div className="space-y-4">
      {/* Header */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-xl font-bold text-[#F1F5F9]">{meta.title}</h1>
          <p className="mt-0.5 text-xs text-[#94A3B8]">{meta.subtitle}</p>
        </div>

        {isManagerOrAdmin && (
          <Button
            size="sm"
            onClick={() => setShowCreateModal(true)}
            icon={<PackagePlus className="h-3.5 w-3.5" />}
          >
            Thêm vật tư mới
          </Button>
        )}
      </div>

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
              if (workshopFilter) next.workshop = workshopFilter;
              if (belowMinOnly) next.below_min = 'true';
              setSearchParams(next);
            }}
            className="flex gap-2"
          >
            <Input
              value={searchText}
              onChange={(e) => setSearchText(e.target.value)}
              leftIcon={<Search className="h-3.5 w-3.5" />}
              placeholder="Tìm Mã vật tư, Tên vật tư, Thông số kỹ thuật, Vị trí H1/H2..."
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
            title="Làm mới danh mục vật tư"
          />
        </div>
      </div>

      {errorMsg && (
        <div className="rounded-xl border border-[#EF4444]/40 bg-[#EF4444]/10 p-3 text-xs text-[#EF4444]">
          {errorMsg}
        </div>
      )}

      {/* Memoized & Virtualized Table */}
      <CatalogTableSection
        data={items}
        columns={columns}
        loading={loading}
        density={tableDensity}
        h2First={selectedWarehouse === 'H2'}
        page={page}
        pageSize={pageSize}
        total={total}
        loadDurationMs={loadDurationMs}
        onPageChange={setPage}
        onPageSizeChange={handlePageSizeChange}
        onRowClick={handleRowClick}
      />

      {/* Modal: + Thêm vật tư mới */}
      <Modal
        open={showCreateModal}
        onClose={() => setShowCreateModal(false)}
        title="Thêm vật tư mới"
        subtitle="Nhập thông tin danh mục vật tư và định mức Min/Max ban đầu"
        maxWidthClass="max-w-xl"
      >
        <form onSubmit={handleCreateMaterial} className="space-y-3">
          <div className="grid gap-3 sm:grid-cols-3">
            <div className="sm:col-span-2">
              <Input
                label="Mã vật tư *"
                value={newMaVatTu}
                onChange={(e) => setNewMaVatTu(e.target.value)}
                placeholder="vd: 01-18-1001"
                required
              />
            </div>
            <Input
              label="STT (tùy chọn)"
              type="number"
              value={newStt}
              onChange={(e) => setNewStt(e.target.value)}
              placeholder="vd: 1"
            />
          </div>

          <Input
            label="Tên vật tư *"
            value={newTenVatTu}
            onChange={(e) => setNewTenVatTu(e.target.value)}
            placeholder="Nhập tên đầy đủ của vật tư"
            required
          />

          <Input
            label="Thông số kỹ thuật"
            value={newDacDiem}
            onChange={(e) => setNewDacDiem(e.target.value)}
            placeholder="Thông số kỹ thuật, kích thước, điện áp..."
          />

          <div className="grid gap-3 sm:grid-cols-2">
            <Input
              label="Nhà sản xuất"
              value={newNhaSx}
              onChange={(e) => setNewNhaSx(e.target.value)}
              placeholder="vd: SMC, Omron, Mitsubishi"
            />
            <Input
              label="Đơn vị tính *"
              value={newDonVi}
              onChange={(e) => setNewDonVi(e.target.value)}
              placeholder="vd: Cái, Bộ, Mét"
              required
            />
          </div>

          <Input
            label="Tổng thiết bị sử dụng"
            value={newTongThietBi}
            onChange={(e) => setNewTongThietBi(e.target.value)}
            placeholder="Tên dây chuyền / thiết bị sử dụng vật tư"
          />

          <div className="grid gap-3 sm:grid-cols-2">
            <Input
              label="Định mức Min khởi tạo"
              type="number"
              step="0.0001"
              min="0"
              value={newMinQty}
              onChange={(e) => setNewMinQty(e.target.value)}
            />
            <Input
              label="Định mức Max khởi tạo"
              type="number"
              step="0.0001"
              min="0"
              value={newMaxQty}
              onChange={(e) => setNewMaxQty(e.target.value)}
            />
          </div>

          {createMinMaxError && (
            <p className="rounded-lg border border-[#EF4444]/40 bg-[#EF4444]/10 px-3 py-2 text-xs text-[#EF4444]">
              {createMinMaxError}
            </p>
          )}

          <div className="flex justify-end gap-2 pt-2">
            <Button variant="secondary" onClick={() => setShowCreateModal(false)}>
              Hủy
            </Button>
            <Button
              type="submit"
              loading={creating}
              disabled={Boolean(createMinMaxError)}
              icon={<PackagePlus className="h-3.5 w-3.5" />}
            >
              Lưu vật tư mới
            </Button>
          </div>
        </form>
      </Modal>

      {/* Drawer Chi tiết vật tư: 4 Tabs */}
      <Drawer
        open={Boolean(drawerCode)}
        onClose={() => {
          setDrawerCode(null);
          setDetail(null);
        }}
        title={detail ? `${detail.ma_vat_tu} — ${detail.ten_vat_tu}` : `Chi tiết: ${drawerCode ?? ''}`}
        subtitle={
          detail
            ? `Tồn H1: ${formatQty(detail.ton_kho_h1)} | Tồn H2: ${formatQty(detail.ton_kho_h2)} | Tổng: ${formatQty(detail.tong_ton_kho)} ${detail.don_vi}${detail.updated_at ? ` • Cập nhật: ${formatDateTime(detail.updated_at)}` : ''}`
            : 'Đang tải chi tiết...'
        }
      >
        {loadingDetail ? (
          <div className="py-12 text-center text-xs text-[#94A3B8]">
            Đang tải chi tiết vật tư {drawerCode}...
          </div>
        ) : detail ? (
          <div className="space-y-4 text-xs">
            {/* Summary strip */}
            <div className="grid grid-cols-3 gap-2 rounded-xl border border-[#1E2D4A] bg-[#090F1C] p-3">
              <div>
                <p className="text-[10px] uppercase text-[#64748B]">Tồn H1 / H2</p>
                <p className="wms-tabular mt-0.5 font-semibold text-[#F1F5F9]">
                  <span className="text-[#3B82F6]">{formatQty(detail.ton_kho_h1)}</span>
                  {' + '}
                  <span className="text-[#14B8A6]">{formatQty(detail.ton_kho_h2)}</span>
                </p>
              </div>
              <div>
                <p className="text-[10px] uppercase text-[#64748B]">Min / Max</p>
                <p className="wms-tabular mt-0.5 font-semibold text-[#F59E0B]">
                  {formatQty(detail.min_qty)} / {formatQty(detail.max_qty)}
                </p>
              </div>
              <div>
                <p className="text-[10px] uppercase text-[#64748B]">Cảnh báo Min</p>
                <div className="mt-0.5">
                  {detail.is_below_min ? (
                    <Badge variant="danger">
                      Thiếu {formatQty(detail.suggested_order_qty)}
                    </Badge>
                  ) : (
                    <Badge variant="success">Đủ tồn</Badge>
                  )}
                </div>
              </div>
            </div>

            {/* 4 Tabs Switcher */}
            <div className="flex flex-wrap gap-1.5 border-b border-[#1E2D4A] pb-3">
              <Button
                size="sm"
                variant={detailTab === 'general' ? 'primary' : 'secondary'}
                onClick={() => setDetailTab('general')}
                icon={<Info className="h-3.5 w-3.5" />}
              >
                1. Thông tin chung
              </Button>
              <Button
                size="sm"
                variant={detailTab === 'workshops' ? 'primary' : 'secondary'}
                onClick={() => setDetailTab('workshops')}
                icon={<Factory className="h-3.5 w-3.5" />}
              >
                2. Phân bổ 6 Xưởng
              </Button>
              <Button
                size="sm"
                variant={detailTab === 'minmax' ? 'primary' : 'secondary'}
                onClick={() => setDetailTab('minmax')}
                icon={<Gauge className="h-3.5 w-3.5" />}
              >
                3. Định mức Min / Max
              </Button>
              <Button
                size="sm"
                variant={detailTab === 'orders' ? 'primary' : 'secondary'}
                onClick={() => setDetailTab('orders')}
                icon={<ShoppingCart className="h-3.5 w-3.5" />}
              >
                4. Đơn hàng ({recentOrders.length})
              </Button>
            </div>

            {/* Tab 1: Thông tin chung */}
            {detailTab === 'general' && (
              <form onSubmit={handleSaveGeneral} className="space-y-3">
                <Input
                  label="Tên vật tư"
                  value={editTenVatTu}
                  onChange={(e) => setEditTenVatTu(e.target.value)}
                  disabled={!isManagerOrAdmin}
                  required
                />
                <Input
                  label="Thông số kỹ thuật"
                  value={editDacDiem}
                  onChange={(e) => setEditDacDiem(e.target.value)}
                  disabled={!isManagerOrAdmin}
                />
                <div className="grid gap-3 sm:grid-cols-2">
                  <Input
                    label="Nhà sản xuất"
                    value={editNhaSx}
                    onChange={(e) => setEditNhaSx(e.target.value)}
                    disabled={!isManagerOrAdmin}
                  />
                  <Input
                    label="Đơn vị"
                    value={editDonVi}
                    onChange={(e) => setEditDonVi(e.target.value)}
                    disabled={!isManagerOrAdmin}
                    required
                  />
                </div>
                <Input
                  label="Tổng thiết bị sử dụng"
                  value={editTongThietBi}
                  onChange={(e) => setEditTongThietBi(e.target.value)}
                  disabled={!isManagerOrAdmin}
                />
                {isManagerOrAdmin && (
                  <>
                    <Input
                      label="Lý do chỉnh sửa"
                      value={editGeneralReason}
                      onChange={(e) => setEditGeneralReason(e.target.value)}
                      placeholder="vd: Cập nhật thông số kỹ thuật chuẩn"
                    />
                    <div className="flex justify-end pt-1">
                      <Button
                        type="submit"
                        loading={savingDetail}
                        icon={<Save className="h-3.5 w-3.5" />}
                      >
                        Lưu Thông tin chung
                      </Button>
                    </div>
                  </>
                )}
              </form>
            )}

            {/* Tab 2: Phân bổ 5 Xưởng */}
            {detailTab === 'workshops' && (
              <form onSubmit={handleSaveWorkshops} className="space-y-3">
                <div className="rounded-lg border border-[#3B82F6]/35 bg-[#3B82F6]/10 p-2.5 text-[11px] text-[#94A3B8]">
                  Ràng buộc bắt buộc: <strong className="text-[#F1F5F9]">SL thực tế &lt;= Thiết bị sử dụng</strong> trên từng xưởng (BS, PS, ASS, QC, ME, ES).
                </div>

                <div className="space-y-2.5">
                  {workshopDrafts.map((ws, idx) => {
                    const errMsg = workshopErrors[ws.workshop_code];
                    return (
                      <div
                        key={ws.workshop_code}
                        className={`rounded-xl border p-3 ${
                          errMsg
                            ? 'border-[#EF4444]/60 bg-[#EF4444]/10'
                            : 'border-[#1E2D4A] bg-[#090F1C]'
                        }`}
                      >
                        <div className="mb-2 flex items-center justify-between">
                          <span className="font-mono font-bold text-[#F1F5F9]">
                            {formatWorkshopCodeLabel(ws.workshop_code)}
                            <span className="ml-2 font-sans text-[11px] font-normal text-[#94A3B8]">
                              {ws.workshop_name}
                            </span>
                          </span>
                          {errMsg && <Badge variant="danger">Vượt ngưỡng!</Badge>}
                        </div>
                        <div className="grid grid-cols-2 gap-2.5">
                          <Input
                            label="Thiết bị sử dụng"
                            type="number"
                            step="0.0001"
                            min="0"
                            disabled={!isManagerOrAdmin}
                            value={ws.thiet_bi_su_dung_qty}
                            onChange={(e) => {
                              const val = e.target.value;
                              setWorkshopDrafts((prev) =>
                                prev.map((item, i) =>
                                  i === idx ? { ...item, thiet_bi_su_dung_qty: val } : item,
                                ),
                              );
                            }}
                          />
                          <Input
                            label="SL thực tế sử dụng"
                            type="number"
                            step="0.0001"
                            min="0"
                            disabled={!isManagerOrAdmin}
                            value={ws.sl_thuc_te_qty}
                            error={errMsg}
                            onChange={(e) => {
                              const val = e.target.value;
                              setWorkshopDrafts((prev) =>
                                prev.map((item, i) =>
                                  i === idx ? { ...item, sl_thuc_te_qty: val } : item,
                                ),
                              );
                            }}
                          />
                        </div>
                      </div>
                    );
                  })}
                </div>

                {isManagerOrAdmin && (
                  <div className="flex justify-end pt-1">
                    <Button
                      type="submit"
                      loading={savingDetail}
                      disabled={hasWorkshopErrors}
                      icon={<Save className="h-3.5 w-3.5" />}
                    >
                      Lưu phân bổ 6 Xưởng
                    </Button>
                  </div>
                )}
              </form>
            )}

            {/* Tab 3: Định mức Min / Max */}
            {detailTab === 'minmax' && (
              <form onSubmit={handleSaveMinMax} className="space-y-3">
                <div className="rounded-lg border border-[#F59E0B]/35 bg-[#F59E0B]/10 p-2.5 text-[11px] text-[#F59E0B]">
                  Quy tắc định mức: <strong>Max &gt;= Min &gt;= 0</strong>. Hệ thống so sánh trực tiếp với tổng tồn kho (H1 + H2).
                </div>
                <div className="grid grid-cols-2 gap-3">
                  <Input
                    label="Định mức tối thiểu (Min)"
                    type="number"
                    step="0.0001"
                    min="0"
                    disabled={!isManagerOrAdmin}
                    value={editMinQty}
                    onChange={(e) => setEditMinQty(e.target.value)}
                    required
                  />
                  <Input
                    label="Định mức tối đa (Max)"
                    type="number"
                    step="0.0001"
                    min="0"
                    disabled={!isManagerOrAdmin}
                    value={editMaxQty}
                    onChange={(e) => setEditMaxQty(e.target.value)}
                    required
                  />
                </div>
                {minMaxError && (
                  <p className="rounded-lg border border-[#EF4444]/40 bg-[#EF4444]/10 px-3 py-2 text-xs text-[#EF4444]">
                    {minMaxError}
                  </p>
                )}
                {isManagerOrAdmin && (
                  <>
                    <Input
                      label="Lý do điều chỉnh Min/Max"
                      value={editMinMaxReason}
                      onChange={(e) => setEditMinMaxReason(e.target.value)}
                      placeholder="vd: Tăng định mức dự phòng theo kế hoạch bảo trì"
                    />
                    <div className="flex justify-end pt-1">
                      <Button
                        type="submit"
                        loading={savingDetail}
                        disabled={Boolean(minMaxError)}
                        icon={<Save className="h-3.5 w-3.5" />}
                      >
                        Lưu định mức Min / Max
                      </Button>
                    </div>
                  </>
                )}
              </form>
            )}

            {/* Tab 4: Đơn đặt hàng gần đây */}
            {detailTab === 'orders' && (
              <div className="space-y-3">
                <div className="flex items-center justify-between gap-2">
                  <p className="text-[11px] text-[#94A3B8]">
                    Danh sách đơn gần đây của{' '}
                    <strong className="text-[#F1F5F9]">{detail.ma_vat_tu}</strong>
                  </p>
                  <Button
                    size="sm"
                    variant="secondary"
                    onClick={() => navigate('/orders')}
                    icon={<ExternalLink className="h-3 w-3" />}
                  >
                    Mở trang Đơn hàng
                  </Button>
                </div>

                {recentOrders.length === 0 ? (
                  <div className="rounded-xl border border-[#1E2D4A] bg-[#090F1C] p-6 text-center text-xs text-[#94A3B8]">
                    Chưa có đơn đặt hàng nào cho vật tư này.
                  </div>
                ) : (
                  <div className="space-y-2.5">
                    {recentOrders.map((ord) => (
                      <div
                        key={ord.order_id}
                        className="space-y-2 rounded-xl border border-[#1E2D4A] bg-[#090F1C] p-3"
                      >
                        <div className="flex flex-wrap items-center justify-between gap-1.5">
                          <div className="flex flex-wrap items-center gap-1.5">
                            <span className="font-mono text-[10px] text-[#64748B]">
                              #{ord.order_id}
                            </span>
                            <Badge variant={orderTypeVariant(ord.order_type)}>
                              {orderTypeLabel(ord.order_type)}
                            </Badge>
                            <Badge variant={ord.kho_yeu_cau === 'H1' ? 'info' : 'teal'}>
                              Kho {ord.kho_yeu_cau}
                            </Badge>
                            <Badge variant={priorityVariant(ord.muc_do_uu_tien)}>
                              {priorityLabel(ord.muc_do_uu_tien)}
                            </Badge>
                          </div>
                          <Badge
                            variant={orderStatusVariant(ord.tinh_trang_xu_ly)}
                            className={orderStatusClassName(ord.tinh_trang_xu_ly)}
                          >
                            {orderStatusLabel(ord.tinh_trang_xu_ly)}
                          </Badge>
                        </div>

                        <div className="grid grid-cols-3 gap-2 text-[11px]">
                          <div>
                            <span className="text-[#64748B]">SL cần đặt</span>
                            <p className="wms-tabular font-bold text-[#10B981]">
                              {formatQty(ord.sl_can_dat)} {ord.don_vi || detail.don_vi}
                            </p>
                          </div>
                          <div>
                            <span className="text-[#64748B]">Người đặt</span>
                            <p className="truncate text-[#F1F5F9]">{ord.nguoi_dat || '—'}</p>
                          </div>
                          <div>
                            <span className="text-[#64748B]">Xưởng YC</span>
                            <p className="truncate text-[#94A3B8]">{ord.xuong_yeu_cau || '—'}</p>
                          </div>
                        </div>

                        <div className="flex flex-wrap items-center gap-3 text-[11px]">
                          {ord.order_type === 'ENGINEER_REQUEST' && (
                            <span className="text-[#94A3B8]">
                              Ngày cần:{' '}
                              <strong className="wms-tabular text-[#F1F5F9]">
                                {formatOrderDate(ord.ngay_can)}
                              </strong>
                            </span>
                          )}
                          {ord.ngay_nhan && (
                            <span className="wms-tabular font-medium text-[#10B981]">
                              Ngày nhận: {formatOrderDate(ord.ngay_nhan)}
                            </span>
                          )}
                        </div>

                        {ord.muc_dich_su_dung && (
                          <p className="text-[11px] text-[#94A3B8]">
                            Mục đích: {ord.muc_dich_su_dung}
                          </p>
                        )}
                        {ord.thong_tin_can_sua && (
                          <p className="text-[11px] text-[#F59E0B]">
                            Thông tin cần sửa: {ord.thong_tin_can_sua}
                          </p>
                        )}
                      </div>
                    ))}
                  </div>
                )}
              </div>
            )}
          </div>
        ) : null}
      </Drawer>
    </div>
  );
}
