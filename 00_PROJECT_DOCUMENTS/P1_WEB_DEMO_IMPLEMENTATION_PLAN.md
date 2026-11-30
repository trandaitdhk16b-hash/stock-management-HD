# KẾ HOẠCH TRIỂN KHAI WEB DEMO PHASE 1 & BÁO CÁO GIAI ĐOẠN 1 – CHUẨN BỊ MÔI TRƯỜNG (`P1-DEMO-G1`)

- **Mã tài liệu:** `WMS-P1-DEMO-PLAN-001` | **Phiên bản:** `v1.1 (Đồng bộ fix BUG-DEMO-G1-001: đặc tả 2 cột tương thích ngược quality_status & warehouse_location trên #7 baseline_items + chốt danh sách 24 tệp Commit đợt 3)` | **Ngày lập:** `2026-11-26`
- **Căn cứ phê duyệt:** `OWNER DIRECTIVE – APPROVE WEB DEMO PHASE 1` (`DEC-09 = APPROVED`, `DEC-24 = APPROVED`)
- **Thiết kế nền tảng bị khóa:**
  - `00_PROJECT_DOCUMENTS/WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.2 – APPROVED`)
  - `00_PROJECT_DOCUMENTS/P1_DESIGN_BACKEND_DB_API_SYNC.md` (`v1.3.1 – APPROVED`)
  - `00_PROJECT_DOCUMENTS/P1_DESIGN_FRONTEND_UI_UX.md` (`v1.3.1 – APPROVED`)
- **Lựa chọn công nghệ đã khóa (CẤM tự ý thay đổi):**
  - **Hạ tầng:** **Mô hình `L1`** (`VPS Ubuntu 24.04` + `Supabase Cloud` + `CENTRAL_HTMV2` + `LOCAL_HTMV1` + `LOCAL_HTMV2`)
  - **Backend Runtime:** **`R1 – .NET 8`** (`ASP.NET Core Web API`, `DocumentFormat.OpenXml`, `Npgsql`, `PostgreSQL / Supabase`)
  - **Frontend:** **Web Responsive** (chạy thực tế trên PC, sẵn sàng PC/Tablet/Android/iOS, dùng chung 1 Backend API `/api/v1`)

---

## 1. KẾT QUẢ KIỂM TRA GIAI ĐOẠN 1 – MÔI TRƯỜNG, WORKSPACE & CƠ CHẾ 4 AGENT

### 1.1. Kiểm tra Phần cứng & Hệ điều hành máy PC phát triển Demo
- **Hệ điều hành:** `Microsoft Windows 10 Pro` (`10.0.19045`, `64-bit`)
- **Phần cứng:** `4` CPU cores | **`7,96 GB` RAM** | Ổ `C:` trống **`95,56 GB`** | Ổ `E:` trống **`19,73 GB`**
- **Cổng mạng dự kiến cho Demo (`5000`, `5001`, `5173`, `5432`):** Toàn bộ **trống (`ALL_TARGET_PORTS_FREE`)**, không xung đột dịch vụ khác.
- **Trình duyệt đã có sẵn:** Google Chrome (`C:\Program Files\Google\Chrome\Application\chrome.exe`) & Microsoft Edge (`C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe`).

### 1.2. Kiểm tra Workspace & Toàn vẹn 3 File Excel gốc
- Cấu trúc Workspace `E:\0000. PHẦN MỀM KHO\1. WMS_PROJECT`: đầy đủ 7 thư mục chuẩn + `.agents/` + `.git/` + `.gitignore`.
- `01_SOURCE_CODE/`: trống (`0` tệp – sẵn sàng tạo `backend/` và `frontend/` ở Giai đoạn 2).
- `02_DATABASE/`: trống (`0` tệp – sẵn sàng tạo `migrations/` và `seed_demo/` ở Giai đoạn 2).
- `04_BACKUP/`: trống (`0` tệp).
- **3 File Excel gốc (`03_EXCEL_DATA\1. File vật tư lưu trữ\`) nguyên vẹn 100% (`SHA-256` bất biến):**
  - `Spare H1.xlsx`: `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922`
  - `Spare H2.xlsx`: `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089`
  - `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx`: `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC`
  - **Ràng buộc an toàn:** Bản Web Demo chỉ chạy trên **bản sao dữ liệu thử nghiệm (`seed_demo`) & Database Demo riêng**, tuyệt đối không ghi đè 3 file gốc này.

### 1.3. Kiểm tra Công cụ & Runtime thực tế trên PC *(100% READ-ONLY – chưa cài đặt gì)*

| Công cụ / Runtime | Mục đích cho Web Demo (`L1` + `R1`) | Trạng thái trên PC | Thiếu sót & Đề xuất hành động trình Owner duyệt |
|---|---|---|---|
| **Git** | Quản lý phiên bản (chưa commit) | **CÓ SẴN** (`2.56.1.windows.1`) | Đạt |
| **PowerShell & `winget`** | Script khởi động/dừng Demo & cài gói chuẩn Windows | **CÓ SẴN** (`PS 5.1`, `winget v1.29.380`) | Đạt |
| **Google Chrome / Edge** | Truy cập & kiểm thử Web Demo trên PC | **CÓ SẴN** | Đạt |
| **`.NET 8 SDK` (`dotnet`)** | **BẮT BUỘC** cho Backend `R1 – .NET 8` + `DocumentFormat.OpenXml` + `Npgsql` | **THIẾU** (`MISSING` cả PATH & `Program Files`) | **CẦN OWNER DUYỆT CÀI:** `winget install Microsoft.DotNet.SDK.8` (miễn phí, ~200 MB RAM khi chạy, tương thích build Ubuntu 24.04) |
| **`PostgreSQL 16` (`psql`/`postgres`)** *HOẶC* **Supabase Demo Project** | **BẮT BUỘC** cho Database Demo (`18` bảng PostgreSQL, kết nối qua `Npgsql`) | **THIẾU** (`MISSING` cả PATH & `Program Files\PostgreSQL`) | **CẦN OWNER CHỌN 1 TRONG 2:**<br>• **PA DB-1 (Khuyến nghị offline trên PC):** Cài `PostgreSQL 16` native (`winget install PostgreSQL.PostgreSQL.16`) tạo DB riêng `wms_demo_db` trên `localhost:5432`.<br>• **PA DB-2 (Cloud Demo):** Owner cung cấp Connection String của 1 **Supabase Project Demo riêng** (tuyệt đối không phải DB sản xuất). |
| **`Node.js 20 LTS` (`node`/`npm`)** | Build Frontend Responsive (`React 18 + TypeScript + Vite`) | **THIẾU** (`MISSING` cả PATH & `Program Files\nodejs`) | **CẦN OWNER DUYỆT CÀI:** `winget install OpenJS.NodeJS.LTS` (miễn phí; hoặc nếu Owner không muốn cài Node.js có thể dùng static HTML/ES6+Tailwind phục vụ trực tiếp từ `.NET 8`, nhưng **khuyến nghị cài Node.js 20 LTS** để dựng React/TypeScript Responsive chuẩn dài hạn cho PC/Tablet/Mobile). |
| **`Docker Desktop` / `WSL2 Linux`** | Mô phỏng container Ubuntu 24.04 | **CHƯA CÀI** (`wsl` chưa có distro; không có Docker) | **KHÔNG KHUYẾN NGHỊ CÀI TRÊN PC NÀY** vì máy có `7,96 GB RAM` (Docker Desktop sẽ chiếm `3–4 GB` gây chậm máy). Chạy native `.NET 8 + PostgreSQL 16 / Supabase Demo` nhẹ hơn rất nhiều; vẫn cung cấp sẵn `Dockerfile` + `docker-compose.yml` chuẩn Ubuntu 24.04 cho bước sau. |

### 1.4. Xác minh Cơ chế Phối hợp Thực tế của 4 Agent trên Antigravity (`PA1`)
- **Cơ chế đã kiểm chứng thực tế (`PASS 5/5` tại `05_QC_REPORTS/AGENT_SYSTEM_4ROLE_TEST.md` và đã vận hành xuyên suốt 10+ vòng QC thực tế từ Phase 0 đến Phase 1 `v1.3.1`):**
  - `BOSS – WMS` (`5750d341-0248-4cae-928b-55615e16adf0`) điều phối trực tiếp qua công cụ `send_message` tới 3 cuộc hội thoại chuyên trách cấp Project:
    1. `BACK-END – WMS` (`edea3d66-c34c-4fbe-854a-a4e30b0d2b81`)
    2. `FRONT-END – WMS` (`3ae3fad6-a677-4454-acd4-eed00f7282ce`)
    3. `TESTER – WMS` (`a120b2aa-b2f3-47e7-ad37-b4497b437a20` – Mode A Read-Only mặc định theo `DEC-20`)
  - Không có giả định Agent tự giao tiếp ngầm: mọi lệnh giao việc, phạm vi `Allowed Files`, báo cáo hoàn thành và hậu kiểm `git status --ignored -s` đều đi qua `BOSS – WMS` và lưu dấu vết tại `06_CHECKPOINTS/AGENT_RUNTIME_STATE.json`.

---

## 2. KẾ HOẠCH THỰC HIỆN WEB DEMO PHASE 1 THEO 5 GIAI ĐOẠN

### 2.1. Cấu trúc mã nguồn & Database Demo dự kiến (Tạo từ Giai đoạn 2)
```text
01_SOURCE_CODE/
├── backend/                     # .NET 8 ASP.NET Core Web API (R1)
│   ├── WmsDemo.Api/             # Controllers (/api/v1/*), Auth/RBAC, OpenXML, Export
│   ├── WmsDemo.Core/            # Domain Entities, EX-01..EX-16 Engine, Normalization
│   ├── WmsDemo.Infrastructure/  # Npgsql Repositories, AuditLog, Snapshot/Rollback, Outbox
│   └── WmsDemo.Tests/           # xUnit tests (TC-CODE-01..08, EX-01..16, RBAC 403)
├── frontend/                    # React 18 + TypeScript + Vite (Responsive PC/Tablet/Mobile)
│   └── src/                     # 7 Màn hình lõi + 13 thành phần nghiệp vụ Owner yêu cầu
└── scripts/                     # start-demo.ps1, stop-demo.ps1 (khởi động/dừng 1 lệnh trên PC)
02_DATABASE/
├── migrations/                  # 001_init_18_tables.sql (PostgreSQL 16 / Supabase; giữ đúng 18 bảng, 0 UNIQUE on normalized_code; bổ sung 2 cột tương thích ngược nullable quality_status & warehouse_location trên bảng #7 baseline_items)
└── seed_demo/                   # Dữ liệu mẫu thử nghiệm (users Demo, bản sao thử nghiệm tách biệt 100% file gốc tại 03_EXCEL_DATA/)
```

### 2.2. Ánh xạ 13 Thành phần Frontend Owner yêu cầu lên 7 Màn hình Lõi (`v1.3.1`)
1. **Đăng nhập** → Màn hình Login (`/login`, `POST /api/v1/auth/login`, JWT + RBAC).
2. **Dashboard tổng quan** → Màn hình 1 (`/dashboard`: KPI lệch tồn, mã mới, tồn âm, mã trùng, cảnh báo `HOLD_ES_PENDING`).
3. **Quản lý danh mục vật tư** → Màn hình 2 (`/baselines/HTMV1`, `/baselines/HTMV2`: danh mục `raw_code`, `Tên VT`, `ĐVT`, `Đặc điểm KT`, tab `UNASSIGNED`).
4. **Tra cứu mã vật tư** → Thanh tìm kiếm nhanh trên Màn hình 2 & Màn hình 4 (tìm theo `raw_code` & `normalized_code` non-unique, giữ số `0` đầu, xem ký tự ẩn `\n`/`NBSP`).
5. **Quản lý tồn kho** → Màn hình 2 (`Tồn kho sở tại` + cột tồn chéo `4b` Read-Only + trạng thái `HOLD_ES_PENDING` cho H1).
6. **Quản lý trạng thái chất lượng** → Cột tương thích ngược **`quality_status VARCHAR(32) NULL`** trên bảng **`#7 baseline_items`** *(mặc định `NULL` / `'NORMAL'` cho dữ liệu sạch, hoặc cờ trạng thái chất lượng theo kho; có B-Tree Index theo `plant_code`, trả trực tiếp trong DTO của `GET /api/v1/baselines/{plant_code}/items` – giữ nguyên `18` bảng & `30` APIs)*, hiển thị thành cột + bộ lọc + Drawer chi tiết trên Màn hình 2; bất biến khi đồng bộ tồn kho (`EX-16`), chỉ `ADMIN` chỉnh qua `EDIT_MASTER_DATA` + Audit Trail 4 yếu tố.
7. **Quản lý vị trí kho** → Cột tương thích ngược **`warehouse_location TEXT NULL`** trên bảng **`#7 baseline_items`** *(đồng bộ tham chiếu từ cột `T` H1 / `Z` H2 của `THEKHO` hoặc vị trí kệ/tủ của từng kho; có B-Tree Index theo `plant_code`, trả trực tiếp trong DTO của `GET /api/v1/baselines/{plant_code}/items` – giữ nguyên `18` bảng & `30` APIs)*, hiển thị thành cột + bộ lọc trên Màn hình 2; bất biến khi đồng bộ tồn kho (`EX-16`), chỉ `ADMIN` chỉnh qua `EDIT_MASTER_DATA` + Audit Trail 4 yếu tố.
8. **Quản lý MIN/MAX** → Màn hình 2 (`LOCKED` bất biến khi đồng bộ; chỉ `ADMIN` chỉnh qua luồng quản trị danh mục + Audit Trail 4 yếu tố) & Màn hình 6 (`SL cần đặt = MAX(0, MIN - Tồn mới)`, `EXACT_DECIMAL`, tách `MISSING_MIN_WARN`).
9. **Import Thẻ kho** → Màn hình 3 (`/imports/thekho`: Upload, Pre-flight vượt `SUM R4`/`AutoFilter`/`S1 hidden`, khóa ánh xạ `E→H1!AC [HOLD_ES_PENDING]`, `F→H2!AB`).
10. **Kiểm tra dữ liệu và xử lý ngoại lệ** → Màn hình 4 (`/reconciliations/:batchId`: 9 tabs gồm `DIFF`, `MULTI_ROW`, `NEGATIVE`, `COLLISION`, `NEW_GROUP_1/2/3`, `UNMATCHED`, `ES_PENDING` + đủ 6 yếu tố cảnh báo) & Màn hình 5 (Hàng đợi Phê duyệt `ADMIN` theo `4a`).
11. **Phân quyền người dùng** → Màn hình 7 (`/admin`: quản trị `ADMIN`/`MANAGER`/`STAFF`, quyền `EXPORT_ORDER_REPORT`, quản lý Thiết bị & Quy tắc làm tròn ĐVT `uom_rounding_rules`).
12. **Nhật ký thao tác** → Màn hình 5 Sub-tab Audit Trail (đủ 4 yếu tố `Trước–Sau`, `Người thực hiện`, `Người duyệt`, `Thời điểm`) & Rollback Snapshot 2 lớp.
13. **Trạng thái đồng bộ** → Thanh Status Bar cố định trên Màn hình 1 & Sub-tab Đồng bộ trên Màn hình 7 (`nodes` 3 máy chủ LAN + `cloud_components` `VPS_GATEWAY`/`SUPABASE_PG`, `Outbox` count & màn hình giải quyết `Sync Conflict`).

### 2.3. Lộ trình 5 Giai đoạn & Điều kiện Chuyển Giai đoạn (Stage Gates)

| Giai đoạn | Phạm vi công việc chính | Phụ trách | Tiêu chí Hoàn thành (Exit Criteria) |
|---|---|---|---|
| **Giai đoạn 1 – Chuẩn bị môi trường Demo** | Kiểm tra Workspace, phần cứng, Runtime, lập kế hoạch 5 giai đoạn, lập hồ sơ kiểm tra Git Commit đợt 3, xác nhận thiếu sót cần Owner duyệt cài đặt | **BOSS** + BE/FE rà soát → **TESTER (Mode A)** | Báo cáo môi trường & kế hoạch đạt `QC PASS`; Owner phê duyệt cài đặt Runtime thiếu (`.NET 8 SDK`, `PostgreSQL 16` / `Supabase Demo`, `Node.js 20 LTS`) |
| **Giai đoạn 2 – Xây dựng nền tảng** | Khởi tạo `02_DATABASE/` (`18` bảng PostgreSQL Demo, `0` `UNIQUE` trên `normalized_code`), tạo `WmsDemo.Api` (`.NET 8`), Auth JWT + RBAC (`403` non-Admin), khung Frontend Responsive + Login + Status Bar 5 thành phần | **BACK-END** & **FRONT-END** song song → **TESTER** | DB Demo migrate thành công; Backend chạy `localhost:5000`, Frontend chạy `localhost:5173` (Responsive); đăng nhập & phân quyền `ADMIN`/`MANAGER`/`STAFF` chạy thật |
| **Giai đoạn 3 – Xây dựng nghiệp vụ** | Danh mục, Tra cứu mã, Tồn kho, Vị trí kho, Trạng thái chất lượng, `MIN/MAX`, **Import `THEKHO` OpenXML streaming (`EX-01..16`, `TC-CODE-01..08`, `NORMALIZATION_COLLISION HOLD`, `HOLD_ES_PENDING`)**, Preview 9 tabs, Hàng đợi Duyệt `ADMIN`, Audit Log 4 yếu tố, Rollback, `SL cần đặt` (`EXACT_DECIMAL` + `uom_rounding_rules`), Export `.xlsx` `Spare H2` (`AB6=H2, AC6=H1`, cột `AK`) | **BACK-END** & **FRONT-END** → **TESTER** | Toàn bộ 13 thành phần FE & `30` API BE chạy end-to-end với dữ liệu thử nghiệm thực tế (không chạm 3 file Excel gốc) |
| **Giai đoạn 4 – Kiểm thử độc lập** | Tester kiểm thử độc lập toàn diện: UI Responsive (PC/Tablet/Mobile viewport), API & RBAC `403`, DB integrity (`0` `UNIQUE` trên `normalized_code`), `TC-CODE-01..08`, `EX-01..16`, Import Excel & Export `Spare H2`, Audit Log & Rollback; BE/FE fix bug & Tester Retest | **TESTER** chủ trì; BE/FE vá lỗi | `0` lỗi Critical/High; 100% kịch bản kiểm thử lõi đạt `PASS` kèm bằng chứng chạy thực tế |
| **Giai đoạn 5 – Bàn giao Web Demo** | Bàn giao địa chỉ truy cập PC, script `start-demo.ps1`/`stop-demo.ps1`, tài khoản Demo từng Role, sơ đồ triển khai thực tế, danh sách chức năng xong/chưa xong, báo cáo QC, bằng chứng khởi động thực tế FE+BE+DB | **BOSS** tổng hợp trình Owner | Owner mở được Web Demo thật trên PC, đăng nhập & kiểm thử trực tiếp (bước 1–3 của khóa P6) |

---

## 3. HỒ SƠ KIỂM TRA DỰ KIẾN GIT COMMIT ĐỢT 3 (`DECISION 05` – CHƯA THỰC HIỆN COMMIT)

> **Tuân thủ `DECISION 05`:** Tuyệt đối **CHƯA chạy `git add` / `git commit`**. Danh sách dưới đây là toàn bộ tệp thay đổi/tạo mới kể từ Commit #2 (`8e20cf5`) để Owner kiểm tra và phê duyệt riêng.

- **Kết quả quét bảo mật & tệp nhạy cảm (chạy thực tế ngày `2026-11-26`):**
  - Tổng tệp dự kiến trong `git status --porcelain=v1 -uall` (tính đủ cả hồ sơ Giai đoạn 1 & báo cáo QC Giai đoạn 1): **`24` tệp** (`4` modified `M` + `20` untracked `??`; không gồm bất kỳ tệp `.xlsx`/`.csv`/`.env`/secret nào).
  - Tệp đuôi nhạy cảm (`.xlsx`, `.xls`, `.csv`, `.env`, `.key`, `.pem`, `.db`, `.bak`): **`0` (`BAD_EXTENSION_COUNT = 0`)**.
  - Mẫu bí mật (`API key`, `secret`, `password`, `JWT`, `connection string` có mật khẩu): **`0` (`SECRET_PATTERN_HITS = 0`)**.
  - Xác nhận `.gitignore` đang chặn **100%** 3 file Excel gốc (`.gitignore:11`), `WMS_MASTER_ROADMAP.xlsx` (`.gitignore:14`) và toàn bộ 5 file `.csv` truy vết (`.gitignore:17`).

| Trạng thái Git | Đường dẫn tệp | Nội dung thay đổi tóm tắt |
|---|---|---|
| `M` | `00_PROJECT_DOCUMENTS/DECISION_LOG.md` | Cập nhật `DEC-23` (đóng Phase 0), `DEC-09` (`L1 + R1`), `DEC-24` (duyệt Phase 1 `v1.3.1` & Web Demo) |
| `M` | `00_PROJECT_DOCUMENTS/PROJECT_STATE.md` | Đồng bộ trạng thái đóng Phase 0, `P1-DESIGN = APPROVED`, mở `P1-DEMO-G1` |
| `M` | `00_PROJECT_DOCUMENTS/WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` | Nâng `v1.2 (APPROVED)`: ánh xạ chuẩn `Spare H2!AB=H2, AC=H1`, `H1!AC=H1+ES [HOLD_ES_PENDING]`, `EX-01..16` |
| `M` | `06_CHECKPOINTS/AGENT_RUNTIME_STATE.json` | Cập nhật trạng thái 4 Agent, đóng `INC-P0-001`, mở `P1-DEMO-G1` |
| `??` | `00_PROJECT_DOCUMENTS/P0_T04_EXCEL_ANALYSIS_BE.md` | Hồ sơ phân tích BE `P0-T04` (có banner hiệu lực `DEC-23`) |
| `??` | `00_PROJECT_DOCUMENTS/P0_T04_EXCEL_ANALYSIS_FE.md` | Hồ sơ phân tích FE `P0-T04` (có banner hiệu lực `DEC-23`) |
| `??` | `00_PROJECT_DOCUMENTS/P1_DESIGN_BACKEND_DB_API_SYNC.md` | Thiết kế BE `v1.3.1` (`18` bảng, `30` APIs, `TC-CODE-01..08`, `5` thành phần, `L1/L2`, `R1/R2/R3`) |
| `??` | `00_PROJECT_DOCUMENTS/P1_DESIGN_FRONTEND_UI_UX.md` | Thiết kế FE `v1.3.1` (`7` màn hình, `9` tabs, `TC-CODE-01..08`, `30` APIs) |
| `??` | `00_PROJECT_DOCUMENTS/P1_WEB_DEMO_IMPLEMENTATION_PLAN.md` | Kế hoạch 5 giai đoạn Web Demo & Báo cáo môi trường Giai đoạn 1 (tệp này) |
| `??` | `05_QC_REPORTS/P0_T04_EXCEL_QC_REPORT.md` | Báo cáo QC `P0-T04` + lịch sử thu hồi & đóng `INC-P0-001` |
| `??` | `05_QC_REPORTS/P0_ROWTRACE_FULL_QC_REPORT.md` | Báo cáo QC độc lập 2 vòng `P0-ROWTRACE-FULL` (`PASS`) |
| `??` | `05_QC_REPORTS/P0_DEEP_AUDIT_4ITEMS_QC_REPORT.md` | Báo cáo QC độc lập 2 vòng 4 mục chuyên sâu (`PASS`) |
| `??` | `05_QC_REPORTS/P1_DESIGN_QC_REPORT.md` | Báo cáo QC độc lập toàn bộ `P1-DESIGN` (`v1.0 → v1.3.1`, `PASS`) |
| `??` | `05_QC_REPORTS/P1_DEMO_STAGE1_QC_REPORT.md` | Báo cáo QC độc lập Giai đoạn 1 – Môi trường Demo & Kiểm toán Git Commit đợt 3 |
| `??` | `06_CHECKPOINTS/P0_ROWTRACE_FULL_20261126/P0_ROWTRACE_FULL_ANALYSIS_BE.md` | Báo cáo phân tích `111` cột & truy vết `14.537` mã *(không gồm `.csv`)* |
| `??` | `06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/P0_DEEP_AUDIT_4ITEMS_BE.md` | Báo cáo phân tích 4 mục & `EX-01..16` *(không gồm `.csv`)* |
| `??` | `06_CHECKPOINTS/SESSION_CHECKPOINT_20261125_{03..05}.md` (`3` tệp) | Các bản ghi Session Checkpoint ngày `2026-11-25` |
| `??` | `06_CHECKPOINTS/SESSION_CHECKPOINT_20261126_{01..05}.md` (`5` tệp) | Các bản ghi Session Checkpoint ngày `2026-11-26` |
