# THIẾT KẾ KỸ THUẬT PHASE 1: CƠ SỞ DỮ LIỆU, ĐỒNG BỘ 3 MÁY CHỦ & API CONTRACT (`P1-DESIGN-BE`)

- **Mã tài liệu:** `WMS-P1-DES-BE-001` | **Phiên bản:** `v1.3.1 (Vá đồng bộ QC P1-DESIGN-BE-V1.3-FIX1 – BUG-P1-007/008/009: chuẩn hóa 8 mã kiểm thử TC-CODE-01..08 theo OpenXML gốc, bổ sung cloud_components vào GET /api/v1/sync/status, đồng bộ Mục 6 & Change Log v1.3.1)`
- **Đơn vị thiết kế:** `BACK-END – WMS` (`wms-backend`) | **Ngày lập:** `2026-11-26`
- **Tài liệu căn cứ bắt buộc:**
  - `00_PROJECT_DOCUMENTS/WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.2 – APPROVED theo DEC-23`)
  - `00_PROJECT_DOCUMENTS/DECISION_LOG.md` (`v1.2`) & `00_PROJECT_DOCUMENTS/PROJECT_STATE.md` (`v1.2`)
  - `06_CHECKPOINTS/P0_ROWTRACE_FULL_20261126/P0_ROWTRACE_FULL_ANALYSIS_BE.md` (`QC PASS`)
  - `06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/P0_DEEP_AUDIT_4ITEMS_BE.md` (`QC PASS`, bộ `EX-01` – `EX-16`)
- **Phạm vi & Ràng buộc (`DEC-23`):** Thiết kế mức đặc tả trước khi lập trình Web Demo; **chưa tạo DB chạy thật, chưa viết source code ứng dụng, chưa sửa 3 file Excel gốc, giữ cứng `ES = HOLD_ES_PENDING` (Hướng 2B)**.

---

## 1. KIẾN TRÚC TỔNG THỂ & ĐỀ XUẤT TECH STACK (`DEC-09`, `DEC-11`, `DEC-19`)

### 1.1. Kiến trúc 3 Máy chủ Nhà máy + `VPS` + `Supabase` (5 Thành phần Độc lập)
- **Plant / Warehouse Codes:** `HTMV1` *(nhà máy 1 – nguồn Baseline `Spare H1`)*, `HTMV2` *(nhà máy 2 – nguồn Baseline `Spare H2`)*.
- **5 Thành phần Độc lập (Tách rõ vai trò, giữ nguyên 100% kiến trúc 3 máy chủ nội bộ tại nhà máy):**
  1. **`VPS Ubuntu 24.04` (`VPS_GATEWAY`):** Máy chủ ảo hóa trên Internet chạy Web Demo (`P5`), Reverse Proxy HTTPS (Nginx), và API/Sync Gateway tiếp nhận đồng bộ an toàn từ nhà máy.
  2. **`Supabase` (`SUPABASE_PG`):** Nền tảng dữ liệu vận hành trên lõi **`PostgreSQL 15/16`** + Supabase Auth + Supabase Storage + Backup mã hóa ngoài site *(tách biệt hoàn toàn về lớp dịch vụ với `VPS Ubuntu 24.04` dù có thể đặt trên VPS hoặc Cloud Supabase Managed)*.
  3. **`CENTRAL_HTMV2`:** Máy chủ Trung tâm tại nhà máy HTMV2 (`Ubuntu 24.04` + `PostgreSQL 16` Hub nội bộ – tổng hợp hai nhà máy, cấp phát/cache danh mục User/Device, làm trạm trung chuyển ra `VPS` & `Supabase`).
  4. **`LOCAL_HTMV1`:** Máy chủ Cục bộ tại nhà máy HTMV1 (`Ubuntu 24.04` + `PostgreSQL 16` – sở hữu ghi dữ liệu `HTMV1`, chạy Offline-First 100% khi đứt `Mas-aio` hoặc mất Internet).
  5. **`LOCAL_HTMV2`:** Máy chủ Cục bộ tại nhà máy HTMV2 (`Ubuntu 24.04` + `PostgreSQL 16` – sở hữu ghi dữ liệu `HTMV2`, chạy Offline-First 100% trong LAN HTMV2).
- **RBAC Roles:** `ADMIN`, `MANAGER`, `STAFF`. Duy nhất `ADMIN` sở hữu `5` quyền cốt lõi (`DEC-21/4a`) + quyền `ROLLBACK_SNAPSHOT` & duyệt xung đột đồng bộ.

```mermaid
flowchart TB
    VPS["1. VPS Ubuntu 24.04 LTS (Web Demo P5 / Nginx HTTPS / Sync Gateway)"]
    SUPA["2. Supabase (PostgreSQL 15/16 Core + Auth + Storage + Off-site Backup)"]
    CEN["3. CENTRAL_HTMV2 (Máy chủ Trung tâm HTMV2 - Ubuntu 24.04 + PostgreSQL 16)"]
    L1["4. LOCAL_HTMV1 (Máy chủ Cục bộ HTMV1 - Ubuntu 24.04 + PostgreSQL 16)"]
    L2["5. LOCAL_HTMV2 (Máy chủ Cục bộ HTMV2 - Ubuntu 24.04 + PostgreSQL 16)"]

    C1["Client Browser HTMV1 (LAN)"] -->|"HTTPS /api/v1"| L1
    C2["Client Browser HTMV2 (LAN)"] -->|"HTTPS /api/v1"| L2
    C3["Remote Admin / Web Demo User"] -->|"HTTPS"| VPS
    L1 <-->|"Mas-aio / VPN (Outbox/Pull Idempotent)"| CEN
    L2 <-->|"LAN HTMV2 (Outbox/Pull Idempotent)"| CEN
    CEN <-->|"HTTPS TLS Sync Gateway (Async)"| VPS
    VPS <-->|"PostgreSQL / Supabase Auth & Storage API"| SUPA
```

### 1.2. Phân bổ Dữ liệu, Xử lý Mất mạng & Luồng Đồng bộ trên 5 Thành phần *(Chờ chốt `DEC-08`–`DEC-11`)*

#### 1.2.1. Dữ liệu nằm ở đâu? (Phân bổ lưu trữ trên 5 thành phần)

| Nhóm dữ liệu | `LOCAL_HTMV1` | `LOCAL_HTMV2` | `CENTRAL_HTMV2` | `VPS Ubuntu 24.04` | `Supabase` |
|---|---|---|---|---|---|
| `Spare H1` Baseline, `unassigned_rows`, `reconciliation_items` (`HTMV1`) | **Bản chính (R/W)** | Không lưu trực tiếp *(chỉ đọc `4b`)* | **Bản sao hợp nhất (R/O Mirror)** | Chỉ định tuyến API / Demo | Mirror Backup / Web Demo Staging |
| `Spare H2` Baseline, `unassigned_rows`, `reconciliation_items` (`HTMV2`) | Không lưu trực tiếp *(chỉ đọc `4b`)* | **Bản chính (R/W)** | **Bản sao hợp nhất (R/O Mirror)** | Chỉ định tuyến API / Demo | Mirror Backup / Web Demo Staging |
| `thekho_staged_rows`, `order_calculation_runs`, `order_report_lines` | Phiên chạy tại H1 **(R/W)** | Phiên chạy tại H2 **(R/W)** | **Bản sao tổng hợp 2 kho** | Cache tạm file export *(nếu tải qua VPS)* | Lưu vết Export/Metadata P5 Demo |
| `approval_requests`, `audit_logs`, `snapshots` | **Ghi ngay cục bộ theo kho H1** | **Ghi ngay cục bộ theo kho H2** | **Lưu tập trung & Đối chiếu chéo** | Audit gateway log | **Kho lưu trữ Audit/Backup dài hạn** |
| `users`, `devices`, `workbook_profiles`, `uom_rounding_rules` | Bản cache đọc/xác thực Offline | Bản cache đọc/xác thực Offline | **Hub đồng bộ xuống 2 Local** | Proxy Auth / Demo UI | **Nguồn Registry Auth/Metadata Cloud** |
| `sync_outbox`, `sync_inbox`, `sync_conflicts` | Hàng đợi Outbox/Inbox H1 | Hàng đợi Outbox/Inbox H2 | Trạm điều phối & Conflict Queue | Queue trung gian khi nhận từ Central | Mirror trạng thái Sync tổng thể |

#### 1.2.2. Máy nào xử lý khi mất mạng? (Ma trận 3 Kịch bản Sự cố Mạng thực tế)

| Kịch bản sự cố mạng | Máy tiếp tục đọc/ghi | Thao tác chạy bình thường tại chỗ (Offline) | Thao tác vào hàng đợi `sync_outbox` | Thao tác bị KHÓA để chống sai dữ liệu |
|---|---|---|---|---|
| **(a) Mất Internet ra `VPS` / `Supabase`, nhưng `Mas-aio` & LAN còn** | `LOCAL_HTMV1`, `LOCAL_HTMV2`, `CENTRAL_HTMV2` | **100% nghiệp vụ 2 nhà máy chạy bình thường:** Upload/Import `THEKHO`, đối chiếu, Admin duyệt H2, `order_report_lines`, Export `.xlsx`, sync H1↔H2 qua `Mas-aio`. | Sự kiện đẩy mirror/backup lên `VPS`/`Supabase` nằm an toàn trong `sync_outbox` của `CENTRAL_HTMV2`. | Truy cập Web từ Internet ngoài công ty qua `VPS`; backup tự động ra Cloud tạm chờ Internet phục hồi. |
| **(b) Đứt liên kết `Mas-aio` giữa `HTMV1 ↔ HTMV2` (tách 2 đảo LAN)** | • Tại H1: `LOCAL_HTMV1`<br>• Tại H2: `LOCAL_HTMV2` + `CENTRAL_HTMV2` | Upload/đối chiếu `THEKHO`, xem tồn kho sở tại, duyệt đề xuất nội bộ kho, tính `SL cần đặt`, Export `.xlsx`, xác thực qua cache `users`/`devices` nội bộ. | Toàn bộ `approval_requests`, `audit_logs`, `snapshots` phát sinh tại `LOCAL_HTMV1` lưu `sync_outbox (PENDING)` chờ `Mas-aio` thông. | Sửa `users`/`devices` từ `LOCAL_HTMV1`; đồng bộ cột chéo `4b` (`H1↔H2`) dừng ở ảnh chụp cuối kèm nhãn `stale_warning`; mọi sửa chéo kho bị khóa `403`. |
| **(c) Lỗi hoặc ngừng `CENTRAL_HTMV2` (2 máy Local vẫn sống)** | `LOCAL_HTMV1` & `LOCAL_HTMV2` | Cả 2 nhà máy vận hành Offline-First hoàn toàn độc lập trên `PostgreSQL 16` cục bộ của từng node Local. | Cả `LOCAL_HTMV1` và `LOCAL_HTMV2` giữ nguyên mọi sự kiện trong `sync_outbox` với `sequence_no` tăng đơn điệu. | Đăng ký thiết bị mới / tạo User toàn cục / giải quyết `sync_conflicts` liên node (phải chờ `CENTRAL_HTMV2` online lại). |

#### 1.2.3. Dữ liệu được gửi và nhận như thế nào? (Luồng Push / Pull trên từng tuyến)
1. **Tuyến `LOCAL_HTMV1 ↔ CENTRAL_HTMV2` (qua `Mas-aio`/VPN TLS) & `LOCAL_HTMV2 ↔ CENTRAL_HTMV2` (LAN nội bộ):**
   - Giao thức: HTTPS REST JSON (`/api/v1/sync/push` & `/api/v1/sync/pull`), xác thực JWT nội bộ (`SYNC_SERVICE`/`ADMIN`) + chữ ký thiết bị.
   - Cơ chế **Push**: Mọi thao tác ghi đều nằm trong cùng DB Transaction với bảng `sync_outbox` (gán `idempotency_key` UUID + `sequence_no` `BIGSERIAL`). Worker gửi batch chưa `ACK` lên `CENTRAL_HTMV2`; phía nhận kiểm tra `sync_inbox(idempotency_key)` để chống lặp và kiểm tra `row_version` phát hiện `sync_conflicts`.
   - Cơ chế **Pull**: Node Local định kỳ gửi watermark `last_pulled_seq` để kéo thay đổi mới của `users`, `devices`, `uom_rounding_rules`, `workbook_profiles` và bản sao `4b` Read-Only từ `CENTRAL_HTMV2`.
2. **Tuyến `CENTRAL_HTMV2 ↔ VPS Ubuntu 24.04 ↔ Supabase`:**
   - `CENTRAL_HTMV2` đóng gói batch dữ liệu đã xác thực (`audit_logs`, `snapshots`, mirror trạng thái) đẩy bất đồng bộ qua HTTPS TLS tới Sync Gateway trên `VPS Ubuntu 24.04`.
   - `VPS Ubuntu 24.04` xác thực token/firewall whitelist IP nhà máy, ghi giao dịch vào **PostgreSQL lõi của `Supabase`** (và đẩy bản sao `snapshots`/Export archive nén mã hóa AES-256 vào `Supabase Storage`).
3. **Làm rõ vai trò thống nhất của `PostgreSQL 16`:** `Supabase` chạy trên lõi `PostgreSQL` (`15/16`), vì vậy toàn bộ **`18` bảng SQL** (`TEXT`, `NUMERIC(18,4)`, `JSONB`, `UUID`, `sync_outbox`) dùng **cùng 1 lược đồ duy nhất** trên `PostgreSQL 16` ở 3 máy chủ nội bộ và PostgreSQL của `Supabase` — **tuyệt đối không có 2 hệ CSDL khác nhau**. Toàn bộ máy chủ Linux đều chuẩn hóa chạy **`Ubuntu 24.04 LTS` (`Docker Compose` / `systemd`)** *(gỡ bỏ hoàn toàn giả định Windows Service)*.

### 1.3. So sánh `Mô hình L1` vs `Mô hình L2` trên 3 Trục *(Trình Owner chọn tại `DEC-09`)*

| Tiêu chí so sánh | **Mô hình L1 (`VPS + Supabase` Cloud/Demo + `PostgreSQL 16` thuần trên 3 Node Ubuntu 24.04)** | **Mô hình L2 (Đồng nhất `Supabase Self-Hosted Docker` trên cả VPS & 3 Node Ubuntu 24.04)** |
|---|---|---|
| **1. Luồng dữ liệu thực tế** | • **Tại nhà máy:** `Client LAN → API Runtime → PostgreSQL 16 Local → Mas-aio (Push/Pull) → CENTRAL_HTMV2 (PostgreSQL 16 Hub)`.<br>• **Ra Cloud/Demo:** `CENTRAL_HTMV2 → HTTPS Gateway (VPS Ubuntu 24.04) → Supabase (PG Core + Storage)`.<br>• *Web Demo P5:* `User → VPS Ubuntu 24.04 → Supabase`. | • **Tại nhà máy:** `Client LAN → Kong Gateway (Supabase Local) → API Runtime → PostgreSQL (Supabase Self-Hosted) → Mas-aio → CENTRAL_HTMV2`.<br>• **Ra Cloud:** `CENTRAL_HTMV2 (Supabase) ↔ VPS Ubuntu 24.04 (Proxy) ↔ Supabase Cloud`. |
| **2. Chi phí (Phần cứng LAN + VPS + Lưu trữ)** | • **3 máy chủ LAN:** Rất nhẹ (`CPU 4 vCPU, RAM 4–8 GB` chạy tốt PostgreSQL 16 + API Runtime).<br>• **VPS + Supabase + Backup:** Tận dụng gói VPS cơ bản + Supabase Free/Pro + S3 archive nằm gọn trong khung **`2–4 triệu VNĐ/năm`** (`DEC-11`). | • **3 máy chủ LAN:** Nặng gấp ~3 lần (`RAM >= 12–16 GB/máy` để chạy đủ ~10 container Supabase: Kong, GoTrue, PostgREST, Realtime, Storage, Studio, PG). Nếu phần cứng nhà máy yếu sẽ tốn chi phí nâng RAM/UPS.<br>• **VPS + Backup:** Tương đương L1 (`2–4 triệu VNĐ/năm`). |
| **3. Khả năng vận hành & Bảo trì** | • **Dịch vụ trên mỗi máy nhà máy:** Chỉ **`2` dịch vụ chính** (`PostgreSQL 16` + `API/Sync Service`).<br>• **Chịu mất điện/UPS:** Khởi động lại rất nhanh (`< 10s`), ít container phụ thuộc khi phục hồi sự cố điện.<br>• **Năng lực IT `STK-01` & RPO/RTO:** IT dễ sao lưu `pg_dump`/WAL và giám sát; đạt `RPO <= 15 phút` ổn định. | • **Dịch vụ trên mỗi máy nhà máy:** **`10+` container Docker** trên từng node Local.<br>• **Chịu mất điện/UPS:** Nếu sập nguồn đột ngột, dễ lỗi lệch state giữa Kong/GoTrue/Storage cần kỹ sư quen Docker Compose xử lý.<br>• **Ưu điểm riêng:** Đồng nhất tuyệt đối API Auth SDK giữa Local và VPS. |

### 1.4. Đánh giá Định lượng Backend Runtime (`R1`, `R2`, `R3`) & Đề xuất cho `DEC-09`

> *Thang điểm định lượng `1–10` đánh giá trên **cùng 1 bộ 6 tiêu chí bắt buộc**; tổng điểm có trọng số trên thang `10,00`.*

| Tiêu chí đánh giá *(Trọng số)* | **R1: `.NET 8 Linux`** *(`DocumentFormat.OpenXml` + `Npgsql`)* | **R2: `Node.js 20 LTS / TypeScript`** *(`ExcelJS`/`xlsx` + `pg`/Supabase JS)* | **R3: `Python 3.12 FastAPI`** *(`openpyxl`/`lxml` + `psycopg3`)* |
|---|---|---|---|
| **1. Xử lý Excel lớn (`53,74 MB` XML giải nén; `24.786 + 12.340 + 7.817 + 6.597` dòng)** *(20%)* | **`9,5`** – Đọc OpenXML streaming dưới `2s` (đã đo thực nghiệm C# P0 trên 3 file gốc). | **`7,0`** – `ExcelJS` đọc XML tốn nhiều heap hơn, dễ nghẽn Event Loop nếu không tách Worker Thread. | **`8,0`** – `lxml` + `openpyxl(read_only=True)` xử lý tốt (~`4–8s`), nhưng chậm hơn compiled IL `.NET 8`. |
| **2. Độ chuẩn OpenXML (`shared formulas`, `<c t="e">`, vượt `SUM R4`/`AutoFilter`, `10 ExtLinks`, Export `AB6/AC6` + `AK`)** *(20%)* | **`9,8`** – SDK chính chủ OOXML (`DocumentFormat.OpenXml`) thao tác trực tiếp từng tag `<f>`, `<c t="e">`, `<autoFilter>`, xóa 100% `externalLinks`. | **`7,2`** – `ExcelJS` từng có bug ghi lại shared formula hoặc mất một số thuộc tính XML đặc thù khi xuất lại workbook phức tạp. | **`8,2`** – `openpyxl` kiểm soát tốt cell/style, nhưng xử lý XML thô mức thấp (`externalLink`, `shared` ref) vẫn cần bổ trợ `lxml`. |
| **3. Bảo toàn dữ liệu gốc (`TEXT` số `0` đầu `12.804`, `\n` `111`, `NBSP`, `NUMERIC(18,4)`)** *(20%)* | **`9,8`** – `decimal` 128-bit & `string` thuần, `0` sai số IEEE-754 trên `NUMERIC(18,4)` và mã `TEXT`. | **`7,0`** – JS `Number` dùng IEEE-754 double (`53-bit`), bắt buộc ép `decimal.js`/`Big` và cẩn thận với chuỗi số trong ExcelJS. | **`8,8`** – `Decimal` chuẩn xác tuyệt đối và `str` Python giữ Unicode/NBSP/`\n` rất sạch. |
| **4. Hiệu năng Import & Tải đồng thời (`30–50+` user, RAM peak)** *(15%)* | **`9,5`** – Compiled JIT/AOT, async I/O đa luồng thật, RAM ổn định (~`150–250 MB`), không nghẽn khi vừa Import vừa phục vụ UI. | **`7,5`** – Nhẹ ở CRUD JSON, nhưng thao tác CPU-bound parse `53,74 MB` XML trên single-thread chính sẽ gây lag request khác nếu không offload worker. | **`7,5`** – Uvicorn nhiều worker đáp ứng tốt CRUD `30–50+` user, nhưng mỗi worker Python import Excel lớn tốn RAM nhiều hơn. |
| **5. Chạy trên `Ubuntu 24.04 LTS` + Tích hợp `Supabase / PostgreSQL 16`** *(15%)* | **`9,0`** – Image chính thức Microsoft `.NET 8 Ubuntu 24.04`, `Npgsql` là driver PostgreSQL hiệu năng hàng đầu; tích hợp JWT Supabase chuẩn HS256/JWKS. | **`9,2`** – Đồng ngôn ngữ TS với Front-End & `@supabase/supabase-js`, triển khai nhanh Docker/VPS Ubuntu 24.04. | **`8,5`** – Tích hợp mượt với Ubuntu 24.04 Docker & `supabase-py` / `psycopg3`. |
| **6. Khả năng bảo trì lâu dài (`EX-01..16` + `TC-CODE-01..08`, chi phí `0đ`, bàn giao)** *(10%)* | **`9,2`** – Static typing chặt phát hiện lỗi biên dịch trước lúc chạy, unit test `xUnit` rất mạnh cho `EX-01..16`, bản quyền `0đ` (MIT). | **`8,2`** – TypeScript typing tốt cho API/FE DTO, nhiều dev web quen thuộc, chi phí `0đ`. | **`8,2`** – `Pydantic v2` + `pytest` viết test cực nhanh, nhưng dynamic typing dễ lọt lỗi runtime nếu thiếu kiểm tra nghiêm ngặt. |
| **Điểm tổng hợp có trọng số (`/10,00`)** | **`9,52 / 10`** *(Hạng 1)* | **`7,57 / 10`** *(Hạng 3)* | **`8,22 / 10`** *(Hạng 2)* |

- **Đề xuất lựa chọn Backend Runtime (`1` phương án duy nhất):** **Khuyến nghị `Option R1: .NET 8 Linux (ASP.NET Core + DocumentFormat.OpenXml + Npgsql)` kết hợp `Mô hình L1`**.
  - *Lý do thuyết phục:* Bài toán lõi Phase 1 có rủi ro kỹ thuật lớn nhất nằm ở tầng OpenXML phức tạp (`53,74 MB` XML giải nén, `shared formulas`, phân biệt `<c t="e">` vs `0`, đọc vượt `SUM R4`/`AutoFilter`, bảo toàn `12.804` số `0` đầu/`111` dòng `\n`/`NBSP`, tính `NUMERIC(18,4)` chính xác tuyệt đối và Export `.xlsx` sạch `10 External Links` + sửa `AB6/AC6` + thêm `AK`). Chính trong Phase 0, script C#/.NET OpenXML đã chứng minh chạy toàn bộ đối chiếu 3 file gốc với **độ chính xác `100%` trong `< 2 giây`**, lại `0đ` bản quyền và chạy nhẹ nhàng trên Ubuntu 24.04 LTS kết nối thẳng lõi PostgreSQL của `Supabase` và `PostgreSQL 16` tại 3 máy chủ nhà máy.
  - > **Trạng thái phê duyệt:** ***Đề xuất kỹ thuật trình Owner quyết định tại `DEC-09` — chưa tự chốt.*** *(Nếu Owner ưu tiên đồng nhất ngôn ngữ JS/Python theo đội bảo trì IT `STK-01`, thiết kế 18 bảng SQL và 30 REST endpoints `/api/v1` vẫn giữ nguyên `100%`.)*

---

## 2. THIẾT KẾ CƠ SỞ DỮ LIỆU LOGICAL (ERD & ĐẶC TẢ BẢNG)

### 2.1. Sơ đồ Thực thể Kết hợp (Logical ERD)

```mermaid
erDiagram
    PLANTS ||--o{ SYNC_NODES : "hosts"
    PLANTS ||--o{ WORKBOOK_PROFILES : "profiles"
    PLANTS ||--o{ IMPORT_BATCHES : "scopes"
    PLANTS ||--o{ BASELINE_ITEMS : "owns_stock"
    PLANTS ||--o{ UNASSIGNED_ROWS : "owns_unassigned"
    USERS ||--o{ DEVICES : "registers"
    USERS ||--o{ APPROVAL_REQUESTS : "requests_or_approves"
    USERS ||--o{ AUDIT_LOGS : "executes_or_approves"
    WORKBOOK_PROFILES ||--o{ IMPORT_BATCHES : "validates"
    IMPORT_BATCHES ||--o{ BASELINE_ITEMS : "snapshots"
    IMPORT_BATCHES ||--o{ UNASSIGNED_ROWS : "extracts"
    IMPORT_BATCHES ||--o{ THEKHO_STAGED_ROWS : "stages"
    IMPORT_BATCHES ||--o{ RECONCILIATION_ITEMS : "reconciles"
    RECONCILIATION_ITEMS ||--o{ APPROVAL_REQUESTS : "generates"
    APPROVAL_REQUESTS ||--o{ AUDIT_LOGS : "traces"
    IMPORT_BATCHES ||--o{ SNAPSHOTS : "backs_up"
    IMPORT_BATCHES ||--o{ ORDER_CALCULATION_RUNS : "calculates"
    ORDER_CALCULATION_RUNS ||--o{ ORDER_REPORT_LINES : "produces"
    UOM_ROUNDING_RULES ||--o{ ORDER_REPORT_LINES : "rounds_when_approved"
    SYNC_NODES ||--o{ SYNC_OUTBOX : "publishes"
    SYNC_NODES ||--o{ SYNC_INBOX : "receives"
    SYNC_NODES ||--o{ SYNC_CONFLICTS : "detects"
```

### 2.2. Nguyên tắc Lưu trữ Dữ liệu Cốt lõi, Cấm `UNIQUE` trên `normalized_code`, Chống `NORMALIZATION_COLLISION` & Bảo toàn Số Thập phân
1. **Bảo toàn Tuyệt đối `raw_code` (`TEXT NOT NULL` bất biến):** Lưu nguyên bản mọi ký tự gốc gồm số `0` đầu (`12.804` mã `05-03-127`), thuần số (`71` mã `20`, `206`), dấu `.`, `-`, `_`, `/`, chữ hoa/thường, dấu tiếng Việt, khoảng trắng đầu/cuối/nội bộ (`51` mã `WHITESPACE_OR_NBSP_DIFF`), `NBSP (\u00A0)` và ký tự xuống dòng `\n` (`111` mã H1 `MULTILINE_RAW_CODE` + `Spare H2!B2589`). Cấm dùng `INTEGER`/`NUMERIC` cho cột mã VT.
2. **Quy tắc `normalized_code` & Ràng buộc Schema Bất biến (CẤM `UNIQUE` trên `normalized_code`):**
   - `normalized_code = trim(regex_replace(replace(raw_code, '\u00A0', ' '), '[\r\n]+', ' '))` *(chỉ thay `NBSP` và `[\r\n]+` thành `' '` rồi `trim` đầu/cuối)*.
   - **Vai trò duy nhất của `normalized_code`:** CHỈ phục vụ tìm kiếm (`INDEX` B-Tree thường / **non-unique**: `(plant_code, normalized_code)` và `(batch_id, normalized_code)`) và phát hiện xung đột. **TUYỆT ĐỐI KHÔNG đặt ràng buộc `UNIQUE` trên `normalized_code`** ở `baseline_items`, `thekho_staged_rows`, `reconciliation_items` hay **bất kỳ bảng nào trong toàn bộ `18` bảng DB**.
   - **TUYỆT ĐỐI KHÔNG tự động loại bỏ ký tự** (`.`, `-`, `_`, `/`, khoảng trắng nội bộ, chữ hoa/thường, dấu tiếng Việt) và **KHÔNG tự động gộp, sửa hoặc cập nhật tồn kho giữa các mã khác nhau** (ví dụ **`05-18-430.1` ≠ `05-18-4301`**; **`01-08-126 đỏ` ≠ `01-08-126`**; giữ nguyên `83` mã có `>= 2` space nội bộ).
3. **Cơ chế Phát hiện & Khóa `NORMALIZATION_COLLISION` (`COLLISION_HOLD` – Chờ `ADMIN` xác minh):**
   - **(a) `EXACT_NORM_COLLISION` (Va chạm chuẩn hóa trực tiếp):** Có `>= 2` `raw_code` khác nhau quy về cùng 1 `normalized_code` (vd `"02-08-134"` vs `" 02-08-134"`, `"05-18-2654"` vs `"05-18-2654 "`).
   - **(b) `SUSPECT_VARIANT_COLLISION` (Va chạm biến thể nghi ngờ):** 2 mã có `normalized_code` khác nhau nhưng khi quét chẩn đoán phụ `alnum-only` cho kết quả trùng ký tự chữ-số (chỉ dùng để **sinh cảnh báo `tab=COLLISION`**, **KHÔNG** dùng làm khóa ghép tự động!), vd `05-18-430.1` (`TK!B3638`) vs `05-18-4301` (`H1!B7430`).
   - Mọi bản ghi dính một trong 2 loại va chạm trên bị khóa trạng thái **`COLLISION_HOLD` (`409 ERR_NORMALIZATION_COLLISION`)**: cấm tự động ghép/cập nhật/gộp dòng cho đến khi **`ADMIN`** kiểm tra và xác minh.
4. **Bảo toàn Nguyên văn Dòng Trùng (`source_row_index`):** Dùng UUID PK + `(batch_id, plant_code, source_row_index)` (ràng buộc theo **số dòng Excel**, không theo mã) để giữ trọn **`2` mã trùng `THEKHO S2`**, **`20` mã trùng `Spare H1`**, **`40` mã trùng `Spare H2`** (`01-01-3252` gồm `4` dòng).
5. **Bất biến Dữ liệu Nền & Giữ nguyên Thập phân `SL cần đặt`:** Trường `min_qty`, `max_qty`, `stock_cross_ref` (`4b`), `item_name`, `unit` bị khóa bất biến trong luồng đồng bộ tồn kho. **`SL cần đặt` mặc định giữ nguyên độ chính xác số thập phân (`ROUNDING_MODE = EXACT_DECIMAL`, `NUMERIC(18,4)`)**, chỉ làm tròn khi có bản ghi `status = 'APPROVED'` khớp `ĐVT` + quy cách trong `uom_rounding_rules`.

### 2.3. Đặc tả Chi tiết Từng Bảng (`18` Bảng Lõi – Tương thích 100% PostgreSQL 16 & PostgreSQL của Supabase, 0% `UNIQUE` trên `normalized_code`)

| # | Tên bảng | Khóa chính (PK) & Khóa duy nhất (UK) | Các cột trọng yếu & Kiểu dữ liệu | Chỉ mục (Index) & Ràng buộc Nghiệp vụ |
|---|---|---|---|---|
| **1** | `plants` | PK: `plant_code` (`VARCHAR(10)`) | `plant_code` (`HTMV1`, `HTMV2`), `plant_name` (`TEXT`), `es_rule_status` (`VARCHAR(20)` – default `'HOLD_ES_PENDING'` cho `HTMV1`, `'N_A'` cho `HTMV2`), `target_stock_column` (`VARCHAR(10)`: `'AC'`/`'AB'`), `cross_ref_column` (`VARCHAR(10)`: `'AD'`/`'AC'`), `active_baseline_batch_id` (`UUID NULL`), `updated_at` (`TIMESTAMPTZ`) | Check `plant_code IN ('HTMV1','HTMV2')`. Khóa cứng phân luồng `H1`/`H2`. |
| **2** | `sync_nodes` | PK: `node_id` (`VARCHAR(20)`) | `node_id` (`CENTRAL_HTMV2`, `LOCAL_HTMV1`, `LOCAL_HTMV2`), `role` (`CENTRAL\|LOCAL`), `plant_code` (`FK NULL` – NULL cho Central hoặc gắn `HTMV2`), `status` (`ONLINE\|OFFLINE\|SYNCING\|CONFLICT`), `last_heartbeat_at` (`TIMESTAMPTZ`), `last_sync_at` (`TIMESTAMPTZ`), `last_pulled_seq` (`BIGINT`), `pending_outbox_count` (`INTEGER`), `base_url` (`TEXT`) | Đọc trực tiếp bởi `GET /api/v1/sync/status`. |
| **3** | `users` | PK: `user_id` (`UUID`)<br>UK: `username` | `username` (`VARCHAR(64)`), `password_hash` (`TEXT`), `full_name` (`TEXT`), `role` (`ADMIN\|MANAGER\|STAFF`), `home_plant_code` (`HTMV1\|HTMV2\|ALL`), `permissions_json` (`JSONB` – 5 quyền Admin), `is_active` (`BOOLEAN`), `created_by` (`UUID`), `created_at` (`TIMESTAMPTZ`) | Đồng bộ master từ `CENTRAL_HTMV2` về 2 node Local; non-Admin không thể nâng quyền. |
| **4** | `devices` | PK: `device_id` (`UUID`)<br>UK: `device_fingerprint` | `device_fingerprint` (`TEXT`), `device_name` (`TEXT`), `plant_code` (`FK`), `assigned_user_id` (`FK NULL`), `approval_status` (`PENDING\|APPROVED\|REVOKED`), `requested_at`, `approved_by` (`FK`), `approved_at`, `revoked_by`, `revoked_at`, `last_seen_ip` (`VARCHAR(45)`) | Đáp ứng `DEC-12` (`ADM-03`): chặn thiết bị `PENDING`/`REVOKED` truy cập API ghi dữ liệu. |
| **5** | `workbook_profiles` | PK: `profile_id` (`UUID`)<br>UK: `sha256_hash` | `workbook_role` (`SPARE_H1\|SPARE_H2\|THEKHO`), `plant_code` (`VARCHAR(10)`), `version_tag` (`VARCHAR(64)` vd `HTMV1_v20261125_1b767e42`), `sha256_hash` (`CHAR(64)`), `original_filename` (`TEXT`), `target_sheet_name` (`TEXT`), `header_rows_json` (`JSONB`), `data_start_row` (`INTEGER`), `schema_json` (`JSONB` – 37/36/34 cột), `formula_profile_json` (`JSONB` – 10 External Links), `is_active` (`BOOLEAN`), `created_at` | Hiện thực thành phần #1–#4 của `Parse Once – Profile Forever`. Trùng `sha256_hash` khi upload sẽ trả lại Profile cũ (không parse lại). |
| **6** | `import_batches` | PK: `batch_id` (`UUID`) | `batch_type` (`BASELINE_SPARE\|THEKHO_RECONCILE`), `plant_code` (`HTMV1\|HTMV2\|BOTH`), `profile_id` (`FK`), `sha256_hash` (`CHAR(64)`), `snapshot_date_label` (`VARCHAR(32)`), `total_data_rows` (`INTEGER`), `row_conservation_json` (`JSONB`), `preflight_warnings_json` (`JSONB` – cảnh báo `SUM R4`, `AutoFilter`, `S1 hidden`, `ExtLinks`), `status` (`PARSED\|RECONCILED\|APPROVED_PARTIAL\|COMPLETED\|ROLLED_BACK`), `uploaded_by` (`FK`), `created_at` | Index `(batch_type, created_at DESC)`. Kiểm tra `row_conservation_json.dropped_rows == 0` trước khi cho phép `RECONCILED`. |
| **7** | `baseline_items` | PK: `item_row_id` (`UUID`)<br>UK: `(batch_id, plant_code, source_row_index)` | `batch_id` (`FK`), `plant_code` (`HTMV1\|HTMV2`), `source_row_index` (`INTEGER` – dòng gốc Excel), `normalized_code` (`TEXT` NOT NULL), `raw_code` (`TEXT` NOT NULL – giữ `\n`/space/`NBSP`/`0` đầu), `has_whitespace_diff` (`BOOLEAN`), `has_multiline` (`BOOLEAN`), `is_duplicate_code` (`BOOLEAN`), `item_name` (`TEXT`), `tech_spec` (`TEXT`), `manufacturer` (`TEXT`), `unit` (`TEXT`), `priority_level` (`TEXT` – `H1!Z`/`H2!Y`), **`stock_managed`** (`NUMERIC(18,4)` – `H2!AB` hoặc `H1!AC`), **`stock_cross_ref`** (`NUMERIC(18,4)` – `4b` `H1!AD` hoặc `H2!AC`), **`min_qty`** (`NUMERIC(18,4) NULL`), **`max_qty`** (`NUMERIC(18,4) NULL`), `es_status` (`HOLD_ES_PENDING\|N_A`), `es_marker_json` (`JSONB` – `N, T, L`), `extra_cells_json` (`JSONB` – đủ 37/36 cột + formula cache), `is_active_row` (`BOOLEAN`), `row_version` (`BIGINT`), `updated_at` | Index `(plant_code, is_active_row, normalized_code)`. Đảm bảo 20 mã trùng H1 & 40 mã trùng H2 nằm riêng từng dòng với `source_row_index` gốc. |
| **8** | `unassigned_rows` | PK: `unassigned_id` (`UUID`)<br>UK: `(batch_id, plant_code, source_row_index)` | `batch_id` (`FK`), `plant_code`, `source_row_index` (`INTEGER`), `code_cell` (`VARCHAR(16)`), `raw_code` (`TEXT` – nguyên văn `\n`), `category` (`MA_MOI_PLACEHOLDER\|TYPO_MA_MOI\|BLANK_CODE`), `item_name` (`TEXT`), `item_name_norm` (`TEXT` – để quét Nhóm `3a`), `stock_managed` (`NUMERIC(18,4)`), `min_qty` (`NUMERIC(18,4)`), `max_qty` (`NUMERIC(18,4)`), `extra_cells_json` (`JSONB`), `linked_recon_code` (`TEXT NULL`) | Index `(plant_code, item_name_norm)` phục vụ phát hiện tức thì `01-17-144` vs `H2!B141` (`3a`). |
| **9** | `thekho_staged_rows` | PK: `tk_row_id` (`UUID`)<br>UK: `(batch_id, sheet_name, source_row_index)` | `batch_id` (`FK`), `sheet_name` (`Tồn kho tháng 11\|Mã vật tư`), `source_row_index` (`INTEGER`), `normalized_code` (`TEXT`), `raw_code` (`TEXT`), `item_name` (`TEXT`), `unit` (`TEXT`), `qty_h1` (`NUMERIC(18,4)` – cột `E`), `qty_h2` (`NUMERIC(18,4)` – cột `F`), `sub_warehouses_json` (`JSONB` – `G:J` & `L:R`), `order_context_json` (`JSONB` – `T:Y` & `Z:AF`), `is_outside_sum_r4` (`BOOLEAN`), `is_outside_autofilter` (`BOOLEAN`), `has_negative_stock` (`BOOLEAN`) | Index `(batch_id, sheet_name, normalized_code)`. Lưu cả `18` dòng `R12323–12340` và `52` dòng `R12289–12340`. |
| **10** | `reconciliation_items` | PK: `recon_id` (`UUID`)<br>*(KHÔNG đặt `UNIQUE` trên `normalized_code`; chỉ dùng non-unique Index)* | `batch_id` (`FK`), `plant_code` (`HTMV1\|HTMV2`), `normalized_code` (`TEXT` NOT NULL), `presence_group` (`VARCHAR(32)`), `tab_category` (`DIFF\|MULTI_ROW\|NEGATIVE\|COLLISION\|NEW_GROUP_1\|NEW_GROUP_2\|NEW_GROUP_3\|UNMATCHED\|ES_PENDING`), `normalization_collision_type` (`VARCHAR(32) NULL`: `EXACT_NORM_COLLISION\|SUSPECT_VARIANT_COLLISION`), `tk_row_ids` (`JSONB`), `baseline_row_ids` (`JSONB`), `exception_codes` (`JSONB` – mảng `["EX-01",...,"NORMALIZATION_COLLISION"]`), `new_item_group` (`VARCHAR(32) NULL`), `evidence_cells_json` (`JSONB`), `diff_six_factors_json` (`JSONB` – đủ 6 yếu tố), `stock_old` (`NUMERIC(18,4)`), `stock_new` (`NUMERIC(18,4)`), `stock_delta` (`NUMERIC(18,4)`), `action_state` (`HOLD_ES_PENDING\|MULTI_ROW_HOLD\|NEGATIVE_STOCK_HOLD\|COLLISION_HOLD\|APPROVAL_PENDING\|APPROVED\|REJECTED\|APPLIED\|NO_CHANGE`) | Non-unique B-Tree Index `(batch_id, plant_code, normalized_code)`, `(batch_id, plant_code, tab_category, action_state)` & `(normalization_collision_type)`. Hỗ trợ đủ **9 tabs** và khóa cứng `COLLISION_HOLD` (`409 ERR_NORMALIZATION_COLLISION`). |
| **11** | `approval_requests` | PK: `request_id` (`UUID`) | `batch_id` (`FK`), `plant_code`, `recon_id` (`FK NULL`), `request_type` (`EDIT_MASTER_DATA\|MERGE_DUPLICATE_ROWS\|APPROVE_NEW_ITEM\|APPROVE_STOCK_UPDATE\|RESOLVE_DISCREPANCY`), `normalized_code` (`TEXT`), `payload_before_json` (`JSONB`), `payload_after_json` (`JSONB`), `manager_note` (`TEXT`), `status` (`PENDING\|APPROVED\|REJECTED\|APPLIED`), `requested_by` (`FK`), `requested_at`, `decided_by` (`FK NULL` – bắt buộc role `ADMIN`), `decided_at`, `decision_note` (`TEXT`) | Index `(plant_code, status, created_at DESC)`. Check `decided_by` chỉ gán cho user có role `ADMIN` (`HTTP 403` nếu vi phạm). |
| **12** | `audit_logs` | PK: `audit_id` (`UUID`) | `plant_code`, `entity_table` (`VARCHAR(64)`), `entity_id` (`UUID`), `action_code` (`VARCHAR(64)`), **`before_data_json`** (`JSONB` – Yếu tố 1), **`after_data_json`** (`JSONB` – Yếu tố 1), **`actor_user_id`** (`FK` – Yếu tố 2), **`approver_user_id`** (`FK` – Yếu tố 3), **`created_at`** (`TIMESTAMPTZ` – Yếu tố 4), `request_id` (`FK NULL`), `device_id` (`FK NULL`), `node_id` (`VARCHAR(20)`) | Bảng Append-Only: thu hồi `UPDATE`/`DELETE` ở mức DB role; Index `(plant_code, created_at DESC)`, `(entity_id)`. |
| **13** | `snapshots` | PK: `snapshot_id` (`UUID`) | `plant_code`, `batch_id` (`FK NULL`), `snapshot_type` (`PRE_APPLY_STOCK\|PRE_MERGE\|PRE_NEW_ITEM\|MANUAL`), `items_snapshot_json` (`JSONB` hoặc đường dẫn file nén đã ký hash), `item_count` (`INTEGER`), `sha256_checksum` (`CHAR(64)`), `created_by` (`FK`), `created_at`, `is_rolled_back` (`BOOLEAN`), `rolled_back_by` (`FK NULL`), `rolled_back_at` (`TIMESTAMPTZ NULL`) | Cho phép `ADMIN` khôi phục nguyên trạng 100% `baseline_items` của `plant_code` trước một lần Apply/Merge. |
| **14** | `order_calculation_runs` | PK: `run_id` (`UUID`) | `plant_code`, `batch_id` (`FK NULL`), `es_rule_applied` (`VARCHAR(32)`), `total_evaluated` (`INTEGER`), `order_gt_0_count` (`INTEGER`), `missing_min_count` (`INTEGER`), `hold_count` (`INTEGER`), `default_rounding_mode` (`VARCHAR(32)` – mặc định `'EXACT_DECIMAL'`), `calculated_by` (`FK`), `created_at` | Tách độc lập từng kho; `HTMV1` đánh dấu `HOLD_ES_PENDING` trên toàn bộ dòng chờ `ES`. |
| **15** | `order_report_lines` | PK: `line_id` (`UUID`) | `run_id` (`FK`), `plant_code`, `item_row_id` (`FK`), `normalized_code` (`TEXT`), `raw_code` (`TEXT`), `source_row_index` (`INTEGER`), `stock_new` (`NUMERIC(18,4)`), `min_qty` (`NUMERIC(18,4) NULL`), **`raw_order_qty`** (`NUMERIC(18,4) NULL` – giá trị chính xác `MAX(0, MIN - stock_new)`), **`final_order_qty`** (`NUMERIC(18,4) NULL` – bằng `raw_order_qty` nếu chưa có rule ĐVT duyệt), **`applied_rounding_rule_id`** (`UUID FK NULL` → `uom_rounding_rules(id)`), **`rounding_rule_applied`** (`TEXT NOT NULL DEFAULT 'EXACT_DECIMAL'` – `"EXACT_DECIMAL"` mặc định khi `applied_rounding_rule_id IS NULL` hoặc chuỗi mô tả quy tắc đã duyệt từ `uom_rounding_rules`, vd `"CEILING (step=1)"` / `"ROUND_STEP (step=5)"`; UI hiển thị `"Giữ nguyên thập phân"` khi `"EXACT_DECIMAL"`), `line_status` (`ORDER_GT_0\|OK_GE_MIN\|MISSING_MIN_WARN\|MULTI_ROW_HOLD\|NEGATIVE_STOCK_HOLD\|COLLISION_HOLD\|HOLD_ES_PENDING`), `purpose_text` (`TEXT`), `requester_name` (`TEXT`), `workshop_name` (`TEXT`), `correction_info_text` (`TEXT`) | Ánh xạ 1–1 ra **8 nhóm cột / 5 cột đỏ** khi Export `.xlsx`; giữ nguyên 100% độ chính xác thập phân mặc định. |
| **16** | `sync_outbox` & `sync_inbox` | `outbox`: PK `outbox_id`, UK `idempotency_key`<br>`inbox`: PK `inbox_id`, UK `idempotency_key` | `outbox`: `source_node_id`, `target_node_id`, `plant_code`, `aggregate_type`, `aggregate_id`, `idempotency_key` (`UUID/TEXT`), `sequence_no` (`BIGSERIAL`), `payload_json` (`JSONB`), `status` (`PENDING\|IN_FLIGHT\|ACKED\|FAILED`), `retry_count`, `created_at`, `acked_at`.<br>`inbox`: ghi dấu `idempotency_key` đã xử lý để Pull/Push lặp lại không tạo bản ghi kép. | Index `sync_outbox (status, sequence_no)`. |
| **17** | `sync_conflicts` | PK: `conflict_id` (`UUID`) | `plant_code`, `entity_table`, `entity_id`, `local_node_id`, `remote_node_id`, `local_payload_json` (`JSONB`), `remote_payload_json` (`JSONB`), `conflict_type` (`CONCURRENT_ADMIN_EDIT\|MASTER_DATA_DIVERGENCE\|OUTBOX_VERSION_MISMATCH`), `status` (`OPEN\|RESOLVED_LOCAL\|RESOLVED_REMOTE\|RESOLVED_MERGED`), `detected_at`, `resolved_by` (`FK NULL` – `ADMIN` only), `resolved_at` | Tuyệt đối **không tự động ghi đè** (No silent LWW); khóa đồng bộ entity liên quan đến khi `ADMIN` giải quyết. |
| **18** | `uom_rounding_rules` | PK: `id` (`UUID`)<br>UK: `(uom_code, COALESCE(spec_pattern, ''))` | `id` (`UUID`), `uom_code` (`TEXT` NOT NULL – ĐVT), `spec_pattern` (`TEXT NULL` – quy cách vật tư), **`rounding_mode`** (`'EXACT_DECIMAL'\|'CEILING'\|'ROUND_STEP'`), `step_size` (`NUMERIC(18,4) NULL`), **`status`** (`'PENDING'\|'APPROVED'\|'DISABLED'`), `approved_by_admin_id` (`UUID FK NULL` → `users`), `approved_at` (`TIMESTAMPTZ NULL`), `note` (`TEXT`) | **Chỉ áp dụng làm tròn** khi `status = 'APPROVED'` khớp `ĐVT` + quy cách; mọi trường hợp khác (kể cả `PENDING`/`DISABLED`) giữ `EXACT_DECIMAL`. Chỉ `ADMIN` được tạo/duyệt/vô hiệu hóa (`403` cho non-Admin). |

### 2.4. Bộ Trường Hợp Kiểm Thử Mã Vật Tư (`TC-CODE-01` – `TC-CODE-08`)

> *Rà soát Index toàn Schema:* Toàn bộ `18` bảng trên **không có bất kỳ ràng buộc `UNIQUE` nào trên `normalized_code`**; riêng `baseline_items` (Index `(plant_code, normalized_code)`), `thekho_staged_rows` (Index `(batch_id, normalized_code)`), và `reconciliation_items` (Index `(batch_id, plant_code, normalized_code)`) đều chỉ dùng **B-Tree Index thường (non-unique)**.

| Mã TC | Dạng kiểm thử | Dữ liệu thực tế / Ca biên & Địa chỉ ô gốc (OpenXML) | `raw_code` lưu DB vs `normalized_code` | Kết quả mong đợi Bắt buộc (Engine & API) |
|---|---|---|---|---|
| **`TC-CODE-01`** | **Dấu chấm (`.`)** | `05-18-430.1` (`THEKHO!Tồn kho tháng 11!B3638`) vs `05-18-4301` (`Spare H1!Tổng!B7430`) | Giữ nguyên cả 2 (`"05-18-430.1"` ≠ `"05-18-4301"`) | `normalized_code` khác nhau hoàn toàn → **KHÔNG tự gộp/cập nhật**; quét phụ `alnum-only` phát hiện trùng stem `05184301` → gắn `SUSPECT_VARIANT_COLLISION` + `NORMALIZATION_COLLISION` (`COLLISION_HOLD`, `tab=COLLISION`, `409 ERR_NORMALIZATION_COLLISION`) chờ **`ADMIN`**. |
| **`TC-CODE-02`** | **Dấu gạch (`-`, `_`, `/`) & Hậu tố phân biệt** | `05-18-830-2Z` (`Spare H1!Tổng!B7577`), `01-ASS05-CĐ` (`Spare H1!Tổng!B1339, B1348`), `01-08-126 đỏ` (`THEKHO!Tồn kho tháng 11!B8117`; `C8117 = "Ống ghen co nhiệt Ø 30 đỏ"`) vs `01-08-126` (`Spare H1!Tổng!B6613`; `C6613 = "Ống ghen co nhiệt Ø 50"`), cộng ca kiểm thử tổng hợp dấu `_` và `/` (`"01_18_430"` vs `"01-18-430"`, `"AB/12"` vs `"AB-12"`) | Giữ nguyên 100% `-`, `_`, `/`, dấu tiếng Việt & khoảng trắng phân biệt (`"01-08-126 đỏ"` ≠ `"01-08-126"`, `"01_18_430"` ≠ `"01-18-430"`, `"AB/12"` ≠ `"AB-12"`) | Cấm tự xóa `-`, `_`, `/` hay cắt hậu tố phân biệt, giữ các mã độc lập tuyệt đối; chỉ cảnh báo `SUSPECT_VARIANT_COLLISION` (`COLLISION_HOLD`) nếu các biến thể trùng khớp chuỗi `alnum-only`. |
| **`TC-CODE-03`** | **Khoảng trắng đầu/cuối (`EXACT_NORM_COLLISION`)** | `"02-08-134"` (`Spare H1!Tổng!B1127`) vs `" 02-08-134"` (`Spare H1!Tổng!B1128`); `"05-18-2654"` (`THEKHO!Tồn kho tháng 11!B6317`) vs `"05-18-2654 "` (`THEKHO!Tồn kho tháng 11!B6323`) | `raw_code` giữ nguyên `" 02-08-134"`, `"05-18-2654 "`; cùng quy về `normalized_code` `"02-08-134"` / `"05-18-2654"` | Không lỗi DB `UNIQUE`; Engine phát hiện `>=2` `raw_code` khác nhau quy về cùng `normalized_code` → gắn **`EXACT_NORM_COLLISION`** + `NORMALIZATION_COLLISION`, khóa `COLLISION_HOLD` (`MULTI_ROW_HOLD` nếu trùng nhiều dòng) chờ **`ADMIN`**. |
| **`TC-CODE-04`** | **Khoảng trắng nội bộ (`>= 2` space)** | Tập `83` mã có `>= 2` khoảng trắng nội bộ liên tiếp trong `FULL_ITEM_TRACE_INDEX.csv` (vd `Spare H1!Tổng!B157`: `"...48  36  24 12 VAC"`) | Không gom `\s+`; giữ nguyên từng khoảng trắng nội bộ (`"  "` giữ nguyên `"  "`) | `normalized_code` khớp `1–1` với chuẩn Phase 0 (`0` gom `\s+`), bảo đảm tra cứu không trượt mất bất kỳ mã nào trong `83` mã. |
| **`TC-CODE-05`** | **Ký tự `NBSP` (`\u00A0`)** | `THEKHO!Mã vật tư!B6 = "\u00A004-18-609"` (`NBSP=1, LEN=10`) | Bảo toàn `\u00A0` nguyên văn trong `raw_code`; `normalized_code` quy đổi `\u00A0 -> ' '` và trim 2 đầu (`"04-18-609"`) | Gắn `EX-09` (`WHITESPACE_OR_NBSP_DIFF`); nếu đụng mã `"04-18-609"` không `NBSP` → phát hiện **`EXACT_NORM_COLLISION`** (`COLLISION_HOLD`) chờ **`ADMIN`**. |
| **`TC-CODE-06`** | **Ký tự xuống dòng (`\n` – Multiline)** | `Spare H1!Tổng!B157` (`"Biến áp NOK-500/1250VA\nIn: 415V..."`, đại diện `111` dòng H1) & `Spare H2!Tổng!B2589` (`"Mã mới - \n'01-ME-389"`) | Bảo toàn nguyên văn `\n` chuẩn RFC 4180 trong `raw_code` DB/CSV; `normalized_code` thay `[\r\n]+ -> ' '` | Không mất `\n` trong `raw_code`, gắn **`MULTILINE_RAW_CODE`** (`EX-10`); tự kiểm tra `NORMALIZATION_COLLISION` nếu trùng `normalized_code` với dòng khác. |
| **`TC-CODE-07`** | **Mã có số `0` đầu (`12.804` mã)** | `Spare H1!Tổng!B6 = "05-03-127"`, `Spare H2!Tổng!B7 = "01-01-2634"` | `raw_code = normalized_code = "05-03-127"` / `"01-01-2634"` (`TEXT`) | Ép kiểu `TEXT (@)` 100% ở mọi công đoạn (đọc OpenXML, lưu PostgreSQL, render API, xuất `.xlsx`), `0` mất số `0` đầu (`EX-11`). |
| **`TC-CODE-08`** | **Mã thuần số (`71` mã) & Ca biên `"0020"` vs `"20"`** | `Spare H1!Tổng!B2451 = "20"`, `THEKHO!Mã vật tư!B5 = "2563103750"`, cộng ca biên `"0020"` vs `"20"` | Giữ nguyên `TEXT`: `"20"`, `"2563103750"`, `"0020"` ≠ `"20"` | Cấm ép `INTEGER`/`float`: `0` sinh `.0` (`20.0`) hay ký hiệu khoa học (`2.5631E+09`); `"0020"` ≠ `"20"` luôn là `2` mã riêng biệt. |

---

## 3. ENGINE `PARSE ONCE – PROFILE FOREVER` & MA TRẬN THỰC THI `EX-01` – `EX-16`

### 3.1. Luồng Thực thi Engine `Parse Once – Profile Forever` (Tất định & Bảo toàn 100% Dòng)
1. **Bước 1 – Tiếp nhận & Băm `SHA-256` (`Parse Once`):** Khi gọi `/baselines/upload` hoặc `/imports/thekho`, Server tính `SHA-256` trên byte stream gốc. Nếu `workbook_profiles.sha256_hash` đã tồn tại và Profile còn hợp lệ, bỏ qua bước phân tích cấu trúc; chỉ staging theo `batch_id` nếu yêu cầu chạy đối soát mới.
2. **Bước 2 – Streaming OpenXML trực tiếp (Không qua Excel COM / Không đọc cache công thức lỗi thời):**
   - Đọc `xl/sharedStrings.xml` *(bỏ qua tag `<rPh>` nếu có, giữ nguyên `\n`, `\u00A0`, khoảng trắng)*.
   - Đọc trực tiếp từng `<row>` trong `<sheetData>` của `Tồn kho tháng 11` (`R5..LastRow`), **bỏ qua** dòng `R4`, **bỏ qua** phạm vi `<autoFilter>`, **bỏ qua** thuộc tính `hidden="1"`, **bỏ qua** cột trung gian `K`.
   - Ép kiểu đọc cột `B` là `STRING` thuần 100%, giữ nguyên số `0` đầu; phân biệt `<c t="e">` (`#N/A`, `#REF!`, `#VALUE!`) với giá trị số `0` thực hoặc ô rỗng.
   - Chạy **Preflight Check**: tự động tính `SUM(R5:LastRow)` trực tiếp và so sánh với `R4` (cảnh báo ngay nếu lệch như `+1.071` trên cột `F/R`), ghi nhận `<autoFilter>` thiếu dòng và `S1` bị ẩn lọc vào `import_batches.preflight_warnings_json`.
3. **Bước 3 – Kiểm định Bảo toàn Số dòng (Row Conservation Gate):**
   - Bắt buộc thỏa: $\text{Unassigned} + \text{UniqueRealCodes} + \text{DuplicateExtraRows} = \text{TotalSheetDataRows}$. Nếu $\text{dropped\_rows} \ne 0$, Engine **Rollback Transaction** và từ chối batch ngay lập tức (`HTTP 422`).
4. **Bước 4 – Đối chiếu Độc lập theo `normalized_code` & Phân luồng Cứng `HTMV1` / `HTMV2`:**
   - Dựng 2 đồ thị tra cứu hoàn toàn tách biệt: `(THEKHO!E → HTMV1)` và `(THEKHO!F → HTMV2)`.
   - Chạy lần lượt 16 bộ phát hiện `EX-01` – `EX-16` và sinh bảng **6 yếu tố cảnh báo** cho từng `reconciliation_items`.

### 3.2. Ma trận Thực thi Đủ `16` Quy tắc Ngoại lệ (`EX-01` – `EX-16`)

| Mã `EX` | Nhóm ngoại lệ | Điều kiện kích hoạt tự động trong Engine | Trạng thái đầu ra (`action_state` / `line_status`) | Quy tắc Bất biến & Chặn ghi đè (Guardrail) |
|---|---|---|---|---|
| **`EX-01`** | Trùng mã tại nguồn `THEKHO S2` | `count(thekho_staged_rows S2, normalized_code) >= 2` | `MULTI_ROW_HOLD` | Không cộng dồn/tự chọn 1 dòng; đánh dấu toàn bộ tổ hợp `(TK, Spare)` lệch vào `exception_codes` (`*_NEQ_*`), đẩy Admin queue. |
| **`EX-02`** | Trùng mã tại đích `Spare H1/H2` | `count(baseline_items active, normalized_code) >= 2` | `MULTI_ROW_HOLD` | Giữ trọn `List<source_row_index>`; chặn `batch-apply-stock` & `ORDER_CALC`; chỉ Admin dùng `MERGE_DUPLICATE_ROWS` mới được gộp. |
| **`EX-03`** | Tồn kho âm (`< 0`) tại nguồn | `qty_h1 < 0 \|\| qty_h2 < 0 \|\| any(sub_warehouses < 0)` | `NEGATIVE_STOCK_HOLD` | Khóa cứng không cho `APPROVE_STOCK_UPDATE` và không cho tính `SL cần đặt`; phát cảnh báo đỏ khẩn (vd `01-18-4255`). |
| **`EX-04`** | Nhãn header `R6` đảo ngược trên `Spare H2` | `workbook_role == 'SPARE_H2'` | Schema locked (`AB -> stock_managed`, `AC -> stock_cross_ref`) | Mapping theo `workbook_profiles` (`col index AB/AC`), bỏ qua text `'H1'` tại `AB6` và `'H2'` tại `AC6`. |
| **`EX-05`** | Thành phần `ES` chưa xác minh (`H1 + ES`) | `plant_code == 'HTMV1' && plants['HTMV1'].es_rule_status == 'HOLD_ES_PENDING'` | `HOLD_ES_PENDING` | Hiển thị đối chiếu `THEKHO!E` cạnh `Spare H1!AC`; API `batch-apply-stock` cho `HTMV1` bị từ chối `HTTP 409 ERR_ES_PENDING`. |
| **`EX-06`** | `VLOOKUP` cắt dải (`$4184/$5522`) & `IFERROR -> 0` | Engine bỏ qua cache `VLOOKUP` của Excel; gắn tag cảnh báo nếu `stock_old == 0 && stock_new > 0` | `APPROVAL_PENDING` *(riêng H2 đủ điều kiện Admin duyệt)* | Không tự động cập nhật trước khi Admin bấm Duyệt (`4a`); đính kèm cờ `H2_EXTLINK_ZERO` trong 6 yếu tố. |
| **`EX-07`** | Lỗi công thức & tĩnh (`#N/A, #REF!, #VALUE!`) | `<c t="e">` hoặc `<v>` là chuỗi lỗi Excel | `ERROR_SOURCE` (trên trường lỗi) | Tuyệt đối không ép lỗi về `0`; nếu lỗi tại `MIN` (`AB4296`) hoặc `Tồn` thì khóa tính `SL đặt`; lỗi ở cột tham khảo chỉ cảnh báo. |
| **`EX-08`** | Vùng `SUM R4` & `AutoFilter` sót dòng / S1 ẩn | Quét `<sheetData>` vượt `R4` & `<autoFilter>`; tính lại `SUM` | Ghi `preflight_warnings_json` | Đọc đủ `R5..R12340` (`+1.071` H2, `52` dòng ngoài `AutoFilter`); cảnh báo quản trị khi tải `THEKHO`. |
| **`EX-09`** | **Khoảng trắng đầu/cuối, `NBSP (\u00A0)` & `NORMALIZATION_COLLISION`** | (a) `EXACT_NORM_COLLISION`: `>=2` `raw_code` khác nhau quy về cùng 1 `normalized_code` (`"02-08-134"` vs `" 02-08-134"`); (b) `SUSPECT_VARIANT_COLLISION`: 2 `normalized_code` khác nhau trùng khóa phụ `alnum-only` (`05-18-430.1` vs `05-18-4301`) | `COLLISION_HOLD` (`tab=COLLISION`) + gắn `NORMALIZATION_COLLISION` | Giữ nguyên `raw_code`; **cấm tuyệt đối** tự loại `.`, `-`, `_`, `/` hay khoảng trắng nội bộ để ghép/cập nhật; khóa `409 ERR_NORMALIZATION_COLLISION` đến khi **`ADMIN`** xác minh. |
| **`EX-10`** | Mã chứa `\n` (Multiline) | `raw_code.Contains("\n") \|\| Contains("\r")` | Tag `EX-10` + `MULTILINE_RAW_CODE` | Bảo toàn `\n` trong DB & RFC 4180 CSV; tách mô tả thừa chỉ qua `EDIT_MASTER_DATA` của Admin. |
| **`EX-11`** | Mã số `0` đầu (`12.804`) & Thuần số (`71`) | Mọi ô cột `B` | Đọc/lưu/xuất dạng `TEXT` 100% | Cấm chuyển đổi `double`/`int` với `raw_code` & `normalized_code`; xuất `.xlsx` bắt buộc định dạng Cell Type `String (@)`. |
| **`EX-12`** | Dòng `"Mã mới..."`, `"Mẫ mới"`, dòng trống | Regex `(?i)(m[ãẫa]\s*m[ớo]i)` hoặc `trim(raw) == ""` | Lưu vào bảng `unassigned_rows` | Không cho ghép làm khóa tồn kho; phục vụ đối chiếu tên VT phát hiện trùng Nhóm `3a`. |
| **`EX-13`** | Mã mới từ `THEKHO` chưa có ở `Spare` (`1.924`/`1.473`) | `baseline_count == 0 && tk_qty > 0` | `NEW_GROUP_1 \| NEW_GROUP_2 \| NEW_GROUP_3` (`2 > 3 > 1`) | Nối cuối chỉ khi Admin duyệt `APPROVE_NEW_ITEM`; bắt buộc `min_qty = NULL, max_qty = NULL`; Nhóm `2/3` giữ chờ Admin rà soát. |
| **`EX-14`** | Thiếu ngưỡng `MIN` khi tính đặt hàng | `min_qty IS NULL` hoặc lỗi | `MISSING_MIN_WARN` / `NEW_ITEM_NO_MIN` | Cấm tự gán `MIN = 0`; tách khỏi danh sách `SL > 0` để Admin thiết lập `MIN/MAX` qua luồng riêng. |
| **`EX-15`** | Chênh lệch tồn kho `05-11 / 16-11 / 25-11` | `ABS(stock_new - stock_old) > 0.0001` | `APPROVAL_PENDING` *(H2)* / `HOLD_ES_PENDING` *(H1)* | Sinh đủ **6 yếu tố cảnh báo**: `(1) Mã VT + Dòng nguồn/đích, (2) Tên VT & ĐVT, (3) Giá trị cũ & Mốc cũ, (4) Giá trị mới & Mốc THEKHO, (5) Chênh lệch & Nguyên nhân RC1..RC5, (6) Khuyến nghị hành động`. |
| **`EX-16`** | Cột tồn chéo (`4b`), `MIN/MAX` & Danh mục `Tên/ĐVT` | Áp dụng toàn cục `DEC-21/4a/4b` & `DEC-23` | Immutable Guards ở DB/API | Cấm ghi đè `stock_cross_ref`, `min_qty`, `max_qty`, `item_name`, `unit` trong Sync/Apply tồn kho; sai khác tên chỉ ghi vào `correction_info_text`. |

---

## 4. KIẾN TRÚC ĐỒNG BỘ 3 MÁY CHỦ & CHẾ ĐỘ OFFLINE-FIRST (`DEC-08`, `DEC-10`, `DEC-11`)

> *Phân bổ chi tiết nơi lưu dữ liệu trên 5 thành phần độc lập, ma trận xử lý sự cố 3 kịch bản mất mạng, và so sánh `Mô hình L1` vs `Mô hình L2` xem Mục 1.1–1.3; phần dưới đây đặc tả chi tiết cơ chế giao dịch Transactional Outbox, Sequence Watermark, Conflict Resolution và Snapshot Rollback.*

### 4.1. Giao thức Đồng bộ Transactional Outbox, Idempotency & Conflict Resolution

```mermaid
sequenceDiagram
    participant Admin as Admin Client (HTMV1)
    participant L1 as LOCAL_HTMV1 (PG16)
    participant C as CENTRAL_HTMV2 (PG16 Hub)
    participant VPS as VPS Ubuntu 24.04 (Gateway)
    participant SUPA as Supabase (PG Core + Storage)
    Admin->>L1: POST /approvals/{id}/approve (HTMV1)
    L1->>L1: Begin TX -> Update + Audit 4 yếu tố + Insert sync_outbox(seq=105, idempotency_key=UUID) -> Commit
    Note over L1,C: Mất kết nối Mas-aio -> Outbox giữ an toàn tại LOCAL_HTMV1 (status=PENDING)
    L1->>C: (Khi có mạng) POST /sync/push {node_id: LOCAL_HTMV1, events:[...]}
    C->>C: Check sync_inbox(idempotency_key) -> Check row_version
    alt Không trùng phiên bản
        C->>C: Áp vào Mirror DB + Ghi sync_inbox + ACK(seq=105) + Ghi Outbox lên Cloud
        C-->>L1: 200 OK {acked:[105]}
        C->>VPS: HTTPS TLS Async Mirror/Backup
        VPS->>SUPA: Persist PG Mirror + Encrypted Snapshot Storage
    else Xung đột phiên bản / 2 Admin sửa khác giá trị
        C->>C: Insert sync_conflicts(status=OPEN) + Lock entity
        C-->>L1: 200 OK {conflicts:[conflict_id]} -> Đẩy hàng đợi Admin giải quyết thủ công
    end
```

1. **Chống mất & chống lặp sự kiện (`sync_outbox` / `sync_inbox`):** Mọi sự kiện Outbox mang `idempotency_key` duy nhất và `sequence_no` tăng đơn điệu theo node. Kết hợp `Push` định kỳ *(mỗi 15–30s khi Online)* và `Pull` từ watermark `last_pulled_seq`.
2. **Giải quyết xung đột (`sync_conflicts`):** Tuyệt đối **không dùng Last-Write-Wins (LWW)** cho dữ liệu tồn kho/danh mục. Khi phát hiện `CONCURRENT_ADMIN_EDIT` hoặc `OUTBOX_VERSION_MISMATCH`, sự kiện vào bảng `sync_conflicts`, khóa các cập nhật tiếp theo trên entity đó và chỉ `ADMIN` gọi `POST /api/v1/sync/conflicts/{conflict_id}/resolve` chọn `RESOLVED_LOCAL` / `RESOLVED_REMOTE` / `RESOLVED_MERGED` (có `audit_logs`).
3. **Backup & Rollback (`DEC-11`):**
   - Trước mỗi lần `batch-apply-stock`, `MERGE_DUPLICATE_ROWS` hoặc `APPROVE_NEW_ITEM`, hệ thống **bắt buộc tự động tạo bản ghi trong `snapshots`** (chụp toàn bộ `baseline_items` đang active của `plant_code`, kèm `sha256_checksum`).
   - Hỗ trợ `POST /api/v1/snapshots/{snapshot_id}/rollback` (`ADMIN` only) khôi phục trạng thái trước đó trong 1 Transaction + ghi nhận Audit Trail 4 yếu tố.
   - Đề xuất RPO/RTO chờ Owner chốt `DEC-11`: `RPO <= 15 phút` *(WAL/Outbox)*, backup full DB hằng ngày vào NAS nội bộ + bản sao mã hóa trên `Supabase` Storage nằm gọn trong ngân sách **`2–4 triệu VNĐ/năm`**.

---

## 5. ĐẶC TẢ ĐẦY ĐỦ API CONTRACT RESTFUL JSON (`/api/v1/...`)

- **Quy chuẩn chung:** Header bắt buộc (trừ `/auth/login`): `Authorization: Bearer <JWT>`, `X-Device-Fingerprint: <hash>`, `X-Plant-Scope: HTMV1|HTMV2|ALL`, `X-Idempotency-Key: <UUID>` (cho các endpoint mutation). Định dạng thời gian: ISO-8601 UTC (`2026-11-26T07:00:00Z`). Số lượng tồn/`MIN`/`MAX` trả chuỗi số chuẩn hoặc số thập phân chính xác (`NUMERIC`).

### 5.1. Ma trận Phân quyền RBAC (`DEC-21/4a`)

| Nhóm API / Hành động | `ADMIN` | `MANAGER` | `STAFF` | Phản hồi khi thiếu quyền |
|---|---|---|---|---|
| Xem dữ liệu tồn kho, đối chiếu, báo cáo, `Audit Logs`, trạng thái 3 node (`GET /sync/status`) & quy tắc làm tròn ĐVT (`GET /admin/uom-rounding-rules`) | Cho phép (toàn cục) | Cho phép (theo kho được gán) | Chỉ xem kho được gán (`HTMV1`/`HTMV2`) | `403 ERR_CROSS_PLANT_FORBIDDEN` |
| **Upload Baseline nền `Spare H1/H2`** (`POST /baselines/upload`) | **DUY NHẤT CHO PHÉP** | **BỊ CHẶN** *(không cấp `UPLOAD_BASELINE`)* | **BỊ CHẶN** | **`403 ERR_FORBIDDEN_ROLE`** |
| **Nạp `THẺ KHO TỔNG` đối chiếu READ-ONLY** (`POST /imports/thekho`), tính đặt hàng (`POST /orders/calculate`) & gửi đề xuất (`POST /approvals/proposals`) | Cho phép | Cho phép *(không tự ghi đè tồn kho)* | **BỊ CHẶN** | **`403 ERR_FORBIDDEN_ROLE`** |
| **Xuất báo cáo Excel** (`POST /orders/{run_id}/export-xlsx`) | Cho phép | Cho phép *(mặc định)* | **Mặc định BỊ CHẶN** *(chỉ mở khi Admin cấp quyền tường minh `EXPORT_ORDER_REPORT` theo `DEC-12`)* | **`403 ERR_FORBIDDEN_ROLE`** |
| **Điều phối đồng bộ thủ công** (`POST /sync/push`, `POST /sync/pull`) | **Cho phép** *(cùng `SYNC_SERVICE`)* | **BỊ CHẶN** *(chỉ xem `GET /sync/status`)* | **BỊ CHẶN** | **`403 ERR_FORBIDDEN_ADMIN_ONLY`** |
| **`5` quyền duyệt cốt lõi + Rollback + `admin/users` + `admin/devices` + `POST/PATCH admin/uom-rounding-rules` + `sync/conflicts/resolve`** | **DUY NHẤT CHO PHÉP** | **BỊ CHẶN** | **BỊ CHẶN** | **`403 ERR_FORBIDDEN_ADMIN_ONLY`** |

### 5.2. Đặc tả 7 Cụm API Chi tiết (`30` Endpoints chuẩn `/api/v1`)

#### Cụm 1: `Auth & RBAC` (`DEC-12` Ready)
1. **`POST /api/v1/auth/login`**
   - *Request:* `{"username": "manager_h2", "password": "***", "device_fingerprint": "SHA256-HW-002", "device_name": "PC-KHO-H2-01", "node_id": "LOCAL_HTMV2"}`
   - *Response (`200 OK`):* `{"access_token": "eyJ...", "expires_in": 28800, "user": {"user_id": "...", "username": "manager_h2", "role": "MANAGER", "home_plant_code": "HTMV2", "permissions": ["VIEW_ITEMS", "UPLOAD_THEKHO", "PROPOSE_NEW_ITEM", "CALCULATE_ORDER", "EXPORT_ORDER_REPORT"]}, "device_status": "APPROVED"}` *(Lưu ý: `MANAGER` không có `UPLOAD_BASELINE`; nếu thiết bị chưa duyệt trả `403 ERR_DEVICE_NOT_APPROVED`)*.
2. **`GET /api/v1/auth/me`** → Trả thông tin User, Role, Permissions, `home_plant_code`, `device_status`, `node_id` hiện tại.
3. **`GET / POST / PATCH /api/v1/admin/users`** *(`ADMIN` only – non-Admin `403`)* → Danh sách user, tạo user mới, gán `role` (`ADMIN|MANAGER|STAFF`), `home_plant_code`, khóa/mở tài khoản (`audit_logs` bắt buộc).
4. **`GET / POST / PATCH /api/v1/admin/devices`** *(`ADMIN` only – non-Admin `403`)* → Duyệt thiết bị PC/Laptop (`approval_status`: `APPROVED|REVOKED`), gán kho & thu hồi tức thì phiên đăng nhập.

#### Cụm 2: `Baseline Memory (Spare H1 / H2)`
1. **`POST /api/v1/baselines/upload`** *(**`ADMIN` ONLY** – `MANAGER`/`STAFF` bị chặn `HTTP 403 ERR_FORBIDDEN_ROLE`; multipart `file` + `plant_code=HTMV1|HTMV2` + `snapshot_date_label`)*
   - *Behavior:* Chạy `Parse Once`, băm `SHA-256`, tách `baseline_items` (`R6..7817` H1 / `R7..6597` H2) và `unassigned_rows` (`766` H1 / `2.651` H2), khóa schema `EX-04` trên `HTMV2`, kiểm tra bảo toàn 100% số dòng.
   - *Response (`201 Created`):* `{"batch_id": "...", "plant_code": "HTMV2", "sha256_hash": "F97988...", "version_tag": "HTMV2_v20261126_f9798838", "conservation": {"total_data_rows": 6591, "unique_codes": 3898, "dup_extra_rows": 42, "unassigned_rows": 2651, "dropped_rows": 0}}`
2. **`GET /api/v1/baselines/{plant_code}/active`** → Trả metadata Baseline đang active (`version_tag`, `sha256_hash`, `es_rule_status`, thống kê số dòng trùng/thiếu `MIN`/lỗi công thức).
3. **`GET /api/v1/baselines/{plant_code}/items`** *(Query: `q`, `only_duplicates`, `only_missing_min`, `page`, `page_size`)*
   - *Response (`200 OK` item schema):*
     ```json
     {
       "item_row_id": "uuid",
       "plant_code": "HTMV2",
       "source_row_index": 383,
       "raw_code": "01-18-1520",
       "normalized_code": "01-18-1520",
       "item_name": "...",
       "unit": "Cái",
       "stock_managed": "3.0000",
       "stock_cross_ref": "8.0000",
       "min_qty": "4.0000",
       "max_qty": "8.0000",
       "es_status": "N_A",
       "is_duplicate_code": false,
       "extra_cells_json": {"col_AB_r6_original_label": "H1", "col_AC_r6_original_label": "H2", "note": "..."}
     }
     ```
4. **`GET /api/v1/baselines/{plant_code}/unassigned`** → Trả `766` (H1) / `2.651` (H2) dòng `unassigned_rows` kèm `raw_code` nguyên văn `\n` (vd `Spare H2!B2589`).

#### Cụm 3: `THEKHO Import & Reconciliation (Parse Once + EX-01..EX-16)`
1. **`POST /api/v1/imports/thekho`** *(`ADMIN`/`MANAGER` – đối chiếu READ-ONLY không tự ghi đè tồn kho; `STAFF` trả `HTTP 403 ERR_FORBIDDEN_ROLE`, multipart `file`)* → Đọc trực tiếp `<sheetData>` `Tồn kho tháng 11` (`R5..LastRow`, bỏ `R4`, `AutoFilter`, cột `K`) và tham khảo `Mã vật tư`, kiểm tra `SHA-256`, chạy đối chiếu song song 2 luồng `HTMV1` & `HTMV2`, áp dụng đủ `EX-01..EX-16`.
   - *Response (`201 Created`):* `{"batch_id": "...", "sha256_hash": "5E25C9...", "total_s2_rows": 12336, "status": "RECONCILED"}`
2. **`GET /api/v1/imports/{batch_id}/preflight`** → Trả kết quả kiểm tra đầu vào: `sha256_hash`, `row_conservation`, cảnh báo `SUM R4` thiếu `18` dòng (`+1.071` H2), `AutoFilter A3:AS12288` thiếu `52` dòng (`29` `E>0 = 299`, `18` `F>0 = 1.071`), `S1` ẩn `24.782` dòng, tồn âm (`01-18-4255` `I8364=-1`), số lượng quy tắc `EX-01..EX-16` kích hoạt.
3. **`GET /api/v1/reconciliations/{batch_id}/summary`** → Thống kê tách riêng `HTMV1` & `HTMV2` theo đủ **9 tabs** (`DIFF`, `MULTI_ROW`, `NEGATIVE`, `COLLISION`, `NEW_GROUP_1`, `NEW_GROUP_2`, `NEW_GROUP_3`, `UNMATCHED`, `ES_PENDING`), số đếm `49/17/112/117`, số lượng `EXACT_NORM_COLLISION` / `SUSPECT_VARIANT_COLLISION` và tiến độ duyệt.
4. **`GET /api/v1/reconciliations/{batch_id}/items`** *(Query: `plant_code=HTMV1|HTMV2`, `tab=DIFF|MULTI_ROW|NEGATIVE|COLLISION|NEW_GROUP_1|NEW_GROUP_2|NEW_GROUP_3|UNMATCHED|ES_PENDING`, `ex_code`, `q`, `page`, `page_size`)*
   - *Response item schema (đủ **6 yếu tố cảnh báo**, `exception_codes` gồm `NORMALIZATION_COLLISION` nếu có, và `normalization_collision_type`):*
     ```json
     {
       "recon_id": "uuid",
       "plant_code": "HTMV2",
       "normalized_code": "01-01-2054",
       "tab_category": "DIFF",
       "normalization_collision_type": null,
       "exception_codes": ["EX-15"],
       "new_item_group": null,
       "action_state": "APPROVAL_PENDING",
       "diff_six_factors": {
         "factor_1_item_code_and_cells": {"code": "01-01-2054", "tk_cell": "Tồn kho tháng 11!B1342", "spare_cell": "Tổng!B932"},
         "factor_2_name_and_unit": {"spare_name": "...", "tk_name": "...", "unit_match": true},
         "factor_3_old_value_and_snapshot": {"value": "70.0000", "snapshot_date": "05-11-2026"},
         "factor_4_new_value_and_snapshot": {"value": "0.0000", "snapshot_date": "25-11-2026"},
         "factor_5_delta_and_root_cause": {"delta": "-70.0000", "root_cause": "RC2A_TIMELINE_H2_STALE_05_11_VS_16_25"},
         "factor_6_recommended_action": "ADMIN_APPROVE_STOCK_UPDATE"
       },
       "stock_old": "70.0000",
       "stock_new": "0.0000",
       "stock_delta": "-70.0000"
     }
     ```
   - *(Ví dụ item thuộc `tab=COLLISION`: `"normalization_collision_type": "EXACT_NORM_COLLISION" | "SUSPECT_VARIANT_COLLISION"`, `"exception_codes": ["EX-09", "NORMALIZATION_COLLISION"]`, `"action_state": "COLLISION_HOLD"`).*

#### Cụm 4: `Proposals & Admin Approval Queue (4a)`
1. **`POST /api/v1/approvals/proposals`** *(`MANAGER` hoặc `ADMIN` – `STAFF` trả `403`)*
   - *Request:* `{"batch_id": "...", "plant_code": "HTMV2", "items": [{"recon_id": "...", "request_type": "APPROVE_NEW_ITEM", "proposed_action": "APPEND_END_WITH_NULL_MIN_MAX", "manager_note": "Nhóm 1 sạch 01-01-004"}]}`
   - *Rule Guardrail:* Nếu đề xuất sửa `min_qty`/`max_qty` trong luồng đồng bộ hoặc đề xuất ghi `HTMV1` khi `HOLD_ES_PENDING` → từ chối ngay (`409 ERR_ES_PENDING` / `422 ERR_MIN_MAX_IMMUTABLE`).
2. **`GET /api/v1/approvals/queue`** *(Query: `plant_code`, `status=PENDING|APPROVED|REJECTED|APPLIED`, `request_type`)* → Danh sách hàng đợi Admin xem trước tác động trước/sau.
3. **`POST /api/v1/approvals/{request_id}/approve`** *(`ADMIN` ONLY – `MANAGER`/`STAFF` trả `403 ERR_FORBIDDEN_ADMIN_ONLY`)*
   - *Request:* `{"decision_note": "Đã đối chiếu thẻ kho 25-11, đồng ý cập nhật"}`
   - *Behavior:* Tự động tạo `snapshot` trước khi áp thay đổi (nếu áp dụng ngay), thực hiện hành động (`APPROVE_STOCK_UPDATE` cho `H2!AB`, hoặc `APPROVE_NEW_ITEM` nối cuối với `MIN/MAX=NULL`, hoặc `MERGE_DUPLICATE_ROWS`), ghi `audit_logs` đủ 4 yếu tố và phát sự kiện `sync_outbox`. Nếu `plant_code=HTMV1` và `request_type=APPROVE_STOCK_UPDATE` khi `es_rule_status=HOLD_ES_PENDING` → trả **`409 Conflict (ERR_ES_PENDING)`**.
4. **`POST /api/v1/approvals/{request_id}/reject`** *(`ADMIN` ONLY)* → Từ chối yêu cầu kèm lý do bắt buộc, giữ nguyên dữ liệu Baseline, ghi `audit_logs`.
5. **`POST /api/v1/approvals/batch-apply-stock`** *(`ADMIN` ONLY)*
   - *Request:* `{"batch_id": "...", "plant_code": "HTMV2", "recon_ids": ["uuid1", "uuid2"], "decision_note": "Duyệt đồng loạt sai khác H2"}`
   - *Guardrails:*
     - Nếu `plant_code == "HTMV1"` và `es_rule_status == "HOLD_ES_PENDING"` → trả ngay **`409 Conflict` (`ERR_ES_PENDING`)**, tuyệt đối không ghi `Spare H1!AC`.
     - Nếu bất kỳ `recon_id` nào đang ở trạng thái `MULTI_ROW_HOLD` (`409 ERR_MULTI_ROW_HOLD`), `NEGATIVE_STOCK_HOLD` (`409 ERR_NEGATIVE_STOCK`), hoặc `COLLISION_HOLD` (`409 ERR_NORMALIZATION_COLLISION`) → từ chối cập nhật dòng đó (trả rõ danh sách bị chặn).
     - Chỉ áp vào `baseline_items.stock_managed` của `HTMV2`, tự động tạo `snapshots`, ghi `audit_logs` 4 yếu tố và đẩy `sync_outbox`.

#### Cụm 5: `Audit Trail & Rollback (4 yếu tố)`
1. **`GET /api/v1/audit-logs`** *(Query: `plant_code`, `normalized_code`, `actor_user_id`, `approver_user_id`, `from`, `to`, `page`, `page_size`)* → Trả đủ 4 yếu tố bắt buộc: `before_data_json`, `after_data_json`, `actor_user`, `approver_user`, `created_at`.
2. **`GET /api/v1/snapshots/{plant_code}`** → Danh sách các điểm chụp an toàn trước Apply/Merge.
3. **`POST /api/v1/snapshots/{snapshot_id}/rollback`** *(`ADMIN` ONLY)* → Khôi phục `baseline_items` của `plant_code` về đúng bản chụp `snapshot_id`, ghi bản ghi Audit Trail mới (không xóa lịch sử Audit cũ), phát Outbox đồng bộ.

#### Cụm 6: `Order Calculation, UOM Rounding Rules & Excel Export`
1. **`POST /api/v1/orders/calculate`** *(`ADMIN`/`MANAGER`)*
   - *Request:* `{"plant_code": "HTMV2", "batch_id": "..."}` *(mặc định toàn hệ thống `ROUNDING_MODE = EXACT_DECIMAL`, chỉ áp làm tròn khi có bản ghi `status = 'APPROVED'` trong `uom_rounding_rules` khớp `ĐVT` + quy cách)*.
   - *Logic:* Nếu `plant_code == "HTMV1"` và `es_rule_status == "HOLD_ES_PENDING"` → chạy ở chế độ **Read-Only Preview (`HOLD_ES_PENDING`)**, không cho phép tính đơn đặt hàng tự động ghi vào `H1`. Với `HTMV2`: tính `raw_order_qty = MAX(0, MIN - Tồn mới)` (`NUMERIC(18,4)`) trên dòng đơn sạch (`action_state NOT IN ('MULTI_ROW_HOLD', 'NEGATIVE_STOCK_HOLD', 'COLLISION_HOLD') AND MIN IS NOT NULL`), sau đó tính `final_order_qty` (`= raw_order_qty` nếu `applied_rounding_rule_id = NULL`, đồng thời gán `rounding_rule_applied = "EXACT_DECIMAL"` hoặc chuỗi mô tả rule đã duyệt như `"CEILING (step=1)"` / `"ROUND_STEP (step=5)"`), phân loại rõ `ORDER_GT_0` (`58` mã theo dữ liệu T11), `OK_GE_MIN` (`94`), `MISSING_MIN_WARN` (`3.328`), `MULTI_ROW_HOLD` (`37`), `NEW_ITEM_NO_MIN` (`1.473`).
2. **`GET /api/v1/orders/{run_id}/lines`** *(Query: `line_status=ORDER_GT_0|MISSING_MIN_WARN|MULTI_ROW_HOLD|COLLISION_HOLD|HOLD_ES_PENDING|ALL`, `q`, `page`)* → Trả đầy đủ `raw_order_qty`, `final_order_qty`, `applied_rounding_rule_id` (`UUID|null`), và **`rounding_rule_applied`** (`"EXACT_DECIMAL"` mặc định khi `applied_rounding_rule_id = null` hoặc `"CEILING (step=1)"` / `"ROUND_STEP (step=5)"`; FE hiển thị nhãn `"Giữ nguyên thập phân"` khi `"EXACT_DECIMAL"`).
3. **`POST /api/v1/orders/{run_id}/export-xlsx`** *(`ADMIN`/`MANAGER` mặc định; **`STAFF`** mặc định bị chặn `HTTP 403 ERR_FORBIDDEN_ROLE`, chỉ được phép khi `ADMIN` cấp permission tường minh `EXPORT_ORDER_REPORT` trong cấu hình RBAC `DEC-12`)*
   - *Request & Quy cách ĐÃ CHỐT CỨNG từ Owner:* `{"filter_mode": "ORDER_GT_0_ONLY", "h2_export_standard": {"fix_inverted_r6_headers": true, "include_col5_correction_info": true, "immutable_source_file": true}}`
   - *Output:* Xuất file `.xlsx` mới **0 External Links** (`10` link ngoài tách bỏ hoàn toàn), cột `Mã VT` ép `TEXT (@)` giữ số `0` đầu & `\n`. **Riêng với Export `Spare H2` (tuyệt đối KHÔNG sửa file gốc `03_EXCEL_DATA/1. File vật tư lưu trữ/Spare H2.xlsx`):** BẮT BUỘC sửa nhãn tiêu đề trên file xuất mới **`AB6 = "H2"`**, **`AC6 = "H1"`** và bổ sung cột thứ 5 **`Thông tin cần sửa` (`AK`)** đồng bộ đủ 5 cột đỏ (`AG:AK`).
4. **`GET /api/v1/admin/uom-rounding-rules`** *(`ADMIN`/`MANAGER`/`STAFF` đều xem được)* → Danh sách quy tắc làm tròn theo `uom_code` & `spec_pattern` (`rounding_mode`: `'EXACT_DECIMAL'|'CEILING'|'ROUND_STEP'`, `step_size`, `status`: `'PENDING'|'APPROVED'|'DISABLED'`).
5. **`POST /api/v1/admin/uom-rounding-rules`** *(**`ADMIN` ONLY** – `MANAGER`/`STAFF` bị chặn `HTTP 403 ERR_FORBIDDEN_ADMIN_ONLY`)* → Tạo quy tắc làm tròn ĐVT/quy cách mới (`rounding_mode`: `'EXACT_DECIMAL'|'CEILING'|'ROUND_STEP'`, `status` khởi tạo `'PENDING'` hoặc `'APPROVED'`) kèm `audit_logs`.
6. **`PATCH /api/v1/admin/uom-rounding-rules/{rule_id}`** *(**`ADMIN` ONLY** – `MANAGER`/`STAFF` bị chặn `HTTP 403 ERR_FORBIDDEN_ADMIN_ONLY`)* → Cập nhật `rounding_mode` (`'EXACT_DECIMAL'|'CEILING'|'ROUND_STEP'`) hoặc chuyển `status` sang duyệt (`'APPROVED'`) / vô hiệu hóa (`'DISABLED'`) kèm `audit_logs`.

#### Cụm 7: `3-Server Sync & Health`
1. **`GET /api/v1/sync/status`** → Trả trạng thái tổng hợp 3 node LAN (`nodes`) và 2 thành phần cloud (`cloud_components`, `status`: `ONLINE | OFFLINE`) *(giữ nguyên tổng `30` API endpoints)*:
   ```json
   {
     "current_node_id": "LOCAL_HTMV2",
     "nodes": [
       {"node_id": "CENTRAL_HTMV2", "status": "ONLINE", "pending_outbox_count": 0, "last_sync_at": "2026-11-26T07:05:00Z"},
       {"node_id": "LOCAL_HTMV1", "status": "OFFLINE", "pending_outbox_count": 4, "last_sync_at": "2026-11-26T06:40:00Z"},
       {"node_id": "LOCAL_HTMV2", "status": "ONLINE", "pending_outbox_count": 0, "last_sync_at": "2026-11-26T07:05:00Z"}
     ],
     "cloud_components": [
       {"component_id": "VPS_GATEWAY", "role": "VPS_UBUNTU_24_04", "status": "ONLINE", "last_heartbeat_at": "2026-11-26T07:05:00Z"},
       {"component_id": "SUPABASE_PG", "role": "SUPABASE_CLOUD_MIRROR", "status": "ONLINE", "last_sync_at": "2026-11-26T07:04:55Z"}
     ],
     "open_conflicts_count": 0
   }
   ```
2. **`POST /api/v1/sync/push`** *(**`ADMIN` & `SYNC_SERVICE` ONLY** – `MANAGER`/`STAFF` bị chặn `HTTP 403 ERR_FORBIDDEN_ADMIN_ONLY`)* → Nhận batch sự kiện từ `sync_outbox` của node gửi, kiểm tra `sync_inbox(idempotency_key)` để đảm bảo idempotent, trả danh sách `acked_sequences` và `detected_conflicts`.
3. **`POST /api/v1/sync/pull`** *(**`ADMIN` & `SYNC_SERVICE` ONLY** – `MANAGER`/`STAFF` bị chặn `HTTP 403 ERR_FORBIDDEN_ADMIN_ONLY`)* → Kéo các bản ghi mới hơn `since_sequence_no` theo phạm vi node nhận (ví dụ `LOCAL_HTMV1` kéo `users`, `devices`, và bản sao `4b` của `HTMV2` từ `CENTRAL_HTMV2`).
4. **`GET / POST /api/v1/sync/conflicts/{conflict_id}/resolve`** *(`ADMIN` ONLY)* → Xem chi tiết xung đột & áp dụng quyết định `RESOLVED_LOCAL` / `RESOLVED_REMOTE` / `RESOLVED_MERGED`, tự động ghi `audit_logs` 4 yếu tố.

### 5.3. Bảng Mã lỗi Nghiệp vụ Chuẩn (`error_code`)

| `error_code` | HTTP Status | Điều kiện phát sinh & Hành vi API |
|---|---|---|
| `ERR_ES_PENDING` | `409 Conflict` | Thử gọi `batch-apply-stock`, `approve` cập nhật tồn kho hoặc xuất đặt hàng chốt số cho `HTMV1` khi `es_rule_status = HOLD_ES_PENDING`. |
| `ERR_MULTI_ROW_HOLD` | `409 Conflict` | Thử cập nhật tồn kho hoặc tính `SL đặt` trực tiếp trên mã `MULTI_ROW` (`2` TK S2, `20` H1, `40` H2) khi Admin chưa gộp/xử lý. |
| `ERR_NEGATIVE_STOCK` | `409 Conflict` | Phát hiện tồn nguồn hoặc tồn kho con `< 0` (`01-18-4255` `Kho E9 = -1`), chặn mọi cập nhật & tính đặt hàng. |
| `ERR_NORMALIZATION_COLLISION` | `409 Conflict` | Phát hiện `EXACT_NORM_COLLISION` (`>=2` `raw_code` trùng `normalized_code`) hoặc `SUSPECT_VARIANT_COLLISION` (`alnum-only` trùng như `05-18-430.1` vs `05-18-4301`), khóa `COLLISION_HOLD` chờ `ADMIN` xác minh. |
| `ERR_MIN_MAX_IMMUTABLE` | `422 Unprocessable` | Payload đồng bộ/đề xuất mã mới cố tình ghi đè `MIN`/`MAX` hoặc điền `MIN`/`MAX` khác `NULL` cho mã mới chưa duyệt. |
| `ERR_MISSING_MIN` | `422 / WARN` | Tính `SL cần đặt` khi `MIN` trống/lỗi (`88` mã H1, `3.328` dòng H2); tách vào `MISSING_MIN_WARN`, cấm ép `MIN = 0`. |
| `ERR_CROSS_PLANT_FORBIDDEN` | `403 Forbidden` | User của `HTMV1` gọi thao tác ghi sang `HTMV2` (hoặc cố sửa cột tồn chéo `4b` `Spare H1!AD` / `Spare H2!AC`). |
| `ERR_FORBIDDEN_ADMIN_ONLY` | `403 Forbidden` | `MANAGER` hoặc `STAFF` gọi bất kỳ API thuộc 5 quyền `ADMIN`, `rollback`, `admin/users`, `admin/devices`, `sync/conflicts/resolve`. |
| `ERR_DEVICE_NOT_APPROVED` | `403 Forbidden` | Thiết bị PC/Laptop có `approval_status = PENDING` hoặc `REVOKED` (`DEC-12`). |
| `ERR_SYNC_CONFLICT` | `409 Conflict` | Dữ liệu thay đổi xung đột phiên bản sau khi nối lại `Mas-aio`; chuyển ngay vào `sync_conflicts` chờ `ADMIN`. |
| `ERR_ROW_CONSERVATION_FAILED` | `422 Unprocessable` | Parser phát hiện tổng dòng đầu ra $\ne$ tổng `<row>` thực tế trong XML (`dropped_rows > 0`), rollback batch ngay. |

---

## 6. ĐIỂM ĐÃ CHỐT TRONG `v1.2–v1.3` & DANH SÁCH ĐIỂM MỞ TRÌNH OWNER DUYỆT (`PENDING`)

### 6.1. Các Quy tắc Kỹ thuật Đã được Owner Chốt Cứng trong `v1.2`
1. **Quy chuẩn `normalized_code` & `NORMALIZATION_COLLISION`:** Tuyệt đối giữ nguyên ký tự phân biệt mã (`.`, `-`, `_`, `/`, space nội bộ, chữ hoa/thường, dấu tiếng Việt); mọi `EXACT_NORM_COLLISION` và `SUSPECT_VARIANT_COLLISION` đưa vào `tab=COLLISION` (`COLLISION_HOLD`, `409 ERR_NORMALIZATION_COLLISION`) chờ **`ADMIN`**.
2. **`SL cần đặt` giữ nguyên Thập phân (`EXACT_DECIMAL`):** Mặc định toàn hệ thống không ép `CEILING` toàn cục; tách `raw_order_qty` vs `final_order_qty` trên `order_report_lines`, chỉ làm tròn khi có bản ghi `APPROVED` trong `uom_rounding_rules` khớp `ĐVT` + quy cách.
3. **Quy cách Export `Spare H2` ĐÃ CHỐT:** File `.xlsx` xuất mới bắt buộc sửa `AB6="H2"`, `AC6="H1"` và thêm cột đỏ thứ 5 `Thông tin cần sửa` (`AK`), đồng thời **không sửa file gốc `Spare H2.xlsx` tại `03_EXCEL_DATA/`**.

### 6.2. Các Điểm Chốt Hạ tầng & Nghiệp vụ Còn Mở (`PENDING` Trình Owner Quyết định)

| # | Hạng mục cần Owner chốt | Liên kết `DEC` / `REQ` | Phương án trình Owner quyết định *(giữ `PENDING`)* | Tác động nếu chưa chốt |
|---|---|---|---|---|
| **1** | **Nguồn dữ liệu & Công thức thành phần `ES` của `HTMV1`** | `REQ-EXL-PEND-12`, `DEC-23`, `EX-05` | Chờ Owner / HTMV1 (`STK-03`) cung cấp nguồn số lượng kho `ES` và xác nhận công thức cộng `THEKHO!E + ES` để mở khóa `Spare H1!AC`. | Khóa cứng `HOLD_ES_PENDING` (`409 ERR_ES_PENDING`) đối với cập nhật tự động tồn `HTMV1`. |
| **2** | **Chọn Backend Runtime (`R1`/`R2`/`R3`) & Mô hình liên kết `L1`/`L2`** | `DEC-08`, `DEC-09`, `DEC-10` | Trình Owner chọn Runtime (khuyến nghị **`Option R1: .NET 8 Linux` [`9,52/10`]** vs `R3: Python FastAPI` [`8,22/10`] vs `R2: Node.js TS` [`7,57/10`]) và mô hình liên kết (**`Mô hình L1`** vs `L2`), kèm thông số phần cứng từ `IT` (`STK-01`) & SLA `Mas-aio` (`STK-02`) — **giữ trạng thái trình Owner chốt tại `DEC-09`, chưa tự chốt**. | Chưa ảnh hưởng thiết kế `18` bảng SQL & `30` APIs; bắt buộc chốt trước khi lập trình Web Demo & cài đặt. |
| **3** | **Thời hạn lưu Audit/Snapshots, RPO/RTO & Quy trình duyệt PC/Laptop** | `DEC-11`, `DEC-12`, `ADM-03`, `ADM-04` | Đề xuất tối thiểu `3–5` năm Audit/Snapshot trên `VPS Supabase` / NAS + Cloud mã hóa trong khung `2–4 triệu VNĐ/năm`, `RPO <= 15 phút`, duyệt thiết bị 1 lần theo Hardware Fingerprint + Admin phê duyệt. | Cần Admin xác nhận danh sách user, quyền `EXPORT_ORDER_REPORT` cho `STAFF` (nếu có) & thiết bị thực tế trước UAT P5. |

---

## 7. CHANGE LOG (`v1.0 → v1.3.1`)

| Phiên bản | Ngày | Nội dung thay đổi |
|---|---|---|
| `v1.0` | 2026-11-26 | Khởi tạo thiết kế Phase 1 (`17` bảng, `27` endpoints, `EX-01..16`, `HOLD_ES_PENDING`, đồng bộ 3 máy chủ). |
| `v1.1` | 2026-11-26 | Vá QC Vòng 1 (`BUG-P1-001` khóa đồng bộ RBAC BE↔FE, `BUG-P1-002` sửa `01-01-2054` = `RC2A`, `BUG-P1-003` sửa `normalized_code` giữ space nội bộ). |
| **`v1.2`** | **2026-11-26** | **Cập nhật 4 yêu cầu Owner trước khi lập trình:** (1) Khóa nguyên tắc `normalized_code` + cơ chế `HOLD` `NORMALIZATION_COLLISION` (`EXACT_NORM_COLLISION` / `SUSPECT_VARIANT_COLLISION`, `tab=COLLISION`, `409 ERR_NORMALIZATION_COLLISION`); (2) Chuyển môi trường sang **Ubuntu 24.04 LTS**, đối chiếu tường minh **`VPS Ubuntu 24.04 + Supabase`** với **`PostgreSQL 16` trên 3 máy chủ nội bộ** và trình bảng chọn Runtime/Liên kết cho `DEC-09`; (3) Chốt `SL cần đặt = EXACT_DECIMAL`, bổ sung bảng **`uom_rounding_rules`** (`18` bảng) + tách `raw_order_qty`/`final_order_qty` trong `order_report_lines` + thêm **3 endpoints** quản trị ĐVT (`30` endpoints); (4) Khóa cứng Export `Spare H2` sửa `AB6="H2"`, `AC6="H1"` & thêm cột đỏ thứ 5 `AK` *(bỏ các câu hỏi đã chốt khỏi mục điểm mở)*. |
| **`v1.2.1`** | **2026-11-26** | **Vá đồng bộ QC `v1.2` (`P1-DESIGN-BE-V1.2-FIX1` – `BUG-P1-004` & `BUG-P1-005`):** Bổ sung tường minh `rounding_rule_applied` (`"EXACT_DECIMAL"` mặc định hoặc chuỗi mô tả rule đã duyệt) trong bảng #15 `order_report_lines` & `GET /api/v1/orders/{run_id}/lines`; khóa đủ enum `rounding_mode` (`'EXACT_DECIMAL'\|'CEILING'\|'ROUND_STEP'`) & `status` (`'PENDING'\|'APPROVED'\|'DISABLED'`) trong bảng #18 `uom_rounding_rules` & `GET/POST/PATCH /api/v1/admin/uom-rounding-rules*`. |
| **`v1.3`** | **2026-11-26** | **Hoàn thiện 3 nội dung sâu trước QC & Owner duyệt mở code (`P1-DESIGN-BE-V1.3`):** (1) Xóa bỏ hoàn toàn mọi `UNIQUE` trên `normalized_code` trong cả `18` bảng (sửa `reconciliation_items` thành non-unique Index), khẳng định `raw_code` bất biến & `normalized_code` chỉ để tìm/phát hiện xung đột, bổ sung đủ `TC-CODE-01` – `TC-CODE-08`; (2) Vẽ lại sơ đồ **5 thành phần độc lập** (`VPS Ubuntu 24.04`, `Supabase`, `CENTRAL_HTMV2`, `LOCAL_HTMV1`, `LOCAL_HTMV2`), làm rõ 3 bảng/mục (*Dữ liệu nằm ở đâu?*, *Máy nào xử lý khi mất mạng?* với 3 kịch bản, *Luồng Push/Pull gửi nhận*) & bảng so sánh `L1` vs `L2` theo đủ 3 trục; (3) Đánh giá định lượng `R1/R2/R3` trên **6 tiêu chí chung** và đề xuất 1 phương án khuyến nghị (`Option R1: .NET 8 Linux`, `9,52/10`) trình Owner quyết định tại `DEC-09` *(chưa tự chốt)*. |
| **`v1.3.1`** | **2026-11-26** | **Vá đồng bộ QC `v1.3` (`P1-DESIGN-BE-V1.3-FIX1` – `BUG-P1-007`, `BUG-P1-008`, `BUG-P1-009`):** (1) Chuẩn hóa 100% địa chỉ ô & văn bản nguyên văn OpenXML trong bảng `TC-CODE-01` – `TC-CODE-08` khớp BE ↔ FE (`THEKHO!Tồn kho tháng 11!B3638`, `Spare H1!Tổng!B7430/B7577/B1339,B1348/B6613/B1127/B1128/B157/B6/B2451`, `Spare H2!Tổng!B2589/B7`, `THEKHO!Tồn kho tháng 11!B8117/B6317/B6323`, `THEKHO!Mã vật tư!B6/B5`, bổ sung ca kiểm thử `_`, `/` và `"0020"` vs `"20"`); (2) Bổ sung mảng `"cloud_components"` (`VPS_GATEWAY` & `SUPABASE_PG`, `status`: `ONLINE \| OFFLINE`) vào payload JSON `GET /api/v1/sync/status` (giữ nguyên `nodes` và tổng `30` endpoints); (3) Cập nhật tiêu đề Mục 6 thành `v1.2–v1.3`. |
