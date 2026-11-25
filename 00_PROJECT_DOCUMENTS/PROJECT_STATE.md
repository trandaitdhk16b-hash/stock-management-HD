# TRẠNG THÁI DỰ ÁN WMS – HTMV1 & HTMV2 (`PROJECT_STATE`)

- **Mã tài liệu:** `WMS-GOV-STATE-001` | **Tầng ngữ cảnh:** `L0 – Hot State (Luôn nạp đầu phiên)`
- **Phiên bản:** `v1.1 (Cập nhật DEC-21, DEC-22, P0-T05 ACCEPTED & mở khóa P0-T04)` | **Cập nhật:** `2026-11-25`
- **Giai đoạn hiện tại:** `P0 – Khảo sát & chuẩn hóa kiến trúc` (`IN PROGRESS`)
- **Workspace xác minh:** `E:\0000. PHẦN MỀM KHO\1. WMS_PROJECT`
- **Giao thức điều hành hiệu lực:** `00_PROJECT_DOCUMENTS/AI_COLLABORATION_PROTOCOL.md` (`v0.2 – APPROVED WITH CONDITIONS`, `DEC-20`)

---

## 1. RÀNG BUỘC CỨNG HIỆN HÀNH (BẮT BUỘC BOSS & 3 WORKER TUÂN THỦ)

- Không viết mã nguồn WMS | Không tự thiết kế DB chính thức & không tạo DB khi chưa đủ dữ liệu và chưa được Owner duyệt | Không deploy | Không tạo bộ cài | Không tự cài phần mềm.
- **Kiến trúc bắt buộc:** **1 Central Server HTMV2 + 1 Local Server HTMV1 + 1 Local Server HTMV2**.
- **Quyết định `DEC-02` (`APPROVED / RESOLVED`):** Xây mới phần mềm WMS hoàn toàn; không có phần mềm/Source Code/DB cũ; **dừng tìm kiếm code/DB cũ**, chuyển trọng tâm khảo sát sang **3 file Excel hiện tại** (`HTMV1`, `HTMV2`, `Thẻ kho`).
- **Bảo vệ Excel gốc & `Parse Once – Profile Forever` (`P0-T05 = ACCEPTED`):** Tuyệt đối không sửa 3 file Excel gốc tại `03_EXCEL_DATA/`, không commit lên Git, không nạp toàn bộ file Excel vào Context; các bước `P0-T04` trở đi chỉ đọc hồ sơ nhẹ `06_CHECKPOINTS/EXCEL_PROFILE_20261125/`.
- **Ràng buộc nghiệp vụ lõi Excel đã chốt (`DEC-21` / `WMS-REQ-EXL-001 v1.0`):** Phân luồng cứng `H1 → Spare H1`, `H2 → Spare H2`, mã có ở cả 2 kho xử lý riêng từng kho; giữ nguyên 2 cột tồn chéo `AD`/`AB` để tham khảo (không tính vào tồn kho quản lý, không tự sửa/đồng bộ); bảo toàn mã text số `0` đầu; giữ nguyên & nhóm gần dòng trùng mã (không tự gộp); đề xuất bổ sung mã mới xuống cuối file tương ứng; cảnh báo sai khác đủ 6 yếu tố; **chỉ Admin duyệt sửa/gộp/bổ sung/cập nhật/sai khác (Manager gửi đề xuất → Admin duyệt)**; Audit Trail đủ 4 yếu tố; sau cập nhật tự tính `SL cần đặt >= MIN` và xuất báo cáo Excel theo form 5 cột đỏ đính kèm.
- **Điều kiện vận hành Protocol `v0.2` (`DEC-20`):** Hệ thống 4 cuộc hội thoại cấp Project (`PA1`, đã `PASS` 5/5) + 3 Custom Subagents; `TESTER – WMS` đảm nhiệm đủ 7 nhóm kiểm thử chất lượng sản phẩm ở **Mode A (Read-Only mặc định)** kèm hậu kiểm `git status --ignored` & `git diff --stat`; Mode B chỉ dùng khi có phê duyệt rõ ràng kèm hậu kiểm toàn bộ Workspace.
- **Khóa nguyên tắc chuyển sang P6 (chuỗi 5 bước bắt buộc):**
  > **`Web Demo → Người dùng kiểm thử → Người dùng nghiệm thu → Người dùng ra lệnh rõ ràng → P6 đóng gói và cài đặt.`**

---

## 2. TỔNG QUAN TIẾN ĐỘ CÁC GIAI ĐOẠN P0–P6

| Giai đoạn | Tên giai đoạn | Trạng thái | Điều kiện mở khóa bắt buộc |
|---|---|---|---|
| **P0** | Khảo sát & chuẩn hóa kiến trúc | `IN PROGRESS` | Đã hoàn tất `P0-T01`..`T03`, **`P0-T05` (`ACCEPTED`)**, `WMS-REQ-EXL-001` (`v1.0` – `DEC-21`) & hệ thống 4 Agent (`PASS` 5/5); **đang thực thi `P0-T04` (`DEC-22`) và chờ dữ liệu khảo sát 5 đầu mối (`DEC-04`)** |
| **P1** | Đồng bộ Excel, QC & báo cáo vật tư | `NOT STARTED` | P0 đạt `ACCEPTED` + `MASTER_IMPLEMENTATION_PLAN.md` được duyệt |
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
| **P0-T04** | Khảo sát & phân tích chuyên sâu **3 file Excel hiện tại** theo `DEC-02` & `DEC-21` (`WMS-REQ-EXL-001 v1.0`, gồm tự tính `SL cần đặt >= MIN` & form xuất Excel): BE (`EXL-BE-01/02`) + FE (`EXL-FE-01`) chạy song song → Tester Mode A (`EXL-QC-01`) kiểm định tuần tự | **BACK-END + FRONT-END + TESTER (Mode A)** *(BOSS điều phối)* | BOSS → Owner | `P0_T04_EXCEL_ANALYSIS_BE.md`, `P0_T04_EXCEL_ANALYSIS_FE.md`, `05_QC_REPORTS/P0_T04_EXCEL_QC_REPORT.md` | `IN PROGRESS` | Đã mở khóa theo **`DEC-22`**; chỉ đọc hồ sơ nhẹ `06_CHECKPOINTS/EXCEL_PROFILE_20261125/` (không sửa Excel gốc, chưa thiết kế DB chính thức/viết code) |
| **P0-T05** | Tiếp nhận, băm `SHA-256`, versioning & chạy `Parse Once – Profile Forever` 7 thành phần cho 3 file Excel mẫu (`DEC-03`) | Antigravity Boss + **BACK-END** | BOSS → **TESTER (Mode A)** → Owner | 3 file gốc bất biến tại `03_EXCEL_DATA/` + 21 tệp tại `06_CHECKPOINTS/EXCEL_PROFILE_20261125/` + 3 báo cáo `05_QC_REPORTS/EXTRACTION_INTEGRITY_*.md` | `ACCEPTED` | Đạt `PASS` 3/3 Workbook (0 lỗi mở) và đã được Owner nghiệm thu **`ACCEPTED`** theo `DEC-21` (không chạy lại) |
| **P0-T06** | Khảo sát hạ tầng 3 máy chủ, mạng `Mas-aio`, cô lập mạng, đồng bộ offline/xung đột, Backup/RPO/RTO & đặc tả nghiệp vụ lõi P1 | **Worker 1 (Back-End)** | Boss → **Worker 2** & **Worker 3** | `P0_ARCHITECTURE_AND_INFRA.md`, phần lõi `P0_EXCEL_AND_BUSINESS_RULES.md` | `NOT STARTED` | **`PENDING` câu trả lời khảo sát 5 đầu mối (`DEC-04`) & kết quả `P0-T05`** |
| **P0-T07** | Khảo sát thiết bị PC/Laptop, UX màn hình P1 (Preview/duyệt gộp), trạng thái Offline/Sync & mẫu báo cáo P1 HTMV1/HTMV2 (`DEC-05`) | **Worker 2 (Front-End)** | Boss → **Worker 1** & **Worker 3** | `P0_UX_AND_CLIENT_SURVEY.md` & mẫu báo cáo P1 | `NOT STARTED` | **`PENDING` mẫu báo cáo 2 nhà máy, dữ liệu thiết bị IT & kết quả `P0-T04`/`P0-T06`** |
| **P0-T08** | Thẩm định độc lập rủi ro P0, kiểm chứng `Extraction Integrity`, kịch bản biên Excel & khung kiểm thử P1–P6 | **Worker 3 (Tester – Mode A)** | Boss *(ghi `05_QC_REPORTS/`)* → Owner | `MASTER_TEST_STRATEGY.md`, `05_QC_REPORTS/P0_QC_AUDIT.md` | `NOT STARTED` | Chạy **Tuần tự sau** khi có phiên bản cố định của `P0-T04`..`P0-T07` |
| **P0-T09** | Tổng hợp hồ sơ nghiệm thu P0 & lập `MASTER_IMPLEMENTATION_PLAN.md` | Antigravity Boss | Owner | Hồ sơ nghiệm thu P0 + Plan tổng thể | `NOT STARTED` | `PENDING` đóng `DEC-08`..`DEC-16` & `P0-T08 = PASS` |

---

## 4. BẢN ĐỒ NGỮ CẢNH 4 TẦNG (`L0–L3`), EXCEL & CHECKPOINT

- **L0 (Hot State – luôn nạp đầu phiên):** `00_PROJECT_DOCUMENTS/PROJECT_STATE.md` (`v1.1`)
- **L1 (Frozen Specs – nạp theo vai trò):** `DECISION_LOG.md` (`v1.1`), `WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.0 – APPROVED theo DEC-21`), `AI_COLLABORATION_PROTOCOL.md` (`v0.2 – APPROVED WITH CONDITIONS`), `P0_INITIAL_ASSESSMENT.md` (`v0.1`)
- **L2 (Tài liệu giai đoạn – nạp theo mục):** `P0_SURVEY_QUESTIONNAIRE.md` (`v1.1`), `06_CHECKPOINTS/EXCEL_PROFILE_20261125/DATA_PROFILE_CHECKPOINT_20261125.md` *(và các file `.md` nhẹ `~65 KB`)*
- **L3 (Dữ liệu thô – CẤM nạp trực tiếp):** `WMS_MASTER_ROADMAP.xlsx`, `03_EXCEL_DATA/1. File vật tư lưu trữ/*` *(đã băm SHA-256 & hồ sơ hóa xong tại `P0-T05 = ACCEPTED`, bị `.gitignore:11` chặn)*, `04_BACKUP/*`
- **Trạng thái Git, 4 Agent & Checkpoint:**
  - Git baseline commit #1: `c9eb92a`; Git commit đợt 2 đang triển khai có kiểm soát theo `DEC-22` (`4c`).
  - Hệ thống 4 cuộc hội thoại cấp Project (`PA1`, đã `PASS` 5/5): `BOSS – WMS` (`5750d341...`), `FRONT-END – WMS` (`3ae3fad6...`), `BACK-END – WMS` (`edea3d66...`), `TESTER – WMS` (`a120b2aa...`, Mode A Read-Only, đủ 7 nhóm QA) + sổ trạng thái `06_CHECKPOINTS/AGENT_RUNTIME_STATE.json`.
  - Session Checkpoint gần nhất: `06_CHECKPOINTS/SESSION_CHECKPOINT_20261125_02.md`.

---

## 5. ĐẦU VÀO & QUYẾT ĐỊNH ĐANG CHỜ OWNER (`PENDING`)

1. **`DEC-04` (`PENDING` đầu vào thực tế):** Danh sách đầu mối hoặc câu trả lời khảo sát cho 5 nhóm (`IT`, `Mas-aio`, `HTMV1`, `HTMV2`, `Admin`) theo `P0_SURVEY_QUESTIONNAIRE.md` (`v1.1`).
2. **9 mục chi tiết bài toán Excel (`REQ-EXL-PEND-01, 03..07, 09..11`):** Chốt sau khi hoàn tất báo cáo phân tích `P0-T04` (trong đó `REQ-EXL-PEND-02` và `REQ-EXL-PEND-08` đã đóng `RESOLVED` theo `DEC-21`; mới bổ sung `REQ-EXL-PEND-11` cho form xuất báo cáo Excel 5 cột đỏ & công thức `SL cần đặt >= MIN`).
3. **Bằng chứng nghiệp vụ P1 (`PENDING`):** 2–3 ví dụ tính tay công thức mức ưu tiên 2 (`VM-05` / `DEC-13`) và xác nhận cột trái đầy đủ cho form báo cáo P1 HTMV1/HTMV2 (`VM-09` / `REQ-EXL-PEND-11`).
4. **`DEC-08`–`DEC-16` (`PENDING`):** Chốt sau khi hoàn tất `P0-T04` và khảo sát thực địa 5 đầu mối (`DEC-19` giữ `DEFERRED`).

---

## 6. CHANGE LOG (`v0.1 → v1.1`)

| Phiên bản | Ngày | Mục chỉnh sửa | Nội dung thay đổi |
|---|---|---|---|
| `v0.1` | 2026-11-25 | Khởi tạo | Tạo bảng điều khiển trạng thái L0 ban đầu. |
| `v0.2` | 2026-11-25 | Mục 1–5 | Bổ sung 2 cấp phê duyệt, phạm vi `DEC-02`, 7 thành phần `Parse Once – Profile Forever`, khung bàn giao 8 trường và khóa P6 5 bước. |
| `v1.0` | 2026-11-25 | Toàn văn | Nâng lên **`v1.0 (Approved)`** theo `DEC-18`; đồng bộ `AI_COLLABORATION_PROTOCOL.md v0.2` (`DEC-20`), `DEC-17` (Git local & baseline commit), `SESSION_CHECKPOINT_20261125_01.md` và cập nhật **`DEC-02 = APPROVED (RESOLVED)`** chuyển trọng tâm `P0-T04` từ tìm kiếm code/DB cũ sang phân tích 3 file Excel hiện tại cho 3 Worker. |
| `v1.1` | 2026-11-25 | Mục 1–5 | Đồng bộ `DEC-21` & `DEC-22`: cập nhật **`P0-T05 = ACCEPTED`**, mở khóa **`P0-T04 = IN PROGRESS`**, đưa `WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.0`) vào tầng `L1`, ghi nhận hệ thống 4 Agent (`PA1`), chốt `4a`/`4b` và bổ sung `REQ-EXL-PEND-11` (form xuất báo cáo Excel 5 cột đỏ & tự tính `SL cần đặt >= MIN`). |
