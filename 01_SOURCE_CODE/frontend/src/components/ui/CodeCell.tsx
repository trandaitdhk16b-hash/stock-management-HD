import { memo, useState } from 'react';
import { Eye } from 'lucide-react';
import { Badge } from './Badge';
import { Button } from './Button';
import { Modal } from './Modal';

interface CodeCellProps {
  rawCode: string;
  normalizedCode?: string;
  isDuplicate?: boolean;
  collisionType?: 'EXACT_NORM_COLLISION' | 'SUSPECT_VARIANT_COLLISION' | null;
}

/**
 * Hiển thị bất biến mã vật tư gốc:
 * - Bảo toàn số 0 đầu (TEXT), khoảng trắng đầu/cuối, >=2 khoảng trắng nội bộ (white-space: pre)
 * - Cảnh báo trực quan NBSP (\u00A0), ký hiệu ␣ khi có khoảng trắng dị thường, nút xem đầy đủ khi có xuống dòng
 */
export const CodeCell = memo(function CodeCell({
  rawCode,
  normalizedCode,
  isDuplicate,
  collisionType,
}: CodeCellProps) {
  const [showRawModal, setShowRawModal] = useState(false);

  const value = rawCode ?? '';
  const hasNbsp = value.includes('\u00A0');
  const hasNewline = value.includes('\n') || value.includes('\r');
  const hasEdgeSpace = /^\s|\s$/.test(value);
  const hasMultiSpace = / {2,}/.test(value);
  const hasSpecialSpace = hasEdgeSpace || hasMultiSpace;

  const firstLine = hasNewline ? value.split(/\r?\n/)[0] : value;

  const renderVisualString = (str: string) => {
    const tokens = str.split(/(\u00A0)/g);
    return tokens.map((part, idx) => {
      if (part === '\u00A0') {
        return (
          <span
            key={idx}
            title="Ký tự NBSP (\\u00A0)"
            className="rounded bg-[#A855F7]/25 px-0.5 text-[#A855F7]"
          >
            ⍽
          </span>
        );
      }
      if (!hasSpecialSpace) return <span key={idx}>{part}</span>;
      return (
        <span key={idx}>
          {part.split('').map((ch, cIdx) =>
            ch === ' ' && (hasMultiSpace || cIdx === 0 || cIdx === part.length - 1) ? (
              <span
                key={cIdx}
                title="Khoảng trắng gốc"
                className="text-[#F59E0B]/80"
              >
                ␣
              </span>
            ) : (
              ch
            ),
          )}
        </span>
      );
    });
  };

  return (
    <>
      <div className="flex flex-col gap-1">
        <div className="flex flex-wrap items-center gap-1.5">
          <span
            className="wms-raw-code rounded bg-[#090F1C] px-1.5 py-0.5 text-xs font-semibold text-[#F1F5F9]"
            title={`Mã gốc: ${value}`}
          >
            {renderVisualString(firstLine)}
            {hasNewline ? ' ↵…' : ''}
          </span>
          {hasNbsp && (
            <Badge variant="purple" title="Chứa ký tự Non-Breaking Space (\\u00A0)">
              NBSP
            </Badge>
          )}
          {hasNewline && (
            <button
              type="button"
              onClick={(e) => {
                e.stopPropagation();
                setShowRawModal(true);
              }}
              className="inline-flex items-center gap-1 rounded border border-[#3B82F6]/40 bg-[#3B82F6]/15 px-1.5 py-0.5 text-[10px] font-medium text-[#3B82F6] hover:bg-[#3B82F6]/25"
              title="Xem nguyên văn raw_code nhiều dòng (\\n)"
            >
              <Eye className="h-3 w-3" />
              Xem raw \n
            </button>
          )}
          {collisionType && (
            <Badge variant="purple" title="NORMALIZATION_COLLISION – Chờ ADMIN xác minh">
              COLLISION_HOLD
            </Badge>
          )}
          {isDuplicate && !collisionType && (
            <Badge variant="warning" title="EX-02 Trùng nhiều dòng trong cùng kho">
              MULTI_ROW
            </Badge>
          )}
        </div>
        {normalizedCode && normalizedCode !== value && (
          <span className="wms-raw-code text-[10px] text-[#64748B]">
            norm (search): {normalizedCode}
          </span>
        )}
      </div>

      {showRawModal && (
        <Modal
          open
          onClose={() => setShowRawModal(false)}
          title="Nguyên văn mã vật tư gốc"
          subtitle="Bảo toàn 100% ký tự gốc trong hệ thống — không tự ý sửa hoặc gộp mã"
          footer={
            <Button variant="secondary" size="sm" onClick={() => setShowRawModal(false)}>
              Đóng
            </Button>
          }
        >
          <div className="space-y-3 text-xs">
            <div>
              <p className="mb-1 font-medium text-[#94A3B8]">Hiển thị nguyên văn:</p>
              <pre className="wms-raw-code overflow-x-auto rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-3 text-xs text-[#F1F5F9]">
                {value}
              </pre>
            </div>
            <div>
              <p className="mb-1 font-medium text-[#94A3B8]">Chuỗi ký tự chi tiết:</p>
              <code className="block overflow-x-auto rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-2.5 font-mono text-xs text-[#10B981]">
                {JSON.stringify(value)}
              </code>
            </div>
            {normalizedCode && (
              <div>
                <p className="mb-1 font-medium text-[#94A3B8]">
                  Mã chuẩn hóa dùng để tìm kiếm &amp; phát hiện trùng:
                </p>
                <code className="block rounded-lg border border-[#1E2D4A] bg-[#090F1C] p-2.5 font-mono text-xs text-[#3B82F6]">
                  {JSON.stringify(normalizedCode)}
                </code>
              </div>
            )}
          </div>
        </Modal>
      )}
    </>
  );
});
