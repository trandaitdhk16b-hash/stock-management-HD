# TRẠNG THÁI DỰ ÁN WMS – HTMV1 & HTMV2 (`PROJECT_STATE`)

- **Mã tài liệu:** `WMS-GOV-STATE-001` | **Tầng ngữ cảnh:** `L0 – Hot State (Luôn nạp đầu phiên)`
- **Phiên bản:** `v1.0 (Approved theo DEC-18)` | **Cập nhật:** `2026-11-25`
- **Giai đoạn hiện tại:** `P0 – Khảo sát & chuẩn hóa kiến trúc` (`IN PROGRESS`)
- **Workspace xác minh:** `E:\0000. PHẦN MỀM KHO\1. WMS_PROJECT`
- **Giao thức điều hành hiệu lực:** `00_PROJECT_DOCUMENTS/AI_COLLABORATION_PROTOCOL.md` (`v0.2 – APPROVED WITH CONDITIONS`, `DEC-20`)

---

## 1. RÀNG BUỘC CỨNG HIỆN HÀNH (BẮT BUỘC BOSS & 3 WORKER TUÂN THỦ)

- Không viết mã nguồn WMS | Không tự thiết kế DB chính thức & không tạo DB khi chưa đủ dữ liệu và chưa được Owner duyệt | Không deploy | Không tạo bộ cài | Không tự cài phần mềm.
- **Kiến trúc bắt buộc:** **1 Central Server HTMV2 + 1 Local Server HTMV1 + 1 Local Server HTMV2**.
- **Quyết định `DEC-02` (`APPROVED / RESOLVED`):** Xây mới phần mềm WMS hoàn toàn; không có phần mềm/Source Code/DB cũ; **dừng tìm kiếm code/DB cũ**, chuyển trọng tâm khảo sát sang **3 file Excel hiện tại** (`HTMV1`, `HTMV2`, `Thẻ kho`).
- **Bảo vệ Excel gốc & `Parse Once – Profile Forever`:** Chưa tự ý chỉnh sửa 3 file Excel gốc tại `03_EXCEL_DATA/`, không commit lên Git, không nạp toàn bộ file Excel vào Context; áp dụng đủ 7 lớp (`SHA-256`, `versioning`, `schema profile`, `formula profile`, `extraction integrity`, `incremental processing`, `checkpoint`) sau khi nhận file từ Owner.
- **Điều kiện vận hành Protocol `v0.2` (`DEC-20`):** Worker 3 (Tester) mặc định **Mode A (`EnableWriteTools=false`)**; Mode B chỉ dùng khi có phê duyệt rõ ràng (không phải sandbox) kèm hậu kiểm trước/sau toàn bộ Workspace kể cả file `.gitignore`/untracked.
- **Khóa nguyên tắc chuyển sang P6 (chuỗi 5 bước bắt buộc):**
  > **`Web Demo → Người dùng kiểm thử → Người dùng nghiệm thu → Người dùng ra lệnh rõ ràng → P6 đóng gói và cài đặt.`**

---

## 2. TỔNG QUAN TIẾN ĐỘ CÁC GIAI ĐOẠN P0–P6

| Giai đoạn | Tên giai đoạn | Trạng thái | Điều kiện mở khóa bắt buộc |
|---|---|---|---|
| **P0** | Khảo sát & chuẩn hóa kiến trúc | `IN PROGRESS` | Đã hoàn tất chuẩn bị quản trị (`v1.0`), Git baseline (`DEC-17`) & khởi tạo 3 Worker; **đang chờ Owner cung cấp 3 file Excel mẫu & dữ liệu khảo sát 5 đầu mối** |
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
| **P0-T04** | Khảo sát & phân tích chuyên sâu **3 file Excel hiện tại** (thay thế tìm kiếm code/DB cũ theo `DEC-02`): W1 cấu trúc/quan hệ/nghiệp vụ/khả năng chuyển đổi DB mới; W2 quy trình dùng Excel → nhu cầu UI/thao tác; W3 kiểm tra toàn vẹn, trùng lặp, thiếu dữ liệu & rủi ro chuyển đổi | **Worker 1 + Worker 2 + Worker 3 (Mode A)** *(Boss điều phối)* | Boss → Owner | Báo cáo phân tích 3 file Excel (BE + FE + QC tại `05_QC_REPORTS/`) | `NOT STARTED` | **`PENDING` Owner cung cấp 3 file Excel mẫu vào `03_EXCEL_DATA/`** (chưa sửa file gốc, chưa thiết kế DB chính thức hay viết code) |
| **P0-T05** | Tiếp nhận, băm `SHA-256`, versioning & chạy `Parse Once – Profile Forever` 7 thành phần cho 3 file Excel mẫu (`DEC-03`) | Antigravity Boss + **Worker 1** | Boss → **Worker 3 (Mode A)** → Owner | 3 file gốc bất biến tại `03_EXCEL_DATA/` + `06_CHECKPOINTS/EXCEL_PROFILE_<VER>/` | `NOT STARTED` | **`PENDING` Owner cung cấp 3 file Excel mẫu**; chạy trước khi mở khóa `P0-T04` & `P0-T06` |
| **P0-T06** | Khảo sát hạ tầng 3 máy chủ, mạng `Mas-aio`, cô lập mạng, đồng bộ offline/xung đột, Backup/RPO/RTO & đặc tả nghiệp vụ lõi P1 | **Worker 1 (Back-End)** | Boss → **Worker 2** & **Worker 3** | `P0_ARCHITECTURE_AND_INFRA.md`, phần lõi `P0_EXCEL_AND_BUSINESS_RULES.md` | `NOT STARTED` | **`PENDING` câu trả lời khảo sát 5 đầu mối (`DEC-04`) & kết quả `P0-T05`** |
| **P0-T07** | Khảo sát thiết bị PC/Laptop, UX màn hình P1 (Preview/duyệt gộp), trạng thái Offline/Sync & mẫu báo cáo P1 HTMV1/HTMV2 (`DEC-05`) | **Worker 2 (Front-End)** | Boss → **Worker 1** & **Worker 3** | `P0_UX_AND_CLIENT_SURVEY.md` & mẫu báo cáo P1 | `NOT STARTED` | **`PENDING` mẫu báo cáo 2 nhà máy, dữ liệu thiết bị IT & kết quả `P0-T04`/`P0-T06`** |
| **P0-T08** | Thẩm định độc lập rủi ro P0, kiểm chứng `Extraction Integrity`, kịch bản biên Excel & khung kiểm thử P1–P6 | **Worker 3 (Tester – Mode A)** | Boss *(ghi `05_QC_REPORTS/`)* → Owner | `MASTER_TEST_STRATEGY.md`, `05_QC_REPORTS/P0_QC_AUDIT.md` | `NOT STARTED` | Chạy **Tuần tự sau** khi có phiên bản cố định của `P0-T04`..`P0-T07` |
| **P0-T09** | Tổng hợp hồ sơ nghiệm thu P0 & lập `MASTER_IMPLEMENTATION_PLAN.md` | Antigravity Boss | Owner | Hồ sơ nghiệm thu P0 + Plan tổng thể | `NOT STARTED` | `PENDING` đóng `DEC-08`..`DEC-16` & `P0-T08 = PASS` |

---

## 4. BẢN ĐỒ NGỮ CẢNH 4 TẦNG (`L0–L3`), EXCEL & CHECKPOINT

- **L0 (Hot State – luôn nạp đầu phiên):** `00_PROJECT_DOCUMENTS/PROJECT_STATE.md` (`v1.0`)
- **L1 (Frozen Specs – nạp theo vai trò):** `DECISION_LOG.md` (`v1.0`), `AI_COLLABORATION_PROTOCOL.md` (`v0.2 – APPROVED WITH CONDITIONS`), `P0_INITIAL_ASSESSMENT.md` (`v0.1`)
- **L2 (Tài liệu giai đoạn – nạp theo mục):** `P0_SURVEY_QUESTIONNAIRE.md` (`v1.0`)
- **L3 (Dữ liệu thô – CẤM nạp trực tiếp):** `WMS_MASTER_ROADMAP.xlsx` *(SHA-256 đã xác minh, không nạp lại)*, `03_EXCEL_DATA/*` *(chờ tiếp nhận)*, `04_BACKUP/*`
- **Trạng thái Git & Checkpoint:**
  - Git local config & Baseline Commit đầu tiên: **Đang chốt theo `DEC-17`** (chỉ gồm `.gitignore`, 5 file `.md` trong `00_PROJECT_DOCUMENTS/` và `06_CHECKPOINTS/SESSION_CHECKPOINT_20261125_01.md`).
  - Session Checkpoint mới nhất: `06_CHECKPOINTS/SESSION_CHECKPOINT_20261125_01.md`.
  - 3 Worker đã khởi tạo trong phiên hiện tại: `worker-backend`, `worker-frontend`, `worker-tester` (**Mode A – `EnableWriteTools=false`**).

---

## 5. ĐẦU VÀO & QUYẾT ĐỊNH ĐANG CHỜ OWNER (`PENDING`)

1. **`DEC-03` (`PENDING` đầu vào thực tế):** 3 file Excel mẫu (`HTMV1`, `HTMV2`, `Thẻ kho`) đặt vào `03_EXCEL_DATA/` để khởi động `P0-T05` và `P0-T04`.
2. **`DEC-04` (`PENDING` đầu vào thực tế):** Danh sách đầu mối hoặc câu trả lời khảo sát cho 5 nhóm (`IT`, `Mas-aio`, `HTMV1`, `HTMV2`, `Admin`) theo `P0_SURVEY_QUESTIONNAIRE.md` (`v1.0`).
3. **Bằng chứng nghiệp vụ P1 (`PENDING`):** Mẫu báo cáo P1 mong muốn cho HTMV1/HTMV2 (`VM-09`) và 2–3 ví dụ tính tay công thức mức ưu tiên 2 (`VM-05`).
4. **`DEC-08`–`DEC-16` (`PENDING`):** Chốt sau khi hoàn tất phân tích 3 file Excel và khảo sát thực địa 5 đầu mối.

---

## 6. CHANGE LOG (`v0.1 → v1.0`)

| Phiên bản | Ngày | Mục chỉnh sửa | Nội dung thay đổi |
|---|---|---|---|
| `v0.1` | 2026-11-25 | Khởi tạo | Tạo bảng điều khiển trạng thái L0 ban đầu. |
| `v0.2` | 2026-11-25 | Mục 1–5 | Bổ sung 2 cấp phê duyệt, phạm vi `DEC-02`, 7 thành phần `Parse Once – Profile Forever`, khung bàn giao 8 trường và khóa P6 5 bước. |
| `v1.0` | 2026-11-25 | Toàn văn | Nâng lên **`v1.0 (Approved)`** theo `DEC-18`; đồng bộ `AI_COLLABORATION_PROTOCOL.md v0.2` (`DEC-20`), `DEC-17` (Git local & baseline commit), `SESSION_CHECKPOINT_20261125_01.md` và cập nhật **`DEC-02 = APPROVED (RESOLVED)`** chuyển trọng tâm `P0-T04` từ tìm kiếm code/DB cũ sang phân tích 3 file Excel hiện tại cho 3 Worker. |
