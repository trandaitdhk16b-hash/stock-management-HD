import { memo, useRef, type ReactNode } from 'react';
import {
  flexRender,
  getCoreRowModel,
  getSortedRowModel,
  useReactTable,
  type ColumnDef,
  type SortingState,
} from '@tanstack/react-table';
import { useVirtualizer } from '@tanstack/react-virtual';
import { ArrowUpDown, ChevronLeft, ChevronRight } from 'lucide-react';
import type { TableDensity } from '../../types/wms';
import { Button } from './Button';
import { HorizontalScrollBar } from './HorizontalScrollBar';

const EMPTY_SORTING: SortingState = [];

interface DataTableProps<T> {
  data: T[];
  columns: ColumnDef<T, unknown>[];
  loading?: boolean;
  emptyMessage?: string;
  density?: TableDensity;
  sorting?: SortingState;
  onSortingChange?: (sorting: SortingState) => void;
  onRowClick?: (row: T) => void;
  renderMobileCard?: (row: T) => ReactNode;
  page: number;
  pageSize: number;
  total: number;
  onPageChange: (nextPage: number) => void;
  maxHeightClass?: string;
}

function DataTableInner<T>({
  data,
  columns,
  loading = false,
  emptyMessage = 'Không có dữ liệu phù hợp.',
  density = 'compact',
  sorting = EMPTY_SORTING,
  onSortingChange,
  onRowClick,
  renderMobileCard,
  page,
  pageSize,
  total,
  onPageChange,
  maxHeightClass = 'h-[560px]',
}: DataTableProps<T>) {
  const tableContainerRef = useRef<HTMLDivElement>(null);

  const table = useReactTable({
    data,
    columns,
    state: { sorting },
    onSortingChange: (updater) => {
      if (!onSortingChange) return;
      const next = typeof updater === 'function' ? updater(sorting) : updater;
      onSortingChange(next);
    },
    getCoreRowModel: getCoreRowModel(),
    getSortedRowModel: getSortedRowModel(),
  });

  const { rows } = table.getRowModel();
  const rowHeight = density === 'compact' ? 46 : 56;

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
  const cellPad = density === 'compact' ? 'px-3 py-2' : 'px-3.5 py-3';

  return (
    <div className="overflow-x-clip rounded-xl border border-[#1E2D4A] bg-[#111B2E] shadow-card">
      {/* Desktop & Tablet Table View */}
      <div
        ref={tableContainerRef}
        className={`hidden overflow-auto rounded-t-xl md:block ${maxHeightClass}`}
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
            {loading ? (
              <tr>
                <td colSpan={columns.length} className="px-4 py-12 text-center text-sm text-[#94A3B8]">
                  Đang tải dữ liệu...
                </td>
              </tr>
            ) : rows.length === 0 ? (
              <tr>
                <td colSpan={columns.length} className="px-4 py-12 text-center text-sm text-[#94A3B8]">
                  {emptyMessage}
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
                    <tr
                      key={row.id}
                      onClick={() => onRowClick?.(row.original)}
                      className={`transition-colors hover:bg-[#16223A] ${
                        onRowClick ? 'cursor-pointer' : ''
                      }`}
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
                            className={`border-r border-[#1E2D4A]/40 align-middle text-[#F1F5F9] ${cellPad} ${stickyCellClass}`}
                          >
                            {flexRender(cell.column.columnDef.cell, cell.getContext())}
                          </td>
                        );
                      })}
                    </tr>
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

      {/* Sticky Horizontal Scroll Bar — luôn bám mép dưới màn hình dù kéo xuống dài cỡ nào */}
      <HorizontalScrollBar scrollContainerRef={tableContainerRef} />

      {/* Mobile Card View (<768px) */}
      <div className="divide-y divide-[#1E2D4A] md:hidden">
        {loading ? (
          <div className="p-6 text-center text-sm text-[#94A3B8]">Đang tải dữ liệu...</div>
        ) : data.length === 0 ? (
          <div className="p-6 text-center text-sm text-[#94A3B8]">{emptyMessage}</div>
        ) : (
          data.map((item, idx) => (
            <div
              key={idx}
              onClick={() => onRowClick?.(item)}
              className={`p-3.5 ${onRowClick ? 'cursor-pointer active:bg-[#16223A]' : ''}`}
            >
              {renderMobileCard ? (
                renderMobileCard(item)
              ) : (
                <pre className="text-xs text-[#94A3B8]">{JSON.stringify(item, null, 2)}</pre>
              )}
            </div>
          ))
        )}
      </div>

      {/* Pagination Footer */}
      <div className="flex flex-wrap items-center justify-between gap-2 rounded-b-xl border-t border-[#1E2D4A] bg-[#090F1C] px-4 py-2.5 text-xs text-[#94A3B8]">
        <span className="wms-tabular">
          Trang <strong className="text-[#F1F5F9]">{page.toLocaleString('en-US')}</strong> / {totalPages.toLocaleString('en-US')} • Tổng{' '}
          <strong className="text-[#F1F5F9]">{total.toLocaleString('en-US')}</strong> dòng
        </span>
        <div className="flex items-center gap-1.5">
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
}

export const DataTable = memo(DataTableInner) as typeof DataTableInner;
