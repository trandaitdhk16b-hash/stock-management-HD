# BÁO CÁO KIỂM ĐỊNH ĐỘC LẬP `P1-DESIGN-QC` (THIẾT KẾ PHASE 1 – VÒNG 1)

- **Người ghi hồ sơ:** `BOSS – WMS` (theo cơ chế Mode A `DEC-20` – `TESTER – WMS` Read-Only tuyệt đối, `0` file sửa/tạo/xóa)
- **Đơn vị kiểm định độc lập:** `TESTER – WMS` (`a120b2aa-b2f3-47e7-ad37-b4497b437a20`)
- **Task ID:** `P1-DESIGN-QC` (Vòng 1)
- **Thời điểm tiếp nhận:** `2026-11-26T14:32:17+07:00` (`2026-11-26T07:32:17Z`)
- **Hậu kiểm Mode A của BOSS:** `PASS` (`git status --ignored -s`, `git diff --stat`, `Get-FileHash SHA256` xác nhận `0` file bị Tester thay đổi, `3/3` Workbook gốc giữ nguyên `SHA-256`)

---

## VÒNG 1 – NGUYÊN VĂN BÁO CÁO TỪ `TESTER – WMS` (`FAILED` – `BUG-P1-001`, `BUG-P1-002`, `BUG-P1-003`)

- **Tài liệu được kiểm định:**
  1. `00_PROJECT_DOCUMENTS/P1_DESIGN_BACKEND_DB_API_SYNC.md` (`WMS-P1-DES-BE-001`, `341` dòng)
  2. `00_PROJECT_DOCUMENTS/P1_DESIGN_FRONTEND_UI_UX.md` (`WMS-P1-DES-FE-001`, `349` dòng)
- **Kết luận QC (Vòng 1):** **`FAILED`** *(Cả BE và FE đều **0% tái phát nhầm cột `AB/AC`**, khớp **27/27 endpoint `/api/v1/...`**, phủ đủ **16/16 quy tắc `EX-01`–`EX-16`** và kiến trúc 3 máy chủ + `HOLD_ES_PENDING`; NHƯNG phát hiện **`3` lỗi thực tế (`BUG-P1-001` [Major], `BUG-P1-002` [Medium], `BUG-P1-003` [Minor])** về xung đột RBAC BE↔FE, gán nhầm nguyên nhân gốc `RC2E` thay vì `RC2A` cho mã `01-01-2054`, và lệch quy chuẩn `normalized_code` / nhãn wireframe `UNMATCHED`.)*
- **Danh sách file đã sửa:** Không có – Read-Only (Mode A) (`0` file sửa/tạo/xóa; `0` code chạy thật; `0` DB thực tế được tạo).

### 1. Xác minh Toàn vẹn 3 Workbook gốc (`SHA-256` bất biến 100%)

| Workbook | SHA-256 kiểm định | Trạng thái |
| :--- | :--- | :--- |
| `Spare H1.xlsx` | `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922` | NGUYÊN VẸN (`100%`) |
| `Spare H2.xlsx` | `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` | NGUYÊN VẸN (`100%`) |
| `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` | `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` | NGUYÊN VẸN (`100%`) |

### 2. Kết quả Kiểm định theo 5 Tiêu chí Bắt buộc

| Tiêu chí | Kết quả | Tóm tắt bằng chứng đối chiếu |
|---|---|---|
| **1. Zero-Relapse Ánh xạ Cột (`DEC-23`/`v1.2`)** | **`PASS (100%)`** | Cả BE (`plants`, `baseline_items`, `EX-04`, `Cụm 4/6`) lẫn FE (`Mục 1.1/1.3`, `MH2–MH6`) đều khóa cứng `Spare H2!AB = TỒN KHO H2`, `Spare H2!AC = H1 (4b)`, `Spare H1!AC = H1 + ES (HOLD_ES_PENDING)`, `Spare H1!AD = H2 (4b)`, `THEKHO S2 E = H1, F = H2`; tra cứu độc lập theo `Mã VT`. |
| **2. Hợp đồng API & Từ vựng BE ↔ FE** | **`FAILED`** *(-> `BUG-P1-001`)* | • **Khớp:** `27/27` endpoint `/api/v1/...`, method, 3 Sync Nodes (`CENTRAL_HTMV2`, `LOCAL_HTMV1`, `LOCAL_HTMV2`), `tab=` (`8` tabs), `h2_export_options`, `error_code` (`ERR_ES_PENDING`, `ERR_MULTI_ROW_HOLD`, `ERR_NEGATIVE_STOCK`, ...), 5+1 quyền Admin.<br>• **Lệch nghiêm trọng (`BUG-P1-001`):** Xung đột phân quyền RBAC giữa BE và FE ở 3 cụm: `Upload Baseline/THEKHO` (BE cho `MANAGER`, FE ẩn/khóa `MANAGER`), `Sync Pull/Push` (BE chỉ cho `ADMIN/SYNC_SERVICE`, FE cho `MANAGER`), `Export Excel` (BE dòng 198/295 chỉ cho `ADMIN/MANAGER`, FE cho `STAFF`). |
| **3. Bao phủ `EX-01`–`EX-16` & Số liệu thực tế `P0`** | **`FAILED`** *(-> `BUG-P1-002`, `BUG-P1-003`)* | • Bao phủ đủ `16/16` quy tắc `EX-01..EX-16` và các số liệu `P0` (`14.537`, `3.417 [766/2.651]`, `240 [49/17/112/117]`, `1.924 [1.791/2/131]`, `1.473 [1.269/0/204]`, `2+20+40`, `18` `+1.071`, `52`, `24.782`, `3.328`, `58`, `111` multiline, `01-18-4255`, `05-18-430.1`, `01-18-1606`, `01-17-144`).<br>• **Sai ví dụ (`BUG-P1-002`):** Cả BE (dòng 260) & FE (dòng 186) ghi nhầm `01-01-2054` là **`RC2E`** trong khi thực tế `INVENTORY_DIFF_ROOT_CAUSE.csv` dòng 10 là `ALL_3_TK_H1_H2` -> **`RC2A_TIMELINE_H2_STALE_05_11_VS_16_25`**.<br>• **Lệch kỹ thuật (`BUG-P1-003`):** BE dùng `\s+` làm thay đổi `83` mã có `>=2` space nội bộ so với chuẩn P0; wireframe FE MH4 dòng 181 ghi `[UNMATCHED (1822/320)]` bỏ sót `61` mã `H1&H2`. |
| **4. Kiến trúc 3 Máy chủ, RBAC (`4a`), Audit 4Y, Rollback & `ES PENDING`** | **`PASS (100%)`** | `PostgreSQL TEXT` giữ `0` đầu/`\n`, PK UUID + `source_row_index`, `MIN/MAX` immutable, `sync_outbox`/`sync_inbox`/`sync_conflicts` không silent LWW, `snapshots` + Rollback 2 lớp, Audit 4 yếu tố append-only, chặn cứng `HTMV1` bằng `409 ERR_ES_PENDING`, giữ đúng các điểm `PENDING` cho Owner (`ES`, `h2_export_options`, làm tròn, `DEC-08..12`). |
| **5. Toàn vẹn & Chuẩn Mode A** | **`PASS (100%)`** | `0` Excel gốc bị chạm, `0` code chạy thật, `0` file sửa/tạo/xóa bởi TESTER. |

### 3. Phiếu Lỗi Độc Lập (`BUG-P1-001`, `BUG-P1-002`, `BUG-P1-003`)

#### `BUG-P1-001`
- **ID:** `BUG-P1-001`
- **Severity:** `Major`
- **Module / Location:**
  - `00_PROJECT_DOCUMENTS/P1_DESIGN_BACKEND_DB_API_SYNC.md`: Mục 5.1 (dòng 198), Cụm 1 (dòng 207), Cụm 2 (dòng 213), Cụm 3 (dòng 240), Cụm 6 (dòng 295), Cụm 7 (dòng 312–313).
  - `00_PROJECT_DOCUMENTS/P1_DESIGN_FRONTEND_UI_UX.md`: MH1 (dòng 107), MH2 (dòng 135–136), MH3 (dòng 159, 166–167), MH6 (dòng 266), Mục 3.2 (dòng 324, 330, 331).
- **Steps to Reproduce:**
  1. Đối chiếu từng role (`ADMIN`, `MANAGER`, `STAFF`) được phép gọi trên từng endpoint của BE Mục 5.1–5.2 với ma trận Ẩn/Hiện & Quyền thao tác UI trên FE Màn hình 1–7 và Mục 3.2.
- **Expected Result:** Quyền thực thi API ở Back-End và quyền hiển thị/kích hoạt nút ở Front-End phải khớp tuyệt đối 100% cho cả 3 vai trò (`ADMIN`, `MANAGER`, `STAFF`), không để UI mở nút mà API trả `403`, hoặc API mở quyền mà UI khóa ẩn.
- **Actual Result:** Có `3` xung đột RBAC trực tiếp giữa BE và FE:
  1. **`POST /api/v1/baselines/upload` & `POST /api/v1/imports/thekho`:** BE (dòng 198, 207, 213, 240) cho phép `ADMIN`/`MANAGER` (kể cả token mẫu `manager_h2` có `"UPLOAD_THEKHO"`), nhưng FE (dòng 135–136, 159, 166–167, 324) chỉ mở cho `ADMIN` và ẩn/khóa `MANAGER`.
  2. **`POST /api/v1/sync/push` & `POST /api/v1/sync/pull`:** BE (dòng 312–313) chỉ cho `SYNC_SERVICE`/`ADMIN`, nhưng FE (dòng 107, 331) hiển thị nút `[Pull]`/`[Push]` cho `MANAGER` thao tác.
  3. **`POST /api/v1/orders/{run_id}/export-xlsx`:** BE (dòng 198, 295) chỉ ghi `ADMIN`/`MANAGER` (dòng 198 cấm `STAFF` với `403 ERR_FORBIDDEN_ROLE`), nhưng FE (dòng 266, 330) lại thiết kế `STAFF` có thể xuất file nếu được cấp quyền (`DEC-12`).
- **Evidence:** Đối chiếu trực tiếp dòng 198/207/213/240/295/312–313 (`P1_DESIGN_BACKEND_DB_API_SYNC.md`) vs dòng 107/135–136/159/166–167/266/324/330–331 (`P1_DESIGN_FRONTEND_UI_UX.md`).

#### `BUG-P1-002`
- **ID:** `BUG-P1-002`
- **Severity:** `Medium`
- **Module / Location:**
  - `00_PROJECT_DOCUMENTS/P1_DESIGN_BACKEND_DB_API_SYNC.md`: Mục 5.2 – Cụm 3, ví dụ JSON dòng 248–266 (cụ thể dòng 260).
  - `00_PROJECT_DOCUMENTS/P1_DESIGN_FRONTEND_UI_UX.md`: Màn hình 4 – Wireframe Tab `DIFF` (dòng 186).
- **Steps to Reproduce:**
  1. Kiểm tra mã ví dụ `01-01-2054` trong `06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/INVENTORY_DIFF_ROOT_CAUSE.csv` (dòng 10, đã QC PASS).
  2. Đối chiếu trường `root_cause` trong JSON mẫu của BE (dòng 260) và cột `Cảnh báo & Đề xuất / RC` trong Wireframe FE (dòng 186).
- **Expected Result:** Với mã `01-01-2054` (`ALL_3_TK_H1_H2`: `H2!AB932=70` mốc `05-11`, `H1!AD5075=0` mốc `16-11`, `TK!F1342=0` mốc `25-11`), nguyên nhân gốc phải ghi là **`RC2A_TIMELINE_H2_STALE_05_11_VS_16_25`** (`RC2A`).
- **Actual Result:** Cả BE (dòng 260: `"root_cause": "RC2E_H2_VS_TK_SNAPSHOT_DIFF"`) và FE (dòng 186: `RC2E`) đều gán sai `01-01-2054` vào nhóm `RC2E`.
- **Evidence:** `INVENTORY_DIFF_ROOT_CAUSE.csv` dòng 10: `01-01-2054, ..., ALL_3_TK_H1_H2, ..., E1342=20, AC5075=20, AC932=20, F1342=0, AB932=70, AD5075=0, ..., RC2A_TIMELINE_H2_STALE_05_11_VS_16_25`.

#### `BUG-P1-003`
- **ID:** `BUG-P1-003`
- **Severity:** `Minor`
- **Module / Location:**
  - `00_PROJECT_DOCUMENTS/P1_DESIGN_BACKEND_DB_API_SYNC.md`: Mục 2.2 dòng 81 (`normalized_code`).
  - `00_PROJECT_DOCUMENTS/P1_DESIGN_FRONTEND_UI_UX.md`: Màn hình 4 – Wireframe dòng 181 (`[UNMATCHED (1822/320)]`).
- **Steps to Reproduce:**
  1. Áp biểu thức BE dòng 81 `trim(regex_replace(replace(raw, '\u00A0', ' '), '\s+', ' '))` lên toàn bộ `14.537` mã trong `FULL_ITEM_TRACE_INDEX.csv` (chuẩn P0 đã QC PASS).
  2. Kiểm tra nhãn tổng số tab `UNMATCHED` trên Wireframe FE dòng 181 so với mô tả chi tiết dòng 198 và API `summary`.
- **Expected Result:** Công thức chuẩn hóa `normalized_code` của Phase 1 phải tương thích 1–1 với tập chuẩn `14.537` mã đã khóa tại Phase 0 (`replace(\u00A0 -> ' ')`, `replace([\r\n]+ -> ' ')`, `trim`) để tránh lệch khóa; nhãn wireframe FE dòng 181 phải phản ánh đủ 3 nhóm unmatched (`1.822` H1 only / `61` H1&H2 / `320` H2 only).
- **Actual Result:**
  1. BE dòng 81 gom mọi khoảng trắng liên tiếp `\s+` thành `' '` — kiểm tra trên `FULL_ITEM_TRACE_INDEX.csv` cho thấy có **`83` mã** chứa `>= 2` khoảng trắng nội bộ liên tiếp (`0` va chạm hợp nhất, nhưng sẽ làm sai khác chuỗi `normalized_code` so với khóa CSV P0 nếu đối chiếu trực tiếp).
  2. FE dòng 181 ghi `[UNMATCHED (1822/320)]` làm ẩn mất `61` mã thuộc `H1_AND_H2_NO_TK` (dù dòng 198 có nêu).
- **Evidence:** Chạy kiểm tra trực tiếp trên `FULL_ITEM_TRACE_INDEX.csv` (`14.537` dòng): `P0 normalized_codes with >=2 internal spaces = 83, \s+ collapse collisions = 0`; FE dòng 181 vs dòng 198.

---

## RETEST 1 – NGUYÊN VĂN BÁO CÁO TỪ `TESTER – WMS` (`PASS` – `BUG-P1-001`, `BUG-P1-002`, `BUG-P1-003` CLOSED)

- **Task ID:** `P1-DESIGN-QC-RETEST1`
- **Thời điểm tiếp nhận:** `2026-11-26T15:31:56+07:00` (`2026-11-26T08:31:56Z`)
- **Đơn vị thực hiện:** `TESTER – WMS` (`a120b2aa-b2f3-47e7-ad37-b4497b437a20`) – Mode A Read-Only tuyệt đối (`DEC-20`)
- **Hậu kiểm Mode A của BOSS (sau Retest 1):** `PASS` (`git status --ignored -s`, `git diff --stat`, `Get-FileHash SHA256` xác nhận `0` file bị Tester thay đổi, `3/3` Workbook gốc giữ nguyên `SHA-256`)
- **Tài liệu được kiểm định:**
  1. `00_PROJECT_DOCUMENTS/P1_DESIGN_BACKEND_DB_API_SYNC.md` (`v1.1`, `343` dòng)
  2. `00_PROJECT_DOCUMENTS/P1_DESIGN_FRONTEND_UI_UX.md` (`v1.1`, `350` dòng)
- **Kết luận Retest 1:** **`PASS (100% đối chiếu BE ↔ FE ↔ DEC-23 khớp tuyệt đối, 0 regression)`**
  - `BUG-P1-001` (`Major`): **`CLOSED (VERIFIED)`**
  - `BUG-P1-002` (`Medium`): **`CLOSED (VERIFIED)`**
  - `BUG-P1-003` (`Minor`): **`CLOSED (VERIFIED)`**
- **Danh sách file đã sửa:** Không có – Read-Only (Mode A) (`0` file sửa/tạo/xóa; `0` code chạy thật; `0` DB tạo).

### 1. Xác minh Toàn vẹn 3 Workbook gốc (`SHA-256` trước == sau)

| Workbook | SHA-256 kiểm định | Trạng thái |
| :--- | :--- | :--- |
| `Spare H1.xlsx` | `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922` | NGUYÊN VẸN (`100%`) |
| `Spare H2.xlsx` | `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` | NGUYÊN VẸN (`100%`) |
| `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` | `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` | NGUYÊN VẸN (`100%`) |

### 2. Xác minh chi tiết từng hạng mục Retest 1

#### (1) Xác minh đóng `BUG-P1-001` (`Major`) — **`CLOSED (VERIFIED)`**
Đối chiếu toàn văn BE Mục 5.1–5.2 (`dòng 195–317`) vs FE MH1–MH7 & Mục 3.2 (`dòng 87–333`) khớp `100%` cả `4` luồng phân quyền:
- **`POST /api/v1/baselines/upload`:** BE (`dòng 198, 209, 215`) & FE (`MH2 dòng 135–137`, `Mục 3.2 dòng 324`) đều khóa **`ADMIN` ONLY**; `MANAGER`/`STAFF` bị ẩn/khóa nút UI và trả `HTTP 403 ERR_FORBIDDEN_ROLE` (`MANAGER` không có `UPLOAD_BASELINE`).
- **`POST /api/v1/imports/thekho`:** BE (`dòng 199, 209, 242`) & FE (`MH3 dòng 159, 166–168`, `Mục 3.2 dòng 325`) đều cho phép **`ADMIN` & `MANAGER`** chạy đối chiếu Pre-flight/Preview `READ-ONLY` và gửi đề xuất `4a`; `STAFF` bị ẩn/khóa UI & `403`.
- **`POST /api/v1/sync/push` & `POST /api/v1/sync/pull`:** BE (`dòng 197, 201, 314–315`) & FE (`MH1 dòng 87, 107`, `MH7 dòng 291`, `Mục 3.2 dòng 332`) đều khóa **`ADMIN` & `SYNC_SERVICE` ONLY**; `MANAGER`/`STAFF` chỉ xem `GET /api/v1/sync/status`, ẩn/khóa `[Pull]`/`[Push]` & trả `HTTP 403 ERR_FORBIDDEN_ADMIN_ONLY`.
- **`POST /api/v1/orders/{run_id}/export-xlsx`:** BE (`dòng 200, 297`) & FE (`MH6 dòng 264–266`, `Mục 3.2 dòng 331`) đều đồng nhất **`ADMIN` & `MANAGER` mặc định**; **`STAFF`** mặc định bị ẩn/vô hiệu hóa & `HTTP 403`, chỉ mở khi `ADMIN` cấp permission tường minh **`EXPORT_ORDER_REPORT`** (`DEC-12`).

#### (2) Xác minh đóng `BUG-P1-002` (`Medium`) — **`CLOSED (VERIFIED)`**
- BE Cụm 3 (`dòng 252, 262`): `"normalized_code": "01-01-2054"`, `"root_cause": "RC2A_TIMELINE_H2_STALE_05_11_VS_16_25"`.
- FE MH4 Wireframe (`dòng 186`): `| 01-01-2054 | ... | HTMV2 | AB932: 70 → 0 | Tồn H2 (AB) | RC2A | Đề xuất cập nhật |`.
- Khớp `100%` với `INVENTORY_DIFF_ROOT_CAUSE.csv` dòng 10.

#### (3) Xác minh đóng `BUG-P1-003` (`Minor`) — **`CLOSED (VERIFIED)`**
- BE Mục 2.2 (`dòng 81`): `normalized_code = trim(regex_replace(replace(raw_code, '\u00A0', ' '), '[\r\n]+', ' '))` — không gom `\s+`, giữ nguyên khoảng trắng nội bộ khớp `100%` `83` mã có `>= 2` space nội bộ trong tập `14.537` mã chuẩn P0.
- FE MH4 Wireframe (`dòng 181`): `[UNMATCHED (H1:1822 | H1&H2:61 | H2:320)]` hiển thị đủ `3` nhánh khớp API `summary`.

#### (4) Regression tổng thể (`0` lỗi phát sinh)
- **Zero-Relapse `AB/AC` (`DEC-23`/`v1.2`):** `100%` nhất quán `Spare H2!AB = TỒN KHO H2`, `Spare H2!AC = H1 (4b)`, `Spare H1!AC = H1 + ES (HOLD_ES_PENDING)`, `Spare H1!AD = H2 (4b)`.
- **API Endpoints:** `27/27` endpoint `/api/v1/...` khớp `1–1` giữa BE và FE; `3` Sync Nodes (`CENTRAL_HTMV2`, `LOCAL_HTMV1`, `LOCAL_HTMV2`), đủ `16/16` quy tắc `EX-01..EX-16`.

### 3. Kết luận bàn giao
- Bộ tài liệu Thiết kế `Phase 1` (`P1_DESIGN_BACKEND_DB_API_SYNC.md v1.1` & `P1_DESIGN_FRONTEND_UI_UX.md v1.1`) **ĐẠT CHUẨN QC (`PASS`)**, sẵn sàng để BOSS tổng hợp trình **Owner** nghiệm thu trước khi lập trình Web Demo.
- **Danh sách file đã sửa:** Không có – Read-Only (Mode A) (`0` file sửa/tạo/xóa).

---

## ĐỢT KIỂM ĐỊNH `v1.2` (4 YÊU CẦU OWNER) – VÒNG 1 (`P1-DESIGN-QC-V1.2` – `FAILED`: `BUG-P1-004`, `BUG-P1-005`, `BUG-P1-006`)

- **Task ID:** `P1-DESIGN-QC-V1.2`
- **Thời điểm tiếp nhận:** `2026-11-26T18:05:00+07:00` (`2026-11-26T11:05:00Z`)
- **Đơn vị thực hiện:** `TESTER – WMS` (`a120b2aa-b2f3-47e7-ad37-b4497b437a20`) – Mode A Read-Only tuyệt đối (`DEC-20`)
- **Hậu kiểm Mode A của BOSS:** `PASS` (`git status --ignored -s`, `git diff --stat`, `Get-FileHash SHA256` xác nhận `0` file bị Tester thay đổi, `3/3` Workbook gốc giữ nguyên `SHA-256`)
- **Đối tượng kiểm định:** `00_PROJECT_DOCUMENTS/P1_DESIGN_BACKEND_DB_API_SYNC.md` (`v1.2`, `388` dòng) & `00_PROJECT_DOCUMENTS/P1_DESIGN_FRONTEND_UI_UX.md` (`v1.2`, `383` dòng)
- **Kết luận chính thức (Vòng 1 `v1.2`):** **`FAILED`** *(Yêu cầu 2, 4, 5 `PASS`; phát hiện `3` lỗi lệch tên trường & enum hợp đồng BE ↔ FE: `BUG-P1-004` [HIGH], `BUG-P1-005` [HIGH], `BUG-P1-006` [MEDIUM]).*
- **Danh sách file đã sửa:** Không có – Read-Only (Mode A)

### 1. Tổng hợp kết quả 5 nhóm tiêu chí
- **Yêu cầu 1 (`normalized_code` & `NORMALIZATION_COLLISION`):** **FAILED (`BUG-P1-006`)** — Nghiệp vụ `PASS` (bảo toàn `raw_code`, cấm tự xóa ký tự, đủ `EXACT_NORM_COLLISION` & `SUSPECT_VARIANT_COLLISION`, `COLLISION_HOLD`, `409 ERR_NORMALIZATION_COLLISION`, đủ 9 tabs); lệch tên field: BE `normalization_collision_type` vs FE dòng 200 `collision_type`.
- **Yêu cầu 2 (`VPS Ubuntu 24.04` & `Supabase` + `PostgreSQL 16` + 3 Máy chủ):** **PASS** — Bảo toàn 3 node, `0` sót `Windows Service`, Runtime & Topology giữ `PENDING` chờ `DEC-09`.
- **Yêu cầu 3 (`SL cần đặt = EXACT_DECIMAL`, `uom_rounding_rules` & `30` Endpoints):** **FAILED (`BUG-P1-004`, `BUG-P1-005`)** — Nghiệp vụ/RBAC/`30` endpoints/18 bảng `PASS`; lệch tên field (`applied_rounding_rule_id` vs `rounding_rule_applied`/`(rounding_app)`) và lệch enum (`EXACT_DECIMAL|CEILING|ROUND_STEP`, `PENDING|APPROVED` vs `ROUND_UP_TO_PACK`, `Active`).
- **Yêu cầu 4 (Export `Spare H2` `h2_export_standard`):** **PASS** — Khóa cứng `AB6="H2"`, `AC6="H1"`, thêm cột đỏ thứ 5 `AK: Thông tin cần sửa` trên file xuất mới, không sửa file gốc; đã gỡ câu hỏi mở.
- **Yêu cầu 5 (Regression & Mode A):** **PASS** — Không tái phát `BUG-P1-001/002/003`, `0%` tái phát ánh xạ `AB/AC`, `HOLD_ES_PENDING`, `0` code/DB, `SHA-256` 3 Excel gốc bất biến.

### 2. Chi tiết 3 phiếu lỗi (`BUG-P1-004`, `BUG-P1-005`, `BUG-P1-006`)
- **`BUG-P1-004` (`HIGH`):** `GET /api/v1/orders/{run_id}/lines` — BE (dòng 126, 321–322) chỉ trả `applied_rounding_rule_id`, FE (dòng 255, 269, 273, 379) bind `rounding_rule_applied` / `(rounding_app)`. Khắc phục: thống nhất trả đủ cả `applied_rounding_rule_id` (`UUID | null`) và `rounding_rule_applied` (`string`, mặc định `"EXACT_DECIMAL"` / nhãn `"Giữ nguyên thập phân"`), bỏ viết tắt `(rounding_app)`.
- **`BUG-P1-005` (`HIGH`):** `uom_rounding_rules` — BE (dòng 129, 326, 328) dùng `rounding_mode ('EXACT_DECIMAL'|'CEILING'|'ROUND_STEP')` & `status ('PENDING'|'APPROVED')` (dòng 328 có nhắc vô hiệu hóa nhưng thiếu trạng thái trong enum); FE (MH7 Sub-tab 4 dòng 301–303) dùng `ROUND_UP_TO_PACK` & `Active`. Khắc phục: khóa đồng nhất `rounding_mode ('EXACT_DECIMAL'|'CEILING'|'ROUND_STEP')` và `status ('PENDING'|'APPROVED'|'DISABLED')` trên cả BE và FE.
- **`BUG-P1-006` (`MEDIUM`):** `GET /api/v1/reconciliations/{batch_id}/items` — BE (dòng 121, 271, 278, 295) dùng `normalization_collision_type`, FE (MH4 dòng 200) ghi `collision_type` (và FE dòng 365 ghi `bảng uom-rounding-rules`). Khắc phục: FE đồng bộ thành `normalization_collision_type` và `uom_rounding_rules`.

---

## ĐỢT KIỂM ĐỊNH `v1.2` – RETEST 1 (`P1-DESIGN-QC-V1.2-RETEST1` – `PASS`: `BUG-P1-004`, `BUG-P1-005`, `BUG-P1-006` CLOSED)

- **Task ID:** `P1-DESIGN-QC-V1.2-RETEST1`
- **Thời điểm tiếp nhận:** `2026-11-26T18:18:32+07:00` (`2026-11-26T11:18:32Z`)
- **Đơn vị thực hiện:** `TESTER – WMS` (`a120b2aa-b2f3-47e7-ad37-b4497b437a20`) – Mode A Read-Only tuyệt đối (`DEC-20`)
- **Hậu kiểm Mode A của BOSS (sau Retest 1 `v1.2`):** `PASS` (`git status --ignored -s`, `git diff --stat`, `Get-FileHash SHA256` xác nhận `0` file bị Tester thay đổi, `3/3` Workbook gốc giữ nguyên `SHA-256`)
- **Đối tượng kiểm định:**
  1. `00_PROJECT_DOCUMENTS/P1_DESIGN_BACKEND_DB_API_SYNC.md` (`v1.2.1`, `389` dòng)
  2. `00_PROJECT_DOCUMENTS/P1_DESIGN_FRONTEND_UI_UX.md` (`v1.2 Fixed`, `387` dòng)
- **Kết luận chính thức:** **`PASS`** *(Cả 3 phiếu lỗi `BUG-P1-004`, `BUG-P1-005`, `BUG-P1-006` đã đóng sạch **100%**, `0` lỗi tồn đọng, `0` hồi quy; bộ tài liệu `v1.2` đồng bộ tuyệt đối BE ↔ FE sẵn sàng trình Owner duyệt.)*
- **Danh sách file đã sửa:** Không có – Read-Only (Mode A)

### 1. Kết quả xác minh đóng 3 phiếu lỗi
1. **`BUG-P1-004` (`HIGH`) – CLOSED (VERIFIED PASS):**
   - BE (bảng #15 `order_report_lines` L126, `POST /api/v1/orders/calculate` L321, `GET /api/v1/orders/{run_id}/lines` L322, Changelog `v1.2.1` L389) và FE (MH6 L255, L269, L273, Changelog L383) khớp 100% cả 2 trường `applied_rounding_rule_id` (`UUID FK NULL` → `uom_rounding_rules(id)`) và `rounding_rule_applied` (`TEXT NOT NULL DEFAULT 'EXACT_DECIMAL'`, FE hiển thị `"Giữ nguyên thập phân"` khi mặc định); `0` xuất hiện `rounding_app`.
2. **`BUG-P1-005` (`HIGH`) – CLOSED (VERIFIED PASS):**
   - BE (bảng #18 `uom_rounding_rules` L129, 3 API `/api/v1/admin/uom-rounding-rules*` L326–328) và FE (MH7 Sub-tab 4 L300–308) khớp 100%: `rounding_mode` = `'EXACT_DECIMAL' | 'CEILING' | 'ROUND_STEP'` (`0` `ROUND_UP_TO_PACK`) và `status` = `'PENDING' | 'APPROVED' | 'DISABLED'` (`0` `| Active |`).
3. **`BUG-P1-006` (`MEDIUM`) – CLOSED (VERIFIED PASS):**
   - FE MH4 `tab=COLLISION` (L200) dùng đúng `normalization_collision_type` khớp 100% BE (`0` `collision_type` đứng một mình); FE Mục 4 (L369) sửa thành `bảng uom_rounding_rules`.

### 2. Kiểm tra hồi quy toàn diện & Mode A
- **API Contract & Schema Parity:** `30/30` endpoints (`29` unique URI paths: `BE_MINUS_FE = ∅`, `FE_MINUS_BE = ∅`), `18` bảng BE (`0` sót `17 bảng`), `9` tabs MH4 (`DIFF`, `MULTI_ROW`, `NEGATIVE`, `COLLISION`, `NEW_GROUP_1`, `NEW_GROUP_2`, `NEW_GROUP_3`, `UNMATCHED`, `ES_PENDING`).
- **Hạ tầng:** `VPS Ubuntu 24.04 + Supabase` + `PostgreSQL 16` + 3 máy chủ (`CENTRAL_HTMV2`, `LOCAL_HTMV1`, `LOCAL_HTMV2`), `0` giả định cũ `Windows Service`; Runtime & Topology giữ `PENDING` chờ `DEC-09`.
- **Regression:** `0` tái phát `BUG-P1-001/002/003`, ánh xạ `AB/AC` (`DEC-23`), `HOLD_ES_PENDING`, Export `Spare H2` (`AB6="H2"`, `AC6="H1"`, cột `AK` trên file xuất mới, không sửa file gốc).
- **Mode A & SHA-256 3 Excel gốc:** `0` source code app, `0` live DB, `0` file sửa bởi TESTER; `SHA-256` 3 Excel gốc bất biến 100%.

---

## ĐỢT KIỂM ĐỊNH `v1.3` (3 NỘI DUNG SÂU OWNER) – VÒNG 1 (`P1-DESIGN-QC-V1.3` – `FAILED`: `BUG-P1-007`, `BUG-P1-008`, `BUG-P1-009`)

- **Task ID:** `P1-DESIGN-QC-V1.3`
- **Thời điểm tiếp nhận:** `2026-11-26T19:01:41+07:00` (`2026-11-26T12:01:41Z`)
- **Đơn vị thực hiện:** `TESTER – WMS` (`a120b2aa-b2f3-47e7-ad37-b4497b437a20`) – Mode A Read-Only tuyệt đối (`DEC-20`)
- **Hậu kiểm Mode A của BOSS:** `PASS` (`git status --ignored -s`, `git diff --stat`, `Get-FileHash SHA256` xác nhận `0` file bị Tester thay đổi, `3/3` Workbook gốc giữ nguyên `SHA-256`)
- **Đối tượng kiểm định:** `P1_DESIGN_BACKEND_DB_API_SYNC.md` (`v1.3`, `438` dòng) & `P1_DESIGN_FRONTEND_UI_UX.md` (`v1.3`, `421` dòng) + đối chiếu trực tiếp XML 3 Excel gốc
- **Kết luận chính thức (Vòng 1 `v1.3`):** **`FAILED`** *(Nội dung 3 [R1/R2/R3 trọng số & điểm tổng] & Nội dung 4 [Regression `30/30` APIs, `18` bảng, `0` UNIQUE trên `normalized_code`] `PASS 100%`; phát hiện `3` lỗi cần vá đồng bộ: `BUG-P1-007` [HIGH], `BUG-P1-008` [HIGH], `BUG-P1-009` [MEDIUM]).*
- **Danh sách file đã sửa:** Không có – Read-Only (Mode A)

### Tóm tắt 3 phiếu lỗi (`BUG-P1-007`, `BUG-P1-008`, `BUG-P1-009`)
- **`BUG-P1-007` (`HIGH`):** Lệch đánh số & phạm vi `TC-CODE-02`–`TC-CODE-08` giữa BE §2.4 (L172–181) và FE §3.3 (L380–391). Khắc phục: đồng bộ 1 bảng 8 mã `TC-CODE-01..08` giống hệt nhau cả BE & FE.
- **`BUG-P1-008` (`HIGH`):** Sai địa chỉ ô & thiếu nguyên văn dữ liệu thực tế XML: FE L385 ghi `H1!R1339,R1348` (thực tế cột mã là **`H1!Tổng!B1339, B1348`**); BE L175 bỏ cụm `"co nhiệt"` và gắn tên vào địa chỉ cột `B` (thực tế `TK!C8117 = "Ống ghen co nhiệt Ø 30 đỏ"`, `H1!C6613 = "Ống ghen co nhiệt Ø 50"`, tên sheet đầy đủ `Tồn kho tháng 11`, bổ sung ví dụ `_` & `/`); FE L389 ghi `[ 04-18-609]` thay vì `"\u00A004-18-609"`.
- **`BUG-P1-009` (`MEDIUM`):** `GET /api/v1/sync/status` (BE L379–390) mới có mảng `"nodes"` cho 3 máy chủ LAN, thiếu trường `cloud_components` (`VPS_GATEWAY`, `SUPABASE_PG`) cho FE MH1 & MH7 hiển thị trạng thái `ONLINE|OFFLINE` của 5 thành phần.

---

## ĐỢT KIỂM ĐỊNH `v1.3` – RETEST 1 (`P1-DESIGN-QC-V1.3-RETEST1` – `PASS`: `BUG-P1-007`, `BUG-P1-008`, `BUG-P1-009` CLOSED)

- **Task ID:** `P1-DESIGN-QC-V1.3-RETEST1`
- **Thời điểm tiếp nhận:** `2026-11-26T19:13:10+07:00` (`2026-11-26T12:13:10Z`)
- **Đơn vị thực hiện:** `TESTER – WMS` (`a120b2aa-b2f3-47e7-ad37-b4497b437a20`) – Mode A Read-Only tuyệt đối (`DEC-20`)
- **Hậu kiểm Mode A của BOSS (sau Retest 1 `v1.3.1`):** `PASS` (`git status --ignored -s`, `git diff --stat`, `Get-FileHash SHA256` xác nhận `0` file bị Tester thay đổi, `3/3` Workbook gốc giữ nguyên `SHA-256`)
- **Đối tượng kiểm định:** `P1_DESIGN_BACKEND_DB_API_SYNC.md` (`v1.3.1`, `443` dòng) & `P1_DESIGN_FRONTEND_UI_UX.md` (`v1.3.1`, `424` dòng) + đối chiếu trực tiếp XML 3 Excel gốc
- **Kết luận chính thức:** **`PASS`** *(Cả 3 phiếu lỗi `BUG-P1-007`, `BUG-P1-008`, `BUG-P1-009` đã đóng sạch **100%**, `0` lỗi tồn đọng, `0` sai sót hygiene/hồi quy; bộ thiết kế Phase 1 `v1.3.1` đồng bộ tuyệt đối BE ↔ FE sẵn sàng trình Owner duyệt.)*
- **Danh sách file đã sửa:** Không có – Read-Only (Mode A)

### 1. Xác minh đóng 3 phiếu lỗi
1. **`BUG-P1-007` (`HIGH`) – CLOSED (VERIFIED PASS):** BE §2.4 (L174–181) và FE §3.3 (L386–393) khớp `1–1` tuyệt đối cả 8 mã `TC-CODE-01` – `TC-CODE-08`.
2. **`BUG-P1-008` (`HIGH`) – CLOSED (VERIFIED PASS):** Khớp `100%` OpenXML gốc: `01-ASS05-CĐ` = `Spare H1!Tổng!B1339, B1348` (`0` `R1339/R1348`); `01-08-126 đỏ` = `THEKHO!Tồn kho tháng 11!B8117` & `C8117 = "Ống ghen co nhiệt Ø 30 đỏ"` vs `01-08-126` = `Spare H1!Tổng!B6613` & `C6613 = "Ống ghen co nhiệt Ø 50"`; `NBSP` = `THEKHO!Mã vật tư!B6 = "\u00A004-18-609"`; đủ ca `_` & `/`; `0` viết tắt `Tồn kho T11`.
3. **`BUG-P1-009` (`MEDIUM`) – CLOSED (VERIFIED PASS):** BE §5.2 Cụm 7 (`GET /api/v1/sync/status`, L379–394) giữ nguyên `"nodes"` (3 node LAN) & tổng `30` endpoints, bổ sung `"cloud_components"` (`VPS_GATEWAY`, `SUPABASE_PG`, `ONLINE|OFFLINE`); FE `MH1` & `MH7` tham chiếu chính xác `nodes` & `cloud_components`.

### 2. Hygiene, Hồi quy toàn diện & Mode A
- BE Mục 6 tiêu đề `v1.2–v1.3`; FE `0` sót `Sync 3Srv` / `Status 3 Server`.
- `0` ràng buộc `UNIQUE` trên `normalized_code` trong cả `18` bảng DB; `30/30` endpoints (`BE_MINUS_FE = ∅`, `FE_MINUS_BE = ∅`); `9` tabs; điểm `R1 = 9,52/10`, `R2 = 7,57/10`, `R3 = 8,22/10` (`100%` trọng số, đề xuất `R1 + L1` chờ Owner chốt `DEC-09`); `0` tái phát `BUG-P1-001..006`; `0` code/DB thật; `SHA-256` 3 Excel gốc bất biến 100%.
