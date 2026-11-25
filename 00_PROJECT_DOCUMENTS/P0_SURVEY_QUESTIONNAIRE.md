# BỘ CÂU HỎI & KẾ HOẠCH KHẢO SÁT GIAI ĐOẠN P0 (`P0_SURVEY_QUESTIONNAIRE`)

- **Mã tài liệu:** `WMS-P0-SURV-001`
- **Tầng ngữ cảnh:** `L2 – Phase Survey Working Document`
- **Phiên bản:** `v1.1 (Cập nhật DEC-21, DEC-22, P0-T05 ACCEPTED & mở khóa P0-T04)`
- **Ngày lập / Cập nhật:** `2026-11-25`
- **Căn cứ:** `WMS_MASTER_ROADMAP.xlsx`, `P0_INITIAL_ASSESSMENT.md`, `DECISION_LOG.md` (`v1.1`), `AI_COLLABORATION_PROTOCOL.md` (`v0.2 – APPROVED WITH CONDITIONS`), `WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.0`)
- **Trạng thái duyệt nội dung tài liệu (`DEC-18`, `DEC-21`):** `APPROVED` *(Chính thức làm căn cứ thực thi P0-T04 và thu thập khảo sát P0)*
- **Trạng thái khảo sát thực địa:** `IN PROGRESS (P0-T04 đã mở khóa trên 3 file Excel; khảo sát 5 đầu mối còn PENDING)`

---

## 1. MỤC ĐÍCH & NGUYÊN TẮC THỰC HIỆN KHẢO SÁT

1. Thu thập đầy đủ bằng chứng thực tế để đóng **11 hạng mục `OPEN`** trong Master Roadmap (`VM-01`–`VM-11`), xác nhận định hướng **`VM-12` (`DEFERRED`)**, thực hiện phân tích chuyên sâu **3 file Excel hiện tại** theo **`DEC-02` (`APPROVED / RESOLVED`)** và xử lý các khoảng trống bổ sung (`GAP-02`–`GAP-08`).
2. **Mọi câu trả lời chưa có xác minh thực tế đều phải giữ nguyên trạng thái `PENDING`**, tuyệt đối không tự điền giả định hoặc suy diễn.
3. **Giới hạn thực thi nghiêm ngặt:** Không viết mã nguồn nghiệp vụ WMS, không tự thiết kế Database chính thức và không tạo Database khi chưa đủ dữ liệu và chưa được Owner phê duyệt; không triển khai ứng dụng, không tạo bộ cài, không tự cài thêm phần mềm và không commit Git ngoài phạm vi `DEC-17` khi chưa có lệnh mới.
4. **Điều hành theo `AI_COLLABORATION_PROTOCOL.md` (`v0.2 – APPROVED WITH CONDITIONS`):** Antigravity Boss điều phối 3 Worker (`Worker 1 – Back-End`, `Worker 2 – Front-End`, `Worker 3 – Tester/QC`) **trong phiên làm việc khi có lệnh từ Owner** (không tự chạy nền). **Tester Mode A (`EnableWriteTools=false`) là mặc định**; Mode B chỉ dùng khi có phê duyệt rõ ràng (không phải sandbox) kèm hậu kiểm toàn diện Workspace trước/sau. Mọi trao đổi với 5 đầu mối thực tế thực hiện qua Owner.
5. **Bảo vệ dữ liệu Excel gốc:** Áp dụng thiết kế đầy đủ 7 thành phần của `Parse Once – Profile Forever` (Mục 4), không tự ý chỉnh sửa 3 file gốc, không commit lên Git và không nạp toàn bộ file Excel vào Context.
6. **Khóa nguyên tắc chuyển sang giai đoạn P6 (áp dụng xuyên suốt dự án):**
   > **`Web Demo → Người dùng kiểm thử → Người dùng nghiệm thu → Người dùng ra lệnh rõ ràng → P6 đóng gói và cài đặt.`**

---

## 2. DANH SÁCH ĐẦU MỐI KHẢO SÁT (`DEC-04`)

> **Trạng thái thông tin liên hệ:** Toàn bộ thông tin người phụ trách cụ thể đang ở trạng thái **`PENDING`** chờ Owner cung cấp.

| Mã nhóm | Nhóm đầu mối | Phạm vi thông tin cần cung cấp | Người liên hệ / Chức vụ | Kênh liên hệ & Thời gian dự kiến | Vai trò khai thác chính | Trạng thái |
|---|---|---|---|---|---|---|
| **STK-01** | **IT (Hạ tầng & Bảo mật)** | 3 máy chủ, Router/Firewall/Switch/AP, cô lập mạng WMS, chính sách bảo mật/SSL/cài đặt P6, PC/Laptop, năng lực vận hành công nghệ | `PENDING` | `PENDING` | Worker 1 (chính), Worker 2 (client), Worker 3 (kiểm chứng) | `PENDING` |
| **STK-02** | **Mas-aio (Mạng / Nhà cung cấp)** | Loại kết nối `Mas-aio`, topology liên kết 2 nhà máy, khả năng chạy khi mất Internet, SLA, băng thông, định tuyến & chi phí | `PENDING` | `PENDING` | Worker 1 (chính), Worker 3 (kịch bản đứt mạng) | `PENDING` |
| **STK-03** | **HTMV1 (Quản lý & Vận hành kho)** | File Excel `HTMV1` & `Thẻ kho`, quy trình thao tác Excel thực tế, quy tắc nghiệp vụ P1/P2/P3 tại HTMV1, mẫu báo cáo P1 HTMV1, người dùng & thiết bị tại HTMV1 | `PENDING` | `PENDING` | Worker 1 + Worker 2 + Worker 3 | `PENDING` |
| **STK-04** | **HTMV2 (Quản lý & Vận hành kho)** | File Excel `HTMV2` & `Thẻ kho`, quy trình thao tác Excel thực tế, quy tắc nghiệp vụ P1/P2/P3 tại HTMV2, mẫu báo cáo P1 HTMV2, luồng chuyển vật tư HTMV1 ↔ HTMV2, người dùng & thiết bị tại HTMV2 | `PENDING` | `PENDING` | Worker 1 + Worker 2 + Worker 3 | `PENDING` |
| **STK-05** | **Admin (Quản trị & Phê duyệt dự án)** | Quyền sở hữu dữ liệu, xử lý xung đột, công thức ưu tiên mức 2, quy tắc duyệt gộp dòng, phân quyền & phê duyệt thiết bị, ngân sách lưu trữ 2–4 triệu/năm, kỳ vọng Web Demo P5 & định hướng P6 | `PENDING` | `PENDING` | Antigravity Boss + Worker 1 + Worker 2 + Worker 3 | `PENDING` |

---

## 3. PHẠM VI XỬ LÝ `DEC-02` / `P0-T04` (ĐÃ XÁC NHẬN TỪ OWNER – CHUYỂN TRỌNG TÂM SANG 3 FILE EXCEL)

### 3.1. Xác nhận chính thức từ Owner (`DEC-02 = APPROVED / RESOLVED`)
- Dự án xây dựng **một phần mềm WMS mới hoàn toàn**.
- Hệ thống quản lý kho hiện tại **không có phần mềm riêng, không có Source Code và không có Database cũ**.
- Hoạt động quản lý kho hiện tại chủ yếu thực hiện bằng **3 file Excel** (`HTMV1`, `HTMV2`, `Thẻ kho`); 3 file này là **nguồn dữ liệu và nghiệp vụ thực tế** để khảo sát, phân tích và xây dựng hệ thống WMS mới.
- **Quyết định thực thi:** **Dừng hoàn toàn việc tìm kiếm Source Code / Database của phần mềm cũ** (các mục `LEG-01`–`LEG-07` ở bản `v0.2` được đóng theo xác nhận trực tiếp của Owner).

### 3.2. Trọng tâm khảo sát mới của `P0-T04` trên 3 file Excel hiện tại (Phân công 3 Worker)

> **Ràng buộc bắt buộc:** Đã hoàn tất `P0-T05` (`ACCEPTED` theo `DEC-21`) và mở khóa `P0-T04` (`DEC-22`). Các Agent chỉ đọc hồ sơ nhẹ `06_CHECKPOINTS/EXCEL_PROFILE_20261125/`; không sửa 3 file Excel gốc; không tự thiết kế DB chính thức hoặc viết code. Đồng thời bám sát `WMS-REQ-EXL-001` (`v1.0`, gồm chốt `4a` Manager đề xuất → Admin duyệt, `4b` cột chéo `AD`/`AB` chỉ hiển thị tham khảo, và bổ sung tính `SL cần đặt >= MIN` + xuất báo cáo Excel form 5 cột đỏ).

| Mã phân tích | Vai trò phụ trách | Phạm vi khảo sát & phân tích chuyên sâu 3 file Excel hiện tại | Đầu ra phân tích | Trạng thái |
|---|---|---|---|---|
| **EXL-BE-01** | **BACK-END – WMS** | Phân tích **cấu trúc dữ liệu** từng file/sheet (`HTMV1`, `HTMV2`, `Thẻ kho`): dòng tiêu đề lệch (`R4–R5` vs `R5–R6`), ánh xạ cột theo tiêu đề, kiểu dữ liệu, công thức/External Links, bảo toàn khóa mã vật tư text số `0` đầu, cột tồn chéo `AD`/`AB` (`4b`), cụm cột tính đặt hàng `AG:AK` (`HTMV1`) & `AE:AJ` (`HTMV2`). | `00_PROJECT_DOCUMENTS/P0_T04_EXCEL_ANALYSIS_BE.md` | `IN PROGRESS` |
| **EXL-BE-02** | **BACK-END – WMS** | Phân tích **quan hệ dữ liệu & phân luồng cứng H1/H2** (xử lý riêng mã có ở cả H1 & H2), tách dòng trùng thật vs `"Mã mới"`, cơ chế tự tính `SL cần đặt >= MIN` & form xuất Excel sau cập nhật (`REQ-EXL-PEND-11`), làm rõ `REQ-EXL-PEND-01, 03..07, 09..11` và **đánh giá khả năng chuyển đổi sang Database mới** *(chỉ đánh giá & đề xuất, chưa thiết kế DB chính thức hay tạo DB)*. | `00_PROJECT_DOCUMENTS/P0_T04_EXCEL_ANALYSIS_BE.md` | `IN PROGRESS` |
| **EXL-FE-01** | **FRONT-END – WMS** | Phân tích **quy trình sử dụng Excel hiện tại** & nhu cầu UI/UX cho 4 nhóm màn hình: (1) Nạp & đối chiếu tách luồng H1/H2 (hiển thị tham khảo cột chéo `AD`/`AB` theo `4b`); (2) Preview giữ nguyên & nhóm gần dòng trùng mã, đề xuất bổ sung mã mới xuống cuối; (3) Cảnh báo sai khác **6 yếu tố**, Hàng đợi phê duyệt duy nhất Admin (Manager đề xuất theo `4a`), Audit Trail **4 yếu tố**; (4) Màn hình & xuất báo cáo Excel sau cập nhật theo form 5 cột đỏ (`SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng`, `Thông tin cần sửa`). | `00_PROJECT_DOCUMENTS/P0_T04_EXCEL_ANALYSIS_FE.md` | `IN PROGRESS` |
| **EXL-QC-01** | **TESTER – WMS (Mode A)** | Kiểm định độc lập đầu ra `EXL-BE-01/02` & `EXL-FE-01` đối chiếu hồ sơ `P0-T05` & `WMS-REQ-EXL-001 v1.0`: toàn vẹn dữ liệu, trùng lặp, thiếu dữ liệu, rủi ro trộn chéo `H1↔H2`, bảo toàn mã số `0` đầu, RBAC (`4a`), tham khảo cột chéo (`4b`), tính `SL cần đặt >= MIN` & xuất báo cáo Excel, lập bộ tiêu chí kiểm thử đủ 7 nhóm QA gửi BOSS ghi vào `05_QC_REPORTS/`. | `05_QC_REPORTS/P0_T04_EXCEL_QC_REPORT.md` *(BOSS ghi theo Mode A)* | `PENDING (chờ BE+FE)` |

---

## 4. THIẾT KẾ TIẾP NHẬN EXCEL & `PARSE ONCE – PROFILE FOREVER` (`DEC-03`, `DEC-07`, `P0-T05 = ACCEPTED`)

### 4.1. Danh sách 3 workbook mẫu đã tiếp nhận tại `03_EXCEL_DATA/1. File vật tư lưu trữ/`
| STT | Tên đại diện | Tệp thực tế | Phiên bản & `SHA-256` (Bất biến 100%) | Trạng thái `P0-T05` |
|---|---|---|---|---|
| 1 | File vật tư nhà máy **HTMV1** | `Spare H1.xlsx` (`4,17 MB`) | `HTMV1_v20261125_1b767e42` (`1B767E42...83BC922`) | **`ACCEPTED`** |
| 2 | File vật tư nhà máy **HTMV2** | `Spare H2.xlsx` (`2,22 MB`) | `HTMV2_v20261125_f9798838` (`F9798838...5443089`) | **`ACCEPTED`** |
| 3 | File **Thẻ kho** | `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` (`6,88 MB`) | `THEKHO_v20261125_5e25c936` (`5E25C936...53E24AC`) | **`ACCEPTED`** |

> **Quy tắc bảo vệ tức thời:** Không tự ý chỉnh sửa file gốc; `.gitignore` đã xác minh chặn `03_EXCEL_DATA/*` và `*.xls*`; chỉ chạy trích xuất sau khi Owner cung cấp file và cho phép thực hiện.

### 4.2. Thiết kế đầy đủ 7 thành phần của cơ chế `Parse Once – Profile Forever`

| STT | Thành phần | Thiết kế kỹ thuật (mức đặc tả – chưa viết code) | Đầu ra / Vị trí lưu trữ | Mục tiêu kiểm soát |
|---|---|---|---|---|
| **1** | **SHA-256 (Định danh toàn vẹn)** | Tính mã băm `SHA-256` trên file gốc ngay khi tiếp nhận (không thay đổi nội dung file). Mọi thao tác về sau đối chiếu `SHA-256` trước: **nếu trùng khớp, bỏ qua hoàn toàn bước đọc lại file gốc**. | Sổ đăng ký hash (`excel_manifest.json` / bảng hash trong hồ sơ P0) | Chống đọc lại trùng lặp; phát hiện mọi thay đổi ngoài ý muốn trên file gốc. |
| **2** | **Versioning (Phiên bản nguồn & hồ sơ)** | Mỗi đợt nhận file gốc gắn mã phiên bản bất biến theo chuẩn `<NHÀ_MÁY/LOẠI>_vYYYYMMDD_<8_KÝ_TỰ_SHA256>` (ví dụ `HTMV1_v20261125_a1b2c3d4`). Mọi tệp hồ sơ trích xuất đều lưu kèm mã phiên bản nguồn (data lineage), không ghi đè phiên bản cũ. | Danh mục phiên bản trong hồ sơ cấu trúc & `06_CHECKPOINTS/` | Truy vết đầy đủ lịch sử thay đổi file Excel qua từng đợt khảo sát và vận hành P1. |
| **3** | **Schema Profile (Hồ sơ cấu trúc)** | Trích xuất **1 lần duy nhất** các siêu dữ liệu nhẹ (vài KB): danh sách sheet (kể cả sheet ẩn), vị trí dòng tiêu đề, tên cột nguyên bản, kiểu dữ liệu thống kê từng cột, tổng số dòng/cột, vùng gộp ô (`merged cells`), định dạng số/ngày, phân vùng **cột trong phạm vi WMS** vs **cột ngoài phạm vi bắt buộc giữ nguyên**. | `EXCEL_SCHEMA_PROFILE_<VERSION>.json` / `.md` (lưu gọn, không chứa toàn bộ dữ liệu gốc) | Worker chỉ đọc Schema Profile thay vì nạp hàng nghìn dòng Excel vào Context/Token. |
| **4** | **Formula Profile (Hồ sơ công thức)** | Trích xuất **1 lần duy nhất** danh sách cột/vùng có công thức: biểu thức công thức mẫu (pattern), tham chiếu nội bộ sheet/liên sheet/liên workbook (`external links`), phân biệt giá trị lưu sẵn (`cached value`) với công thức, nhận diện sự tồn tại của Macro/VBA (`.xlsm`) hoặc định dạng có điều kiện/Data Validation. | `EXCEL_FORMULA_PROFILE_<VERSION>.json` / `.md` | Ngăn rủi ro ghi đè làm hỏng công thức kế toán/kho hoặc cột ngoài phạm vi khi cập nhật ở P1. |
| **5** | **Extraction Integrity (Toàn vẹn trích xuất)** | Sau khi trích xuất, tự động tạo bảng đối chiếu toàn vẹn (reconciliation): tổng số sheet, tổng số dòng có dữ liệu, tổng số cột, số lượng ô trống / số `0` / thiếu mã vật tư / dòng trùng mã, tỷ lệ lỗi đọc kiểu dữ liệu. **Worker 3 (Tester – Mode A)** kiểm tra chéo mẫu ngẫu nhiên (sampling) đối chiếu với file gốc để xác nhận hồ sơ phản ánh trung thực 100%. | `EXTRACTION_INTEGRITY_<VERSION>.md` tại `05_QC_REPORTS/` *(Boss ghi ở Mode A)* | Đảm bảo không làm việc trên bản trích xuất sai lệch hoặc thiếu sót. |
| **6** | **Incremental Processing (Xử lý tăng dần)** | Khi Owner cung cấp phiên bản Excel mới (`SHA-256` khác bản trước): so sánh mức cấu trúc & công thức trước (`schema diff`, `formula diff`); chỉ trích xuất bổ sung các sheet/cột/nhóm dòng biến động hoặc mẫu biên mới phát sinh so với phiên bản trước, thay vì trích xuất và nạp lại toàn bộ lịch sử không đổi. | `EXCEL_DELTA_<OLD_VER>_TO_<NEW_VER>.md` | Giảm tối đa thời gian xử lý và mức tiêu thụ Token khi file Excel lớn cập nhật định kỳ. |
| **7** | **Checkpoint (Lưu điểm trạng thái)** | Đóng gói bộ ảnh chụp hồ sơ trích xuất đã xác minh toàn vẹn (`SHA-256 manifest` + `Schema Profile` + `Formula Profile` + `Integrity Report` + `Edge Cases Sample`) thành một **Data Profile Checkpoint** bất biến. Phiên làm việc mới của 3 Worker chỉ cần nạp checkpoint nhẹ này. | `06_CHECKPOINTS/EXCEL_PROFILE_<VERSION>/` *(không chứa bản sao dữ liệu thô nhạy cảm)* | Bảo toàn ngữ cảnh dài hạn qua các phiên làm việc và hỗ trợ quay lui đối chiếu. |

---

## 5. BỘ CÂU HỎI KHẢO SÁT CHI TIẾT THEO 5 NHÓM ĐẦU MỐI

### 5.1. Nhóm 1: IT Hạ tầng & Bảo mật (`STK-01`)

| Mã câu hỏi | Tham chiếu | Nội dung câu hỏi khảo sát | Vai trò khai thác | Bằng chứng cần thu thập | Trạng thái |
|---|---|---|---|---|---|
| **IT-01** | `VM-02` | Thông số chi tiết 3 máy chủ (**Central tại HTMV2**, **Local tại HTMV1**, **Local tại HTMV2**): CPU, RAM, dung lượng SSD/HDD trống, RAID, hệ điều hành (Windows Server / Linux / phiên bản), địa chỉ IP nội bộ hiện tại? | Worker 1 | Bảng kiểm kê cấu hình 3 máy chủ | `PENDING` |
| **IT-02** | `VM-02` | 3 máy chủ này dùng riêng cho WMS hay đang chạy chung dịch vụ khác (file server, ERP, AD...)? Có bộ lưu điện (UPS) và nguồn dự phòng khi mất điện không? | Worker 1 + Worker 3 | Xác nhận tài nguyên khả dụng & UPS | `PENDING` |
| **IT-03** | `VM-03` | Danh sách thiết bị mạng hiện có tại HTMV1 và HTMV2 (Router, Firewall, Core/Access Switch, Wi-Fi AP — hãng/model) và sơ đồ kết nối mạng hiện tại? | Worker 1 | Sơ đồ mạng sơ bộ / danh sách thiết bị | `PENDING` |
| **IT-04** | `VM-03` | IT có cho phép và có khả năng cấu hình **cô lập mạng WMS** (VLAN riêng, ACL/Firewall rule) để hạn chế ảnh hưởng mạng công ty không? Quy trình xin phê duyệt thay đổi mạng của IT như thế nào? | Worker 1 | Chính sách phê duyệt mạng của IT | `PENDING` |
| **IT-05** | `VM-10` | Hiện công ty có NAS, ổ cứng dự phòng hoặc dịch vụ lưu trữ đám mây nào không? Ai vận hành kiểm tra Backup/Restore định kỳ? Yêu cầu bảo mật khi lưu backup ngoài site (nếu dùng cloud trong khung 2–4 triệu/năm)? | Worker 1 + Worker 3 | Chính sách backup & lưu trữ IT | `PENDING` |
| **IT-06** | `GAP-06`, `GAP-07` | Cấu hình tiêu chuẩn PC/Laptop của người dùng kho (OS Windows 10/11, trình duyệt Chrome/Edge/phiên bản, quyền cài đặt phần mềm — User thường có quyền Admin cục bộ không)? | Worker 2 + Worker 1 | Danh mục chuẩn máy trạm PC/Laptop | `PENDING` |
| **IT-07** | `GAP-07` | Chính sách IT đối với cài đặt phần mềm nội bộ (định hướng cho P6 sau khi Web Demo được nghiệm thu & cho phép): yêu cầu chứng chỉ SSL/HTTPS nội bộ (Internal CA hay tự ký), yêu cầu chữ ký số (code signing), whitelist antivirus/firewall, mở port nội bộ? | Worker 1 + Worker 2 | Quy định an ninh CNTT nội bộ | `PENDING` |
| **IT-08** | `GAP-04` | Đội IT nội bộ quen thuộc và có khả năng hỗ trợ vận hành công nghệ/CSDL nào (Windows/Linux, PostgreSQL/SQL Server/SQLite, Docker/Native service...)? Máy phát triển/chạy thử nào sẽ được dùng ở P1? | Worker 1 | Xác nhận năng lực vận hành IT | `PENDING` |

### 5.2. Nhóm 2: Mạng `Mas-aio` (`STK-02` – Nhà cung cấp & IT)

| Mã câu hỏi | Tham chiếu | Nội dung câu hỏi khảo sát | Vai trò khai thác | Bằng chứng cần thu thập | Trạng thái |
|---|---|---|---|---|---|
| **NET-01** | `VM-01` | `Mas-aio` chính xác là dịch vụ/giải pháp gì (Leased Line, MPLS, SD-WAN, VPN qua Internet, mạng nội bộ quang riêng, hay dịch vụ của nhà cung cấp nào)? | Worker 1 | Tài liệu kỹ thuật / hợp đồng dịch vụ `Mas-aio` | `PENDING` |
| **NET-02** | `VM-01` | Đường truyền `Mas-aio` có kết nối **trực tiếp** giữa Local Server HTMV1 và Local/Central Server HTMV2 không? Khi **Internet công ty mất**, kết nối `Mas-aio` giữa 2 nhà máy có còn hoạt động không? | Worker 1 + Worker 3 | Xác nhận topology & độ độc lập với Internet | `PENDING` |
| **NET-03** | `VM-01` | Băng thông cam kết (Upload/Download), độ trễ (latency), tỷ lệ mất gói và cam kết SLA/thời gian khắc phục sự cố của `Mas-aio` là bao nhiêu? Tần suất thực tế bị mất kết nối hiện tại? | Worker 1 + Worker 3 | Thông số SLA & lịch sử gián đoạn | `PENDING` |
| **NET-04** | `VM-01` | Cơ chế bảo mật trên đường truyền `Mas-aio` (mã hóa đường truyền sẵn có hay cần WMS tự mã hóa TLS/VPN), chính sách định tuyến (static IP/subnet) và chi phí phát sinh (nếu có khi mở rộng kết nối)? | Worker 1 | Bảng thông số route, bảo mật & chi phí | `PENDING` |

### 5.3. Nhóm 3: Quản lý & Vận hành kho `HTMV1` (`STK-03`)

| Mã câu hỏi | Tham chiếu | Nội dung câu hỏi khảo sát | Vai trò khai thác | Bằng chứng cần thu thập | Trạng thái |
|---|---|---|---|---|---|
| **H1-01** | `GAP-02` | Trong file Excel `HTMV1` và `Thẻ kho`: file có bao nhiêu sheet, sheet nào dùng để đối chiếu/cập nhật, dòng tiêu đề nằm ở dòng nào, có cột nào **ngoài phạm vi WMS nhưng bắt buộc giữ nguyên** (công thức, ghi chú, màu sắc, định dạng)? Quy trình nhập/cập nhật Excel hiện tại thực hiện theo bước nào và tần suất bao lâu? | Worker 1 + Worker 2 + Worker 3 | 3 file mẫu + xác nhận từ Quản lý kho HTMV1 | `PENDING` |
| **H1-02** | `VM-06` | Tại HTMV1, cần xử lý thế nào cho từng tình huống: (a) Ô số lượng để trống; (b) Ô số lượng bằng `0`; (c) Thiếu mã vật tư; (d) Có trong file `HTMV1` nhưng thiếu trong `Thẻ kho` và ngược lại? Trường hợp nào **chặn (BLOCK)**, trường hợp nào **cảnh báo (WARN)** và ai có quyền bổ sung? | Worker 1 + Worker 3 | Bảng quy tắc xử lý ngoại lệ dữ liệu | `PENDING` |
| **H1-03** | `VM-07` | Khi cùng một mã vật tư xuất hiện nhiều dòng trong file HTMV1: tiêu chí nào là **dòng trùng hợp lệ** (ví dụ khác vị trí/Lot/trạng thái) và tiêu chí nào là **dòng trùng cần gộp**? Khi gộp thì từng cột xử lý thế nào (cộng dồn, lấy lớn nhất/nhỏ nhất, nối chuỗi hay chọn thủ công)? | Worker 1 + Worker 2 + Worker 3 | Bảng quy tắc gộp theo từng loại cột | `PENDING` |
| **H1-04** | `VM-05`, `GAP-03` | Quy trình tính đề xuất mua vật tư tại HTMV1: có bao nhiêu mức ưu tiên (mức 1, mức 2, mức 3...)? Công thức chính xác của **mức ưu tiên 2** (cơ sở tính tỷ lệ bước 1% là dựa trên `Min`, `Max`, tồn hiện tại hay định mức?) và quy tắc làm tròn ra số nguyên (làm tròn lên `CEIL`, làm tròn chuẩn `ROUND` hay quy tắc riêng)? Xin **2–3 ví dụ tính tay thực tế**. | Worker 1 + Worker 3 | Công thức văn bản + 2–3 ví dụ tính tay đã xác nhận | `PENDING` |
| **H1-05** | `VM-08` | Khi Manager HTMV1 thêm mã vật tư mới trong phạm vi HTMV1: những trường nào bắt buộc nhập? Có quy tắc đặt mã vật tư chuẩn (prefix, độ dài, ký tự) và quy trình kiểm tra trùng mã với HTMV2 không? | Worker 1 + Worker 2 | Danh sách trường bắt buộc & chuẩn mã vật tư | `PENDING` |
| **H1-06** | `VM-09` | **Báo cáo P1 riêng cho HTMV1**: muốn hiển thị toàn bộ danh mục vật tư hay chỉ vật tư cần chú ý (dưới Min / có đề xuất mua / có lỗi QC)? Cấu trúc cột cuối cùng, thứ tự sắp xếp, bộ lọc và định dạng xuất (Excel/PDF/xem web) mong muốn? | Worker 2 + Worker 1 | Mẫu báo cáo mong muốn của HTMV1 | `PENDING` |
| **H1-07** | `GAP-05` | Khung nghiệp vụ P2–P3 tại HTMV1: phân cấp vị trí (`Kho → Khu vực → Kệ → Vị trí`), nhóm vật tư nào bắt buộc theo dõi **Lot/Serial**, cách ghi nhận **người giữ/sử dụng**, **giá mua / giá thu hồi / chi phí sửa chữa**, và các bước phê duyệt nhập/xuất/thu hồi/sửa chữa/kiểm kê? | Worker 1 + Worker 2 | Mô tả luồng nghiệp vụ kho HTMV1 | `PENDING` |
| **H1-08** | `GAP-06` | Tại HTMV1 có bao nhiêu người dùng dự kiến (theo từng vai trò), số người dùng đồng thời cao điểm, loại thiết bị thao tác (PC bàn/Laptop/máy quét mã vạch/máy in tem), và khi mất mạng sang HTMV2 thì nghiệp vụ nào **bắt buộc vẫn phải chạy được tại chỗ**? | Worker 2 + Worker 1 + Worker 3 | Danh sách vai trò, số lượng user & nghiệp vụ offline cốt lõi | `PENDING` |

### 5.4. Nhóm 4: Quản lý & Vận hành kho `HTMV2` (`STK-04`)

| Mã câu hỏi | Tham chiếu | Nội dung câu hỏi khảo sát | Vai trò khai thác | Bằng chứng cần thu thập | Trạng thái |
|---|---|---|---|---|---|
| **H2-01** | `GAP-02` | Cấu trúc file Excel `HTMV2` và `Thẻ kho` có giống hoàn toàn HTMV1 hay có cột/sheet/quy tắc riêng nào khác? Có cột ngoài phạm vi nào bắt buộc giữ nguyên không? Quy trình thao tác Excel & tần suất cập nhật tại HTMV2? | Worker 1 + Worker 2 + Worker 3 | So sánh cấu trúc thực tế HTMV2 vs HTMV1 | `PENDING` |
| **H2-02** | `VM-05`, `VM-06`, `VM-07`, `VM-08` | Các quy tắc P1 tại HTMV2 (công thức mức ưu tiên 2, làm tròn, ô trống vs số 0, gộp dòng trùng, trường bắt buộc thêm mã mới) có **thống nhất 100%** với HTMV1 hay có ngoại lệ riêng cho HTMV2? | Worker 1 + Worker 3 | Xác nhận thống nhất hoặc bảng ngoại lệ | `PENDING` |
| **H2-03** | `VM-09` | **Báo cáo P1 riêng cho HTMV2**: hiển thị toàn bộ hay chỉ vật tư cần chú ý? Cấu trúc cột cuối cùng và yêu cầu lọc/xuất báo cáo có khác HTMV1 không? | Worker 2 + Worker 1 | Mẫu báo cáo mong muốn của HTMV2 | `PENDING` |
| **H2-04** | `GAP-05`, `VM-04` | **Quy trình chuyển vật tư giữa HTMV1 ↔ HTMV2**: các bước tạo phiếu xuất chuyển, duyệt, vận chuyển, xác nhận nhận hàng, xử lý chênh lệch khi giao/nhận và trường hợp mất kết nối giữa 2 nhà máy khi đang chuyển hàng? | Worker 1 + Worker 2 + Worker 3 | Sơ đồ quy trình chuyển kho liên nhà máy | `PENDING` |
| **H2-05** | `GAP-06` | Tại HTMV2 có bao nhiêu người dùng dự kiến theo vai trò, số người dùng đồng thời cao điểm, thiết bị sử dụng (PC/Laptop/máy quét), và kịch bản thao tác nếu Central Server gặp sự cố nhưng Local Server HTMV2 vẫn hoạt động? | Worker 2 + Worker 1 + Worker 3 | Danh sách vai trò, số lượng user & kịch bản dự phòng | `PENDING` |

### 5.5. Nhóm 5: Quản trị hệ thống & Phê duyệt (`STK-05 – Admin`)

| Mã câu hỏi | Tham chiếu | Nội dung câu hỏi khảo sát | Vai trò khai thác | Bằng chứng cần thu thập | Trạng thái |
|---|---|---|---|---|---|
| **ADM-01** | `VM-04` | Chốt nguyên tắc **Quyền sở hữu dữ liệu (Data Ownership)** và **xử lý xung đột đồng bộ**: (a) Dữ liệu tồn kho/giao dịch mỗi nhà máy do Local Server nhà máy đó sở hữu tuyệt đối hay Central được sửa trực tiếp? (b) Khi cùng 1 mã vật tư danh mục chung bị sửa ở 2 nơi lúc mất mạng thì ưu tiên theo quy tắc nào (đưa vào hàng đợi Admin duyệt thủ công, không tự ghi đè)? | Worker 1 + Worker 3 | Văn bản chốt quy tắc sở hữu dữ liệu & conflict | `PENDING` |
| **ADM-02** | `VM-07`, `VM-05` | Xác nhận luồng **Admin xem Preview & duyệt gộp dòng** trong P1: màn hình Preview cần hiển thị thông tin gì để Admin ra quyết định nhanh và an toàn (so sánh trước/sau, nguồn dòng, cảnh báo QC, nút từ chối toàn bộ hay theo nhóm)? | Worker 2 + Worker 1 | Xác nhận yêu cầu màn hình Preview/Merge | `PENDING` |
| **ADM-03** | `VM-11` | Quy trình **đăng ký, phê duyệt và thu hồi PC/Laptop** truy cập hệ thống: khi thiết bị mới đăng nhập thì định danh thiết bị bằng tiêu chí nào, luồng gửi yêu cầu → Admin duyệt → thu hồi khi mất/đổi máy? Danh sách vai trò và tài khoản thực tế dự kiến? | Worker 1 + Worker 2 + Worker 3 | Quy trình duyệt thiết bị & ma trận RBAC | `PENDING` |
| **ADM-04** | `VM-10` | Chính sách lưu trữ dài hạn: thời hạn lưu **Audit log**, **các phiên bản file Excel P1** và **bản Backup DB** (ví dụ 3 năm / 5 năm / vô thời hạn)? Yêu cầu **RPO** và **RTO**? Xác nhận khung ngân sách **2–4 triệu VNĐ/năm** áp dụng riêng cho lưu trữ dài hạn. | Worker 1 + Worker 3 | Xác nhận RPO/RTO, thời hạn lưu & ngân sách | `PENDING` |
| **ADM-05** | `P5`, `P6` | Kỳ vọng đối với **Web Demo (P5)** và định hướng **đóng gói/cài đặt (P6)** trên máy được Admin duyệt (chỉ ghi nhận yêu cầu kiến trúc; thực thi P6 khóa chặt theo chuỗi `Web Demo → Người dùng kiểm thử → Người dùng nghiệm thu → Người dùng ra lệnh rõ ràng → P6 đóng gói và cài đặt`, không tự mặc định công nghệ đóng gói)? | Worker 2 + Worker 1 | Xác nhận yêu cầu trải nghiệm đầu cuối P5/P6 | `PENDING` |
| **ADM-06** | `VM-12` | Xác nhận lại phạm vi **Mobile (Android/iOS)** ở trạng thái `DEFERRED`: trong tương lai nếu mở rộng Mobile sẽ ưu tiên nhóm thao tác nào (tra cứu, kiểm kê, quét mã, duyệt phiếu...) để Worker 1 thiết kế API tương thích ngay từ đầu? | Worker 1 | Ghi nhận định hướng API tương thích (chưa triển khai) | `DEFERRED` |

### 5.6. Câu hỏi bổ sung chốt quy tắc bài toán Excel & Báo cáo đặt vật tư (`WMS-REQ-EXL-001 v1.0` – `DEC-21`)
> *Ghi chú:* `REQ-EXL-PEND-02` (cột tồn chéo `AD`/`AB` chỉ hiển thị tham khảo, không tính vào tồn kho quản lý, không tự sửa/đồng bộ) và `REQ-EXL-PEND-08` (Manager gửi đề xuất, Admin duyệt mới được bổ sung) đã chốt **`RESOLVED`**. 9 mục còn lại cần chốt sau `P0-T04`:
> - **`REQ-EXL-PEND-01`:** Tiêu chí định lượng phân biệt dòng `THEKHO` thuộc H1 / H2 / cả hai (`E`/`F > 0`, kho con `G:J`/`L:R`, hay khối `T:Y`/`Z:AF`).
> - **`REQ-EXL-PEND-03`, `04`, `05`, `09`:** Trường đối chiếu sai khác 6 yếu tố & chuẩn hóa `NBSP`/khoảng trắng; xử lý `386+`/`2.291` dòng `"Mã mới"`; vai trò Sheet 1 vs Sheet 2 `THEKHO` (`23` mã trùng S1, `18` dòng cuối ngoài `SUM`); ma trận ô trống / `0` cứng / `"0"` / `" "` / `#N/A`.
> - **`REQ-EXL-PEND-06`, `07`, `10`:** Thứ tự sắp xếp phụ dòng cùng mã & phạm vi áp dụng; bộ trường điền sẵn & kế thừa công thức khi thêm mã mới xuống cuối; cơ chế DB/xuất file phiên bản mới & xử lý `10 External Links`.
> - **`REQ-EXL-PEND-11`:** Chốt danh sách cột trái đầy đủ đi kèm 5 cột đỏ (`SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng`, `Thông tin cần sửa` – gồm bổ sung cột `Thông tin cần sửa` cho `HTMV2`), điều kiện lọc dòng xuất Excel, công thức chính xác tính `SL cần đặt >= MIN` theo mức ưu tiên (`DEC-13`) và quy tắc xử lý dòng trống `Min` trên `HTMV2`.

---

## 6. CƠ CHẾ QUẢN LÝ TASK & BÀN GIAO 3 WORKER (ĐỒNG BỘ `AI_COLLABORATION_PROTOCOL.md v0.2`)

Toàn bộ cơ chế giao việc, 8 trường Task Contract + `Allowed Files`, File Ownership Lock, phân biệt điều phối **Song song / Tuần tự**, **Tester Mode A mặc định (`EnableWriteTools=false`)**, chuẩn `BUG-ID` + Anti-Spin Rule tối đa 2 vòng và **Session Checkpoint** tuân thủ chặt `00_PROJECT_DOCUMENTS/AI_COLLABORATION_PROTOCOL.md` (`v0.2 – APPROVED WITH CONDITIONS`).

### 6.1. Bảng Task Contract khảo sát P0 (đầy đủ 8 trường + Chế độ điều phối)

| Task ID | Owner | Receiver | Chế độ điều phối | Status | Input bắt buộc | Output | Acceptance Criteria & Handoff / Failure Handling |
|---|---|---|---|---|---|---|---|
| **P0-T05** | **Antigravity Boss** + **BACK-END** | BOSS → **TESTER (Mode A)** → Owner | **Đã hoàn tất trước `P0-T04`** | `ACCEPTED` | 3 file mẫu `HTMV1`, `HTMV2`, `Thẻ kho` tại `03_EXCEL_DATA/` | 21 tệp tại `06_CHECKPOINTS/EXCEL_PROFILE_20261125/` + 3 báo cáo `05_QC_REPORTS/EXTRACTION_INTEGRITY_*.md` | Đạt `PASS` 3/3 Workbook (0 lỗi mở) & Owner nghiệm thu `ACCEPTED` theo `DEC-21`. Không chạy lại. |
| **P0-T04** | **BACK-END + FRONT-END + TESTER (Mode A)** *(theo `DEC-02`, `DEC-21`, `DEC-22`)* | BOSS → Owner | **BE & FE chạy Song song** *(file tách biệt)*; **Tester kiểm định Tuần tự** | `IN PROGRESS` | Hồ sơ nhẹ `06_CHECKPOINTS/EXCEL_PROFILE_20261125/` + `WMS-REQ-EXL-001 v1.0` | `P0_T04_EXCEL_ANALYSIS_BE.md`, `P0_T04_EXCEL_ANALYSIS_FE.md`, `05_QC_REPORTS/P0_T04_EXCEL_QC_REPORT.md` | Không đọc/sửa Excel gốc; không tự thiết kế DB chính thức/viết code; đối chiếu khớp 100% số liệu `P0-T05`; mọi mục chưa xác minh ghi `PENDING`; Tester Mode A kiểm định độc lập (`0` file sửa). |
| **P0-T06** | **Worker 1 (Back-End)** | Boss → **Worker 2** & **Worker 3** | **Song song** được phần hạ tầng độc lập với khảo sát client `P0-T07`; **Tuần tự trước** phần ghép UX báo cáo `P0-T07` | `NOT STARTED` | Câu trả lời 5 đầu mối (`IT`, `Mas-aio`, `HTMV1`, `HTMV2`, `Admin`) + kết quả `P0-T04`/`P0-T05` | `P0_ARCHITECTURE_AND_INFRA.md` + phần lõi `P0_EXCEL_AND_BUSINESS_RULES.md` + đề xuất Tech Stack | Đóng hoặc gắn rõ `PENDING` cho `VM-01`–`VM-11`; bảo toàn 3 máy chủ; tách rõ chi phí hạ tầng vs lưu trữ 2–4 triệu/năm. Có giả định ngầm → Tester gắn `FAILED` trả về W1. |
| **P0-T07** | **Worker 2 (Front-End)** *(theo `DEC-05`)* | Boss → **Worker 1** & **Worker 3** | **2 chặng:** (a) Khảo sát thiết bị/mẫu báo cáo **Song song** `P0-T06`; (b) Chốt luồng màn hình **Tuần tự sau** đặc tả lõi `P0-T06` | `NOT STARTED` | Mẫu báo cáo 2 nhà máy + dữ liệu thiết bị IT + kết quả `EXL-FE-01` + đặc tả lõi W1 được Boss xác nhận | `P0_UX_AND_CLIENT_SURVEY.md` (thiết bị PC/Laptop, luồng Preview/gộp dòng, trạng thái Offline/Sync, mẫu báo cáo P1, đầu vào P6) | Khớp 100% quy tắc nghiệp vụ W1; không suy diễn công thức; không mặc định công nghệ đóng gói P6. Lệch trường dữ liệu → `FAILED` trả về W2. |
| **P0-T08** | **Worker 3 (Tester – Mode A)** | **Boss** *(ghi `05_QC_REPORTS/`)* → Owner | **Tuần tự sau** khi Boss cố định phiên bản đầu ra `P0-T04`..`P0-T07` | `NOT STARTED` | Phiên bản cố định của `P0-T04`..`P0-T07` + Excel Profile | `MASTER_TEST_STRATEGY.md` & `05_QC_REPORTS/P0_QC_AUDIT.md` *(Boss ghi theo Mode A)* | Kiểm chứng chéo mọi mục `Đã xác nhận`/`PENDING`; đủ kịch bản biên P1 & kịch bản bắt buộc P5 (30–50+ user, đứt mạng, lỗi server, backup/restore); không cấp `PASS` khi thiếu bằng chứng. |
| **P0-T09** | **Antigravity Boss** | **Owner** | **Tuần tự cuối cùng** sau `P0-T08 = PASS` | `NOT STARTED` | Kết quả `PASS` của `P0-T08` + quyết định Owner cho `DEC-08`–`DEC-16` | Hồ sơ nghiệm thu P0 + `MASTER_IMPLEMENTATION_PLAN.md` + cập nhật `PROJECT_STATE.md`/`DECISION_LOG.md` + Session Checkpoint | 100% hạng mục phân loại rõ; chờ Owner cấp **`ACCEPTED`** cho P0 trước khi mở khóa P1. |

---

## 7. CHANGE LOG (`v0.1 → v1.0`)

| Phiên bản | Ngày | Mục chỉnh sửa | Nội dung thay đổi |
|---|---|---|---|
| `v0.1` | 2026-11-25 | Khởi tạo | Tạo bảng hỏi khảo sát 5 nhóm đầu mối và khung Task Contract ban đầu. |
| `v0.2` | 2026-11-25 | Mục 1, 3, 4, 6 | Làm rõ `DEC-18`, mở rộng `LEG-01`–`07`, hoàn thiện 7 thành phần `Parse Once – Profile Forever`, khung 8 trường bàn giao & khóa P6 5 bước. |
| `v1.0` | 2026-11-25 | Toàn văn (`DEC-18`, `DEC-02`, `DEC-20`) | Nâng lên **`v1.0 (Approved)`** theo `DEC-18`; cập nhật Mục 3 theo **`DEC-02 = APPROVED (RESOLVED)`** (dừng tìm kiếm source code/DB cũ, chuyển trọng tâm `P0-T04` sang phân tích 3 file Excel cho Worker 1/2/3: `EXL-BE-01`, `EXL-BE-02`, `EXL-FE-01`, `EXL-QC-01`); đồng bộ Mục 6 với `AI_COLLABORATION_PROTOCOL.md v0.2` (Mode A mặc định & điều phối Song song/Tuần tự). |
| `v1.1` | 2026-11-25 | Mục 3, 4, 5.6, 6.1 | Đồng bộ `DEC-21` & `DEC-22`: ghi nhận **`P0-T05 = ACCEPTED`** (3 file mẫu kèm SHA-256), mở khóa **`P0-T04 = IN PROGRESS`**, bổ sung Mục 5.6 chốt `REQ-EXL-PEND-02`/`08` & 9 mục `REQ-EXL-PEND` còn lại (bao gồm `REQ-EXL-PEND-11` form xuất báo cáo Excel 5 cột đỏ & công thức `SL cần đặt >= MIN`). |
