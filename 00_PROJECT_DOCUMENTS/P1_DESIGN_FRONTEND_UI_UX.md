# TÀI LIỆU THIẾT KẾ GIAO DIỆN & TRẢI NGHIỆM NGƯỜI DÙNG PHASE 1 (`P1-DESIGN-FE`)

- **Mã tài liệu:** `WMS-P1-DES-FE-001` | **Task ID:** `P1-DESIGN-FE`
- **Phiên bản:** `v1.3.1 (Vá đồng bộ QC P1-DESIGN-FE-V1.3-FIX1 – BUG-P1-007/008/009: chuẩn hóa 8 mã kiểm thử TC-CODE-01..08 theo OpenXML gốc, tham chiếu mảng cloud_components trong GET /api/v1/sync/status, đồng bộ nhãn 5 thành phần & Change Log v1.3.1)` | **Ngày lập:** `2026-11-26`
- **Vai trò lập:** `FRONT-END – WMS` (`3ae3fad6-a677-4454-acd4-eed00f7282ce`)
- **Người nhận / Điều phối:** `BOSS – WMS` (`5750d341-0248-4cae-928b-55615e16adf0`) → `TESTER – WMS` (`Mode A`) → `Owner`
- **Căn cứ bắt buộc đã đồng bộ 100%:**
  - `00_PROJECT_DOCUMENTS/WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.2 – APPROVED theo DEC-23`)
  - `00_PROJECT_DOCUMENTS/DECISION_LOG.md` (`v1.2`) & `00_PROJECT_DOCUMENTS/PROJECT_STATE.md` (`v1.2`)
  - `06_CHECKPOINTS/P0_ROWTRACE_FULL_20261126/P0_ROWTRACE_FULL_ANALYSIS_BE.md` (`QC PASS`)
  - `06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/P0_DEEP_AUDIT_4ITEMS_BE.md` (`EX-01`–`EX-16`, `QC PASS`)
- **Giới hạn tuân thủ:** Chỉ tạo duy nhất tệp này; chưa viết mã nguồn UI chạy thật; không sửa 3 file Excel gốc, không sửa bất kỳ tài liệu nào khác trong `00_PROJECT_DOCUMENTS/*`, không cài phần mềm.

---

## 1. KIẾN TRÚC THÔNG TIN (IA), PHÂN TÁCH TRỰC QUAN `HTMV1` VS `HTMV2` & DESIGN TOKENS

### 1.1. Quy ước định danh, Hạ tầng & Hợp đồng đồng nhất BE ↔ FE (`/api/v1` – `30` endpoints)
- **Plant Codes:** `HTMV1` (`Spare H1.xlsx`), `HTMV2` (`Spare H2.xlsx`).
- **Sync Nodes (3 Máy chủ bắt buộc – Bảo toàn nguyên vẹn):** `CENTRAL_HTMV2`, `LOCAL_HTMV1`, `LOCAL_HTMV2` (trạng thái: `ONLINE | OFFLINE | SYNCING | CONFLICT`).
- **Đối chiếu hạ tầng triển khai (`VPS Ubuntu 24.04` & `Supabase` + `PostgreSQL 16`):** Web App và tầng giao tiếp API được thiết kế tương thích triển khai trên hạ tầng **Linux `VPS Ubuntu 24.04` + `Supabase`** (với **`PostgreSQL 16`** làm lõi DB thống nhất của `Supabase` và cả 3 máy chủ nội bộ `CENTRAL_HTMV2`, `LOCAL_HTMV1`, `LOCAL_HTMV2` — **không phụ thuộc Windows Service**). Việc giữ nguyên 3 máy chủ nội bộ là bắt buộc; topology chi tiết liên kết giữa `VPS Ubuntu 24.04 + Supabase` với 3 máy chủ nội bộ chờ Owner chốt tại `DEC-09`.
- **RBAC Roles:** `ADMIN`, `MANAGER`, `STAFF`.
- **6 hành động nhạy cảm chỉ `ADMIN` được thực thi (UI ẩn/khóa với non-Admin; Backend chặn `HTTP 403`):**
  1. `EDIT_MASTER_DATA` (Sửa dữ liệu)
  2. `MERGE_DUPLICATE_ROWS` (Gộp dòng)
  3. `APPROVE_NEW_ITEM` (Phê duyệt bổ sung mã mới)
  4. `APPROVE_STOCK_UPDATE` (Cập nhật dữ liệu tồn kho)
  5. `RESOLVE_DISCREPANCY` (Quyết định xử lý sai khác)
  6. `ROLLBACK_SNAPSHOT` (Khôi phục phiên bản Snapshot)
- **Bảo toàn tuyệt đối `raw_code`, vai trò `normalized_code` & Cấm tự gộp mã (`COLLISION_HOLD`):**
  - `raw_code` là mã gốc bất biến, luôn được bảo toàn nguyên văn **100%** trên UI và API (giữ nguyên số `0` đầu, dấu `.`, `-`, `_`, khoảng trắng, `NBSP`, `\n`).
  - **`normalized_code` chỉ phục vụ tìm kiếm & phát hiện xung đột (KHÔNG phải khóa `UNIQUE`).**
  - UI **tuyệt đối không có thao tác tự động gộp, tự sửa hoặc cập nhật tồn kho giữa 2 mã khác nhau**; mọi `NORMALIZATION_COLLISION` (`ERR_NORMALIZATION_COLLISION`: `EXACT_NORM_COLLISION` & `SUSPECT_VARIANT_COLLISION`) bắt buộc trạng thái **`COLLISION_HOLD`** đưa vào hàng đợi **`ADMIN`** xác minh.
- **Ánh xạ chính thức `v1.2` (`DEC-23` – khóa cứng trên UI, thay thế `v1.1`):**
  - `THEKHO!Tồn kho tháng 11!E` (`H1`) → đối chiếu `Spare H1!Tổng!AC` (**`TỒN KHO H1 + ES`**, khóa **`HOLD_ES_PENDING`** theo Hướng 2B, cấm ghi đè); `Spare H1!Tổng!AD` = `TỒN KHO H2` (**tham khảo chéo `4b` – Read-Only**).
  - `THEKHO!Tồn kho tháng 11!F` (`H2`) → cập nhật `Spare H2!Tổng!AB` (**`TỒN KHO H2`**, khóa theo `EX-04`, bỏ qua nhãn đảo `AB6="H1"`); `Spare H2!Tổng!AC` = `TỒN KHO H1` (**tham khảo chéo `4b` – Read-Only**, bỏ qua nhãn đảo `AC6="H2"`).

### 1.2. Kiến trúc Thông tin (IA) & Khung Giao diện Toàn cục (App Shell)
- **Phiên đăng nhập & Phê duyệt thiết bị:** Khi mở Web App, người dùng đăng nhập qua `POST /api/v1/auth/login` (kèm định danh thiết bị PC/Laptop `DEC-12`) và lấy hồ sơ vai trò/kho (`ADMIN | MANAGER | STAFF`, `plant_code`) qua `GET /api/v1/auth/me` trước khi dựng App Shell.

```
┌────────────────────────────────────────────────────────────────────────────────────────┐
│ [LOGO WMS]  Kho đang chọn: [HTMV1 (Spare H1) | HTMV2 (Spare H2)]   User: Role (Plant)  │
│ 5-Component Bar: [LAN: LOCAL_H1 | CENTRAL_H2 | LOCAL_H2] + [Cloud: VPS | Supabase]     │
├──────────────┬─────────────────────────────────────────────────────────────────────────┤
│ MENU TRÁI    │  [BANNER NGỮ CẢNH KHO: HTMV1 = HOLD_ES_PENDING | HTMV2 = AB->H2 (EX-04)]│
│ 1. Tổng quan │                                                                         │
│ 2. Dữ liệu   │                        NỘI DUNG MÀN HÌNH LÕI (1–7)                      │
│    nền Spare │                                                                         │
│ 3. Nạp Thẻ   │  • Tối ưu PC/Laptop kho: bảng server-side pagination + virtual scroll   │
│    kho tổng  │  • Sticky cột trái (Mã VT TEXT + Tên VT), nhóm cột thu gọn/mở rộng      │
│ 4. Preview   │  • Font monospace cho cột Mã VT (bảo toàn 12.804 mã số 0 đầu)           │
│    đối chiếu │                                                                         │
│ 5. Duyệt &   │                                                                         │
│    Audit Log │                                                                         │
│ 6. Tính đặt  │                                                                         │
│    & Export  │                                                                         │
│ 7. RBAC & 5  │                                                                         │
│    Thành phần│                                                                         │
└──────────────┴─────────────────────────────────────────────────────────────────────────┘
```

### 1.3. Hệ thống Phân tách Trực quan `HTMV1` vs `HTMV2` & Tối ưu Bảng lớn
| Quy chuẩn | Áp dụng cho `HTMV1` (`Spare H1`) | Áp dụng cho `HTMV2` (`Spare H2`) | Mục tiêu chống nhầm lẫn |
|---|---|---|---|
| **Màu chủ đạo ngữ cảnh** | Xanh dương công nghiệp (`#1D4ED8` / nền `#EFF6FF`) | Xanh ngọc lục bảo (`#0F766E` / nền `#F0FDFA`) | Phân biệt tức thì đang thao tác ở kho nào |
| **Cột tồn kho chính** | `AC` – **`TỒN KHO CHÍNH HTMV1 (H1 + ES)`** + Badge **`HOLD_ES_PENDING`** | `AB` – **`TỒN KHO CHÍNH HTMV2`** + Badge **`KHÓA SCHEMA EX-04`** | Chặn nhầm cột `AB/AC` do tiêu đề `R6` đảo trên H2 |
| **Cột tham khảo chéo `4b`** | `AD` – **`THAM KHẢO HTMV2 (4b – Read-Only)`** (nền xám `#F3F4F6`, tách bên phải) | `AC` – **`THAM KHẢO HTMV1 (4b – Read-Only)`** (nền xám `#F3F4F6`, tách bên phải) | Không lấy tồn chéo tính đặt hàng, không sửa |
| **Hiệu năng bảng `14.537` mã** | Server-side pagination (`50`/`100`/`200` dòng/trang) + Virtual scrolling mượt mà; giữ cố định 2 cột trái (`Mã VT`, `Tên VT`) khi cuộn ngang `36–37` cột; nút `[Hiện/Ẩn nhóm cột phụ]` & `[Chi tiết Drawer]`. | Như trên + định dạng `font-variant-numeric: tabular-nums` và `monospace` cho cột `Mã VT` (`TEXT`, giữ nguyên `0...`). | Vận hành ổn định trên PC/Laptop kho tiêu chuẩn |

### 1.4. Hệ thống Design Tokens & Badge Trạng thái cho `EX-01` – `EX-16`

| Nhóm Token | Mã màu / Biểu tượng | Áp dụng cho Quy tắc / Trạng thái | Hành vi UI đi kèm |
|---|---|---|---|
| **`CRITICAL_BLOCK`** | Đỏ đậm (`#DC2626` / `#FEF2F2`) + Icon Chặn | `EX-03` (`NEGATIVE_STOCK_HOLD`), `Sync CONFLICT`, sai phạm RBAC | Khóa nút cập nhật & tính đặt hàng; hiện banner khẩn |
| **`HOLD_PENDING`** | Cam hổ phách (`#D97706` / `#FFFBEB`) + Icon Tạm giữ | `EX-01`/`EX-02` (`MULTI_ROW_HOLD`), `EX-05` (`HOLD_ES_PENDING`), `EX-13` (`Nhóm 3`), **`NORMALIZATION_COLLISION`** (`ERR_NORMALIZATION_COLLISION`: `EXACT_NORM_COLLISION` & `SUSPECT_VARIANT_COLLISION`) | Chặn ghi đè/gộp tự động; hiển thị song song `raw_code` vs `normalized_code` chờ **`ADMIN` xác minh** |
| **`WARN_ATTENTION`** | Vàng (`#CA8A04` / `#FEFCE8`) + Icon Cảnh báo | `EX-06` (`H2_EXTLINK_ZERO`), `EX-07` (`ERROR_SOURCE`), `EX-08` (vượt `SUM R4`/`AutoFilter`), `EX-09` (`WHITESPACE_OR_NBSP_DIFF`), `EX-10` (`MULTILINE_RAW_CODE`), `EX-12` (`UNASSIGNED`), `EX-14` (`MISSING_MIN_WARN`), `EX-15` (`DIFF 240`) | Gắn tag nguyên nhân; tự đẩy nội dung cảnh báo sang `Thông tin cần sửa` |
| **`LOCKED_IMMUTABLE`** | Xám đá (`#475569` / `#F1F5F9`) + Icon Ổ khóa | `EX-16` (`MIN`, `MAX`, `Mã VT`, `Tên VT`, `ĐVT`, cột nền cố định) & `EX-04` (`AB=H2`) | Vô hiệu hóa chỉnh sửa trong luồng đồng bộ |
| **`READ_ONLY_4B`** | Xám nhạt (`#6B7280` / `#F9FAFB`) + Tag `4b` | `EX-16` (`H1!AD`, `H2!AC`) | Gắn nhãn `"Chỉ tham khảo – Không tính đặt hàng"` |
| **`SUCCESS_READY`** | Xanh lá (`#15803D` / `#F0FDF4`) + Icon Tick | `EX-11` (`TEXT 0...` hợp lệ), `EX-13` (`Nhóm 1` sạch), khớp 1-1 đơn dòng | Cho phép Manager gửi đề xuất hoặc Admin duyệt |

---

## 2. THIẾT KẾ CHI TIẾT 7 MÀN HÌNH LÕI

### Màn hình 1 – Dashboard Tổng quan & Thanh trạng thái 5 Thành phần Hạ tầng (3 Server LAN + VPS/Supabase)
- **Mục tiêu:** Hiển thị bức tranh sức khỏe dữ liệu toàn cục từ `P0-ROWTRACE-FULL` & `P0-DEEP-AUDIT-4ITEMS`, trạng thái kết nối tách bạch 5 thành phần hạ tầng (3 node nội bộ LAN + liên kết `VPS Ubuntu 24.04` / `Supabase` Cloud Mirror) và phản ứng UI theo 3 kịch bản mất mạng.
- **Sơ đồ Wireframe:**
```
┌────────────────────────────────────────────────────────────────────────────────────────┐
│ [5-COMPONENT STATUS BAR | GET /api/v1/sync/status (nodes + cloud_components)]        │
│ LAN (`nodes`): ● LOCAL_HTMV1 [ONLINE|Outbox:0] | ● CENTRAL_HTMV2 [ONLINE] | ● LOCAL_H2 │
│ Cloud (`cloud_components`): ● VPS_GATEWAY [ONLINE] | ● SUPABASE_PG [ONLINE]            │
│                                                                 (Admin Only: [Pull][Push]*)│
├────────────────────────────────────────────────────────────────────────────────────────┤
│ [BANNER MẤT MẠNG ĐỘNG - 3 Kịch bản]:                                                  │
│ (a) Mất Internet ra VPS/Supabase → [VÀNG] LAN 2 nhà máy vẫn chạy 100%                  │
│ (b) Đứt Mas-aio HTMV1↔HTMV2     → [CAM] Mỗi kho chạy Local độc lập + đếm Outbox: N     │
│ (c) Lỗi CENTRAL_HTMV2           → [CAM] Local phục vụ cục bộ + chờ Central phục hồi    │
├────────────────────────────────────────────────────────────────────────────────────────┤
│ [BANNER CAM] HTMV1 (Spare H1!AC): Đang giữ HOLD_ES_PENDING (DEC-23/2B) – Cấm ghi đè    │
├─────────────────┬─────────────────┬─────────────────┬─────────────────┬────────────────┤
│ MÃ LỆCH TỒN KHO │ MÃ MỚI CẦN XÉT  │ TỒN ÂM (KHẨN)   │ MÃ TRÙNG (HOLD) │ UNASSIGNED     │
│   240 mã (DIFF) │ H1: 1.924       │   1 mã (ĐỎ)     │ TK:2 | H1:20    │ H1: 766        │
│ (49/17/112/117) │ H2: 1.473       │ 01-18-4255 (-1) │ H2: 40 mã       │ H2: 2.651      │
├─────────────────┴─────────────────┴─────────────────┴─────────────────┴────────────────┤
│ TRẠNG THÁI ĐỢT ĐỐI CHIẾU GẦN NHẤT (Batch ID)               │ HÀNG ĐỢI CHỜ DUYỆT (4a)   │
│ • HTMV2: Sẵn sàng duyệt cập nhật AB (58 mã cần đặt < MIN)  │ • Đề xuất mã mới          │
│ • HTMV1: Chế độ đối chiếu Read-Only (chờ nguồn ES)         │ • Sai khác / COLLISION_HOLD│
└────────────────────────────────────────────────────────────┴───────────────────────────┘
```
- **Bảng thành phần, 3 Kịch bản mất mạng & Số liệu KPI mặc định:**
  - **Hiển thị 5 thành phần hạ tầng tách bạch từ `GET /api/v1/sync/status`:**
    - Mảng **`nodes`** (`3` máy chủ LAN nội bộ bắt buộc): `LOCAL_HTMV1`, `LOCAL_HTMV2`, `CENTRAL_HTMV2` (`status: ONLINE | OFFLINE | SYNCING | CONFLICT`, `pending_outbox_count`).
    - Mảng **`cloud_components`** (`2` thành phần Cloud Mirror): **`component_id: "VPS_GATEWAY"`** (`VPS Ubuntu 24.04`) và **`component_id: "SUPABASE_PG"`** (`Supabase` Cloud Mirror), với `status: "ONLINE" | "OFFLINE"`.
  - **Hành vi UI trong 3 kịch bản mất mạng:**
    - *(a) Mất Internet ra `VPS` / `Supabase`:* Status Bar đọc mảng **`cloud_components`** cập nhật **`VPS_GATEWAY: OFFLINE`**, **`SUPABASE_PG: OFFLINE`**, hiện thông báo nhẹ *"Mất kết nối Cloud Mirror – toàn bộ thao tác LAN tại HTMV1 & HTMV2 hoạt động 100%"*.
    - *(b) Đứt đường truyền `Mas-aio` giữa `HTMV1 ↔ HTMV2`:* Mỗi nhà máy làm việc cục bộ trên `LOCAL_HTMV1` / `LOCAL_HTMV2` (theo mảng `nodes`), hiển thị bộ đếm `pending_outbox_count` ngay trên Status Bar và cảnh báo `stale_warning` ở dữ liệu tham khảo chéo `4b`.
    - *(c) Lỗi / Offline `CENTRAL_HTMV2`:* `LOCAL_HTMV1` & `LOCAL_HTMV2` tiếp tục phục vụ thao tác kho cục bộ không gián đoạn; UI gắn banner cam *"CENTRAL_HTMV2 đang OFFLINE – giao dịch lưu an toàn tại Local Outbox chờ Central phục hồi"*, khóa trạng thái xác nhận đồng bộ toàn cục.
  - `Tổng mã thực toàn cục`: `14.537` mã (`ALL_3`: `1.115`, `TK+H1`: `4.028`, `TK+H2`: `2.402`, `TK_ONLY`: `4.789`, `H1_ONLY`: `1.822`, `H1+H2`: `61`, `H2_ONLY`: `320`).
  - `KPI Sai khác tồn kho`: **`240`** mã (`49` `H1_AC!=E`, `17` `H1_AD!=F`, `112` `H2_AB!=F`, `117` `H2_AC!=E`).
  - `KPI Mã mới`: **`1.924`** (`H1`: `1.791` N1 / `2` N2 / `131` N3) & **`1.473`** (`H2`: `1.269` N1 / `0` N2 / `204` N3).
  - `KPI Rủi ro giữ chặn`: **`1`** tồn âm (`01-18-4255`), **`2 + 20 + 40`** mã trùng nhiều dòng, **`3.417`** unassigned (`766` H1 + `2.651` H2).
- **Tương tác & RBAC:**
  - Click từng KPI card → điều hướng thẳng sang đúng tab tương ứng trên Màn hình 4 hoặc Màn hình 2.
  - Nút `[Pull]` / `[Push]` đồng bộ 3 máy chủ (`POST /api/v1/sync/push`, `POST /api/v1/sync/pull`, dấu `*`) **CHỈ hiển thị & mở cho `ADMIN`** (`MANAGER` và `STAFF` chỉ xem `Status Bar` qua `GET /api/v1/sync/status` — đọc cả mảng `nodes` & `cloud_components` với `component_id: "VPS_GATEWAY" | "SUPABASE_PG"`, `status: "ONLINE" | "OFFLINE"`, ẩn/khóa nút `[Pull]`/`[Push]`; khi `CONFLICT`, chỉ `ADMIN` mở được màn hình xử lý).
- **Liên kết API:** `GET /api/v1/auth/me`, `GET /api/v1/reconciliations/{batch_id}/summary`, `GET /api/v1/sync/status` *(payload `nodes` + `cloud_components`)*, `POST /api/v1/sync/push`, `POST /api/v1/sync/pull`.

---

### Màn hình 2 – Quản lý Dữ liệu Nền `Spare H1` & `Spare H2` (`Baseline Memory`)
- **Mục tiêu:** Quản lý và tra cứu dữ liệu nền bất biến của từng kho, hiển thị rõ cột tồn kho đích vs cột tham khảo `4b`, tách riêng nhóm `UNASSIGNED`.
- **Sơ đồ Wireframe:**
```
┌─────────────────────────────────────────────────────────────────────────────────────┐
│ Tab Kho: [● HTMV1 (Spare H1 - 7.812 dòng)]  [○ HTMV2 (Spare H2 - 6.591 dòng)]       │
│ Sub-tab: [Danh mục mã chuẩn (7.026 / 3.898)]  [UNASSIGNED: Mã mới & Trống (766/2.651)]│
├─────────────────────────────────────────────────────────────────────────────────────┤
│ [Nếu HTMV1]: Banner CAM: AC = "TỒN KHO H1 + ES" [HOLD_ES_PENDING]. AD = Tham khảo H2 │
│ [Nếu HTMV2]: Banner XANH/VÀNG: Khóa theo EX-04: AB = TỒN KHO H2 (bỏ qua nhãn R6=H1);│
│              AC = Tham khảo H1 [4b] (bỏ qua nhãn R6=H2).                             │
├──────────┬──────────────┬──────┬───────┬───────┬─────────────────┬──────────────────┤
│ Mã VT    │ Tên VT       │ MIN  │ MAX   │ Cột   │ TỒN CHÍNH       │ THAM KHẢO (4b)  │
│ [LOCKED] │ [LOCKED]     │[LOCK]│[LOCK] │ Cờ/Lỗi│ H1:AC / H2:AB   │ H1:AD / H2:AC    │
├──────────┼──────────────┼──────┼───────┼───────┼─────────────────┼──────────────────┤
│ 05-03-127│ Ắc quy...    │  1   │  2    │  —    │ 2 [HOLD_ES]     │ 0 [Read-Only 4b] │
│ 01-18-1520│ ... [Xem\n] │  4   │  8    │ [\n]  │ 3 [H2: AB383]   │ 8 [H1 ref: AC383]│
└──────────┴──────────────┴──────┴───────┴───────┴─────────────────┴──────────────────┘
```
- **Bảng cột hiển thị & Quy chuẩn chống nhầm:**
  - `STT / RowNumber gốc`, `Mã vật tư` (`TEXT`, giữ **`raw_code` bất biến nguyên văn 100%** — số `0` đầu, dấu `.`, `-`, `_`, khoảng trắng, `NBSP`, `\n`; **`normalized_code` chỉ dùng tìm kiếm & phát hiện xung đột, KHÔNG phải khóa `UNIQUE`**; UI tuyệt đối không tự động gộp, sửa hay cập nhật tồn kho giữa 2 mã khác nhau; có nút `[Xem raw \n]` cho `111` mã H1 `MULTILINE_RAW_CODE`, icon `␣` cho `WHITESPACE_OR_NBSP_DIFF` và badge **`COLLISION_HOLD` (`NORMALIZATION_COLLISION` / `ERR_NORMALIZATION_COLLISION`)** khi va chạm `EXACT_NORM_COLLISION` / `SUSPECT_VARIANT_COLLISION`, `LOCKED`), `Tên vật tư` (`LOCKED`), `Đặc điểm KT`, `ĐVT` (`LOCKED`), `Xưởng`, `MIN cố định` (`H1!AA` / `H2!Z` – `LOCKED`), `MAX cố định` (`H1!AB` / `H2!AA` – `LOCKED`), `Tồn kho chính` (`H1!AC` kèm tag `HOLD_ES_PENDING` hoặc `H2!AB` kèm tooltip `EX-04`), `Tồn kho tham khảo (4b)` (`H1!AD` hoặc `H2!AC` kèm nhãn `"Chỉ tham khảo – không tính đặt hàng"`), `Trạng thái lỗi nguồn` (`#N/A/#REF!/#VALUE!`).
  - Tab **`UNASSIGNED`**: Liệt kê đủ `766` dòng `HTMV1` (gồm `765` `"Mã mới..."` + `1` `"Mẫ mới - T11L1"` tại `R2956`) và `2.651` dòng `HTMV2` (gồm `2.650` `"Mã mới..."` như `R4158`/`R4159`/`R2589`/`R4464` + `1` dòng trống `R141`).
- **Tương tác & RBAC:**
  - `ADMIN`: Duy nhất thấy & bấm nút Upload Baseline (`POST /api/v1/baselines/upload`), chỉnh sửa danh mục nền qua luồng quản trị riêng (`EDIT_MASTER_DATA`).
  - `MANAGER`: Chỉ xem kho được phân công (`HTMV1` hoặc `HTMV2`), **ẩn/khóa nút Upload Baseline**; tìm kiếm/lọc theo `Mã VT` (tự nhận biết cả `normalized_code` & `raw_code`), mở Drawer xem toàn bộ `36–37` cột gốc.
  - `STAFF`: Chỉ xem theo phạm vi quyền kho được cấp (`READ-ONLY`), ẩn/khóa nút Upload Baseline.
- **Liên kết API:** `POST /api/v1/baselines/upload`, `GET /api/v1/baselines/{plant_code}/active`, `GET /api/v1/baselines/{plant_code}/items`, `GET /api/v1/baselines/{plant_code}/unassigned`.

---

### Màn hình 3 – Nạp `THẺ KHO TỔNG H1+H2` & Pre-flight Check
- **Mục tiêu:** Kiểm soát toàn vẹn file `THEKHO` trước khi đối chiếu, khóa cứng ánh xạ cột đọc và hiển thị mọi bất thường vùng `SUM`/`AutoFilter`/lỗi công thức.
- **Sơ đồ Wireframe:**
```
┌─────────────────────────────────────────────────────────────────────────────────────┐
│ [UPLOAD ZONE] Chọn file THẺ KHO TỔNG H1+H2 (.xlsx)  →  SHA-256: 5E25C936...         │
├─────────────────────────────────────────────────────────────────────────────────────┤
│ KẾT QUẢ PRE-FLIGHT CHECK (Đọc trực tiếp OpenXML Sheet 2: R5 – R12340 = 12.336 dòng) │
│ [WARN] Vượt SUM R4: Phát hiện 18 dòng cuối (R12323–R12340) cộng thêm +1.071 tồn H2! │
│ [WARN] Vượt AutoFilter (A3:AS12288): Phát hiện 52 dòng cuối (29 E>0=299, 18 F>0=1071)│
│ [INFO] Bỏ qua AutoFilter ẩn Sheet 1: Đọc đủ 24.784 dòng (24.782 dòng đang ẩn lọc)   │
│ [WARN] Lỗi & Link: Bỏ qua 10 ExtLinks; giữ nguyên cờ ERROR_SOURCE (10.411 lỗi gốc)  │
├─────────────────────────────────────────────────────────────────────────────────────┤
│ BẢNG KHÓA CỨNG ÁNH XẠ NGUỒN → ĐÍCH + MAPPING PREVIEW 5 DÒNG MẪU THỰC TẾ             │
│ • THEKHO!E (H1) ──▶ Spare H1!AC [HOLD_ES_PENDING – Chỉ đối chiếu, khóa ghi đè]      │
│ • THEKHO!F (H2) ──▶ Spare H2!AB [TARGET UPDATE – Khóa EX-04, bỏ qua nhãn R6="H1"]   │
│ [Bảng 5 dòng mẫu đối chiếu Mã VT | TK!E | H1!AC | TK!F | H2!AB | H2!AC(4b)]         │
│                        [Upload THEKHO & Chạy Pre-flight/Preview →] (Admin & Manager)│
└─────────────────────────────────────────────────────────────────────────────────────┘
```
- **Bảng cột Pre-flight & Mapping Preview 5 dòng mẫu:**
  - Bảng thống kê kiểm tra: `Sheet đọc`, `Dải dòng thực tế (R5–R12340)`, `Số dòng vượt SUM R4 (18)`, `Số dòng vượt AutoFilter (52)`, `Dòng ẩn S1 bỏ qua lọc (24.782)`, `Mã trùng trên TK S2 (2 mã: 01-18-2723, 05-18-2654)`, `Số mã âm (1: 01-18-4255)`.
  - Bảng 5 dòng mẫu đối chiếu thực tế (ví dụ `01-01-2054`, `01-18-1520`, `01-18-1220`, `05-17-003`, `01-18-3236`) hiển thị giá trị `THEKHO!E/F` song song `Spare H1!AC` và `Spare H2!AB/AC` để chống nhầm cột trước khi bấm chạy.
- **Tương tác & RBAC:**
  - `ADMIN`: Upload `THEKHO` (`POST /api/v1/imports/thekho`), xem Pre-flight, xác nhận Mapping Preview và khởi chạy đối chiếu cả 2 kho.
  - `MANAGER`: **Được thấy & bấm nút Upload `THẺ KHO TỔNG` (`POST /api/v1/imports/thekho`)** để chạy Pre-flight/Preview đối chiếu `READ-ONLY` (không tự ghi đè tồn kho) trong phạm vi kho được gán và gửi đề xuất (`4a`).
  - `STAFF`: Bị ẩn/khóa nút Upload `THEKHO`; chỉ xem trạng thái batch nếu được cấp quyền.
- **Liên kết API:** `POST /api/v1/imports/thekho`, `GET /api/v1/imports/{batch_id}/preflight`.

---

### Màn hình 4 – Preview Đối chiếu & Xử lý đủ 16 Ngoại lệ (`EX-01` – `EX-16`)
- **Mục tiêu:** Màn hình làm việc trung tâm để tra cứu kết quả đối chiếu độc lập theo `Mã VT`, phân loại chính xác toàn bộ 16 ngoại lệ và gửi đề xuất lên Hàng đợi Admin.
- **Sơ đồ Wireframe:**
```
┌─────────────────────────────────────────────────────────────────────────────────────┐
│ Bộ lọc Kho: [Tất cả | HTMV1 | HTMV2]   Tìm Mã VT / Tên VT: [____________]           │
│ 9 TABS ĐỒNG NHẤT API:                                                               │
│ [DIFF (240)] [MULTI_ROW (2+20+40)] [NEGATIVE (1)] [COLLISION] [NEW_G1 (1791/1269)]  │
│ [NEW_G2 (2/0)] [NEW_G3 (131/204)] [UNMATCHED (H1:1822 | H1&H2:61 | H2:320)] [ES_PENDING (8950)]│
├─────────────────────────────────────────────────────────────────────────────────────┤
│ (Ví dụ Tab DIFF - Bắt buộc đủ 6 yếu tố cảnh báo + Nguyên nhân gốc RC1..RC5)        │
│ Mã VT     │ Tên VT  │ Kho  │ Hiện tại vs Mới │ Trường khác │ Cảnh báo & Đề xuất / RC│
├───────────┼─────────┼──────┼─────────────────┼─────────────┼────────────────────────┤
│ 01-01-2054│ ...     │ HTMV2│ AB932: 70 → 0   │ Tồn H2 (AB) │ RC2A | Đề xuất cập nhật│
│ 01-18-4255│ ...     │ HTMV1│ AC6678:0 vs -1  │ Tồn H1 (AC) │ RC5 [NEGATIVE_HOLD ĐỎ] │
│ 05-18-2654│ ...     │H1&H2 │ TK 2 dòng lệch  │ Đa dòng TK  │ RC4 [MULTI_ROW_HOLD]   │
└─────────────────────────────────────────────────────────────────────────────────────┘
```
- **Chi tiết hiển thị theo từng Tab (`tab=` parameter khớp 100% BE – đủ 9 tabs):**
  1. `tab=DIFF` (`240` mã – `EX-15`): Hiển thị đủ **6 yếu tố cảnh báo** (`Mã VT`, `Tên VT`, `Kho H1/H2`, `Hiện tại vs Mới`, `Trường bị khác`, `Cảnh báo & Đề xuất`) + badge nguyên nhân gốc **`RC1A`, `RC1B`, `RC2A..RC2E`, `RC3`, `RC4`, `RC5`**.
  2. `tab=MULTI_ROW` (`MULTI_ROW_HOLD` – `EX-01`, `EX-02`): Hiển thị toàn bộ **`List<RowNumber>`** xếp liền kề trong nhóm mã (`2` mã TK S2, `20` mã H1, `40` mã H2; nổi bật `01-01-3252` 4 dòng H2, `05-18-2654` 2 dòng TK khác giá trị `E=1,F=1` vs `E=0,F=0`). Tuyệt đối không tự gộp.
  3. `tab=NEGATIVE` (`NEGATIVE_STOCK_HOLD` – `EX-03`): Nổi bật đỏ khẩn mã **`01-18-4255`** (`TK!I8364=-1 -> E8364=-1` vs `H1!AC6678=0`), khóa mọi nút cập nhật/tính đặt hàng.
  4. **`tab=COLLISION` (`NORMALIZATION_COLLISION` – `ERR_NORMALIZATION_COLLISION`, trạng thái cứng `COLLISION_HOLD`):** Khẳng định `raw_code` bất biến và `normalized_code` chỉ phục vụ tìm kiếm & phát hiện xung đột (KHÔNG phải khóa `UNIQUE`); UI **tuyệt đối không có nút tự gộp, tự sửa hay cập nhật tồn kho giữa 2 mã khác nhau**. Tách rõ 2 loại cảnh báo để **`ADMIN` xác minh** ở MH5:
     - **`EXACT_NORM_COLLISION`:** Hai hoặc nhiều dòng có `raw_code` khác khoảng trắng/`NBSP`/`\n` nhưng cho cùng `normalized_code` (vd `"02-08-134"` tại `Spare H1!Tổng!B1127` vs `" 02-08-134"` tại `Spare H1!Tổng!B1128`; `"05-18-2654"` tại `THEKHO!Tồn kho tháng 11!B6317` vs `"05-18-2654 "` tại `THEKHO!Tồn kho tháng 11!B6323`).
     - **`SUSPECT_VARIANT_COLLISION`:** Mã mới nghi trùng với mã đã có khi bỏ ký tự phân cách như dấu `.` (vd `05-18-430.1` tại `THEKHO!Tồn kho tháng 11!B3638` vs `05-18-4301` tại `Spare H1!Tổng!B7430`).
     - *Cột bắt buộc trong tab `COLLISION`:* `raw_code` (hiển thị ký tự `␣`/`\n`), `normalized_code`, `normalization_collision_type` (`EXACT_NORM_COLLISION | SUSPECT_VARIANT_COLLISION`), `Địa chỉ ô (TK / Spare)`, `Tên VT`, `Đặc điểm KT`, nút `[Gửi Admin xác minh]`.
  5. `tab=NEW_GROUP_1` (`1.791` H1 / `1.269` H2 – `EX-13`): Hiển thị vị trí đề xuất nối cuối (`sau H1!R7817` / `sau H2!R6597`), cột `MIN = TRỐNG`, `MAX = TRỐNG`, nút `[Gửi đề xuất bổ sung]` (`POST /api/v1/approvals/proposals`).
  6. `tab=NEW_GROUP_2` (`2` H1 / `0` H2 – `EX-13`): Hiển thị đối chiếu bằng chứng ô đích (`05-18-430.1` vs `H1!B7430="05-18-4301"`; `01-18-1606` vs `H1!AE4330="Tồn 2 ,mã 01-18-1606"`).
  7. `tab=NEW_GROUP_3` (`131` H1 / `204` H2 – `EX-13`): Lọc phụ theo `3A` (`9` H1 / `5` H2 trùng tên dòng trống/Mã mới như `01-17-144` vs `H2!B141`), `3B` (`19` H1 / `20` H2 ngoài `SUM`/`AutoFilter`/`WHITESPACE`), `3C` (`103` H1 / `179` H2 có ở kho đối diện).
  8. `tab=UNMATCHED` (`1.822` H1 only + `61` H1&H2 + `320` H2 only): Cảnh báo giữ nguyên tồn cũ do không có trong `THEKHO`.
  9. `tab=ES_PENDING` (`8.950` mã mang cờ `ES_PENDING`, gồm `560` dòng H1 có dấu vết `ES` / `348` khớp TK – `EX-05`): Chỉ hiển thị song song `THEKHO!E` vs `Spare H1!AC`, khóa cứng nút áp dụng cập nhật.
- **Tương tác & RBAC:**
  - `MANAGER`: Lọc xem trong phạm vi kho, bấm `[Gửi đề xuất]` (chọn dòng `NEW_GROUP_1`, hoặc gửi đề xuất xử lý `DIFF`/`MULTI_ROW`).
  - `ADMIN`: Xem toàn bộ 2 kho, tạo hoặc duyệt trực tiếp tại Màn hình 5.
  - `STAFF`: Chỉ xem (`READ-ONLY`) nếu được cấp quyền; không có nút gửi đề xuất.
- **Liên kết API:** `GET /api/v1/reconciliations/{batch_id}/summary`, `GET /api/v1/reconciliations/{batch_id}/items`, `POST /api/v1/approvals/proposals`.

---

### Màn hình 5 – Hàng đợi Phê duyệt Admin (`4a`), Audit Trail 4 yếu tố & Rollback
- **Mục tiêu:** Thực thi khóa quyền quyết định duy nhất của `ADMIN` (`DEC-21/4a`), bảo vệ `HOLD_ES_PENDING` trên `HTMV1`, lưu truy vết 4 yếu tố và hỗ trợ Rollback an toàn.
- **Sơ đồ Wireframe:**
```
┌─────────────────────────────────────────────────────────────────────────────────────┐
│ Sub-tab: [1. Hàng đợi Phê duyệt (4a)]  [2. Nhật ký Audit Trail (4 yếu tố)] [3. Rollback]│
├─────────────────────────────────────────────────────────────────────────────────────┤
│ [KHU VỰC ÁP DỤNG CẬP NHẬT TỒN KHO HÀNG LOẠT - batch-apply-stock]                    │
│ • HTMV2 (Spare H2!AB): [SẴN SÀNG] → [Áp dụng cập nhật tồn kho H2 (Admin Only)]      │
│ • HTMV1 (Spare H1!AC): [LOCKED - HOLD_ES_PENDING] → Nút cập nhật bị KHÓA CỨNG (DEC-23)│
├─────────────────────────────────────────────────────────────────────────────────────┤
│ DANH SÁCH PHIẾU ĐỀ XUẤT (Manager gửi → Admin duyệt)                                 │
│ ID   │ Kho   │ Loại hành động        │ Mã VT      │ Trước → Sau │ Người gửi │ Duyệt │
├──────┼───────┼───────────────────────┼────────────┼─────────────┼───────────┼───────┤
│ RQ-01│ HTMV2 │ APPROVE_STOCK_UPDATE  │ 01-01-2054 │ AB932:70→0  │ mgr_h2    │ [✓][✗]│
│ RQ-02│ HTMV2 │ APPROVE_NEW_ITEM      │ 01-18-3236 │ Cuối(MIN=∅) │ mgr_h2    │ [✓][✗]│
└──────┴───────┴───────────────────────┴────────────┴─────────────┴───────────┴───────┘
```
- **Bảng cột & Cơ chế kiểm soát:**
  - **Hàng đợi Phê duyệt (`4a`):** Hiển thị `request_id`, `plant_code`, `action_type` (5 quyền Admin: `EDIT_MASTER_DATA`, `MERGE_DUPLICATE_ROWS`, `APPROVE_NEW_ITEM`, `APPROVE_STOCK_UPDATE`, `RESOLVE_DISCREPANCY`), `Mã VT`, `Tóm tắt trước → sau`, `Người đề xuất (Manager)`, `Trạng thái`. Bao gồm nhóm phiếu **`COLLISION_HOLD` (`NORMALIZATION_COLLISION` / `ERR_NORMALIZATION_COLLISION`)** — hiển thị nguyên văn `raw_code`, `normalized_code` (chỉ phục vụ đối chiếu, không phải `UNIQUE`), địa chỉ ô, Tên VT & Đặc điểm KT; **tuyệt đối cấm tự động gộp, sửa hoặc cập nhật tồn kho giữa 2 mã khác nhau** khi `ADMIN` chưa xác minh. Với `MANAGER`/`STAFF`, 2 nút `[Phê duyệt]`/`[Từ chối]` và nút `[Áp dụng cập nhật]` bị ẩn/vô hiệu hóa hoàn toàn.
  - **Khóa cứng `HOLD_ES_PENDING`:** Nút `[Áp dụng cập nhật tồn kho HTMV1]` (`batch-apply-stock` cho `HTMV1`) bị khóa cứng (`disabled`) kèm tooltip `"Đang giữ HOLD_ES_PENDING theo DEC-23 – Chờ Owner chốt nguồn ES"`.
  - **Audit Trail đủ 4 yếu tố:** Bắt buộc hiển thị 4 cột: **(1) `Dữ liệu trước & sau` (Diff JSON/Table)**, **(2) `Người thực hiện`**, **(3) `Người phê duyệt`**, **(4) `Thời điểm thay đổi`**, kèm `Lý do quyết định` và `Batch/Snapshot ID`.
  - **Hộp thoại Xác nhận Rollback 2 lớp (`ADMIN` Only):**
    - *Lớp 1:* Chọn `Snapshot ID` (`GET /api/v1/snapshots/{plant_code}`), xem bảng tóm tắt số dòng bị hoàn tác và diff mẫu.
    - *Lớp 2:* Nhập **Lý do Rollback bắt buộc** + nhập lại chính xác mã `Snapshot ID` để kích hoạt nút `[Xác nhận Rollback]`.
- **Liên kết API:** `POST /api/v1/approvals/proposals`, `GET /api/v1/approvals/queue`, `POST /api/v1/approvals/{request_id}/approve`, `POST /api/v1/approvals/{request_id}/reject`, `POST /api/v1/approvals/batch-apply-stock`, `GET /api/v1/audit-logs`, `GET /api/v1/snapshots/{plant_code}`, `POST /api/v1/snapshots/{snapshot_id}/rollback`.

---

### Màn hình 6 – Tính `SL cần đặt` (`EXACT_DECIMAL` + Quy tắc `ĐVT`) & Xuất Báo cáo Excel (`Export`)
- **Mục tiêu:** Tự động tính `SL cần đặt = MAX(0, MIN cố định - Tồn kho mới)` (mặc định giữ nguyên 100% độ chính xác số thập phân, chỉ làm tròn theo quy tắc `ĐVT`/quy cách đã được Admin duyệt), lọc `Tồn kho mới < MIN`, tách riêng cảnh báo thiếu `MIN` và xuất file Excel chuẩn hóa theo từng nhà máy.
- **Sơ đồ Wireframe:**
```
┌─────────────────────────────────────────────────────────────────────────────────────┐
│ Chọn Kho: [● HTMV2 (Sẵn sàng) | ○ HTMV1 (HOLD_ES_PENDING - Khóa tính/xuất chính)]   │
│ Công thức: SL = MAX(0, MIN - Tồn mới) | Mặc định: EXACT_DECIMAL (Giữ nguyên số lẻ)  │
├─────────────────────────────────────────────────────────────────────────────────────┤
│ Tabs: [Cần đặt hàng: Tồn mới < MIN (58 mã H2)]  [Thiếu MIN cố định: 3.328 dòng H2!] │
│       [Giữ đa dòng: MULTI_ROW_HOLD (37)]        [Chặn tồn âm: NEGATIVE_HOLD (0/1)]  │
├──────────┬────────┬─────┬──────────────┬──────────────┬──────────────────────────────────┬────────┬──────┬──────┬───────────┐
│ Mã VT    │Tồn mới │ MIN │ SL GỐC       │ SL ĐẶT*      │ Quy tắc ĐVT áp dụng              │Mục đích│Ng.đặt│Xưởng │Cần sửa/CB*│
│ (TEXT)   │(H2:AB) │ (Z) │(raw_order_qty│(final_order) │(applied_rounding_rule_id/applied)│ [ĐỎ #2]│[ĐỎ#3]│[ĐỎ#4]│ [ĐỎ #5]   │
├──────────┼────────┼─────┼──────────────┼──────────────┼──────────────────────────────────┼────────┼──────┼──────┼───────────┤
│01-01-2054│   0    │ 20  │   20         │   20         │ null / Giữ nguyên thập phân      │Bảo trì │Thịnh │ PS   │Giảm 70→0  │
│01-01-011 │  2.3   │ 10  │   7.7        │   7.7        │ null / Giữ nguyên thập phân      │...     │...   │ ...  │(Không ép) │
├──────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ QUY CÁCH EXPORT SPARE H2 ĐÃ CHỐT (`h2_export_standard` – BẮT BUỘC):                                              │
│ [LOCKED ON] fix_inverted_r6_headers = true  (Chuẩn hóa AB6="H2", AC6="H1" file xuất)                             │
│ [LOCKED ON] include_col5_correction_info = true (Đủ cột đỏ #5 AK: Thông tin cần sửa)                             │
│ [CẢNH BÁO CỨNG] "File Excel gốc Spare H2.xlsx tuyệt đối không bị chỉnh sửa"                              [Xuất] │
└──────────────────────────────────────────────────────────────────────────────────────────────────────────────────┘
```
- **Chi tiết nghiệp vụ & Kiểm soát hiển thị:**
  - **Độ chính xác số thập phân & Làm tròn theo `ĐVT` (`Owner Vấn đề 3`):**
    - Mặc định hệ thống hiển thị và xuất file **giữ nguyên 100% độ chính xác số thập phân (`EXACT_DECIMAL`)**, **KHÔNG mặc định `CEILING` cho toàn bộ**.
    - Bảng Preview (`GET /api/v1/orders/{run_id}/lines`) và Export hiển thị rõ 2 cột/trường: **`SL tính toán gốc (raw_order_qty)`** và **`SL đặt sau quy tắc ĐVT (final_order_qty)`**, đi kèm đầy đủ cặp trường khớp BE là **`applied_rounding_rule_id`** (`UUID | null`) và **`rounding_rule_applied`** (mặc định **`"EXACT_DECIMAL"`** → UI hiển thị `"Giữ nguyên thập phân"`, hoặc mô tả rule `APPROVED` khớp `ĐVT` từ `GET /api/v1/admin/uom-rounding-rules`).
  - **Tab chính (`Tồn mới < MIN`):** Chỉ hiển thị mã đơn dòng, `Tồn kho mới >= 0`, `MIN` hợp lệ, `SL cần đặt > 0` (`58` mã thực tế trên `HTMV2` như `01-01-2054` SL=20, `01-03-077` SL=3, `01-03-094` SL=1, `01-05-065` SL=16, `01-05-283` SL=2).
  - **Tab `Thiếu MIN cố định (MISSING_MIN_WARN)`:** Hiển thị **`3.328`** dòng khớp trên `HTMV2` (và `88` mã trên `HTMV1`) bị trống `MIN`; gắn cảnh báo cấm ép `MIN = 0` (`EX-14`).
  - **Quy cách Export `Spare H2` đã chốt (`Owner Vấn đề 4`):** Khi bấm Export `.xlsx` cho `HTMV2`, UI khóa sẵn chuẩn **`h2_export_standard: { fix_inverted_r6_headers: true, include_col5_correction_info: true, immutable_source_file: true }`** để file xuất mới tự động chuẩn hóa tiêu đề `AB6 = "H2"`, `AC6 = "H1"` và bổ sung đủ cột đỏ thứ 5 (`AK`: `Thông tin cần sửa`), kèm ghi chú cố định: ***"File Excel gốc Spare H2.xlsx tuyệt đối không bị chỉnh sửa"***.
  - **Xem trước đủ 8 nhóm cột bắt buộc + 5 cột tiêu đề đỏ có AutoFilter:** `Mã vật tư (TEXT)`, `Tồn kho mới H1/H2`, `MIN cố định`, và **5 cột đỏ**: `SL cần đặt` (`raw_order_qty` + `final_order_qty` + `applied_rounding_rule_id` + `rounding_rule_applied`), `Mục đích sử dụng`, `Người đặt`, `Xưởng`, `Thông tin cần sửa / cảnh báo`.
  - **Chặn trên `HTMV1`:** Khi `HOLD_ES_PENDING` còn hiệu lực, khóa tính toán/xuất báo cáo chính thức của `HTMV1` (`EX-05`).
- **Tương tác & RBAC:**
  - `ADMIN`: Chạy `POST /api/v1/orders/calculate`, xem quy tắc `ĐVT`, xuất `.xlsx` cả 2 kho theo `h2_export_standard`.
  - `MANAGER`: Xem trước, điền/kiểm tra thông tin 4 cột phụ trợ trong phạm vi kho mình, xuất `.xlsx` (`POST /api/v1/orders/{run_id}/export-xlsx`) kho mình (mặc định được mở nếu không thuộc trạng thái `HOLD_ES_PENDING`).
  - `STAFF`: Xem theo quyền được cấp; **mặc định ẩn/vô hiệu hóa nút Export `.xlsx` (`HTTP 403`)**, chỉ mở nút Export khi được Admin cấp permission tường minh **`EXPORT_ORDER_REPORT`** trong ma trận RBAC `DEC-12`.
- **Liên kết API:** `POST /api/v1/orders/calculate`, `GET /api/v1/orders/{run_id}/lines`, `POST /api/v1/orders/{run_id}/export-xlsx`, `GET /api/v1/admin/uom-rounding-rules`.

---

### Màn hình 7 – Quản trị Phân quyền RBAC, Thiết bị, Quy tắc làm tròn `ĐVT` & Trạng thái 5 Thành phần Hạ tầng
- **Mục tiêu:** Quản lý tài khoản/vai trò/thiết bị PC-Laptop truy cập (`DEC-12`), cấu hình quy tắc làm tròn theo `ĐVT` / quy cách, giám sát 5 thành phần hạ tầng (**3 node nội bộ `CENTRAL_HTMV2`, `LOCAL_HTMV1`, `LOCAL_HTMV2` + liên kết `VPS Ubuntu 24.04` / `Supabase` Cloud Mirror** trên lõi `PostgreSQL 16`) và xử lý `Sync Conflict` khi đường truyền phục hồi.
- **Sơ đồ Wireframe:**
```
┌─────────────────────────────────────────────────────────────────────────────────────┐
│ Sub-tab: [1. Tài khoản & RBAC] [2. Thiết bị] [3. Sync 5 Thành phần] [4. Quy tắc ĐVT]│
├─────────────────────────────────────────────────────────────────────────────────────┤
│ [SUB-TAB 3 - TRẠNG THÁI 5 THÀNH PHẦN HẠ TẦNG & XUNG ĐỘT ĐỒNG BỘ (PostgreSQL 16)]    │
│ • LAN (`nodes`): LOCAL_HTMV1 [ONLINE|Outbox:0] | CENTRAL_HTMV2 [ONLINE] | LOCAL_HTMV2 │
│ • Cloud (`cloud_components`): VPS_GATEWAY [ONLINE] | SUPABASE_PG [ONLINE]           │
│ • Kịch bản mất mạng: (a) Mất Internet VPS/Supabase → LAN 100%; (b) Đứt Mas-aio →    │
│   Local chạy độc lập + đếm Outbox; (c) Lỗi CENTRAL_HTMV2 → Local giữ Outbox chờ hồi │
├─────────────────────────────────────────────────────────────────────────────────────┤
│ Conflict ID: CF-001 | Mã VT: 01-18-1520 | Trường: Tồn kho / Đề xuất (Admin Only)    │
│ ┌─────────────────────────────┬─────────────────────────────┐                       │
│ │ BẢN LOCAL (LOCAL_HTMV2)     │ BẢN CENTRAL (CENTRAL_HTMV2) │                       │
│ │ Giá trị: 3 | User: mgr_h2   │ Giá trị: 5 | User: admin_01 │                       │
│ │ Thời gian: 10:15:22 (Offline)│ Thời gian: 10:18:04        │                       │
│ └─────────────────────────────┴─────────────────────────────┘                       │
│ Quyết định Admin: ( ) Chọn Local  ( ) Chọn Central  ( ) Giá trị chốt tay: [____]    │
│ Lý do bắt buộc: [__________________________]        [Giải quyết xung đột (Audit 4Y)]│
├─────────────────────────────────────────────────────────────────────────────────────┤
│ [SUB-TAB 4 - QUY TẮC LÀM TRÒN THEO ĐVT & QUY CÁCH (Bảng `uom_rounding_rules`)]        │
│ Enum `rounding_mode`: EXACT_DECIMAL | CEILING | ROUND_STEP                           │
│ Enum `status`:        PENDING | APPROVED | DISABLED                                  │
│ ĐVT / Quy cách │ rounding_mode  │ Bước (step_size) │ status   │ Thao tác (*ADMIN)    │
│ Chiếc / Bộ     │ ROUND_STEP     │ 1 (bội số hộp)   │ APPROVED │ [Sửa] / [Tắt]*       │
│ Cuộn / Thùng   │ CEILING        │ — (làm tròn lên) │ PENDING  │ [Duyệt APPROVED]*    │
│ Kg / Lít / Mét │ EXACT_DECIMAL  │ — (giữ thập phân)│ APPROVED │ [Sửa]*               │
│ Mét cũ (nháp)  │ ROUND_STEP     │ 0.5              │ DISABLED │ [Kích hoạt lại]*     │
└────────────────┴────────────────┴──────────────────┴──────────┴──────────────────────┘
```
- **Tương tác & RBAC:**
  - Tab 1 & 2 (`ADMIN` Only): Tạo/sửa User, gán Role (`ADMIN | MANAGER | STAFF`), gán kho (`HTMV1 | HTMV2`), duyệt/thu hồi thiết bị PC/Laptop (`DEC-12`).
  - Tab 3 (`Sync Conflict & Trạng thái 5 Thành phần` – Hạ tầng Linux `Ubuntu 24.04` + `Supabase`/`PostgreSQL 16`, không dùng Windows Service; topology VPS chờ `DEC-09`): Mọi vai trò thấy trạng thái `CONFLICT` và đầy đủ 5 thành phần từ `GET /api/v1/sync/status` — gồm mảng **`nodes`** (`CENTRAL_HTMV2`, `LOCAL_HTMV1`, `LOCAL_HTMV2`) và mảng **`cloud_components`** (`component_id: "VPS_GATEWAY"` & `"SUPABASE_PG"`, `status: "ONLINE" | "OFFLINE"`), nhưng **chỉ `ADMIN`** được bấm `[Pull]`/`[Push]` (`POST /api/v1/sync/pull|push`) và thực thi `POST /api/v1/sync/conflicts/{conflict_id}/resolve` (ghi bắt buộc Audit Trail 4 yếu tố).
  - **Tab 4 (`Quy tắc làm tròn theo ĐVT & Quy cách` – 3 endpoints mới):**
    - `GET /api/v1/admin/uom-rounding-rules`: `ADMIN`, `MANAGER`, `STAFF` được xem bảng quy tắc làm tròn theo `ĐVT` / quy cách.
    - `POST /api/v1/admin/uom-rounding-rules` & `PATCH /api/v1/admin/uom-rounding-rules/{rule_id}`: **CHỈ `ADMIN`** được thêm mới, chỉnh sửa hoặc bật/tắt quy tắc; với `MANAGER` và `STAFF`, nút `[+ Thêm quy tắc ĐVT]` và `[Sửa]` bị ẩn/khóa cứng trên UI (API trả `HTTP 403`).
- **Liên kết API:** `GET/POST/PATCH /api/v1/admin/users`, `GET/POST/PATCH /api/v1/admin/devices`, `GET/POST /api/v1/admin/uom-rounding-rules`, `PATCH /api/v1/admin/uom-rounding-rules/{rule_id}`, `GET /api/v1/sync/status`, `POST /api/v1/sync/push`, `POST /api/v1/sync/pull`, `GET/POST /api/v1/sync/conflicts/{conflict_id}/resolve`.

---

## 3. MA TRẬN KIỂM SOÁT UX CHO `EX-01` – `EX-16` & MA TRẬN PHÂN QUYỀN RBAC

### 3.1. Ma trận kiểm soát UX cho 16 quy tắc ngoại lệ (`EX-01` – `EX-16`)

| Mã QT | Màn hình hiển thị chính | Badge / Token UX | Hành vi UI bắt buộc & Giới hạn thao tác | Quyền quyết định |
|---|---|---|---|---|
| **`EX-01`** | MH1, MH3, MH4 (`MULTI_ROW`) | `HOLD_PENDING` (`MULTI_ROW_HOLD`) | Hiển thị đủ các dòng trùng trên `THEKHO S2` (`01-18-2723`, `05-18-2654`) kèm cờ `*_NEQ_*`; cấm tự chọn 1 dòng. | `ADMIN` |
| **`EX-02`** | MH1, MH2, MH4 (`MULTI_ROW`), MH6 | `HOLD_PENDING` (`MULTI_ROW_HOLD`) | Giữ đủ `List<RowNumber>` xếp liền kề (`20` H1, `40` H2 như `01-01-3252`); khóa tự gộp & khóa tính đặt hàng tự động. | `ADMIN` |
| **`EX-03`** | MH1, MH3, MH4 (`NEGATIVE`), MH6 | `CRITICAL_BLOCK` (`NEGATIVE_STOCK_HOLD`) | Tô đỏ khẩn `01-18-4255` (`TK!I8364=-1 -> E8364=-1`); **chặn cứng** cập nhật đích & tính `SL cần đặt`. | `ADMIN` (+ Thủ kho) |
| **`EX-04`** | MH2, MH3, MH4, MH6 | `LOCKED_IMMUTABLE` (`Khóa EX-04`) | Banner cố định: `H2!AB = Tồn kho H2`, `H2!AC = H1 ref (4b)`, bỏ qua nhãn đảo `R6="H1"/"H2"`. | System / `ADMIN` |
| **`EX-05`** | MH1, MH2, MH3, MH4 (`ES_PENDING`), MH5, MH6 | `HOLD_PENDING` (`HOLD_ES_PENDING`) | Hiển thị đối chiếu `THEKHO!E` cạnh `H1!AC` (`8.950` mã gắn cờ); **khóa cứng nút ghi đè `H1!AC` & xuất đặt hàng H1**. | Owner / `ADMIN` |
| **`EX-06`** | MH3, MH4 (`DIFF`) | `WARN_ATTENTION` (`H2_EXTLINK_ZERO`) | Cảnh báo các ca `Spare H2 = 0` do cắt dải `$4184`/`$5522` + `IFERROR->0` (`31`/`32` mã `RC1A`); đọc thẳng `R5–R12340`. | `ADMIN` duyệt cập nhật |
| **`EX-07`** | MH2, MH3, MH4 | `WARN_ATTENTION` (`ERROR_SOURCE`) | Hiển thị nguyên văn `#N/A`, `#REF!`, `#VALUE!` (`10.411` lỗi gốc); không ép về `0`; chặn tính nếu thuộc `MIN/MAX/Tồn`. | `ADMIN` |
| **`EX-08`** | MH3 (Pre-flight) | `WARN_ATTENTION` (`SUM/Filter lệch`) | Banner nêu rõ `18` dòng ngoài `SUM R4` (`+1.071` H2), `52` dòng ngoài `AutoFilter`, `24.782` dòng ẩn `S1` đã được đọc đủ. | System Parser / `ADMIN` |
| **`EX-09`** | MH2, MH4 (`COLLISION`), MH6 | `HOLD_PENDING` (`NORMALIZATION_COLLISION` / `WHITESPACE_OR_NBSP_DIFF`) | Giữ nguyên `raw_code` 100%, không tự xóa ký tự gộp mã; tách `EXACT_NORM_COLLISION` (vd `"02-08-134"` vs `" 02-08-134"`) vào tab `COLLISION` & đẩy cảnh báo vào `Thông tin cần sửa`. | `ADMIN` xác minh |
| **`EX-10`** | MH2, MH4 (`COLLISION`) | `WARN_ATTENTION` (`MULTILINE_RAW_CODE`) | Nút `[Xem raw \n]` cho `111` mã H1 + `H2!B2589`; bảo toàn `\n` nguyên văn khi xem/xuất; đưa vào `COLLISION` nếu va chạm. | `ADMIN` |
| **`EX-11`** | Toàn bộ MH2–MH6 | `SUCCESS_READY` (`TEXT 0...`) | Font monospace, ép `TEXT 100%` chống rơi số `0` đầu (`12.804` mã) và chống thêm `.0` (`71` mã thuần số). | System Parser (cứng) |
| **`EX-12`** | MH2 (`UNASSIGNED`), MH4 (`NEW_G3`) | `WARN_ATTENTION` (`UNASSIGNED`) | Tách `766` (H1) + `2.651` (H2) dòng `"Mã mới..."`/`"Mẫ mới"`/trống khỏi bảng khớp mã chính thức. | `ADMIN` |
| **`EX-13`** | MH1, MH4 (`NEW_G1/2/3`, `COLLISION`), MH5 | `SUCCESS` (N1) / `HOLD` (N2, N3, `SUSPECT_VARIANT_COLLISION`) | Tách tab Nhóm `2 > 3 > 1`; biến thể nghi vấn như `05-18-430.1` vs `05-18-4301` (`H1!B7430`) gắn `SUSPECT_VARIANT_COLLISION` tại `COLLISION`; Nhóm 1 nối cuối bắt buộc `MIN/MAX = TRỐNG`. | `MANAGER` đề xuất → `ADMIN` |
| **`EX-14`** | MH4, MH6 (`Thiếu MIN`) | `WARN_ATTENTION` (`MISSING_MIN_WARN`) | Tách riêng **`88`** mã H1 & **`3.328`** dòng H2 thiếu `MIN`; **cấm tự gán `MIN = 0`**. | `ADMIN` thiết lập `MIN` |
| **`EX-15`** | MH1, MH4 (`DIFF`), MH5 | `WARN_ATTENTION` (`DIFF 240`) | Bảng **6 yếu tố cảnh báo** + tag `RC1..RC5` cho `240` mã lệch; chỉ cập nhật khi Admin duyệt (`4a`). | `ADMIN` |
| **`EX-16`** | MH2, MH4, MH5, MH6 | `LOCKED` & `READ_ONLY_4B` | Cấm sửa `MIN/MAX/Mã/Tên/ĐVT` & tồn chéo `H1!AD`, `H2!AC`; sai khác `Tên/ĐVT` chỉ xuất ra `Thông tin cần sửa`. | `ADMIN` (luồng riêng) |

### 3.2. Ma trận Ẩn / Hiện & Quyền Thao tác UI theo RBAC (`ADMIN` / `MANAGER` / `STAFF`)

| Chức năng / Nút thao tác UI | `ADMIN` | `MANAGER` *(trong phạm vi kho)* | `STAFF` *(theo quyền được cấp)* |
|---|---|---|---|
| **Xem Dashboard, Status 5 Thành phần (3 Máy chủ LAN + VPS/Supabase) & Pre-flight `THEKHO`** | Toàn quyền (Cả `H1` & `H2`) | Xem (Kho được gán) | Xem (Nếu được cấp) |
| **Upload Baseline nền `Spare H1`/`H2` (`POST /api/v1/baselines/upload`)** | **Hiện & Mở** | **Ẩn / Khóa cứng** *(chỉ xem)* | **Ẩn / Khóa cứng** |
| **Nạp `THẺ KHO TỔNG` chạy Pre-flight/Preview (`POST /api/v1/imports/thekho`)** | **Hiện & Mở** | **Hiện & Mở** *(chạy Preview Read-Only, gửi đề xuất `4a`)* | **Ẩn / Khóa cứng** |
| **Xem Preview đối chiếu 9 tabs (`EX-01`–`EX-16`, gồm tab `COLLISION`) & Tồn chéo `4b`** | **Hiện đủ 2 kho** | **Hiện trong phạm vi kho được gán** *(có nút gửi xác minh `COLLISION`)* | Xem `READ-ONLY` theo quyền |
| **Gửi đề xuất bổ sung mã mới / xử lý sai khác (`POST /api/v1/approvals/proposals`)** | **Hiện & Mở** | **Hiện & Mở** (Kho mình phụ trách) | **Ẩn / Khóa** |
| **5 nút quyết định Admin (`EDIT_MASTER_DATA`, `MERGE_DUPLICATE_ROWS`, `APPROVE_NEW_ITEM`, `APPROVE_STOCK_UPDATE`, `RESOLVE_DISCREPANCY`)** | **DUY NHẤT HIỆN & MỞ** *(Khóa H1 `batch-apply` khi `HOLD_ES_PENDING`)* | **ẨN / KHÓA CỨNG** *(Chỉ xem trạng thái phiếu)* | **ẨN / KHÓA CỨNG** |
| **Xem Audit Trail 4 yếu tố (`GET /api/v1/audit-logs`)** | **Hiện toàn bộ (`H1` & `H2`)** | Hiện lịch sử thuộc kho mình | Xem cơ bản nếu được cấp |
| **Nút `ROLLBACK_SNAPSHOT` (Hộp thoại 2 lớp)** | **DUY NHẤT HIỆN & MỞ** | **ẨN / KHÓA CỨNG** | **ẨN / KHÓA CỨNG** |
| **Tính `SL cần đặt` & Xuất Excel (`POST /api/v1/orders/calculate`, `/export-xlsx`)** | **Hiện & Mở** *(Khóa H1 khi `HOLD_ES_PENDING`)* | Xem trước, điền 4 cột phụ trợ & **Hiện/Mở Xuất `.xlsx` kho mình** | Xem theo quyền; **mặc định Ẩn/Khóa nút Export (`HTTP 403`)**, chỉ mở khi có permission **`EXPORT_ORDER_REPORT`** (`DEC-12`) |
| **Quản trị User/Device, `[Pull]`/`[Push]` (`POST /api/v1/sync/pull|push`) & Giải quyết `Sync Conflict`** | **DUY NHẤT HIỆN & MỞ** | **ẨN / KHÓA** *(chỉ xem `GET /api/v1/sync/status`)* | **ẨN / KHÓA CỨNG** *(chỉ xem `GET /api/v1/sync/status`)* |
| **Xem Quy tắc làm tròn theo `ĐVT` (`GET /api/v1/admin/uom-rounding-rules`)** | **Hiện & Mở** | **Hiện (Read-Only)** | **Hiện (Read-Only)** |
| **Thêm/Sửa Quy tắc làm tròn theo `ĐVT` (`POST/PATCH /api/v1/admin/uom-rounding-rules*`)** | **DUY NHẤT HIỆN & MỞ** | **ẨN / KHÓA CỨNG** *(`HTTP 403`)* | **ẨN / KHÓA CỨNG** *(`HTTP 403`)* |

### 3.3. Bảng Kịch bản Hiển thị & Kiểm thử UI cho 6 Dạng Mã Biên (`TC-CODE-01` – `TC-CODE-08`)

| Mã TC | Dạng mã biên | Ví dụ thực tế & Địa chỉ ô gốc (OpenXML) | Quy chuẩn hiển thị UI & Khẳng định bất biến | Trạng thái / Cờ & Quyền xử lý |
|---|---|---|---|---|
| **`TC-CODE-01`** | **Dấu chấm (`.`)** | `05-18-430.1` (`THEKHO!Tồn kho tháng 11!B3638`) vs `05-18-4301` (`Spare H1!Tổng!B7430`) | Giữ nguyên dấu `.` ở `raw_code` (`"05-18-430.1"` ≠ `"05-18-4301"`); `normalized_code` không xóa dấu `.` và không phải khóa `UNIQUE`. Cấm tự gộp hay cập nhật chéo tồn kho giữa 2 mã. | `SUSPECT_VARIANT_COLLISION` + `NORMALIZATION_COLLISION` (`COLLISION_HOLD` – `tab=COLLISION`) chờ **`ADMIN`** |
| **`TC-CODE-02`** | **Dấu gạch (`-`, `_`, `/`) & Hậu tố phân biệt** | `05-18-830-2Z` (`Spare H1!Tổng!B7577`), `01-ASS05-CĐ` (`Spare H1!Tổng!B1339, B1348`), `01-08-126 đỏ` (`THEKHO!Tồn kho tháng 11!B8117`; `C8117 = "Ống ghen co nhiệt Ø 30 đỏ"`) vs `01-08-126` (`Spare H1!Tổng!B6613`; `C6613 = "Ống ghen co nhiệt Ø 50"`), cộng ca kiểm thử tổng hợp dấu `_` và `/` (`"01_18_430"` vs `"01-18-430"`, `"AB/12"` vs `"AB-12"`) | Render nguyên văn 100% `-`, `_`, `/`, chữ hoa/thường, dấu tiếng Việt & khoảng trắng phân biệt (`"01-08-126 đỏ"` ≠ `"01-08-126"`, `"01_18_430"` ≠ `"01-18-430"`, `"AB/12"` ≠ `"AB-12"`); **không** tự xóa `-`, `_`, `/` hay cắt hậu tố. | Giữ độc lập từng mã; không tự gộp/cập nhật chéo *(chỉ cảnh báo `SUSPECT_VARIANT_COLLISION` / `COLLISION_HOLD` nếu trùng `alnum-only`)* |
| **`TC-CODE-03`** | **Khoảng trắng đầu/cuối (`EXACT_NORM_COLLISION`)** | `"02-08-134"` (`Spare H1!Tổng!B1127`) vs `" 02-08-134"` (`Spare H1!Tổng!B1128`); `"05-18-2654"` (`THEKHO!Tồn kho tháng 11!B6317`) vs `"05-18-2654 "` (`THEKHO!Tồn kho tháng 11!B6323`) | Hiển thị nguyên văn `raw_code` (`white-space: pre` + ký hiệu `␣`); tra cứu qua `normalized_code` không gây lỗi `UNIQUE`, phát hiện `>= 2` `raw_code` cùng `normalized_code` mà không tự sửa `raw_code`. | **`EXACT_NORM_COLLISION`** + `NORMALIZATION_COLLISION` (`COLLISION_HOLD` – `tab=COLLISION`) chờ **`ADMIN`** |
| **`TC-CODE-04`** | **Khoảng trắng nội bộ (`>= 2` space)** | Tập `83` mã có `>= 2` khoảng trắng nội bộ liên tiếp trong `FULL_ITEM_TRACE_INDEX.csv` (vd `Spare H1!Tổng!B157`: `"...48  36  24 12 VAC"`) | Không gom `\s+`, giữ nguyên từng khoảng trắng nội bộ khi hiển thị (`white-space: pre` + ký hiệu `␣`). | Khớp `1–1` chuẩn `normalized_code` Phase 0; tra cứu không trượt mất mã nào trong `83` mã |
| **`TC-CODE-05`** | **Ký tự `NBSP` (`\u00A0`)** | `THEKHO!Mã vật tư!B6 = "\u00A004-18-609"` (`NBSP=1, LEN=10`) | Bảo toàn `\u00A0` nguyên văn trong `raw_code`; hiển thị badge **`NBSP`** / `WHITESPACE_OR_NBSP_DIFF` (`EX-09`) và đẩy cảnh báo sang `Thông tin cần sửa`. | Gắn **`EXACT_NORM_COLLISION`** + **`COLLISION_HOLD`** nếu trùng `"04-18-609"` chờ **`ADMIN`** |
| **`TC-CODE-06`** | **Xuống dòng (`\n` – Multiline)** | `Spare H1!Tổng!B157` (`"Biến áp NOK-500/1250VA\nIn: 415V..."`, đại diện `111` dòng H1) & `Spare H2!Tổng!B2589` (`"Mã mới - \n'01-ME-389"`) | Giữ nguyên `\n` nguyên văn trong DB/UI/Export; hiển thị nút `[Xem raw \n]` (`EX-10`), đưa vào `COLLISION_HOLD` nếu va chạm `normalized_code`. | Gắn **`MULTILINE_RAW_CODE`** (`ADMIN` dùng `EDIT_MASTER_DATA` nếu cần tách mô tả) |
| **`TC-CODE-07`** | **Mã có số `0` đầu (`12.804` mã)** | `Spare H1!Tổng!B6 = "05-03-127"`, `Spare H2!Tổng!B7 = "01-01-2634"` | Render font monospace kiểu `TEXT (@)` 100%, **`0` mất số `0` đầu** (`EX-11`). | `SUCCESS_READY` (`TEXT 0...`) |
| **`TC-CODE-08`** | **Mã thuần số (`71` mã) & Ca biên `"0020"` vs `"20"`** | `Spare H1!Tổng!B2451 = "20"`, `THEKHO!Mã vật tư!B5 = "2563103750"`, cộng ca biên `"0020"` vs `"20"` | Giữ nguyên kiểu `TEXT` + font monospace: **`0` sinh `.0`** (`20.0`) hay ký hiệu khoa học (`2.5631E+09`); **`"0020"` ≠ `"20"`** luôn hiển thị thành 2 mã riêng biệt. | `SUCCESS_READY` (`TEXT 0...` – `EX-11`) |

---

## 4. DANH SÁCH CÂU HỎI CÒN `PENDING` CẦN OWNER CHỐT Ở REVIEW `P1-DESIGN`

*(Đã gỡ bỏ 2 câu hỏi về quy cách Export `Spare H2` và làm tròn `CEILING` vs giữ thập phân vì Owner đã chốt chính thức trong `v1.2`.)*

1. **Topology liên kết `VPS Ubuntu 24.04 + Supabase` với 3 Máy chủ nội bộ (`DEC-09`):**
   - Cách thức kết nối đồng bộ giữa `VPS Ubuntu 24.04 + Supabase` (`PostgreSQL 16`) với 3 máy chủ nội bộ (`CENTRAL_HTMV2`, `LOCAL_HTMV1`, `LOCAL_HTMV2`) qua `Mas-aio`/VPN và vai trò Mirror/Auth/Backup cụ thể của từng node.
2. **Danh mục quy tắc làm tròn theo `ĐVT` / Quy cách thực tế của 2 nhà máy (`MH7`):**
   - Trước khi nạp vào **bảng `uom_rounding_rules`**, kho `HTMV1`/`HTMV2` có danh sách `ĐVT` nào cần làm tròn theo bội số quy cách (hộp/cuộn/bộ) ngoài mặc định `EXACT_DECIMAL`, và mối liên hệ với Mức ưu tiên 2 bước 1% (`DEC-13`).
3. **Thông số thiết bị truy cập PC/Laptop thực tế tại kho (`IT-06`, `H1-08`, `H2-05`):**
   - Độ phân giải màn hình phổ biến (ví dụ `1366×768` hay `1920×1080`), trình duyệt chuẩn (`Chrome` / `Edge`), và số lượng người dùng đồng thời cao điểm tại `HTMV1` / `HTMV2` để chốt mật độ cột mặc định trên bảng Web Demo.
4. **Bổ sung nguồn dữ liệu `ES` (`REQ-EXL-PEND-12` – `HOLD_ES_PENDING`):**
   - Bao giờ Owner cung cấp file/quy tắc nguồn `ES` để mở khóa nút `[Áp dụng cập nhật tồn kho HTMV1]` và luồng tính đặt hàng tự động cho `HTMV1` trên Màn hình 5 & Màn hình 6?

---

## 5. CHANGE LOG (`v1.0 → v1.3.1`)

| Phiên bản | Ngày | Nội dung thay đổi |
|---|---|---|
| `v1.0` | 2026-11-26 | Khởi tạo thiết kế UI/UX `Phase 1` (7 màn hình, 8 tabs Preview, 27 endpoints `/api/v1`, ma trận `EX-01`–`EX-16`). |
| `v1.1` | 2026-11-26 | Vá QC Vòng 1 (`P1-DESIGN-FE-FIX1`): đóng `BUG-P1-001` (RBAC 4 luồng Upload Baseline / Upload THEKHO / Sync Push-Pull / Export `EXPORT_ORDER_REPORT`), `BUG-P1-002` (`01-01-2054 = RC2A`), `BUG-P1-003` (`UNMATCHED (H1:1822 \| H1&H2:61 \| H2:320)`). |
| `v1.2` | 2026-11-26 | Cập nhật 4 yêu cầu của Owner (`P1-DESIGN-FE-V1.2`) & Vá đồng bộ `P1-DESIGN-FE-V1.2-FIX1` (`BUG-P1-004`, `BUG-P1-005`, `BUG-P1-006`): `NORMALIZATION_COLLISION` + 9 tabs (`tab=COLLISION`, `normalization_collision_type`), đối chiếu `VPS Ubuntu 24.04 + Supabase` (`PostgreSQL 16`, `0` Windows Service), `EXACT_DECIMAL` (`applied_rounding_rule_id` + `rounding_rule_applied`), 3 API `uom_rounding_rules` (`30` endpoints, enum `EXACT_DECIMAL\|CEILING\|ROUND_STEP` & `PENDING\|APPROVED\|DISABLED`), Export `Spare H2` chuẩn hóa (`AB6="H2"`, `AC6="H1"`, cột `AK`). |
| `v1.3` | 2026-11-26 | Đồng bộ 2 nội dung hoàn thiện theo yêu cầu Owner (`P1-DESIGN-FE-V1.3`, giữ nguyên 100% phần đã `QC PASS` ở `v1.2 Fixed`): (1) `raw_code` bất biến, `normalized_code` chỉ tìm kiếm & phát hiện xung đột, cấm tự gộp, thêm Mục 3.3 (`TC-CODE-01`–`TC-CODE-08`); (2) Tách bạch 5 thành phần hạ tầng & 3 kịch bản mất mạng. |
| **`v1.3.1`** | **2026-11-26** | **Vá đồng bộ QC `P1-DESIGN-FE-V1.3-FIX1` (`BUG-P1-007`, `BUG-P1-008`, `BUG-P1-009`):**<br>1. Chuẩn hóa 100% bảng 8 ca **`TC-CODE-01` – `TC-CODE-08`** (§3.3) khớp BE & OpenXML gốc (`THEKHO!Tồn kho tháng 11!B3638/B8117/B6317/B6323`, `Spare H1!Tổng!B7430/B7577/B1339, B1348/B6613/B1127/B1128/B157/B6/B2451`, `Spare H2!Tổng!B2589/B7`, `THEKHO!Mã vật tư!B6="\u00A004-18-609"/B5`, bổ sung ca kiểm thử `_`, `/` và `"0020"` vs `"20"`, bỏ `[ 04-18-609]`).<br>2. Tham chiếu chính xác mảng **`cloud_components`** (`component_id: "VPS_GATEWAY"` & `"SUPABASE_PG"`, `status: "ONLINE" \| "OFFLINE"`) cùng **`nodes`** trong payload `GET /api/v1/sync/status` tại `MH1` & `MH7` (`BUG-P1-009`, giữ nguyên `30` endpoints).<br>3. Hygiene nhãn `7. RBAC & 5 Thành phần` (§1.2) và `Status 5 Thành phần (3 Máy chủ LAN + VPS/Supabase)` (§3.2). |

---

*Hết tài liệu thiết kế `00_PROJECT_DOCUMENTS/P1_DESIGN_FRONTEND_UI_UX.md` (`v1.3.1`).*
