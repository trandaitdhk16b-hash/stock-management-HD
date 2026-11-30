# BÁO CÁO KIỂM ĐỊNH ĐỘC LẬP GIAI ĐOẠN 2 – WEB DEMO PHASE 1 (`P1-DEMO-G2`)

- **Mã tác vụ:** `P1-DEMO-G2` (`P1-DEMO-S2-QC` Vòng 1 → `P1-DEMO-S2-QC-R2` Vòng 2)
- **Đơn vị kiểm định độc lập:** `TESTER – WMS` (`Mode A – Read-Only` theo `DEC-20`)
- **Đơn vị tổng hợp & xác nhận Mode A:** `BOSS – WMS`
- **Ngày hoàn thành:** `2026-11-26`
- **Kết luận chính thức:** **PASS** (`6/6` lỗi Vòng 1 đã đóng `CLOSED VERIFIED`, `0` lỗi tồn đọng, `0` lỗi hồi quy)

---

## 1. Tóm tắt 2 vòng kiểm định

| Vòng | Phạm vi | DB Demo (`wms_demo_db`) | Backend `.NET 8` | Frontend & Contract FE↔BE | Toàn vẹn Excel & Git | Kết luận |
|---|---|---|---|---|---|---|
| **Vòng 1 (`P1-DEMO-S2-QC`)** | Toàn bộ nền tảng Stage 2 | PASS *(ghi chú enum `es_rule_status`)* | PASS (`20/20` xUnit, HTTP `5000` OK) | **FAIL** (`6` lỗi lệch contract `BUG-DEMO-G2-001..006`) | PASS (`HEAD = 8e20cf5`) | **FAIL** |
| **Vòng 2 (`P1-DEMO-S2-QC-R2`)** | Tái kiểm định 6 bug + hồi quy | **PASS** (`HOLD_ES_PENDING`/`N_A`, `0` `UNIQUE` trên `normalized_code`) | **PASS** (`0` warning/error, `26/26` xUnit `PASS`, HTTP `5000` OK) | **PASS** (`npx tsc --noEmit` `0` lỗi, `npm run build` `0` lỗi, khớp 1–1 BE) | **PASS** (`HEAD = 8e20cf5`, `0` sửa Excel gốc) | **PASS** |

---

## 2. Trạng thái đóng 6 phiếu lỗi Vòng 1 (`6/6 CLOSED VERIFIED`)

| Mã lỗi | Mức độ | Mô tả ngắn | Xác minh Vòng 2 | Trạng thái |
|---|---|---|---|---|
| `BUG-DEMO-G2-001` | Critical | Sai mật khẩu preset 4 tài khoản trên `LoginPage.tsx` | Khớp 100% seed (`Admin@Demo123`, `Manager@Demo123`, `Staff@Demo123`); `POST /api/v1/auth/login` trả `HTTP 200` | `CLOSED VERIFIED` |
| `BUG-DEMO-G2-002` | Critical | `admin_demo` (`home_plant_code="ALL"`) gọi `/baselines/ALL/active` → `400` | Thêm `PlantScope = PlantCode \| 'ALL'`; `AuthContext.tsx` giữ `'HTMV2'` khi `'ALL'`; `Header.tsx`/`AdminPage.tsx` hiển thị `'TOÀN HỆ THỐNG'` | `CLOSED VERIFIED` |
| `BUG-DEMO-G2-003` | High | Lệch khóa `id` (BE) vs `rule_id` (FE) ở `uom_rounding_rules` | Đồng bộ dùng `id` ở `wms.ts` & `AdminPage.tsx` (`0` sót `rule_id`) | `CLOSED VERIFIED` |
| `BUG-DEMO-G2-004` | High | `POST /admin/users` trên FE thiếu `full_name` & gửi `home_plant_code: null` | FE thêm input bắt buộc `full_name` & gửi `HTMV1\|HTMV2\|ALL`; BE trả `HTTP 400 ERR_VALIDATION` khi thiếu `full_name` hoặc sai `home_plant_code` | `CLOSED VERIFIED` |
| `BUG-DEMO-G2-005` | High | Lệch schema `ActiveBaselineDto` & `es_rule_status` | DB chuẩn hóa `HOLD_ES_PENDING`/`N_A`; BE & FE chốt khớp 1–1 toàn bộ 11 trường `ActiveBaselineDto` (`200` cả `HTMV1` & `HTMV2`) | `CLOSED VERIFIED` |
| `BUG-DEMO-G2-006` | High | Lệch enum `quality_status` & field `tech_spec`/`category` | Đồng bộ 100% `GOOD \| NEED_INSPECTION \| HOLD_QC \| DEFECTIVE`, `tech_spec`, `category` | `CLOSED VERIFIED` |

---

## 3. Bằng chứng kỹ thuật & an toàn dữ liệu

- **Database Demo (`PostgreSQL 16.16`, `wms_demo_db` @ `127.0.0.1:5432`):**
  - Đủ **18 bảng đặc tả** (`19` bảng vật lý với `sync_outbox` + `sync_inbox`).
  - **`0` ràng buộc `UNIQUE` trên `normalized_code`** (xác minh `pg_indexes` & `pg_constraint`).
  - `#7 baseline_items` có đủ `quality_status VARCHAR(32) NULL` và `warehouse_location TEXT NULL`.
  - `audit_logs` có trigger `trg_audit_logs_no_update` (`BEFORE UPDATE OR DELETE`).
  - `uom_rounding_rules` đúng CHECK `EXACT_DECIMAL|CEILING|ROUND_STEP` & `PENDING|APPROVED|DISABLED`; toàn bộ `17` cột số lượng dùng `NUMERIC(18,4)`.
- **Backend `.NET 8` (`R1 – .NET 8`, `Npgsql 8.0.5`, `DocumentFormat.OpenXml 3.1.1`):**
  - `dotnet build --no-restore`: `0 Warning(s), 0 Error(s)`.
  - `dotnet test --no-build`: **`Passed: 26, Failed: 0, Skipped: 0`**.
  - Kiểm thử HTTP trực tiếp port `5000`: `/health`, `/auth/login` (cả `DEMO-DEV-PENDING-01` → `403 ERR_DEVICE_NOT_APPROVED`), `/auth/me` (`200`/`401`), RBAC `staff_h2` (`403` trên `/admin/users`, `POST /admin/uom-rounding-rules`, `/baselines/HTMV1/items`), `/baselines/HTMV1/active`, `/baselines/HTMV2/active`, `/baselines/HTMV2/items` (`q=01-01-3252` trả đủ 4 dòng trùng), `/sync/status` (`3` LAN nodes + `2` `cloud_components`).
- **Frontend (`React 18 + TS + Vite + Tailwind CSS`):**
  - `npx tsc --noEmit`: `0` lỗi; `npm run build`: `0` lỗi.
  - Đạt chuẩn Chỉ đạo UI của Owner: Dark Mode Navy, Sidebar cố định đủ **16 mục**, Header đủ **6 mục**, Design System **15 component**, bảo toàn hiển thị mã gốc (`\n`, `NBSP`, số `0` đầu), Responsive Mobile Card View (`<768px`) & Drawer.
- **Toàn vẹn Excel gốc, Git & Mode A:**
  - `HEAD = 8e20cf5` (`0` commit trái phép).
  - `SHA-256` 3 file Excel gốc trong `03_EXCEL_DATA/` giữ nguyên `100%`:
    - `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx`: `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC`
    - `Spare H1.xlsx`: `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922`
    - `Spare H2.xlsx`: `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089`
  - Hậu kiểm BOSS xác nhận `TESTER – WMS` tuân thủ tuyệt đối Mode A Read-Only (`0` file sửa).
