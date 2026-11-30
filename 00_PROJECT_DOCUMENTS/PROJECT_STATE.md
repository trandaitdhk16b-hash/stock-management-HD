# TRẠNG THÁI DỰ ÁN WMS – HTMV1 & HTMV2 (`PROJECT_STATE`)

- **Mã tài liệu:** `WMS-GOV-STATE-001` | **Tầng ngữ cảnh:** `L0 – Hot State (Luôn nạp đầu phiên)`
- **Phiên bản:** `v1.4 (Cập nhật 2026-11-30 – Hoàn tất Web Demo P1, 174/174 tests PASS, đẩy GitHub stock-management-HD & triển khai Cloud UAT 24/7 trên Render + Supabase)` | **Cập nhật:** `2026-11-30`
- **Giai đoạn hiện tại:** `P0 ACCEPTED` & `P1-DESIGN APPROVED (v1.3.1)` → **`P1-DEMO – ĐANG UAT CLOUD 24/7 (Render + Supabase)`**
- **Workspace xác minh:** `E:\0000. PHẦN MỀM KHO\1. WMS_PROJECT`
- **GitHub Remote chính thức:** `https://github.com/trandaitdhk16b-hash/stock-management-HD` (`master`)
- **Môi trường vận hành chuẩn (2 môi trường sạch, tách biệt 100%):**
  1. **Cloud 24/7 UAT (Render Docker + Supabase PostgreSQL 17.12 IPv4 Session Pooler):** `https://stock-management-hd.onrender.com` (`LIVE / HEALTHY`, `14,434` vật tư, `9,844` hồ sơ Spare H1/H2, `6` phân xưởng `BS/PS/ASS/QC/ME/ES`, `2,581` dòng PO dưới Min).
  2. **Local Main (Phát triển & Kho gốc nội bộ):** `http://localhost:5000` → `wms_demo_db` (PostgreSQL 16 local, cách ly tuyệt đối, không mở ra Internet).
- **Báo cáo đồng bộ hiện trạng mới nhất:** `00_PROJECT_DOCUMENTS/BAO_CAO_THAY_DOI_VA_VAN_HANH_WMS_20261130.txt`
- **Giao thức điều hành hiệu lực:** `00_PROJECT_DOCUMENTS/AI_COLLABORATION_PROTOCOL.md` (`v0.2 – APPROVED WITH CONDITIONS`, `DEC-20`)

---

## 1. RÀNG BUỘC CỨNG HIỆN HÀNH (BẮT BUỘC BOSS & 3 WORKER TUÂN THỦ)

- **Phạm vi lập trình được mở khóa (`DEC-24`):** Chỉ xây dựng **Web Demo Phase 1 chạy trên PC** với Database Demo & dữ liệu thử nghiệm riêng (`Mô hình L1` + `Runtime R1 – .NET 8` + Frontend Responsive). **CẤM** kết nối/ghi DB sản xuất, **CẤM** sửa 3 file Excel gốc, **CẤM** triển khai sản xuất, **CẤM** tự ý cài phần mềm ngoài phạm vi duyệt, **CẤM** Git Commit đợt 3 khi chưa có phê duyệt riêng.
- **Kiến trúc bắt buộc:** **1 Central Server HTMV2 + 1 Local Server HTMV1 + 1 Local Server HTMV2**.
- **Quyết định `DEC-02` (`APPROVED / RESOLVED`):** Xây mới phần mềm WMS hoàn toàn; không có phần mềm/Source Code/DB cũ; **dừng tìm kiếm code/DB cũ**, chuyển trọng tâm sang **3 file Excel hiện tại** (`HTMV1`, `HTMV2`, `Thẻ kho`).
- **Bảo vệ Excel gốc & `Parse Once – Profile Forever` (`P0-T05 = ACCEPTED`):** Tuyệt đối không sửa 3 file Excel gốc tại `03_EXCEL_DATA/`, không commit lên Git, không nạp toàn bộ file Excel vào Context.
- **Ràng buộc nghiệp vụ lõi Excel đã chốt (`DEC-21` + `DEC-23` / `WMS-REQ-EXL-001 v1.2`):** Tra cứu độc lập theo `Mã VT` trên từng Workbook (không áp số dòng); phân luồng cứng `THEKHO!E → Spare H1!AC (TỒN KHO H1 + ES – giữ HOLD_ES_PENDING)`, `THEKHO!F → Spare H2!AB (TỒN KHO H2, bỏ qua nhãn đảo AB6="H1")`; giữ nguyên 2 cột tồn chéo `Spare H1!AD (H2)` & `Spare H2!AC (H1)` chỉ tham khảo (`4b`); bất biến `MIN/MAX`; giữ `List<RowNumber>` & `MULTI_ROW_HOLD` cho mã trùng; áp dụng đủ **16 quy tắc ngoại lệ `EX-01` – `EX-16`**; **chỉ Admin duyệt 5 quyền cốt lõi (Manager đề xuất → Admin duyệt `4a`)**; Audit Trail 4 yếu tố; tự tính `SL cần đặt = MAX(0, MIN - Tồn mới)` & xuất báo cáo Excel 8 nhóm cột / 5 cột đỏ.
- **Điều kiện vận hành Protocol `v0.2` (`DEC-20`):** Hệ thống 4 cuộc hội thoại cấp Project (`PA1`, đã `PASS` 5/5) + 3 Custom Subagents; `TESTER – WMS` đảm nhiệm đủ 7 nhóm kiểm thử chất lượng sản phẩm ở **Mode A (Read-Only mặc định)** kèm hậu kiểm `git status --ignored` & `git diff --stat`; Mode B chỉ dùng khi có phê duyệt rõ ràng kèm hậu kiểm toàn bộ Workspace.
- **Khóa nguyên tắc chuyển sang P6 (chuỗi 5 bước bắt buộc):**
  > **`Web Demo → Người dùng kiểm thử → Người dùng nghiệm thu → Người dùng ra lệnh rõ ràng → P6 đóng gói và cài đặt.`**

---

## 2. TỔNG QUAN TIẾN ĐỘ CÁC GIAI ĐOẠN P0–P6

| Giai đoạn | Tên giai đoạn | Trạng thái | Điều kiện mở khóa bắt buộc |
|---|---|---|---|
| **P0** | Khảo sát & chuẩn hóa kiến trúc | `ACCEPTED (Excel Core)` | Đã đóng **`INC-P0-001 = RESOLVED`**, nghiệm thu **`P0-T01`..`T05`**, **`P0-ROWTRACE-FULL`**, **`P0-DEEP-AUDIT-4ITEMS`** (`EX-01..EX-16`) & **`WMS-REQ-EXL-001 v1.2`** theo **`DEC-23`** *(còn khảo sát hạ tầng 5 đầu mối `DEC-08..12` & nguồn `ES` giữ `PENDING`)* |
| **P1** | Đồng bộ Excel, QC & báo cáo vật tư | **`WEB DEMO G1 IN PROGRESS (DESIGN v1.3.1 APPROVED DEC-24)`** | **Đã phê duyệt Thiết kế `v1.3.1` & chốt `L1 + R1 (.NET 8)` theo `DEC-09`/`DEC-24`**; đang hoàn tất Giai đoạn 1 chuẩn bị môi trường Demo trên PC |
| **P2** | Quản lý dữ liệu kho cốt lõi | `NOT STARTED` | P1 đạt `ACCEPTED` |
| **P3** | Nghiệp vụ vận hành kho | `NOT STARTED` | P2 đạt `ACCEPTED` + duyệt quy tắc chi tiết nghiệp vụ kho |
| **P4** | Quản trị, báo cáo & kiểm soát | `NOT STARTED` | P3 đạt `ACCEPTED` |
| **P5** | Kiểm thử tổng thể & nghiệm thu bản Web Demo | `NOT STARTED` | P4 đạt `ACCEPTED` → Chạy **Web Demo → Người dùng kiểm thử → Người dùng nghiệm thu** |
| **P6** | Đóng gói phần mềm & cài đặt tại các máy | `NOT STARTED` | **Khóa cứng:** Chỉ mở sau chuỗi `Web Demo → Người dùng kiểm thử → Người dùng nghiệm thu → Người dùng ra lệnh rõ ràng` |

---

## 3. BẢNG THEO DÕI NHIỆM VỤ P0 & BÀN GIAO (TASK TRACKER)

> Áp dụng khung **8 trường chuẩn + Allowed Files** theo `AI_COLLABORATION_PROTOCOL.md` (`v0.2`) và `P0_SURVEY_QUESTIONNAIRE.md` (`v1.0`).

| Task ID | Nhiệm vụ | Owner | Receiver | Output chính | Status | Ghi chú / Điều kiện kích hoạt |
|---|---|---|---|---|---|---|
| **P0-T01** | Đánh giá khởi tạo P0 & đọc 4 sheet Roadmap | Antigravity Boss | Owner | `P0_INITIAL_ASSESSMENT.md` (`v0.1`) | `ACCEPTED` | Đã duyệt theo `DEC-01` |
| **P0-T02** | Đổi tên Roadmap, `git init`, `.gitignore`, cấu hình Git local & Baseline Commit (`DEC-06`, `DEC-17`) | Antigravity Boss | Owner | `WMS_MASTER_ROADMAP.xlsx`, `.git/`, `.gitignore`, Baseline Commit | `PASS` | Đã hoàn tất theo `DEC-06` & `DEC-17` (chỉ commit `.gitignore`, 5 file `.md` & Session Checkpoint; không gồm Excel/backup/bí mật) |
| **P0-T03** | Hoàn thiện & duyệt bộ tài liệu quản trị (`v1.0`) + Protocol (`v0.2`) + Session Checkpoint #1 | Antigravity Boss | Owner | `PROJECT_STATE.md`, `DECISION_LOG.md`, `P0_SURVEY_QUESTIONNAIRE.md` (`v1.0`), `AI_COLLABORATION_PROTOCOL.md` (`v0.2`), `SESSION_CHECKPOINT_20261125_01.md` | `ACCEPTED` | Đã duyệt theo `DEC-18` & `DEC-20` |
| **P0-T04** | Khảo sát & phân tích chuyên sâu **3 file Excel hiện tại** + truy vết toàn bộ `14.537` mã (`P0-ROWTRACE-FULL`) + kiểm toán 4 mục & `EX-01..EX-16` (`P0-DEEP-AUDIT-4ITEMS`) | **BACK-END + FRONT-END + TESTER (Mode A)** *(BOSS điều phối)* | BOSS → Owner | `WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.2`), `P0_ROWTRACE_FULL_ANALYSIS_BE.md`, `P0_DEEP_AUDIT_4ITEMS_BE.md`, `05_QC_REPORTS/P0_*_QC_REPORT.md` | **`ACCEPTED`** | Đã đóng **`INC-P0-001 = RESOLVED`** và nghiệm thu theo **`DEC-23`** (`2026-11-26`); giữ cứng `HOLD_ES_PENDING` cho `Spare H1!AC` |
| **P1-DESIGN** | Thiết kế Kiến trúc Kỹ thuật `Phase 1` (`18` bảng – `0` `UNIQUE` trên `normalized_code`, `TC-CODE-01..08`, kiến trúc `5` thành phần + `L1 vs L2`, đánh giá `R1/R2/R3`, `30` APIs, `7` màn hình / `9` tabs) | **BACK-END + FRONT-END** → **TESTER (Mode A)** | BOSS → Owner | `00_PROJECT_DOCUMENTS/P1_DESIGN_BACKEND_DB_API_SYNC.md` (`v1.3.1`), `00_PROJECT_DOCUMENTS/P1_DESIGN_FRONTEND_UI_UX.md` (`v1.3.1`), `05_QC_REPORTS/P1_DESIGN_QC_REPORT.md` | **`APPROVED (DEC-24)`** | Đã được Owner phê duyệt chính thức ngày `2026-11-26` (`DEC-24`); khóa `L1` & `R1 – .NET 8` |
| **P1-DEMO-G1** | **Web Demo Phase 1 – Giai đoạn 1: Chuẩn bị môi trường Demo** (kiểm tra Workspace, Runtime, kế hoạch 5 giai đoạn, danh sách thiếu sót & hồ sơ đề xuất Git Commit đợt 3) | **BOSS + BACK-END + FRONT-END** → **TESTER (Mode A)** | BOSS → Owner | `00_PROJECT_DOCUMENTS/P1_WEB_DEMO_IMPLEMENTATION_PLAN.md` (`v1.1`), `05_QC_REPORTS/P1_DEMO_STAGE1_QC_REPORT.md` | **`OWNER_APPROVAL`** | Đạt `QC PASS` (`BUG-DEMO-G1-001/002` CLOSED); chờ Owner phê duyệt cài Runtime thiếu (`.NET 8 SDK`, `PostgreSQL 16` / `Supabase Demo`, `Node.js 20 LTS`) & quyết định Git Commit #3 trước khi mở Giai đoạn 2 |
| **P0-T05** | Tiếp nhận, băm `SHA-256`, versioning & chạy `Parse Once – Profile Forever` 7 thành phần cho 3 file Excel mẫu (`DEC-03`) | Antigravity Boss + **BACK-END** | BOSS → **TESTER (Mode A)** → Owner | 3 file gốc bất biến tại `03_EXCEL_DATA/` + 21 tệp tại `06_CHECKPOINTS/EXCEL_PROFILE_20261125/` + 3 báo cáo `05_QC_REPORTS/EXTRACTION_INTEGRITY_*.md` | `ACCEPTED` | Đạt `PASS` 3/3 Workbook (0 lỗi mở) và đã được Owner nghiệm thu **`ACCEPTED`** theo `DEC-21` (không chạy lại) |
| **P0-T06** | Khảo sát hạ tầng 3 máy chủ, mạng `Mas-aio`, cô lập mạng, đồng bộ offline/xung đột, Backup/RPO/RTO & đặc tả nghiệp vụ lõi P1 | **Worker 1 (Back-End)** | Boss → **Worker 2** & **Worker 3** | `P0_ARCHITECTURE_AND_INFRA.md`, phần lõi `P0_EXCEL_AND_BUSINESS_RULES.md` | `NOT STARTED` | **`PENDING` câu trả lời khảo sát 5 đầu mối (`DEC-04`) & kết quả `P0-T05`** |
| **P0-T07** | Khảo sát thiết bị PC/Laptop, UX màn hình P1 (Preview/duyệt gộp), trạng thái Offline/Sync & mẫu báo cáo P1 HTMV1/HTMV2 (`DEC-05`) | **Worker 2 (Front-End)** | Boss → **Worker 1** & **Worker 3** | `P0_UX_AND_CLIENT_SURVEY.md` & mẫu báo cáo P1 | `NOT STARTED` | **`PENDING` mẫu báo cáo 2 nhà máy, dữ liệu thiết bị IT & kết quả `P0-T04`/`P0-T06`** |
| **P0-T08** | Thẩm định độc lập rủi ro P0, kiểm chứng `Extraction Integrity`, kịch bản biên Excel & khung kiểm thử P1–P6 | **Worker 3 (Tester – Mode A)** | Boss *(ghi `05_QC_REPORTS/`)* → Owner | `MASTER_TEST_STRATEGY.md`, `05_QC_REPORTS/P0_QC_AUDIT.md` | `NOT STARTED` | Chạy **Tuần tự sau** khi có phiên bản cố định của `P0-T04`..`P0-T07` |
| **P0-T09** | Tổng hợp hồ sơ nghiệm thu P0 & lập `MASTER_IMPLEMENTATION_PLAN.md` | Antigravity Boss | Owner | Hồ sơ nghiệm thu P0 + Plan tổng thể | `NOT STARTED` | `PENDING` đóng `DEC-08`..`DEC-16` & `P0-T08 = PASS` |

---

## 4. BẢN ĐỒ NGỮ CẢNH 4 TẦNG (`L0–L3`), EXCEL & CHECKPOINT

- **L0 (Hot State – luôn nạp đầu phiên):** `00_PROJECT_DOCUMENTS/PROJECT_STATE.md` (`v1.3`)
- **L1 (Frozen Specs – nạp theo vai trò):** `DECISION_LOG.md` (`v1.3` – gồm `DEC-09`, `DEC-23`, `DEC-24`), `WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.2 – APPROVED theo DEC-23`), `P1_DESIGN_BACKEND_DB_API_SYNC.md` (`v1.3.1 – APPROVED theo DEC-24`), `P1_DESIGN_FRONTEND_UI_UX.md` (`v1.3.1 – APPROVED theo DEC-24`), `AI_COLLABORATION_PROTOCOL.md` (`v0.2 – APPROVED WITH CONDITIONS`)
- **L2 (Tài liệu giai đoạn – nạp theo mục):** `P1_WEB_DEMO_IMPLEMENTATION_PLAN.md` (`v1.1`), `P0_SURVEY_QUESTIONNAIRE.md` (`v1.1`), `06_CHECKPOINTS/P0_ROWTRACE_FULL_20261126/P0_ROWTRACE_FULL_ANALYSIS_BE.md`, `06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/P0_DEEP_AUDIT_4ITEMS_BE.md`
- **L3 (Dữ liệu thô – CẤM nạp trực tiếp):** `WMS_MASTER_ROADMAP.xlsx`, `03_EXCEL_DATA/1. File vật tư lưu trữ/*` *(đã băm SHA-256 & bất biến 100%, bị `.gitignore:11` chặn)*, `04_BACKUP/*`
- **Trạng thái Git, 4 Agent & Checkpoint:**
  - GitHub chính thức (`origin/master`): `https://github.com/trandaitdhk16b-hash/stock-management-HD` (lịch sử commit sạch: `c9eb92a` → `8e20cf5` → `141f717` → `c3a3734` → đồng bộ hiện tại; 0 file Excel/dump/secret).
  - Bộ kiểm thử tự động: `174 / 174` xUnit PASS (`.NET 8` Release build); QA tổng thể độc lập đang chờ lệnh Owner sau vòng UAT trên Cloud.
  - Hệ thống 4 cuộc hội thoại cấp Project (`PA1`, đã `PASS` 5/5): `BOSS – WMS` (`5750d341...`), `FRONT-END – WMS` (`3ae3fad6...`), `BACK-END – WMS` (`edea3d66...`), `TESTER – WMS` (`a120b2aa...`, Mode A Read-Only, đủ 7 nhóm QA) + sổ trạng thái `06_CHECKPOINTS/AGENT_RUNTIME_STATE.json`.
  - Session Checkpoint gần nhất: `06_CHECKPOINTS/SESSION_CHECKPOINT_20261126_06.md`.

---

## 5. ĐẦU VÀO & QUYẾT ĐỊNH ĐANG CHỜ OWNER (`PENDING`)

1. **`DEC-04` (`PENDING` đầu vào thực tế):** Danh sách đầu mối hoặc câu trả lời khảo sát cho 5 nhóm (`IT`, `Mas-aio`, `HTMV1`, `HTMV2`, `Admin`) theo `P0_SURVEY_QUESTIONNAIRE.md` (`v1.1`).
2. **9 mục chi tiết bài toán Excel (`REQ-EXL-PEND-01, 03..07, 09..11`):** Chốt sau khi hoàn tất báo cáo phân tích `P0-T04` (trong đó `REQ-EXL-PEND-02` và `REQ-EXL-PEND-08` đã đóng `RESOLVED` theo `DEC-21`; mới bổ sung `REQ-EXL-PEND-11` cho form xuất báo cáo Excel 5 cột đỏ & công thức `SL cần đặt >= MIN`).
3. **Bằng chứng nghiệp vụ P1 (`PENDING`):** 2–3 ví dụ tính tay công thức mức ưu tiên 2 (`VM-05` / `DEC-13`) và xác nhận cột trái đầy đủ cho form báo cáo P1 HTMV1/HTMV2 (`VM-09` / `REQ-EXL-PEND-11`).
4. **`DEC-08`–`DEC-16` (`PENDING`):** Chốt sau khi hoàn tất `P0-T04` và khảo sát thực địa 5 đầu mối (`DEC-19` giữ `DEFERRED`).

---

## 6. CHANGE LOG (`v0.1 → v1.3`)

| Phiên bản | Ngày | Mục chỉnh sửa | Nội dung thay đổi |
|---|---|---|---|
| `v0.1` | 2026-11-25 | Khởi tạo | Tạo bảng điều khiển trạng thái L0 ban đầu. |
| `v0.2` | 2026-11-25 | Mục 1–5 | Bổ sung 2 cấp phê duyệt, phạm vi `DEC-02`, 7 thành phần `Parse Once – Profile Forever`, khung bàn giao 8 trường và khóa P6 5 bước. |
| `v1.0` | 2026-11-25 | Toàn văn | Nâng lên **`v1.0 (Approved)`** theo `DEC-18`; đồng bộ `AI_COLLABORATION_PROTOCOL.md v0.2` (`DEC-20`), `DEC-17` (Git local & baseline commit), `SESSION_CHECKPOINT_20261125_01.md` và cập nhật **`DEC-02 = APPROVED (RESOLVED)`** chuyển trọng tâm `P0-T04` từ tìm kiếm code/DB cũ sang phân tích 3 file Excel hiện tại cho 3 Worker. |
| `v1.1` | 2026-11-25 | Mục 1–5 | Đồng bộ `DEC-21` & `DEC-22`: cập nhật **`P0-T05 = ACCEPTED`**, mở khóa **`P0-T04 = IN PROGRESS`**, đưa `WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.0`) vào tầng `L1`, ghi nhận hệ thống 4 Agent (`PA1`), chốt `4a`/`4b` và bổ sung `REQ-EXL-PEND-11` (form xuất báo cáo Excel 5 cột đỏ & tự tính `SL cần đặt >= MIN`). |
| `v1.2` | 2026-11-26 | Mục 1–6 (`DEC-23`) | Đóng **`INC-P0-001 = RESOLVED`**, cập nhật **`P0-T04 = ACCEPTED`** (`P0-ROWTRACE-FULL` & `P0-DEEP-AUDIT-4ITEMS` đều QC `PASS`), nâng `WMS-REQ-EXL-001` lên `v1.2 (APPROVED)` (`Spare H2!AB = H2`, `Spare H2!AC = H1 ref`, `Spare H1!AC = H1+ES [HOLD_ES_PENDING]`), và mở khóa **`P1-DESIGN = IN PROGRESS`** (thiết kế DB, Đồng bộ 3 Máy chủ, API Contract & UI/UX trước khi lập trình Web Demo). |
| `v1.3` | 2026-11-26 | Mục 1–6 (`DEC-09`, `DEC-24`) | Phê duyệt Thiết kế `Phase 1 v1.3.1` (`P1-DESIGN = APPROVED`), khóa chính thức **`Mô hình L1`** & **`Runtime R1 – .NET 8`**, mở khóa **`P1-DEMO-G1`** (Chuẩn bị môi trường Demo trên PC); giữ khóa cứng chưa Git Commit đợt 3 và chưa cài đặt phần mềm khi chưa được Owner duyệt. |
| `v1.4` | 2026-11-30 | Header, Mục 4, 6 | Hoàn tất Web Demo P1 (`14,434` vật tư, `9,844` hồ sơ Spare H1/H2, `6` phân xưởng `BS/PS/ASS/QC/ME/ES`, xuất phiếu mua hàng `ME/QT.02-BM.18`, `174/174` xUnit PASS), đẩy GitHub `stock-management-HD`, triển khai Cloud UAT 24/7 trên **Render + Supabase PostgreSQL 17.12** (`https://stock-management-hd.onrender.com`), gỡ bỏ hoàn toàn các script/dịch vụ chia sẻ local cũ và đồng bộ báo cáo chuẩn `BAO_CAO_THAY_DOI_VA_VAN_HANH_WMS_20261130.txt`. |
