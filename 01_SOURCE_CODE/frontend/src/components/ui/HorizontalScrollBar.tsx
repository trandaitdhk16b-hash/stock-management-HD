import { memo, useEffect, useRef, useState, type RefObject } from 'react';
import {
  ChevronLeft,
  ChevronRight,
  ChevronsLeft,
  ChevronsRight,
  MoveHorizontal,
} from 'lucide-react';

interface HorizontalScrollBarProps {
  /** Ref pointing to the horizontally scrollable table container (overflow-auto / overflow-x-auto) */
  scrollContainerRef: RefObject<HTMLDivElement | null>;
  /** Optional label shown on wide screens */
  label?: string;
  /** Extra classes for the sticky wrapper */
  className?: string;
}

/**
 * Thanh trượt ngang nổi luôn bám sát mép dưới màn hình (sticky bottom-2),
 * giúp người dùng ở bất kỳ vị trí nào của danh sách dài cũng có thể:
 * - Kéo thanh trượt lớn (hỗ trợ Pointer Capture không tuột tay) hoặc bấm vào rãnh để nhảy cột
 * - Bấm hoặc NHẤN GIỮ nút ◀ / ▶ để trượt mượt liên tục 60fps
 * - Nhảy nhanh về đầu trái (|<) hoặc cuối phải (>|)
 * - Hỗ trợ Shift + Cuộn chuột trực tiếp trên bảng
 *
 * Toàn bộ chuyển động cập nhật trực tiếp qua DOM refs + requestAnimationFrame (0 re-render khi kéo).
 */
export const HorizontalScrollBar = memo(function HorizontalScrollBar({
  scrollContainerRef,
  label = 'Trượt ngang xem cột',
  className = '',
}: HorizontalScrollBarProps) {
  const [hasOverflow, setHasOverflow] = useState(false);

  const trackRef = useRef<HTMLDivElement>(null);
  const thumbRef = useRef<HTMLDivElement>(null);
  const pctRef = useRef<HTMLSpanElement>(null);
  const leftBtnRef = useRef<HTMLButtonElement>(null);
  const startBtnRef = useRef<HTMLButtonElement>(null);
  const rightBtnRef = useRef<HTMLButtonElement>(null);
  const endBtnRef = useRef<HTMLButtonElement>(null);

  const dragStateRef = useRef<{
    active: boolean;
    pointerId: number;
    startX: number;
    startScrollLeft: number;
    scrollPerPx: number;
  } | null>(null);

  const holdRafRef = useRef<number | null>(null);
  const syncRafRef = useRef<number | null>(null);

  const stopHoldScroll = () => {
    if (holdRafRef.current !== null) {
      cancelAnimationFrame(holdRafRef.current);
      holdRafRef.current = null;
    }
  };

  useEffect(() => {
    const el = scrollContainerRef.current;
    if (!el) return;

    const updateVisuals = () => {
      syncRafRef.current = null;
      const scrollWidth = el.scrollWidth;
      const clientWidth = el.clientWidth;
      const maxScroll = Math.max(0, scrollWidth - clientWidth);
      const overflow = maxScroll > 4;

      setHasOverflow((prev) => (prev === overflow ? prev : overflow));

      if (!overflow) return;

      const scrollLeft = Math.min(maxScroll, Math.max(0, el.scrollLeft));
      const ratio = maxScroll > 0 ? scrollLeft / maxScroll : 0;

      const track = trackRef.current;
      const thumb = thumbRef.current;
      if (track && thumb) {
        const trackWidth = track.clientWidth;
        if (trackWidth > 0) {
          const minThumb = Math.min(56, Math.max(36, trackWidth * 0.14));
          const thumbWidth = Math.max(minThumb, Math.round((clientWidth / scrollWidth) * trackWidth));
          const maxThumbTravel = Math.max(0, trackWidth - thumbWidth);
          const thumbX = Math.round(ratio * maxThumbTravel);
          thumb.style.width = `${thumbWidth}px`;
          thumb.style.transform = `translate3d(${thumbX}px, 0, 0)`;
        }
      }

      if (pctRef.current) {
        pctRef.current.textContent = `${Math.round(ratio * 100)}%`;
      }

      const atStart = scrollLeft <= 2;
      const atEnd = scrollLeft >= maxScroll - 2;
      if (startBtnRef.current) startBtnRef.current.disabled = atStart;
      if (leftBtnRef.current) leftBtnRef.current.disabled = atStart;
      if (rightBtnRef.current) rightBtnRef.current.disabled = atEnd;
      if (endBtnRef.current) endBtnRef.current.disabled = atEnd;
    };

    const scheduleSync = () => {
      if (syncRafRef.current === null) {
        syncRafRef.current = requestAnimationFrame(updateVisuals);
      }
    };

    const onWheel = (e: WheelEvent) => {
      if (!e.shiftKey) return;
      if (el.scrollWidth <= el.clientWidth + 4) return;
      if (Math.abs(e.deltaY) > Math.abs(e.deltaX)) {
        e.preventDefault();
        el.scrollLeft += e.deltaY;
      }
    };

    el.addEventListener('scroll', scheduleSync, { passive: true });
    el.addEventListener('wheel', onWheel, { passive: false });

    const ro = new ResizeObserver(scheduleSync);
    ro.observe(el);
    const firstTable = el.firstElementChild;
    if (firstTable) ro.observe(firstTable);
    if (trackRef.current) ro.observe(trackRef.current);

    // Watch column/content changes inside the table (e.g., async data load or filter changes)
    const mo = new MutationObserver(scheduleSync);
    mo.observe(el, { childList: true, subtree: false });

    window.addEventListener('resize', scheduleSync, { passive: true });
    scheduleSync();

    return () => {
      stopHoldScroll();
      if (syncRafRef.current !== null) {
        cancelAnimationFrame(syncRafRef.current);
        syncRafRef.current = null;
      }
      el.removeEventListener('scroll', scheduleSync);
      el.removeEventListener('wheel', onWheel);
      window.removeEventListener('resize', scheduleSync);
      ro.disconnect();
      mo.disconnect();
    };
  }, [scrollContainerRef, hasOverflow]);

  const scrollBySmooth = (delta: number) => {
    const el = scrollContainerRef.current;
    if (!el) return;
    el.scrollBy({ left: delta, behavior: 'smooth' });
  };

  const scrollToEdge = (edge: 'start' | 'end') => {
    const el = scrollContainerRef.current;
    if (!el) return;
    el.scrollTo({
      left: edge === 'start' ? 0 : el.scrollWidth - el.clientWidth,
      behavior: 'smooth',
    });
  };

  const startHoldScroll = (direction: -1 | 1) => {
    const el = scrollContainerRef.current;
    if (!el) return;
    stopHoldScroll();

    // Immediate nudge on tap + continuous smooth glide while holding pointer down
    const startedAt = performance.now();
    let lastTs = startedAt;
    el.scrollLeft += direction * 120;

    const tick = (now: number) => {
      const dt = Math.min(32, now - lastTs);
      lastTs = now;
      // Ramp speed slightly after 180ms hold for effortless scanning of very wide tables
      const elapsed = now - startedAt;
      if (elapsed > 140) {
        const pxPerMs = elapsed > 600 ? 1.55 : 0.95;
        el.scrollLeft += direction * dt * pxPerMs;
      }
      holdRafRef.current = requestAnimationFrame(tick);
    };

    holdRafRef.current = requestAnimationFrame(tick);
  };

  const handleTrackPointerDown = (e: React.PointerEvent<HTMLDivElement>) => {
    const el = scrollContainerRef.current;
    const track = trackRef.current;
    const thumb = thumbRef.current;
    if (!el || !track || !thumb) return;

    const maxScroll = Math.max(0, el.scrollWidth - el.clientWidth);
    if (maxScroll <= 0) return;

    e.preventDefault();
    const trackRect = track.getBoundingClientRect();
    const thumbRect = thumb.getBoundingClientRect();
    const thumbWidth = thumbRect.width;
    const maxThumbTravel = Math.max(1, trackRect.width - thumbWidth);
    const scrollPerPx = maxScroll / maxThumbTravel;

    // If user clicked directly on the track outside the thumb, jump thumb center to pointer immediately
    const clickedThumb = e.target === thumb || thumb.contains(e.target as Node);
    if (!clickedThumb) {
      const targetThumbLeft = Math.min(
        maxThumbTravel,
        Math.max(0, e.clientX - trackRect.left - thumbWidth / 2),
      );
      el.scrollLeft = targetThumbLeft * scrollPerPx;
    }

    track.setPointerCapture(e.pointerId);
    dragStateRef.current = {
      active: true,
      pointerId: e.pointerId,
      startX: e.clientX,
      startScrollLeft: el.scrollLeft,
      scrollPerPx,
    };
  };

  const handleTrackPointerMove = (e: React.PointerEvent<HTMLDivElement>) => {
    const drag = dragStateRef.current;
    const el = scrollContainerRef.current;
    if (!drag || !drag.active || !el) return;
    const dx = e.clientX - drag.startX;
    el.scrollLeft = drag.startScrollLeft + dx * drag.scrollPerPx;
  };

  const handleTrackPointerEnd = (e: React.PointerEvent<HTMLDivElement>) => {
    const drag = dragStateRef.current;
    if (!drag || drag.pointerId !== e.pointerId) return;
    dragStateRef.current = null;
    try {
      trackRef.current?.releasePointerCapture(e.pointerId);
    } catch {
      // Ignore if pointer already released
    }
  };

  if (!hasOverflow) return null;

  return (
    <div
      className={`sticky bottom-2 z-30 mx-2 my-1.5 hidden select-none items-center gap-2 rounded-xl border border-[#3B82F6]/35 bg-[#0B1528]/95 px-2.5 py-1.5 shadow-[0_8px_28px_rgba(0,0,0,0.65)] md:flex ${className}`}
      role="region"
      aria-label="Thanh trượt ngang bảng dữ liệu"
    >
      {/* Left label */}
      <span className="hidden items-center gap-1.5 whitespace-nowrap text-[11px] font-medium text-[#93C5FD] xl:inline-flex">
        <MoveHorizontal className="h-3.5 w-3.5 shrink-0 text-[#3B82F6]" />
        {label}
      </span>

      {/* Left jump & continuous-scroll buttons */}
      <div className="flex shrink-0 items-center gap-1">
        <button
          ref={startBtnRef}
          type="button"
          onClick={() => scrollToEdge('start')}
          title="Về cột đầu tiên bên trái"
          aria-label="Về cột đầu tiên bên trái"
          className="inline-flex h-7 w-7 items-center justify-center rounded-lg border border-[#1E2D4A] bg-[#111B2E] text-[#CBD5E1] transition-colors hover:border-[#3B82F6]/60 hover:bg-[#16223A] hover:text-white disabled:cursor-not-allowed disabled:opacity-35"
        >
          <ChevronsLeft className="h-3.5 w-3.5" />
        </button>
        <button
          ref={leftBtnRef}
          type="button"
          onPointerDown={(e) => {
            if (e.button !== 0) return;
            e.preventDefault();
            startHoldScroll(-1);
          }}
          onPointerUp={stopHoldScroll}
          onPointerLeave={stopHoldScroll}
          onPointerCancel={stopHoldScroll}
          onKeyDown={(e) => {
            if (e.key === 'Enter' || e.key === ' ') {
              e.preventDefault();
              scrollBySmooth(-320);
            }
          }}
          title="Trượt sang trái (bấm hoặc giữ chuột để trượt liên tục)"
          aria-label="Trượt sang trái"
          className="inline-flex h-7 items-center gap-0.5 rounded-lg border border-[#3B82F6]/40 bg-[#172554]/70 px-2 text-[11px] font-semibold text-[#93C5FD] transition-colors hover:bg-[#1D4ED8]/45 hover:text-white disabled:cursor-not-allowed disabled:opacity-35"
        >
          <ChevronLeft className="h-3.5 w-3.5" />
          <span className="hidden sm:inline">Trái</span>
        </button>
      </div>

      {/* Wide interactive slider track */}
      <div
        ref={trackRef}
        onPointerDown={handleTrackPointerDown}
        onPointerMove={handleTrackPointerMove}
        onPointerUp={handleTrackPointerEnd}
        onPointerCancel={handleTrackPointerEnd}
        className="group relative flex h-7 min-w-[120px] flex-1 cursor-pointer items-center touch-none"
        title="Kéo thanh trượt hoặc bấm vị trí bất kỳ để xem nhanh các cột"
      >
        {/* Rail */}
        <div className="h-2.5 w-full rounded-full border border-[#1E2D4A] bg-[#060B16] shadow-inner" />
        {/* Draggable Thumb */}
        <div
          ref={thumbRef}
          className="absolute inset-y-0 left-0 my-auto flex h-3.5 cursor-grab items-center justify-center rounded-full bg-[#3B82F6] shadow-[0_0_10px_rgba(59,130,246,0.55)] transition-colors group-hover:bg-[#60A5FA] active:cursor-grabbing active:bg-[#93C5FD]"
          style={{ width: '80px', transform: 'translate3d(0px, 0, 0)' }}
        >
          <span className="h-1 w-6 rounded-full bg-white/60" />
        </div>
      </div>

      {/* Right continuous-scroll & jump buttons */}
      <div className="flex shrink-0 items-center gap-1">
        <button
          ref={rightBtnRef}
          type="button"
          onPointerDown={(e) => {
            if (e.button !== 0) return;
            e.preventDefault();
            startHoldScroll(1);
          }}
          onPointerUp={stopHoldScroll}
          onPointerLeave={stopHoldScroll}
          onPointerCancel={stopHoldScroll}
          onKeyDown={(e) => {
            if (e.key === 'Enter' || e.key === ' ') {
              e.preventDefault();
              scrollBySmooth(320);
            }
          }}
          title="Trượt sang phải (bấm hoặc giữ chuột để trượt liên tục)"
          aria-label="Trượt sang phải"
          className="inline-flex h-7 items-center gap-0.5 rounded-lg border border-[#3B82F6]/40 bg-[#172554]/70 px-2 text-[11px] font-semibold text-[#93C5FD] transition-colors hover:bg-[#1D4ED8]/45 hover:text-white disabled:cursor-not-allowed disabled:opacity-35"
        >
          <span className="hidden sm:inline">Phải</span>
          <ChevronRight className="h-3.5 w-3.5" />
        </button>
        <button
          ref={endBtnRef}
          type="button"
          onClick={() => scrollToEdge('end')}
          title="Tới cột cuối cùng bên phải"
          aria-label="Tới cột cuối cùng bên phải"
          className="inline-flex h-7 w-7 items-center justify-center rounded-lg border border-[#1E2D4A] bg-[#111B2E] text-[#CBD5E1] transition-colors hover:border-[#3B82F6]/60 hover:bg-[#16223A] hover:text-white disabled:cursor-not-allowed disabled:opacity-35"
        >
          <ChevronsRight className="h-3.5 w-3.5" />
        </button>
      </div>

      {/* Position indicator */}
      <span
        ref={pctRef}
        className="wms-tabular w-9 shrink-0 text-right text-[11px] font-semibold text-[#94A3B8]"
      >
        0%
      </span>
    </div>
  );
});
