# SỔ THEO DÕI QUYẾT ĐỊNH DỰ ÁN WMS (`DECISION_LOG`)

- **Mã tài liệu:** `WMS-GOV-DEC-001`
- **Tầng ngữ cảnh:** `L1 – Frozen Governance & Decisions`
- **Phiên bản:** `v1.1 (Cập nhật DEC-21, DEC-22 & nghiệm thu P0-T05)`
- **Cập nhật lần cuối:** `2026-11-25`
- **Chủ sở hữu:** `Antigravity Boss (Điều phối)` & `Người dùng / Owner (Phê duyệt)`
- **Tài liệu gốc tham chiếu:** `00_PROJECT_DOCUMENTS/WMS_MASTER_ROADMAP.xlsx`, `00_PROJECT_DOCUMENTS/P0_INITIAL_ASSESSMENT.md`, `00_PROJECT_DOCUMENTS/AI_COLLABORATION_PROTOCOL.md` (`v0.2 – APPROVED WITH CONDITIONS`), `00_PROJECT_DOCUMENTS/WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.0`)

---

## 1. QUY TẮC QUẢN TRỊ SỔ QUYẾT ĐỊNH & PHÂN BIỆT 2 CẤP PHÊ DUYỆT

1. Chỉ **Người dùng (Owner)** mới có quyền chuyển trạng thái quyết định sang `APPROVED`, `APPROVED WITH CONDITIONS` hoặc `REJECTED`.
2. **Phân biệt rõ 2 cấp phê duyệt:**
   - **Phê duyệt nguyên tắc / chủ trương (Principle Approval):** Người dùng đồng ý về mặt định hướng, cho phép khởi tạo tài liệu, áp dụng khung phương pháp hoặc chuẩn bị điều kiện đầu vào (ví dụ: `DEC-01`, `DEC-03`, `DEC-04`, `DEC-05`, `DEC-07`). **Phê duyệt nguyên tắc không đồng nghĩa với việc nội dung chi tiết của tài liệu/sản phẩm đã được nghiệm thu.**
   - **Phê duyệt nội dung tài liệu / sản phẩm (Content Approval):** Người dùng kiểm tra và phê duyệt chính thức nội dung chi tiết cụ thể của tài liệu (`Draft v0.x` → `v1.0 Approved`) để làm căn cứ thực thi (ví dụ: `DEC-18` đối với 3 tài liệu quản trị P0; `DEC-20` đối với `AI_COLLABORATION_PROTOCOL.md`).
3. Mọi nội dung chưa được xác minh hoặc chưa có quyết định chính thức phải giữ nguyên trạng thái **`PENDING`** (hoặc `DEFERRED` theo Master Roadmap).
4. **Không tự ý thay đổi** các quy tắc nghiệp vụ, phạm vi hoặc kiến trúc đã được duyệt; mọi điều chỉnh phải mở mã `DEC` mới tham chiếu mã cũ và đi qua quy trình `Khảo sát → Đề xuất → Duyệt`.
5. Các Worker (`Worker 1 – Back-End`, `Worker 2 – Front-End`, `Worker 3 – Tester/QC`) do Antigravity Boss điều phối **trong phiên làm việc khi có lệnh từ Owner** (không tự chạy nền) phải đối chiếu `DECISION_LOG.md` trước khi khảo sát, phân tích, thiết kế hoặc kiểm thử.

---

## 2. CÁC QUYẾT ĐỊNH ĐÃ ĐƯỢC OWNER PHÊ DUYỆT / XÁC NHẬN

| Mã DEC | Ngày | Hạng mục | Cấp phê duyệt | Nội dung quyết định | Trạng thái | Điều kiện / Ghi chú thực thi |
|---|---|---|---|---|---|---|
| **DEC-01** | 2026-11-25 | Duyệt `P0_INITIAL_ASSESSMENT.md` & cho phép tạo bộ tài liệu quản trị | **Nội dung** (`P0_INITIAL_ASSESSMENT.md`) + **Nguyên tắc** (tạo 3 file mới) | Phê duyệt `P0_INITIAL_ASSESSMENT.md`; cho phép tạo `P0_SURVEY_QUESTIONNAIRE.md`, `PROJECT_STATE.md` và `DECISION_LOG.md`. | `APPROVED` | Nội dung 3 tài liệu mới đã được phê duyệt chính thức tại `DEC-18`. |
| **DEC-02** | 2026-11-25 | Xác nhận hiện trạng hệ thống cũ & chuyển trọng tâm khảo sát sang 3 file Excel | **Xác nhận chính thức từ Owner** | Owner xác nhận **xây dựng phần mềm WMS mới hoàn toàn**; hiện tại **không có phần mềm riêng, không có Source Code và không có Database cũ**; quản lý kho hiện chủ yếu bằng **3 file Excel** (`HTMV1`, `HTMV2`, `Thẻ kho`). **Dừng tìm kiếm Source Code/DB cũ; chuyển trọng tâm `P0-T04` sang phân tích 3 file Excel thực tế** (W1: cấu trúc/quan hệ dữ liệu/quy tắc nghiệp vụ/khả năng chuyển đổi sang DB mới; W2: quy trình dùng Excel hiện tại để xác định nhu cầu UI/thao tác; W3: tính toàn vẹn, trùng lặp, thiếu dữ liệu & rủi ro chuyển đổi). | `APPROVED` *(RESOLVED)* | Chưa chỉnh sửa 3 file Excel gốc; chưa thiết kế Database chính thức hoặc viết code khi chưa đủ dữ liệu và chưa được Owner phê duyệt. Chờ Owner cung cấp 3 file Excel mẫu để kích hoạt phân tích. |
| **DEC-03** | 2026-11-25 | Tiếp nhận 3 file Excel mẫu (`HTMV1`, `HTMV2`, `Thẻ kho`) | **Nguyên tắc** | Chuẩn bị tiếp nhận 3 workbook mẫu vào `03_EXCEL_DATA/`. **Chưa xử lý hoặc thay đổi file gốc**. | `APPROVED` | Owner sẽ cung cấp 3 file mẫu sau khi hoàn tất `DEC-18` và `DEC-17`. Áp dụng đầy đủ 7 thành phần `Parse Once – Profile Forever`; `.gitignore` chặn commit file Excel gốc. |
| **DEC-04** | 2026-11-25 | Danh sách đầu mối khảo sát P0 | **Nguyên tắc** | Lập danh sách đầu mối cần khảo sát gồm 5 nhóm: **IT**, **Mas-aio**, **HTMV1**, **HTMV2** và **Admin**. | `APPROVED` | Khung đăng ký đã sẵn sàng tại `P0_SURVEY_QUESTIONNAIRE.md`; thông tin liên hệ / câu trả lời cụ thể đang chờ Owner cung cấp (`PENDING`). |
| **DEC-05** | 2026-11-25 | Vai trò Front-End trong P0 | **Nguyên tắc** | Cho phép **Worker 2 (Front-End)** tham gia khảo sát UX, thiết bị truy cập (PC/Laptop), mẫu báo cáo P1 và phân tích quy trình sử dụng 3 file Excel hiện tại. | `APPROVED` | Đã thiết lập Task Contract cho Worker 2 trong `P0_SURVEY_QUESTIONNAIRE.md`. |
| **DEC-06** | 2026-11-25 | Chuẩn hóa tên file Roadmap & Khởi tạo Git | **Nguyên tắc có điều kiện** | Đổi tên `WMS_MASTER_ROADMAP.xlsx.xlsx` → `WMS_MASTER_ROADMAP.xlsx`; `git init` tại `WMS_PROJECT`; tạo `.gitignore` chặn dữ liệu Excel gốc, thông tin bí mật và file backup. | `APPROVED WITH CONDITIONS` | Đã hoàn tất và kiểm chứng `git check-ignore`. Baseline commit được mở khóa tại `DEC-17`. |
| **DEC-07** | 2026-11-25 | Quy chuẩn vận hành 3 Worker, Context 4 tầng & Excel lớn | **Nguyên tắc** | Áp dụng mô hình Boss & 3 Workers, Context 4 tầng `L0–L3`, 7 thành phần `Parse Once – Profile Forever`, Task Contract 8 trường, Checkpoint, Git và kiểm thử độc lập. | `APPROVED` | Chi tiết điều hành được khóa trong `AI_COLLABORATION_PROTOCOL.md` (`v0.2 – APPROVED WITH CONDITIONS`, xem `DEC-20`). |
| **DEC-17** | 2026-11-25 | Cấu hình Git cục bộ & Baseline Commit đầu tiên | **Phê duyệt thao tác Git** | Cho phép cấu hình `git config --local user.name` / `user.email` và tạo **Git baseline commit đầu tiên** (chỉ gồm `.gitignore`, các tài liệu `.md` đã duyệt trong `00_PROJECT_DOCUMENTS/` và `06_CHECKPOINTS/SESSION_CHECKPOINT_20261125_01.md`; tuyệt đối không gồm Excel gốc, backup hay bí mật). | `APPROVED` | Thực thi ngay trong đợt chốt `v1.0` này; các đợt commit sau vẫn cần lệnh rõ ràng từ Owner. |
| **DEC-18** | 2026-11-25 | Phê duyệt nội dung 3 tài liệu quản trị P0 | **Phê duyệt nội dung tài liệu** | Phê duyệt nội dung `PROJECT_STATE.md`, `DECISION_LOG.md`, `P0_SURVEY_QUESTIONNAIRE.md` (nâng từ `v0.2 – Draft` lên **`v1.0 Approved`**), đồng bộ `AI_COLLABORATION_PROTOCOL.md v0.2` và tạo Session Checkpoint đầu tiên tại `06_CHECKPOINTS/`. | `APPROVED` | Đã hoàn tất nâng bản `v1.0` và tạo `06_CHECKPOINTS/SESSION_CHECKPOINT_20261125_01.md`. |
| **DEC-20** | 2026-11-25 | Phê duyệt `AI_COLLABORATION_PROTOCOL.md` (`v0.2`) | **Nội dung có điều kiện** | Phê duyệt giao thức điều hành **Boss & 3 Workers** (`v0.2`) với **2 điều kiện vận hành bắt buộc**: (1) Tester Mode A (`EnableWriteTools=false`) là mặc định; Mode B chỉ dùng khi có phê duyệt rõ ràng và không phải sandbox bảo vệ mã nguồn; (2) Sau mỗi lần chạy Mode B, Boss phải đối chiếu trước/sau toàn bộ Workspace (kể cả file bị `.gitignore` bỏ qua/chưa được Git theo dõi), không coi `git status` sạch là đủ, dừng báo Owner nếu không xác định chính xác và không tự ý xóa/restore. | `APPROVED WITH CONDITIONS` | Giữ nguyên phiên bản `v0.2` của `AI_COLLABORATION_PROTOCOL.md` (không sửa file này trong đợt cập nhật `v1.0`). |
| **DEC-21** | 2026-11-25 | Nghiệm thu `P0-T05` & Phê duyệt yêu cầu nghiệp vụ cốt lõi `WMS-REQ-EXL-001` (`v1.0`) | **Nghiệm thu + Nội dung nghiệp vụ** | 1. Nghiệm thu **`ACCEPTED`** cho **`P0-T05`** (`PASS` 3/3 Workbook, không chạy lại).<br>2. Phê duyệt **`WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.0`)**: ghi nhớ nền `Spare H1`/`H2` (cấu trúc, mã VT, dữ liệu, công thức, quan hệ sheet/liên kết); phân luồng cứng `H1 → Spare H1`, `H2 → Spare H2`, mã có ở cả 2 kho xử lý riêng từng kho; giữ nguyên & nhóm gần dòng trùng mã (không tự gộp); đề xuất bổ sung mã mới xuống cuối file tương ứng; bảo toàn mã text số `0` đầu; cảnh báo sai khác đủ **6 yếu tố**; **5 quyền duy nhất của Admin** & **Audit Trail đủ 4 yếu tố**.<br>3. Chốt **`REQ-EXL-PEND-08 = RESOLVED` (`4a`)**: **Manager gửi đề xuất, Admin duyệt mới được bổ sung**; nhân viên thường chỉ thao tác theo quyền được cấp.<br>4. Chốt **`REQ-EXL-PEND-02 = RESOLVED` (`4b`)**: giữ nguyên 2 cột tồn chéo (`AD: H2` trên `Spare H1`, `AB: H1` trên `Spare H2`) trong dữ liệu nguồn, cho hiển thị tham khảo khi xem vật tư, **không lấy làm tồn kho đang quản lý**, **không tự động sửa/đồng bộ**, mọi thay đổi vẫn theo quyền Admin.<br>5. Bổ sung luồng sau cập nhật: sau khi nạp `THẺ KHO TỔNG` và cập nhật xong H1/H2 (đã duyệt), tự tính **`SL cần đặt`** để tồn `= hoặc > MIN` và xuất báo cáo Excel theo form 5 cột đỏ đính kèm (`SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng`, `Thông tin cần sửa`) — chi tiết cột trái, lọc dòng & công thức khóa tại `REQ-EXL-PEND-11` (`PENDING`). | `APPROVED` | Áp dụng bắt buộc cho `P0-T04`, `P0-T06`..`T09` và triển khai lõi P1. Các mục `REQ-EXL-PEND-01, 03..07, 09..11` giữ `PENDING` để phân tích trong `P0-T04` & trình Owner chốt. |
| **DEC-22** | 2026-11-25 | Mở khóa `P0-T04` & Phê duyệt Git Commit đợt 2 có kiểm soát (`4c`) | **Phê duyệt thực thi + Thao tác Git có điều kiện** | 1. Mở khóa thực thi **`P0-T04`** (BE & FE chạy song song trên hồ sơ nhẹ `P0-T05`, Tester Mode A kiểm định tuần tự `EXL-QC-01`; không đọc lại Excel gốc, chưa thiết kế DB chính thức/viết code).<br>2. Cho phép tạo **Git Commit đợt 2** lưu cấu hình 4 Agent, hồ sơ nhẹ `P0-T05`, báo cáo QC và tài liệu quản trị đã đồng bộ **`v1.1`** với điều kiện bắt buộc: kiểm tra toàn bộ danh sách file trước khi commit, bảo đảm không chứa dữ liệu Excel (`.xlsx`/`.xls`), thông tin bí mật, file cấu hình chứa khóa hoặc dữ liệu nhạy cảm. | `APPROVED WITH CONDITIONS` | Các đợt commit sau tiếp tục cần lệnh rõ ràng từ Owner. |

---

## 3. RÀNG BUỘC CỨNG HIỆN HÀNH (ÁP DỤNG ĐẾN KHI CÓ QUYẾT ĐỊNH MỚI)

1. Không viết mã nguồn nghiệp vụ WMS.
2. Không tự thiết kế Database chính thức và không tạo Database khi chưa đủ dữ liệu và chưa được Owner phê duyệt.
3. Không triển khai ứng dụng; không tạo bộ cài; không tự cài thêm phần mềm.
4. Không tự commit Git ngoài phạm vi `DEC-17` khi chưa có lệnh mới của Owner.
5. Bảo toàn kiến trúc 3 máy chủ bắt buộc: **1 Central Server HTMV2 + 1 Local Server HTMV1 + 1 Local Server HTMV2**.
6. Không thay đổi các quy tắc nghiệp vụ/quyết định đã duyệt; mọi thông tin chưa xác minh giữ nguyên trạng thái **`PENDING`**.
7. Bảo vệ tuyệt đối 3 file Excel gốc (`03_EXCEL_DATA/`): không sửa, không commit lên Git, áp dụng `Parse Once – Profile Forever`, không nạp toàn bộ file Excel vào Context.
8. **Khóa nguyên tắc chuyển sang P6 (bắt buộc tuân thủ chuỗi 5 bước tuần tự):**
   > **`Web Demo → Người dùng kiểm thử → Người dùng nghiệm thu → Người dùng ra lệnh rõ ràng → P6 đóng gói và cài đặt.`**

---

## 4. DANH MỤC QUYẾT ĐỊNH ĐANG CHỜ (`PENDING` / `DEFERRED`)

Các quyết định kiến trúc, hạ tầng & nghiệp vụ sau đây sẽ được chốt sau khi Owner cung cấp 3 file Excel mẫu và dữ liệu khảo sát từ 5 đầu mối:

| Mã DEC | Nhóm | Nội dung cần chốt | Tham chiếu Roadmap / GAP | Trạng thái |
|---|---|---|---|---|
| **DEC-08** | Hạ tầng mạng | Kiến trúc kết nối `Mas-aio` giữa 2 nhà máy & phương án cô lập mạng WMS (Router/Firewall/Switch/AP/VLAN). | `VM-01`, `VM-03` | `PENDING` |
| **DEC-09** | Hạ tầng & Tech Stack | Phân bổ dịch vụ trên 3 máy chủ (1 Central HTMV2 + 2 Local HTMV1/HTMV2) & lựa chọn Tech Stack (ưu tiên miễn phí khi xây dựng/chạy thử). | `VM-02`, `GAP-04` | `PENDING` |
| **DEC-10** | Đồng bộ | Quyền sở hữu dữ liệu (Data Ownership), cơ chế hoạt động offline & quy tắc xử lý xung đột khi kết nối lại. | `VM-04` | `PENDING` |
| **DEC-11** | Lưu trữ & Backup | Thời hạn lưu Audit/phiên bản Excel/Backup, mục tiêu RPO/RTO và phương án lưu trữ trong khung 2–4 triệu VNĐ/năm; cơ chế DB/xuất Excel phiên bản mới & `10 External Links` (`REQ-EXL-PEND-10`). | `VM-10`, `REQ-EXL-PEND-10` | `PENDING` |
| **DEC-12** | Truy cập & Bảo mật | Quy trình đăng ký/phê duyệt/thu hồi PC & Laptop; ma trận phân quyền RBAC và danh sách tài khoản thực tế *(đã chốt `DEC-21/4a`: Manager gửi đề xuất, chỉ Admin duyệt bổ sung/sửa/gộp/cập nhật)*. | `VM-11`, `GAP-06`, `GAP-07` | `PENDING` |
| **DEC-13** | Nghiệp vụ P1 | Công thức chính xác mức ưu tiên 1/2/3, công thức tự tính `SL cần đặt` (`>= MIN` vs `Max - Tồn`), quy tắc làm tròn số nguyên & xử lý `Min` trống (`REQ-EXL-PEND-11`). | `VM-05`, `GAP-03`, `REQ-EXL-PEND-11` | `PENDING` |
| **DEC-14** | Nghiệp vụ P1 | Quy tắc phân loại & xử lý: ô trống vs số 0 cứng vs `"0"` vs `" "` vs `#N/A/#REF!`, thiếu mã vật tư/`Mã mới`, nguồn đối chiếu Sheet 1 vs Sheet 2 `THEKHO`, trường so sánh sai khác 6 yếu tố & tiêu chí định lượng H1/H2 (`REQ-EXL-PEND-01, 03, 04, 05, 09`). | `VM-06`, `REQ-EXL-PEND-01/03/04/05/09` | `PENDING` |
| **DEC-15** | Nghiệp vụ P1 | Tiêu chí phân biệt dòng trùng hợp lệ vs dòng cần gộp; quy tắc cộng/chọn dữ liệu theo loại cột, sắp xếp phụ khi giữ nguyên & nhóm gần dòng cùng mã (`REQ-EXL-PEND-06`) và luồng Admin duyệt gộp. | `VM-07`, `REQ-EXL-PEND-06` | `PENDING` |
| **DEC-16** | Nghiệp vụ P1 | Trường bắt buộc & kế thừa công thức khi đề xuất bổ sung mã mới xuống cuối file (`REQ-EXL-PEND-07`); chốt form cột trái + 5 cột đỏ (`SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng`, `Thông tin cần sửa`) & bộ lọc Báo cáo Excel sau cập nhật riêng HTMV1/HTMV2 (`REQ-EXL-PEND-11`). | `VM-08`, `VM-09`, `REQ-EXL-PEND-07/11` | `PENDING` |
| **DEC-19** | Mở rộng Mobile | Phạm vi ứng dụng Android/iOS ở giai đoạn mở rộng (giai đoạn đầu chỉ yêu cầu thiết kế API tương thích). | `VM-12` | `DEFERRED` |

---

## 5. CHANGE LOG (`v0.1 → v1.0`)

| Phiên bản | Ngày | Mục chỉnh sửa | Nội dung thay đổi |
|---|---|---|---|
| `v0.1` | 2026-11-25 | Khởi tạo | Tạo bản nháp đầu tiên ghi nhận `DEC-01`–`DEC-19`. |
| `v0.2` | 2026-11-25 | Mục 1–4 | Bổ sung 2 cấp phê duyệt (`DEC-18`), phạm vi khảo sát `DEC-02`, 7 thành phần `Parse Once – Profile Forever`, năng lực thực tế Antigravity và khóa P6 5 bước. |
| `v1.0` | 2026-11-25 | Toàn văn (`DEC-18`, `DEC-17`, `DEC-02`, `DEC-20`) | Nâng lên **`v1.0 (Approved)`** theo `DEC-18`; cập nhật `DEC-17 = APPROVED` (cấu hình Git local & baseline commit); cập nhật **`DEC-02 = APPROVED (RESOLVED)`** theo xác nhận chính thức của Owner (xây mới hoàn toàn, không có source code/DB cũ, dừng tìm kiếm code/DB cũ và chuyển trọng tâm khảo sát sang 3 file Excel cho 3 Worker); bổ sung `DEC-20` ghi nhận `AI_COLLABORATION_PROTOCOL.md v0.2 – APPROVED WITH CONDITIONS`. |
| `v1.1` | 2026-11-25 | Mục 2, 4 (`DEC-21`, `DEC-22`) | Nghiệm thu **`P0-T05 = ACCEPTED`**; mở **`DEC-21`** phê duyệt `WMS-REQ-EXL-001 v1.0` (kèm chốt `4a` Manager đề xuất → Admin duyệt, `4b` cột chéo `AD`/`AB` chỉ hiển thị tham khảo, bổ sung tự tính `SL cần đặt >= MIN` & form xuất báo cáo Excel 5 cột đỏ); mở **`DEC-22`** cho phép Git Commit đợt 2 có kiểm tra danh sách file (`4c`) và mở khóa **`P0-T04`**; gắn tham chiếu 9 mục `REQ-EXL-PEND` còn mở vào `DEC-11`..`DEC-16`. |
