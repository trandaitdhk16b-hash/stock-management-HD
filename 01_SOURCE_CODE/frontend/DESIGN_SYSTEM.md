# WMS PHASE 1 – DESIGN SYSTEM DARK MODE NAVY (`v1.3.1`)

- **Phạm vi:** Tài liệu quy chuẩn Design Tokens & 15 thành phần giao diện dùng chung cho Web Demo Responsive (`PC >= 1024px`, `Tablet 768–1023px`, `Mobile < 768px`) tại `01_SOURCE_CODE/frontend/`.
- **Chuẩn tham chiếu:** `OWNER DIRECTIVE – WMS UI DESIGN REFERENCE` & `00_PROJECT_DOCUMENTS/P1_DESIGN_FRONTEND_UI_UX.md` (`v1.3.1`).

---

## 1. Bảng Design Tokens (`Dark Mode Navy`)

| Nhóm Token | Tên Token (`Tailwind / CSS`) | Giá trị HEX | Mục đích sử dụng |
|---|---|---|---|
| **Nền chính** | `bg-navy-900` | `#0B1220` | Nền vùng làm việc trung tâm toàn ứng dụng |
| **Nền Sidebar** | `bg-navy-950` | `#090F1C` | Thanh điều hướng trái cố định (`16` mục) & Header bar |
| **Nền Card / KPI** | `bg-navy-850` / `bg-navy-800` | `#111B2E` / `#16223A` | Thẻ KPI, bảng dữ liệu, panel cấu hình, Drawer, Modal |
| **Viền mảnh** | `border-navy-700` / `border-navy-600` | `#1E2D4A` / `#2A3F66` | Đường chia cấu trúc, viền ô bảng, viền nút focus |
| **Chữ hiển thị** | `text-wms-text` / `text-wms-muted` | `#F1F5F9` / `#94A3B8` | Tiêu đề, nội dung chính (`#F1F5F9`), nhãn phụ (`#94A3B8`) |
| **Trạng thái 1 – Xanh lá** | `wms.success` | `#10B981` | Hợp lệ (`TEXT 0...`), `ONLINE`, `APPROVED`, tồn kho sạch |
| **Trạng thái 2 – Đỏ** | `wms.danger` | `#EF4444` | Tồn âm (`01-18-4255`), lỗi nguồn, `OFFLINE`, `Sync CONFLICT`, sai phạm `RBAC` |
| **Trạng thái 3 – Vàng/Cam** | `wms.warning` | `#F59E0B` | Cảnh báo, chờ duyệt (`PENDING`), `HOLD_ES_PENDING` (`HTMV1`) |
| **Trạng thái 4 – Xanh dương** | `wms.info` | `#3B82F6` | Thông tin chính, ngữ cảnh kho `HTMV1` (`Spare H1`) |
| **Trạng thái 5 – Tím** | `wms.purple` | `#A855F7` | Phân loại đặc biệt (`MULTI_ROW_HOLD`, `NORMALIZATION_COLLISION`, `COLLISION_HOLD`) |
| **Ngữ cảnh `HTMV2`** | `wms.teal` | `#14B8A6` | Phân tách trực quan kho `HTMV2` (`Spare H2`) |

---

## 2. Typography & Quy chuẩn hiển thị Mã Vật Tư (`TC-CODE-01` – `TC-CODE-08`)

- **UI Sans:** `Inter, Segoe UI, Roboto, system-ui, sans-serif` (`13px–14px` cho bảng dày dữ liệu, heading `18px–24px`).
- **Monospace bắt buộc (`font-mono tabular-nums`):** `JetBrains Mono, Consolas, ui-monospace, monospace` áp dụng cho toàn bộ cột `Mã VT (raw_code)`, `normalized_code`, số liệu tồn kho, `MIN/MAX`, `SL cần đặt`.
- **Bảo toàn nguyên văn `raw_code` (`CodeCell`):**
  - `white-space: pre`: **không** nén `\s+`, giữ nguyên `>= 2` khoảng trắng nội bộ (`83` mã) và khoảng trắng đầu/cuối (`" 02-08-134"`, `"05-18-2654 "`).
  - Bảo toàn số `0` đầu (`12.804` mã `TEXT`) và mã thuần số (`"0020"` ≠ `"20"`, `0` sinh `.0`).
  - Đánh dấu trực quan ký tự đặc biệt: hiển thị ký hiệu `␣` cho leading/trailing/double spaces, badge `NBSP` khi phát hiện `\u00A0` (`THEKHO!Mã vật tư!B6`), và nút `[Xem raw \n]` mở Modal xem nguyên văn khi có `\n` (`111` dòng H1 + `H2!B2589`).

---

## 3. Spacing, Layout Breakpoints & 15 Thành phần Dùng chung

- **Spacing Scale:** `4px` base (`gap-2` = `8px`, `gap-3` = `12px`, `p-4` = `16px` compact / `p-5` = `20px` comfortable, `rounded-lg` = `8px`, `rounded-xl` = `12px`).
- **Responsive Breakpoints (`DECISION 04`):**
  - `Desktop (>= 1024px)`: Sidebar trái `264px` cố định, bảng `@tanstack/react-table` + `@tanstack/react-virtual` với 2 cột sticky trái (`Mã VT`, `Tên VT`).
  - `Tablet (768px – 1023px)`: Sidebar thu gọn thành Drawer trượt trái, giữ nguyên bảng cuộn ngang + Drawer chi tiết.
  - `Mobile (< 768px)`: Navigation Drawer, bộ lọc xếp dọc, `DataTable` tự chuyển **Mobile Card View** (từng thẻ mã vật tư rõ ràng, bấm mở Drawer chi tiết).

### Danh mục 15 Thành phần dùng chung (`src/components/`)
1. `DesignTokens` (`tailwind.config.js` + `src/index.css`) — Bảng màu Navy & biến trạng thái.
2. `Button` (`src/components/ui/Button.tsx`) — Biến thể `primary | secondary | ghost | warning | danger`, trạng thái `loading`/`disabled`.
3. `Input` (`src/components/ui/Input.tsx`) — Ô nhập chuẩn kèm icon tìm kiếm, nhãn và lỗi validation.
4. `Select` (`src/components/ui/Input.tsx`) — Dropdown lọc kho/trạng thái/mật độ Dark Mode Navy.
5. `Badge` (`src/components/ui/Badge.tsx`) — 5 màu trạng thái + token chuyên dụng (`HOLD_ES_PENDING`, `LOCKED`, `READ_ONLY_4B`, `COLLISION_HOLD`, `NBSP`).
6. `CodeCell` (`src/components/ui/CodeCell.tsx`) — Hiển thị `raw_code` bất biến (`font-mono`, `white-space: pre`, `␣`, `NBSP`, `[Xem raw \n]`).
7. `KpiCard` (`src/components/ui/KpiCard.tsx`) — Thẻ KPI có icon, giá trị monospace `tabular-nums`, badge trạng thái và link điều hướng nhanh.
8. `DataTable` (`src/components/ui/DataTable.tsx`) — `@tanstack/react-table` + `@tanstack/react-virtual` mượt cho `14.537` dòng, sticky 2 cột trái & tự chuyển Card View trên Mobile.
9. `Modal` (`src/components/ui/Modal.tsx`) — Hộp thoại xác nhận, xem `raw \n` hoặc tạo mới User/Device/Rule.
10. `Drawer` (`src/components/ui/Drawer.tsx`) — Tấm trượt phải xem chi tiết 36–37 cột gốc, `4b`, chất lượng & vị trí kho.
11. `Toast` (`src/components/ui/Toast.tsx`) — Thông báo nổi góc phải phản hồi kết quả API / cảnh báo `403`/`409`.
12. `Sidebar` (`src/components/layout/Sidebar.tsx`) — Sidebar cố định đủ **16 mục** theo `OWNER DIRECTIVE` kèm badge động & Drawer trên Tablet/Mobile.
13. `Header` (`src/components/layout/Header.tsx`) — Đủ **6 thành phần** (Logo `WMS`, Global Search, Bộ chọn kho `HTMV1`/`HTMV2`, Thông báo Popover, Cài đặt mật độ bảng/Dark Mode, Tài khoản & Role).
14. `SyncStatusBar` (`src/components/layout/SyncStatusBar.tsx`) — Hiển thị tách bạch 5 thành phần (`nodes` + `cloud_components`) & banner động 3 kịch bản mất mạng.
15. `AppShell` (`src/components/layout/AppShell.tsx`) — Khung bố cục tổng thể ghép `Sidebar + Header + SyncStatusBar + Content` chuẩn Responsive.
