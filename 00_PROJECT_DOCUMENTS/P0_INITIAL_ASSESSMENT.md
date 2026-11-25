# P0 – BÁO CÁO ĐÁNH GIÁ KHỞI TẠO & KẾ HOẠCH KHẢO SÁT DỰ ÁN WMS (HTMV1 & HTMV2)

- **Mã tài liệu:** `WMS-P0-INIT-001`
- **Phiên bản:** `v0.1 (Draft – Chờ người dùng duyệt)`
- **Ngày lập:** `2026-11-25`
- **Căn cứ:** `00_PROJECT_DOCUMENTS/WMS_MASTER_ROADMAP.xlsx.xlsx` *(tên file thực tế trên đĩa; yêu cầu ghi `WMS_MASTER_ROADMAP.xlsx`)*
- **Trạng thái giai đoạn P0:** `NOT STARTED` *(Mới hoàn thành bước đánh giá khởi tạo và đề xuất kế hoạch khảo sát; chưa thực hiện khảo sát thực địa và chưa nghiệm thu P0)*
- **Trạng thái tổng thể P0–P6:** Tất cả giai đoạn `P0`–`P6` đều ở trạng thái `NOT STARTED` theo Master Roadmap.

> **Nguyên tắc lập báo cáo:** Tuân thủ nghiêm giới hạn quyền P0 — không viết mã nguồn, không tạo Database, không triển khai ứng dụng, không tải/cài thêm phần mềm, không thay đổi cấu trúc Workspace hiện tại, không suy diễn thông tin chưa có và không đánh dấu hoàn thành hạng mục chưa kiểm chứng.

---

## MỤC LỤC

1. [Tóm tắt phân loại 5 nhóm thông tin](#1-tóm-tắt-phân-loại-5-nhóm-thông-tin)
2. [Hiện trạng Workspace và môi trường máy làm việc](#2-hiện-trạng-workspace-và-môi-trường-máy-làm-việc)
3. [Tổng hợp đầy đủ 4 Sheet trong WMS_MASTER_ROADMAP](#3-tổng-hợp-đầy-đủ-4-sheet-trong-wms_master_roadmap)
4. [Tổng hợp mục tiêu, phạm vi và lộ trình P0–P6](#4-tổng-hợp-mục-tiêu-phạm-vi-và-lộ-trình-p0p6)
5. [Danh sách thông tin còn thiếu cần khảo sát](#5-danh-sách-thông-tin-cần-xác-minh--còn-thiếu-cần-khảo-sát)
6. [Phân công nhiệm vụ khảo sát P0 cho Front-End, Back-End và Tester](#6-phân-công-nhiệm-vụ-khảo-sát-p0-cho-front-end-back-end-và-tester)
7. [Đề xuất quy trình phối hợp, bàn giao và nghiệm thu giữa 3 Agent](#7-đề-xuất-quy-trình-phối-hợp-bàn-giao-và-nghiệm-thu-giữa-3-agent)
8. [Cơ chế quản lý Context, Token và file Excel dung lượng lớn](#8-cơ-chế-quản-lý-context-token-và-file-excel-dung-lượng-lớn)
9. [Đề xuất cấu trúc tài liệu quản lý dự án](#9-đề-xuất-cấu-trúc-tài-liệu-quản-lý-dự-án)
10. [Rủi ro đã nhận diện & Phương án kiểm soát](#10-rủi-ro-đã-nhận-diện--phương-án-kiểm-soát)
11. [Danh mục các nội dung cần người dùng quyết định](#11-danh-mục-các-nội-dung-cần-người-dùng-quyết-định)

---

## 1. TÓM TẮT PHÂN LOẠI 5 NHÓM THÔNG TIN

### 1.1. Đã xác nhận (Confirmed)
- **Workspace dự án** nằm tại `E:\0000. PHẦN MỀM KHO\1. WMS_PROJECT`, gồm đúng **7 thư mục cấp 1**: `00_PROJECT_DOCUMENTS`, `01_SOURCE_CODE`, `02_DATABASE`, `03_EXCEL_DATA`, `04_BACKUP`, `05_QC_REPORTS`, `06_CHECKPOINTS`.
- **Tài liệu duy nhất hiện có** trong Workspace là `00_PROJECT_DOCUMENTS/WMS_MASTER_ROADMAP.xlsx.xlsx` (dung lượng `16.173 bytes`, tạo bằng `openpyxl`, tạo ngày `2026-11-24T12:52:17Z`, chỉnh sửa cuối `2026-11-24T12:52:41Z`).
- **6 thư mục còn lại** (`01_SOURCE_CODE` đến `06_CHECKPOINTS`) hiện **trống hoàn toàn**; thư mục gốc **chưa khởi tạo Git** (không có thư mục `.git`).
- **Nội dung Master Roadmap** đã được đọc đầy đủ cả **4 sheet**: `Lộ trình tổng thể`, `Thông tin cần xác minh`, `Quản trị & nghiệm thu`, `Hướng dẫn sử dụng`.
- **Định hướng triển khai** trong Roadmap là **Phương án A: thiết kế tổng thể, triển khai tuần tự** qua 7 giai đoạn **P0 → P6** (hiện tất cả ở trạng thái `NOT STARTED`).
- **Mô hình máy chủ định hướng** gồm: **1 Central Server đặt tại HTMV2 + 1 Local Server tại HTMV1 + 1 Local Server tại HTMV2**; Local Server phục vụ nghiệp vụ cốt lõi khi mất kết nối và đồng bộ lại khi có liên kết.
- **Định hướng chi phí**: ưu tiên miễn phí trong giai đoạn xây dựng/chạy thử; mục tiêu **2–4 triệu VNĐ/năm** cho lưu trữ dài hạn; các chi phí hạ tầng khác tách riêng và xác minh trước khi mua.
- **Định hướng giao diện & triển khai**: xây dựng và nghiệm thu bản **Web Demo** trước (P1–P5), sau đó mới đóng gói & cài đặt lên các máy được Admin phê duyệt (P6); Mobile (Android/iOS) ở trạng thái `DEFERRED` (mở rộng sau, chỉ thiết kế API tương thích).
- **Môi trường máy làm việc hiện tại** (kiểm tra chỉ đọc, không cài đặt): Windows PowerShell `5.1.19041.6456` và `Git` (`C:\Program Files\Git\cmd\git.exe`) có sẵn; các công cụ `python`, `py`, `node`, `npm`, `dotnet`, `java`, `docker`, `sqlcmd`, `psql`, `mysql`, `sqlite3`, `code` **không tìm thấy trong PATH**.
- **Ghi nhận sai lệch nhỏ về tên file & văn bản trong Roadmap**:
  1. Tên file thực tế bị lặp đuôi mở rộng: `WMS_MASTER_ROADMAP.xlsx.xlsx` (chưa đổi tên để tuân thủ giới hạn không tự ý sửa Workspace).
  2. Sheet `Hướng dẫn sử dụng` (dòng 4) ghi `Lộ trình tổng thể: P0–P5`, trong khi Sheet `Lộ trình tổng thể` thực tế gồm **P0–P6** và chính dòng 9 Sheet `Hướng dẫn sử dụng` cũng nêu bước cuối là **P6**.

### 1.2. Chưa xác minh (Unverified)
- **Hiện trạng code và Database cũ** (có tồn tại ngoài Workspace hiện tại hay dự án làm mới hoàn toàn).
- **3 file Excel nghiệp vụ thực tế** (`HTMV1`, `HTMV2`, `Thẻ kho`): chưa có trong `03_EXCEL_DATA`; chưa rõ dung lượng, số sheet, dòng tiêu đề, kiểu dữ liệu, công thức, ô gộp, mật khẩu bảo vệ hay chất lượng dữ liệu thực tế.
- **11 hạng mục trạng thái `OPEN`** trong Sheet `Thông tin cần xác minh` (mạng Mas-aio, cấu hình 3 máy chủ, thiết bị mạng/cô lập mạng WMS, quy tắc xung đột đồng bộ, công thức mức ưu tiên 2 & làm tròn, quy tắc ô trống/0/thiếu mã/thiếu bản ghi, quy tắc dòng trùng/gộp, trường bắt buộc khi thêm mã vật tư mới, mẫu báo cáo P1, chính sách lưu trữ Audit/Excel/Backup & RPO/RTO, quy trình phê duyệt thiết bị & danh sách tài khoản).
- **1 hạng mục trạng thái `DEFERRED`**: phạm vi Mobile Android/iOS ở giai đoạn mở rộng.
- **Công nghệ nền tảng (Tech Stack)** cho Back-End, Front-End, Database, cơ chế đồng bộ và phương thức đóng gói P6 (Roadmap yêu cầu khảo sát và chốt trong PLAN, không tự mặc định).
- **Chi tiết nghiệp vụ P2–P4**: quy trình chuyển vật tư liên nhà máy HTMV1 ↔ HTMV2, phân cấp phê duyệt, quy tắc Lot/Serial, giá mua/giá thu hồi/chi phí sửa chữa, danh sách vai trò và ma trận phân quyền chi tiết.
- **Môi trường người dùng đầu cuối**: cấu hình PC/Laptop, hệ điều hành, trình duyệt, độ phân giải, số lượng truy cập đồng thời thực tế (Roadmap nêu mục tiêu kiểm thử `30–50+ người dùng`), thiết bị quét mã vạch/QR (nếu có).
- **Các công cụ phát triển trên máy hiện tại/máy chủ đích**: chưa xác minh có cài ngoài biến môi trường `PATH` hay không, hoặc dự án sẽ phát triển trên máy nào.

### 1.3. Rủi ro (Risks)
*(Chi tiết ma trận đánh giá và biện pháp kiểm soát xem tại [Mục 10](#10-rủi-ro-đã-nhận-diện--phương-án-kiểm-soát))*
- Rủi ro hạ tầng mạng (`Mas-aio` chưa rõ bản chất kỹ thuật, Internet thường mất, chưa khảo sát thiết bị mạng/cô lập VLAN).
- Rủi ro đồng bộ phân tán & xung đột dữ liệu giữa 1 Central + 2 Local Server khi mất kết nối.
- Rủi ro dữ liệu Excel thực tế phức tạp/dung lượng lớn/sai cấu trúc chưa được nhìn thấy trước khi thiết kế P1.
- Rủi ro sai lệch nghiệp vụ tính toán đề xuất mua (công thức mức 2, làm tròn, ô trống vs số 0, gộp dòng).
- Rủi ro thiếu đồng bộ phạm vi giữa 3 Agent hoặc làm hỏng chức năng đã `PASS`/`ACCEPTED` do chưa khởi tạo Git và chưa có hợp đồng bàn giao.
- Rủi ro chi phí lưu trữ dài hạn vượt khung 2–4 triệu VNĐ/năm hoặc phát sinh chi phí hạ tầng/bản quyền chưa lường trước.
- Rủi ro tràn Context/Token khi xử lý nhiều file Excel dung lượng lớn và nhiều vòng trao đổi giữa các Agent.
- Rủi ro thiếu bộ công cụ phát triển/runtime trên máy hiện tại (chưa thấy Python/Node/.NET/Docker trong PATH).

### 1.4. Đề xuất (Proposals)
- **Kế hoạch khảo sát P0 theo 3 luồng chuyên môn** (Back-End, Front-End, Tester) do Antigravity điều phối ([Mục 6](#6-phân-công-nhiệm-vụ-khảo-sát-p0-cho-front-end-back-end-và-tester)), bổ sung vai trò khảo sát UX/thiết bị đầu cuối cho Front-End ngay từ P0.
- **Quy trình phối hợp – bàn giao – nghiệm thu chuẩn hóa giữa 3 Agent** với Task Contract, hợp đồng API/Schema khóa trước (Contract-First), Git Checkpoint, kiểm thử độc lập và ranh giới rõ giữa `PASS` và `ACCEPTED` ([Mục 7](#7-đề-xuất-quy-trình-phối-hợp-bàn-giao-và-nghiệm-thu-giữa-3-agent)).
- **Cơ chế quản lý Context phân tầng (L0–L3) & Pipeline "Parse Once – Profile Forever"** cho file Excel dung lượng lớn ([Mục 8](#8-cơ-chế-quản-lý-context-token-và-file-excel-dung-lượng-lớn)).
- **Cấu trúc bộ tài liệu quản lý dự án** bám đúng 7 thư mục sẵn có trong Workspace, không xáo trộn cấu trúc hiện tại ([Mục 9](#9-đề-xuất-cấu-trúc-tài-liệu-quản-lý-dự-án)).

### 1.5. Cần người dùng quyết định (Needs User Decision)
*(Chi tiết bảng quyết định xem tại [Mục 11](#11-danh-mục-các-nội-dung-cần-người-dùng-quyết-định))*
- Duyệt báo cáo khởi tạo này và cho phép bắt đầu khảo sát P0 theo lộ trình đề xuất.
- Xác nhận về sự tồn tại của code/DB cũ và cung cấp bộ 3 file Excel mẫu (`HTMV1`, `HTMV2`, `Thẻ kho`) vào `03_EXCEL_DATA`.
- Xác nhận đầu mối làm việc (IT hạ tầng, nhà cung cấp `Mas-aio`, Quản lý kho HTMV1 & HTMV2, Admin phê duyệt).
- Quyết định việc chuẩn hóa tên file `WMS_MASTER_ROADMAP.xlsx.xlsx` → `WMS_MASTER_ROADMAP.xlsx` và khởi tạo Git repository trong Workspace.
- Xác nhận cho phép Front-End Agent tham gia khảo sát P0 (bổ sung cho danh sách phụ trách P0 trong Sheet 1).
- Chốt các nguyên tắc làm việc về cấu trúc tài liệu, quy trình 3 Agent và cơ chế lưu trữ trích xuất metadata Excel.

---

## 2. HIỆN TRẠNG WORKSPACE VÀ MÔI TRƯỜNG MÁY LÀM VIỆC

### 2.1. Cấu trúc Workspace đã xác minh (`E:\0000. PHẦN MỀM KHO\1. WMS_PROJECT`)

| Đường dẫn tương đối | Loại | Trạng thái hiện tại | Ghi chú xác minh |
|---|---|---|---|
| `00_PROJECT_DOCUMENTS/` | Thư mục | Có 1 file trước khi tạo báo cáo này | Chứa `WMS_MASTER_ROADMAP.xlsx.xlsx` (`16.173 bytes`) |
| `01_SOURCE_CODE/` | Thư mục | **Trống** | Không có mã nguồn cũ trong Workspace |
| `02_DATABASE/` | Thư mục | **Trống** | Không có schema/backup DB cũ trong Workspace |
| `03_EXCEL_DATA/` | Thư mục | **Trống** | Chưa có 3 workbook mẫu (`HTMV1`, `HTMV2`, `Thẻ kho`) |
| `04_BACKUP/` | Thư mục | **Trống** | Chưa có bản sao lưu |
| `05_QC_REPORTS/` | Thư mục | **Trống** | Chưa có báo cáo QC |
| `06_CHECKPOINTS/` | Thư mục | **Trống** | Chưa có điểm khôi phục/checkpoint |
| `.git/` | Thư mục ẩn | **Không tồn tại** | Chưa khởi tạo Git repository |

### 2.2. Môi trường công cụ trên máy hiện tại (kiểm tra chỉ đọc)

| Công cụ / Runtime | Trạng thái kiểm tra (trong `PATH`) | Ghi chú |
|---|---|---|
| Windows PowerShell | **Đã xác nhận có sẵn** (`5.1.19041.6456`) | Đủ dùng để đọc XML/ZIP và kiểm tra hệ thống |
| Git | **Đã xác nhận có sẵn** (`C:\Program Files\Git\cmd\git.exe`) | Sẵn sàng dùng khi người dùng cho phép khởi tạo repo |
| Python (`python` / `py`) | **Không thấy trong PATH** | Chưa xác minh có cài ở đường dẫn khác không |
| Node.js / npm | **Không thấy trong PATH** | Chưa xác minh |
| .NET / Java / Docker | **Không thấy trong PATH** | Chưa xác minh |
| CLI DB (`sqlcmd`, `psql`, `mysql`, `sqlite3`) | **Không thấy trong PATH** | Chưa xác minh |

> **Lưu ý:** Theo đúng giới hạn quyền P0, chưa tải hoặc cài đặt bất kỳ phần mềm/thư viện nào.

---

## 3. TỔNG HỢP ĐẦY ĐỦ 4 SHEET TRONG `WMS_MASTER_ROADMAP`

Nguồn đọc trực tiếp: `00_PROJECT_DOCUMENTS/WMS_MASTER_ROADMAP.xlsx.xlsx` (4 sheet, toàn bộ dữ liệu trích xuất từ XML nội bộ).

### 3.1. Sheet 1: `Lộ trình tổng thể` (`xl/worksheets/sheet1.xml`)
Gồm 9 cột (`Mã`, `Giai đoạn`, `Mục tiêu`, `Phạm vi công việc chính`, `Đầu ra cần bàn giao`, `Tiêu chí hoàn thành / nghiệm thu`, `Phụ trách chính`, `Trạng thái`, `Ghi chú`) với **7 dòng giai đoạn từ P0 đến P6** (tổng hợp chi tiết tại [Mục 4](#4-tổng-hợp-mục-tiêu-phạm-vi-và-lộ-trình-p0p6)).

### 3.2. Sheet 2: `Thông tin cần xác minh` (`xl/worksheets/sheet2.xml`)
Gồm **12 hạng mục** (`11 OPEN`, `1 DEFERRED`) chia theo 6 nhóm: `Hạ tầng` (3 mục), `Đồng bộ` (1 mục), `Nghiệp vụ` (5 mục), `Quản trị` (1 mục), `Truy cập` (1 mục), `Mobile` (1 mục – `DEFERRED`). Bảng chi tiết được tổng hợp đầy đủ tại [Mục 5.1](#51-các-hạng-mục-từ-sheet-thông-tin-cần-xác-minh-đã-xác-nhận-từ-roadmap).

### 3.3. Sheet 3: `Quản trị & nghiệm thu` (`xl/worksheets/sheet3.xml`)

| Hạng mục | Quy định đề xuất (theo Roadmap) | Tiêu chí kiểm soát (theo Roadmap) |
|---|---|---|
| **Vai trò Agent** | Front-End: giao diện; Back-End: API/DB/nghiệp vụ; Tester: kiểm thử độc lập; Antigravity điều phối | Task có owner, phạm vi, đầu vào, đầu ra và điều kiện bàn giao |
| **Quy trình thay đổi** | Khảo sát → đề xuất → duyệt → thực hiện → kiểm thử → nghiệm thu | Không tự ý đổi nghiệp vụ/kiến trúc đã duyệt |
| **Bảo vệ chức năng PASS** | Git checkpoint trước thay đổi lớn; sửa đúng phạm vi; kiểm thử hồi quy phần liên quan | Không làm hỏng chức năng đã nghiệm thu; có rollback |
| **Trạng thái** | `NOT STARTED` / `IN PROGRESS` / `TESTING` / `FAILED` / `PASS` / `ACCEPTED` | `PASS` là kiểm thử đạt; `ACCEPTED` là người dùng nghiệm thu |
| **Điều kiện qua giai đoạn** | Hoàn thành deliverables, kiểm thử đạt, tài liệu cập nhật và người dùng nghiệm thu | Không tự chuyển giai đoạn khi chưa được chấp thuận |
| **Triển khai chính thức** | Chỉ thực hiện sau khi người dùng cho phép rõ ràng | Không tự deploy khi hoàn thành kiểm thử |
| **Chi phí** | Ưu tiên miễn phí khi xây dựng/chạy thử; mục tiêu 2–4 triệu VNĐ/năm cho lưu trữ dài hạn | Tách chi phí thiết bị, đường truyền, điện và dịch vụ; xác minh trước khi mua |
| **Hoạt động offline** | Local Server từng nhà máy phục vụ nghiệp vụ cốt lõi; dữ liệu đồng bộ khi liên kết trở lại | Kiểm thử mất Internet, mất inter-site link và lỗi Central Server |
| **Đóng gói và cài đặt** | Chỉ thực hiện sau khi Web Demo được nghiệm thu; phải có bộ cài/gói triển khai, hướng dẫn, versioning và rollback | Kiểm thử cài đặt, cập nhật, phân quyền, kết nối và đồng bộ trên máy mục tiêu; chỉ triển khai khi người dùng cho phép |

### 3.4. Sheet 4: `Hướng dẫn sử dụng` (`xl/worksheets/sheet4.xml`)

| Mục | Nội dung đã xác nhận từ Roadmap |
|---|---|
| **Mục đích** | Lộ trình tổng thể dự án WMS theo **Phương án A: thiết kế tổng thể, triển khai tuần tự**. |
| **Phạm vi** | Roadmap cấp cao, chưa phải lịch theo ngày/tuần và chưa phải chỉ thị triển khai cho Antigravity. |
| **Cấu trúc** | Ghi chú mô tả `Lộ trình tổng thể: P0–P5` *(lưu ý thực tế Sheet 1 có P0–P6)*; `Thông tin cần xác minh`: các mục còn mở; `Quản trị & nghiệm thu`: cách kiểm soát chất lượng; `Hướng dẫn sử dụng`: ghi chú. |
| **Quy tắc** | Nội dung chưa xác minh phải được khảo sát và duyệt trước khi triển khai phần liên quan. **Không tự suy diễn.** |
| **Máy chủ** | 1 Central Server đặt HTMV2 + 1 Local Server tại HTMV1 + 1 Local Server tại HTMV2. |
| **Ngân sách** | Ưu tiên miễn phí khi xây dựng/chạy thử; mục tiêu 2–4 triệu VNĐ/năm cho lưu trữ dài hạn. Chi phí hạ tầng khác cần khảo sát riêng. |
| **Triển khai** | Chỉ bắt đầu triển khai chức năng sau khi PLAN và tài liệu nền tảng được duyệt. Chỉ deploy production khi có cho phép rõ ràng. |
| **Bước cuối** | Sau khi Web Demo được nghiệm thu, thực hiện P6: đóng gói phần mềm và cài đặt trên các máy được Admin phê duyệt. Hình thức đóng gói sẽ được khảo sát và chốt trong PLAN, không tự mặc định công nghệ. |

---

## 4. TỔNG HỢP MỤC TIÊU, PHẠM VI VÀ LỘ TRÌNH P0–P6

### 4.1. Mục tiêu và phạm vi tổng thể (Đã xác nhận từ Roadmap)
- **Hệ thống mục tiêu:** Hệ thống quản lý kho (Inventory Management System – WMS) phục vụ **2 nhà máy HTMV1 và HTMV2** với dữ liệu độc lập theo nhà máy nhưng đồng bộ có kiểm soát về hệ thống tổng thể.
- **Kiến trúc mục tiêu cấp cao:** 1 Central Server tại HTMV2 + 2 Local Server tại HTMV1 và HTMV2; đảm bảo vận hành cốt lõi khi mất Internet hoặc mất kết nối liên nhà máy và đồng bộ có kiểm soát xung đột khi kết nối phục hồi.
- **Chiến lược thực hiện:** Phương án A — thiết kế nền tảng tổng thể ở P0, triển khai tuần tự từng giai đoạn P1 → P6, nghiệm thu xong giai đoạn trước mới chuyển sang giai đoạn sau.
- **Phạm vi không triển khai trong giai đoạn đầu:** Ứng dụng Mobile (Android/iOS) ở trạng thái `DEFERRED` (chỉ yêu cầu thiết kế API tương thích).

### 4.2. Chi tiết các giai đoạn P0–P6

| Mã | Giai đoạn | Mục tiêu | Phạm vi công việc chính | Đầu ra cần bàn giao | Tiêu chí hoàn thành / nghiệm thu | Phụ trách chính | Trạng thái | Ghi chú / Ràng buộc |
|---|---|---|---|---|---|---|---|---|
| **P0** | Khảo sát & chuẩn hóa kiến trúc | Xác minh hiện trạng và chốt thiết kế nền tảng toàn dự án | Kiểm tra code/DB hiện tại; khảo sát 3 máy chủ (1 Central HTMV2, 2 Local HTMV1/HTMV2); xác minh mạng `Mas-aio`; khảo sát Router/Firewall/Switch/AP; thiết kế phân vùng mạng; xác định quyền sở hữu dữ liệu; thiết kế đồng bộ khi mất kết nối & xử lý xung đột; thiết kế Backup/Restore; chốt quy tắc nghiệp vụ còn thiếu | Báo cáo hiện trạng; sơ đồ kiến trúc; thiết kế mạng; thiết kế đồng bộ; thiết kế Backup/Restore; danh sách quyết định nghiệp vụ; rủi ro và phương án xử lý | Giả định kỹ thuật được xác minh hoặc ghi rõ chưa xác minh; kiến trúc được người dùng duyệt; không sửa code hoặc triển khai khi chưa được phép | Antigravity điều phối + Back-End + Tester *(đề xuất bổ sung FE khảo sát UX/client)* | `NOT STARTED` | Giai đoạn khảo sát, chưa triển khai chức năng |
| **P1** | Đồng bộ Excel, QC & báo cáo vật tư | Hoàn thiện quy trình cập nhật dữ liệu từ 3 workbook | Nhận file `HTMV1`, `HTMV2`, `Thẻ kho`; kiểm tra cấu trúc; ánh xạ cột theo tiêu đề; đối chiếu bằng mã vật tư; phát hiện thiếu/trùng/sai lệch; Preview; Admin duyệt gộp dòng; cập nhật có kiểm soát; tính đề xuất mua theo Min và mức ưu tiên; báo cáo riêng từng nhà máy; lưu phiên bản và rollback | Quy trình upload; bộ QC; màn hình Preview; lịch sử phiên bản; chức năng cập nhật; báo cáo HTMV1 và HTMV2; tài liệu hướng dẫn | Kiểm thử dữ liệu mẫu và tình huống lỗi; không ghi khi QC chưa đạt/không được duyệt; giữ nguyên cột ngoài phạm vi; đọc lại file sau ghi; người dùng nghiệm thu | Back-End + Front-End; Tester độc lập | `NOT STARTED` | Giai đoạn triển khai đầu tiên; phải chốt công thức mức 2 & quy tắc còn thiếu trước khi bật tính toán |
| **P2** | Quản lý dữ liệu kho cốt lõi | Xây dựng nền dữ liệu vận hành kho cho hai nhà máy | Danh mục vật tư; kho/khu vực/kệ/vị trí; số lượng; trạng thái chất lượng; Lot/Serial; người giữ/sử dụng; giá mua, giá thu hồi, chi phí sửa chữa; dữ liệu HTMV1 & HTMV2 độc lập | Mô hình dữ liệu; màn hình danh mục & tra cứu; quản lý vị trí; quản lý trạng thái và thông tin vật tư | Dữ liệu 2 nhà máy độc lập; mã vật tư nhất quán; quyền truy cập đúng phạm vi; kiểm thử CRUD và lịch sử thay đổi | Back-End + Front-End; Tester độc lập | `NOT STARTED` | Chỉ triển khai sau khi P1 được nghiệm thu |
| **P3** | Nghiệp vụ vận hành kho | Số hóa các luồng nhập xuất và vận hành vật tư | Nhập kho; xuất kho; điều chuyển nội bộ; thu hồi; sửa chữa; thay đổi trạng thái; bàn giao; kiểm kê; xử lý chênh lệch; chuyển vật tư giữa hai nhà máy | Quy trình nghiệp vụ; màn hình thao tác; luồng phê duyệt; nhật ký giao dịch | Kiểm thử luồng thành công/thất bại; chống ghi nhận trùng; có audit và truy vết | Back-End + Front-End; Tester độc lập | `NOT STARTED` | Quy tắc chi tiết từng nghiệp vụ cần được duyệt trước khi phát triển |
| **P4** | Quản trị, báo cáo & kiểm soát | Cung cấp công cụ giám sát và quản trị toàn hệ thống | Dashboard; báo cáo tồn kho/biến động/giá trị; cảnh báo Min/Max; cảnh báo ưu tiên; Audit; quản lý tài khoản, thiết bị và quyền; tra cứu/xuất lịch sử | Dashboard; bộ báo cáo; màn hình quản trị; báo cáo audit; tài liệu phân quyền | Kiểm tra độ chính xác số liệu; phân quyền Backend; log đầy đủ; kiểm thử xuất báo cáo và truy vấn | Back-End + Front-End; Tester độc lập | `NOT STARTED` | Báo cáo HTMV1/HTMV2 trong P1 vẫn độc lập |
| **P5** | Kiểm thử tổng thể & nghiệm thu bản Web Demo | Xác nhận hệ thống Web hoạt động ổn định, đúng nghiệp vụ trước khi đóng gói | Kiểm thử 30–50+ người dùng; mất Internet; mất kết nối liên nhà máy; lỗi Central/Local Server; Backup/Restore; bảo mật; phân quyền; hiệu năng; demo Web với người dùng thực tế; sửa lỗi; hồi quy; chuẩn bị tiêu chí và phương án đóng gói | Báo cáo kiểm thử tổng thể; bản Web Demo được nghiệm thu; danh sách lỗi đã xử lý; biên bản nghiệm thu Web; tài liệu vận hành; quyết định/phương án đóng gói | Các kịch bản bắt buộc đạt; lỗi nghiêm trọng được xử lý; khôi phục được kiểm chứng; người dùng xác nhận Web Demo đạt trước khi sang P6 | Tester chủ trì; Back-End + Front-End hỗ trợ | `NOT STARTED` | Chưa đóng gói/cài đặt chính thức ở giai đoạn này |
| **P6** | Đóng gói phần mềm & cài đặt tại các máy | Chuyển bản Web Demo đã nghiệm thu thành bộ cài/phương thức triển khai trên các máy được cấp quyền | Khảo sát & chốt hình thức đóng gói (không mặc định trước); tạo bộ cài & versioning; ký/kiểm tra toàn vẹn nếu phù hợp; cài đặt tại Central & 2 Local Server; thiết lập truy cập trên PC/Laptop được Admin duyệt; cấu hình địa chỉ server, kết nối, chứng chỉ, cập nhật; kiểm thử sau cài đặt; hướng dẫn cài/cập nhật/gỡ/khôi phục | Bộ cài/gói triển khai; hướng dẫn cài đặt; danh sách máy đã cài; cấu hình triển khai; quy trình cập nhật phiên bản; tài liệu hỗ trợ và khôi phục | Cài đặt thành công trên máy mục tiêu; truy cập đúng Central/Local theo phân quyền; kiểm thử kết nối & đồng bộ; cập nhật không mất dữ liệu; có rollback; người dùng nghiệm thu trước khi vận hành chính thức | Back-End + Front-End; Antigravity điều phối; Tester nghiệm thu | `NOT STARTED` | Bước cuối sau khi Web Demo được nghiệm thu; chỉ cài đặt/triển khai khi người dùng cho phép |

---

## 5. DANH SÁCH THÔNG TIN CẦN XÁC MINH / CÒN THIẾU CẦN KHẢO SÁT

### 5.1. Các hạng mục từ Sheet `Thông tin cần xác minh` (Đã xác nhận từ Roadmap)

| ID | Nhóm | Nội dung cần xác minh / chốt | Thông tin hiện có (theo Roadmap) | Cách xử lý dự kiến trong P0/PLAN | Trạng thái |
|---|---|---|---|---|---|
| **VM-01** | Hạ tầng | Mạng `Mas-aio` là dịch vụ/kết nối gì; có kết nối trực tiếp hai Local Server và đáp ứng khi Internet thường mất không? | Người dùng cung cấp tên `Mas-aio`; loại kết nối chưa rõ | Khảo sát với IT/nhà cung cấp; xác minh topology, SLA, route và bảo mật | `OPEN` |
| **VM-02** | Hạ tầng | Cấu hình 3 máy chủ (CPU/RAM/SSD/OS) và khả năng chạy vai trò dự kiến | 1 Central tại HTMV2 + 2 Local tại mỗi nhà máy | Kiểm kê phần cứng, xác định tài nguyên và khả năng tách dịch vụ | `OPEN` |
| **VM-03** | Hạ tầng | Router/Firewall/Switch/AP và phương án cô lập mạng WMS | Mong muốn mạng WMS riêng, hạn chế ảnh hưởng mạng công ty | Khảo sát thiết bị và phê duyệt IT trước thay đổi mạng | `OPEN` |
| **VM-04** | Đồng bộ | Quy tắc xử lý xung đột khi hai nhà máy mất kết nối rồi kết nối lại | Mỗi nhà máy hoạt động độc lập; sau đó tự trao đổi và cập nhật | Thiết kế quyền sở hữu dữ liệu, idempotency và xử lý conflict; không tự ghi đè | `OPEN` |
| **VM-05** | Nghiệp vụ | Công thức chính xác mức ưu tiên 2 và quy tắc làm tròn số lượng mua | Tỷ lệ cấu hình theo bước 1%; kết quả số nguyên | Chốt công thức, cơ sở tính tỷ lệ và rounding trước khi bật tính năng | `OPEN` |
| **VM-06** | Nghiệp vụ | Ý nghĩa ô trống, số 0, thiếu mã vật tư và thiếu bản ghi trong file thẻ kho | Không tự coi ô trống là 0; yêu cầu quản lý bổ sung | Định nghĩa từng trường hợp và quy tắc block/warn/manual correction | `OPEN` |
| **VM-07** | Nghiệp vụ | Tiêu chí dòng trùng hợp lệ so với dòng cần gộp; quy tắc cộng/chọn dữ liệu khi gộp | Admin chọn dòng và duyệt gộp; mỗi nhà máy độc lập | Chốt quy tắc theo loại cột và preview trước xác nhận | `OPEN` |
| **VM-08** | Nghiệp vụ | Trường bắt buộc khi thêm mã vật tư mới tại từng nhà máy | Admin thêm cả hai; Manager thêm trong phạm vi nhà máy theo quy trình | Chốt schema và validation theo vai trò | `OPEN` |
| **VM-09** | Nghiệp vụ | Báo cáo P1: hiển thị toàn bộ vật tư hay chỉ vật tư cần chú ý; cấu trúc cột cuối cùng | Báo cáo HTMV1 và HTMV2 tách riêng | Duyệt mẫu báo cáo và quy tắc lọc trước khi hoàn thiện | `OPEN` |
| **VM-10** | Quản trị | Thời hạn lưu Audit, phiên bản Excel và backup; RPO/RTO mong muốn | Muốn lưu lịch sử lâu dài; mục tiêu 2–4 triệu VNĐ/năm cho lưu trữ | Đề xuất chính sách lưu trữ, vòng đời và chi phí; người dùng duyệt | `OPEN` |
| **VM-11** | Truy cập | Quy trình đăng ký/phê duyệt thiết bị và danh sách tài khoản thực tế | PC/Laptop mới cần Admin duyệt; tài khoản có phân quyền | Chốt luồng cấp quyền, thu hồi thiết bị và xác thực | `OPEN` |
| **VM-12** | Mobile | Phạm vi Android/iOS ở giai đoạn mở rộng | Web trước; Mobile sau | Thiết kế API tương thích; chưa triển khai Mobile giai đoạn đầu | `DEFERRED` |

### 5.2. Thông tin còn thiếu bổ sung phát hiện từ thực tế Workspace & phạm vi P0–P6 (`Chưa xác minh`)

| Mã | Nhóm | Nội dung còn thiếu cần khảo sát | Vì sao quan trọng ở P0 |
|---|---|---|---|
| **GAP-01** | Hiện trạng Code/DB | Có mã nguồn hoặc Database cũ nào đang lưu ở máy/server khác không, hay dự án xây dựng mới hoàn toàn? *(Hiện `01_SOURCE_CODE` và `02_DATABASE` đang trống)* | Xác định bài toán là kế thừa/nâng cấp hay thiết kế mới hoàn toàn. |
| **GAP-02** | Dữ liệu Excel P1 | 3 workbook mẫu thực tế (`HTMV1`, `HTMV2`, `Thẻ kho`): dung lượng, số sheet, số dòng/cột, vị trí dòng tiêu đề, tên cột chính xác, cột ngoài phạm vi cần bảo toàn, công thức/macro/merged cells, định dạng ngày/số, tần suất cập nhật. | Trực tiếp quyết định thiết kế bộ QC, ánh xạ cột theo tiêu đề, cơ chế ghi không hỏng cột ngoài phạm vi và chiến lược xử lý file lớn. |
| **GAP-03** | Quy tắc tính toán P1 | Định nghĩa đầy đủ **tất cả các mức ưu tiên** (không chỉ mức 2), ngưỡng `Min`/`Max`, quy tắc đọc lại file sau ghi và điều kiện cho phép/chặn rollback. | Roadmap yêu cầu chốt đầy đủ trước khi bật tính toán P1. |
| **GAP-04** | Công nghệ & Môi trường | Tech stack dự kiến (BE, FE, DB, Sync engine, Runtime) và năng lực cài đặt/bảo trì của đội IT nội bộ; xác minh môi trường máy phát triển & máy chạy thử. | Tránh chọn công nghệ vượt cấu hình 3 máy chủ hoặc phát sinh chi phí bản quyền ngoài dự toán. |
| **GAP-05** | Nghiệp vụ kho P2–P3 | Chuẩn mã vật tư hiện hành, phân cấp vị trí (`Kho → Khu vực → Kệ → Vị trí`), nhóm vật tư bắt buộc theo dõi Lot/Serial, quy tắc định giá (giá mua/thu hồi/sửa chữa), luồng phê duyệt từng giao dịch và đặc biệt là **luồng chuyển vật tư giữa HTMV1 ↔ HTMV2**. | Cần nắm khung nghiệp vụ ngay từ P0 để thiết kế mô hình dữ liệu và quyền sở hữu dữ liệu đúng chuẩn (Phương án A). |
| **GAP-06** | Người dùng & Thiết bị đầu cuối | Danh sách vai trò (Admin, Manager HTMV1/HTMV2, Thủ kho, Người dùng khác), số lượng tài khoản thực tế, phân bố 30–50+ người dùng theo 2 nhà máy, cấu hình/OS/trình duyệt PC & Laptop, nhu cầu in ấn/quét mã vạch (nếu có). | Cơ sở cho thiết kế UX, kiểm thử tải P5 và phương án đóng gói P6. |
| **GAP-07** | Bảo mật & Vận hành IT | Chính sách IT công ty về mở port, chứng chỉ HTTPS/SSL nội bộ, quyền cài đặt phần mềm trên máy người dùng (P6), UPS/mất điện tại 3 máy chủ, người chịu trách nhiệm vận hành Backup/Restore. | Ảnh hưởng trực tiếp đến thiết kế mạng, chứng chỉ và khả năng triển khai thực tế P6. |
| **GAP-08** | Đầu mối liên hệ & Lịch khảo sát | Danh sách đầu mối phụ trách cung cấp thông tin: IT hạ tầng, nhà cung cấp `Mas-aio`, Quản lý kho HTMV1, Quản lý kho HTMV2, Admin phê duyệt dự án. | Không thể hoàn tất khảo sát P0 nếu thiếu đầu mối xác nhận từng hạng mục. |

---

## 6. PHÂN CÔNG NHIỆM VỤ KHẢO SÁT P0 CHO FRONT-END, BACK-END VÀ TESTER

> **Ghi chú minh bạch về vai trò P0:** Trong Sheet 1 (`Lộ trình tổng thể`), cột `Phụ trách chính` của P0 ghi `Antigravity điều phối + Back-End + Tester`. Tuy nhiên, theo yêu cầu khởi tạo P0 và để đảm bảo tính đồng bộ theo Phương án A (đặc biệt cho màn hình Preview/duyệt gộp dòng ở P1, trải nghiệm khi hoạt động offline và phương án đóng gói P6), báo cáo này **đề xuất bổ sung phạm vi khảo sát nhẹ nhưng trọng tâm cho Front-End Agent trong P0**, trình người dùng phê duyệt.

### 6.0. Antigravity (Điều phối chung / Coordinator)
- **Nhiệm vụ:** Lập và theo dõi bảng hỏi khảo sát P0; tổng hợp câu trả lời thực tế từ người dùng/IT/kho; kiểm soát ranh giới `Đã xác nhận` vs `Chưa xác minh`; quản lý sổ quyết định (`DECISION_LOG`); điều phối luồng bàn giao giữa BE – FE – Tester; kiểm tra điều kiện đóng giai đoạn P0 để trình người dùng duyệt trước khi bước sang lập PLAN triển khai P1.

### 6.1. Back-End Agent (Trọng tâm: Hạ tầng, Dữ liệu, Đồng bộ, Bảo mật, Nghiệp vụ lõi)
- **Phạm vi khảo sát:**
  1. Kiểm tra hiện trạng code/DB cũ (xác minh `GAP-01`).
  2. Khảo sát cấu hình 3 máy chủ (`VM-02`: CPU/RAM/SSD/OS/UPS/khả năng tách dịch vụ) và hạ tầng mạng (`VM-01` `Mas-aio`, `VM-03` Router/Firewall/Switch/AP/VLAN).
  3. Khảo sát chuyên sâu 3 file Excel mẫu (`GAP-02`): cấu trúc sheet, tiêu đề cột, kiểu dữ liệu, công thức, kích thước file, cột ngoài phạm vi cần bảo toàn, cơ chế đọc lại sau ghi và lưu phiên bản/rollback.
  4. Chốt đặc tả logic nghiệp vụ P1 (`VM-05` công thức ưu tiên & làm tròn, `VM-06` ô trống/0/thiếu mã, `VM-07` quy tắc trùng/gộp, `VM-08` trường bắt buộc theo vai trò).
  5. Khảo sát & đề xuất kiến trúc nền tảng: phân vùng mạng, quyền sở hữu dữ liệu (Data Ownership) giữa Central/HTMV1/HTMV2, cơ chế hoạt động offline & xử lý xung đột (`VM-04`), thiết kế Backup/Restore + RPO/RTO + chi phí lưu trữ trong khung 2–4 triệu VNĐ/năm (`VM-10`), luồng đăng ký/phê duyệt/thu hồi thiết bị & RBAC (`VM-11`), định hướng API tương thích Mobile (`VM-12`).
  6. Đề xuất phương án Tech Stack (so sánh phương án, ưu tiên mã nguồn mở/miễn phí khi xây dựng & chạy thử) để người dùng quyết định.
- **Đầu vào cần có:** Bảng thông số 3 máy chủ & thiết bị mạng từ IT; thông tin `Mas-aio`; 3 file Excel mẫu; xác nhận nghiệp vụ từ Quản lý kho/Admin.
- **Đầu ra bàn giao P0:** Báo cáo khảo sát hiện trạng kỹ thuật; Sơ đồ kiến trúc tổng thể & phân vùng mạng; Đặc tả cơ chế đồng bộ & xử lý xung đột; Thiết kế Backup/Restore & dự toán lưu trữ; Tài liệu phân tích cấu trúc 3 file Excel & đặc tả nghiệp vụ/dữ liệu lõi; Đề xuất Tech Stack.
- **Điều kiện hoàn thành:** Mọi giả định kỹ thuật được gắn nhãn rõ `Đã xác nhận` hoặc `Chưa xác minh`; không tự mặc định công nghệ chưa duyệt; được Tester rà soát chéo và người dùng phê duyệt.

### 6.2. Front-End Agent (Đề xuất tham gia P0 – Trọng tâm: UX/UI, Thiết bị người dùng, Quy trình thao tác & P6)
- **Phạm vi khảo sát:**
  1. Khảo sát môi trường thiết bị người dùng đầu cuối (`GAP-06`): PC/Laptop OS, trình duyệt phổ biến, độ phân giải màn hình, thói quen thao tác tại kho HTMV1 & HTMV2, thiết bị ngoại vi (nếu có).
  2. Khảo sát luồng thao tác & kỳ vọng hiển thị cho P1: màn hình Upload 3 workbook, hiển thị kết quả QC (phân biệt lỗi chặn `BLOCK`, cảnh báo `WARN`, mục cần bổ sung), màn hình **Preview & Admin chọn/duyệt gộp dòng** (`VM-07`), lịch sử phiên bản & nút rollback, bố cục cột và bộ lọc **Báo cáo P1 riêng cho HTMV1 & HTMV2** (`VM-09`).
  3. Khảo sát yêu cầu hiển thị trạng thái vận hành phân tán: cách báo rõ người dùng đang kết nối Local Server hay Central Server, trạng thái đang offline/chờ đồng bộ/có xung đột cần xử lý để tránh thao tác nhầm.
  4. Khảo sát sơ bộ luồng thao tác & cấu trúc menu/phân quyền giao diện cho P2–P4 (Admin, Manager từng nhà máy, người dùng kho) và bảng thuật ngữ tiếng Việt chuẩn tại nhà máy.
  5. Khảo sát yêu cầu trải nghiệm cài đặt & truy cập trên máy người dùng cho P6 (cách mở ứng dụng, cập nhật phiên bản, thông báo mất kết nối — không tự mặc định công nghệ đóng gói).
- **Đầu vào cần có:** Mẫu báo cáo hiện tại của 2 nhà máy; mô tả luồng công việc từ Admin & Quản lý kho; thông tin PC/Laptop từ IT; đặc tả dữ liệu/quyền sơ bộ từ Back-End.
- **Đầu ra bàn giao P0:** Báo cáo khảo sát môi trường client & người dùng; Sơ đồ luồng màn hình (User Flow) & wireframe/mockup khái niệm cho P1 (Upload → QC → Preview/Gộp dòng → Báo cáo) và trạng thái Offline/Sync; Bảng thuật ngữ giao diện chuẩn; Danh sách yêu cầu UX đầu vào cho P6.
- **Điều kiện hoàn thành:** Luồng màn hình khớp 100% với quy tắc nghiệp vụ BE khảo sát, không chứa nghiệp vụ tự suy diễn, được Admin/Quản lý kho xác nhận mẫu báo cáo P1 và được Tester rà soát khả năng kiểm thử.

### 6.3. Tester Agent (Độc lập – Trọng tâm: Thẩm định rủi ro, Dữ liệu mẫu kiểm thử, Tiêu chí nghiệm thu)
- **Phạm vi khảo sát:**
  1. Thẩm định độc lập các kết quả khảo sát của Back-End và Front-End: phát hiện giả định ngầm, điểm mâu thuẫn giữa các yêu cầu, lỗ hổng bảo mật/phân quyền hoặc điểm mù trong kịch bản mất kết nối/xung đột.
  2. Thu thập và phân loại bộ dữ liệu kiểm thử thực tế từ 3 file Excel mẫu (`GAP-02`) kèm các tình huống biên: ô trống vs số 0, thiếu mã vật tư, thiếu bản ghi thẻ kho, dòng trùng hợp lệ vs dòng cần gộp, cột đổi thứ tự, cột ngoài phạm vi, công thức làm tròn mức 2, file lỗi/hỏng định dạng, file dung lượng lớn.
  3. Xây dựng khung **Tiêu chí nghiệm thu (Acceptance Criteria)** cho từng giai đoạn P0–P6 bám sát Sheet 1 và Sheet 3, đặc biệt chuẩn hóa sớm bộ kịch bản bắt buộc cho P5: tải 30–50+ người dùng, mất Internet, mất inter-site link, lỗi Central Server, lỗi Local Server, diễn tập Backup/Restore, kiểm thử vượt quyền Backend, đọc lại file sau ghi.
  4. Xây dựng **Ma trận truy vết yêu cầu – kiểm thử (RTM)** và mẫu báo cáo QC/Nghiệm thu (`05_QC_REPORTS`) để dùng thống nhất xuyên suốt dự án.
- **Đầu vào cần có:** Toàn bộ báo cáo khảo sát nháp của BE & FE; 3 file Excel mẫu; danh mục quyết định nghiệp vụ từ người dùng.
- **Đầu ra bàn giao P0:** Báo cáo thẩm định độc lập hiện trạng & rủi ro P0; Bộ kịch bản biên dữ liệu Excel P1; Khung chiến lược kiểm thử tổng thể (Master Test Strategy) & Tiêu chí nghiệm thu P1–P6; Mẫu báo cáo QC/Nghiệm thu chuẩn.
- **Điều kiện hoàn thành:** Mọi hạng mục `OPEN` trong Roadmap đều có tiêu chí kiểm chứng tương ứng; không xác nhận `PASS` cho bất kỳ hạng mục nào thiếu bằng chứng kiểm chứng.

---

## 7. ĐỀ XUẤT QUY TRÌNH PHỐI HỢP, BÀN GIAO VÀ NGHIỆM THU GIỮA 3 AGENT

Quy trình sau tuân thủ chặt Sheet 3 (`Quản trị & nghiệm thu`) của Master Roadmap.

### 7.1. Chu trình chuẩn cho mọi hạng mục công việc
```
[1. Khảo sát] → [2. Đề xuất / Thiết kế] → [3. Người dùng duyệt]
       → [4. Tạo Git Checkpoint & Thực hiện (BE / FE)]
       → [5. Kiểm thử độc lập (Tester)] → [6. Người dùng nghiệm thu (ACCEPTED)]
```
- **Nguyên tắc cứng:** Không thực hiện bước 4 khi bước 3 chưa được duyệt; không tự chuyển giai đoạn khi chưa đạt `ACCEPTED`; không tự deploy production kể cả sau khi đạt `PASS`.

### 7.2. Vòng đời trạng thái chuẩn (State Machine)

| Trạng thái | Ý nghĩa chính thức | Ai có quyền cập nhật | Điều kiện chuyển trạng thái |
|---|---|---|---|
| `NOT STARTED` | Chưa bắt đầu | Antigravity | Mặc định ban đầu |
| `IN PROGRESS` | Đang thực hiện theo Task Contract đã duyệt | BE / FE / Tester | Có Task Contract rõ owner, phạm vi, đầu vào/đầu ra |
| `TESTING` | Đã bàn giao cho Tester kiểm thử độc lập | Antigravity / Owner | Có đầy đủ deliverable + tự kiểm tra cơ bản + ghi rõ phạm vi thay đổi |
| `FAILED` | Kiểm thử phát hiện lỗi/sai lệch hoặc chưa đủ bằng chứng | Tester | Đính kèm báo cáo lỗi (bước tái hiện, dữ liệu mẫu, mức độ nghiêm trọng) → quay lại `IN PROGRESS` |
| `PASS` | **Kiểm thử kỹ thuật đạt** theo bộ test & không phá hồi quy | **Chỉ Tester** | 100% test bắt buộc đạt + đã chạy hồi quy phần liên quan + cập nhật tài liệu |
| `ACCEPTED` | **Người dùng chính thức nghiệm thu** | **Chỉ Người dùng** | Người dùng xác nhận kết quả thực tế/demo và ký duyệt biên bản |

### 7.3. Hợp đồng giao việc & Cơ chế bàn giao (Task Contract & Handover)
Mỗi task giao cho BE, FE hoặc Tester đều phải có phiếu ngắn gồm 6 trường bắt buộc (đúng tiêu chí kiểm soát Sheet 3):
1. `Task ID & Owner` (1 người chịu trách nhiệm chính duy nhất).
2. `Phạm vi được phép sửa` (Allow-list module/file — cấm sửa ngoài phạm vi).
3. `Đầu vào đã khóa` (phiên bản tài liệu thiết kế, API contract, dữ liệu mẫu).
4. `Đầu ra cần bàn giao` (tài liệu, mã nguồn, test report, hướng dẫn).
5. `Điều kiện bàn giao (Exit Criteria)` (ví dụ: không còn lỗi Critical/High, có bằng chứng đối chiếu).
6. `Ảnh hưởng hồi quy & phương án Rollback` (liên kết tới Git checkpoint tương ứng).

**Luồng bàn giao cụ thể giữa 3 Agent:**
- **BE → FE (Contract-First):** Trước khi FE ghép API, BE bàn giao đặc tả API/Schema/Mã lỗi đã được duyệt; hai bên chốt mock/payload mẫu để làm song song mà không lệch dữ liệu.
- **BE + FE → Tester:** Bàn giao kèm *Handover Note* (những gì thay đổi, cách chạy kiểm thử, giới hạn đã biết, Git commit/checkpoint). BE và FE **không tự cấp trạng thái `PASS`**.
- **Tester → Antigravity → Người dùng:** Tester lưu báo cáo kiểm thử độc lập vào `05_QC_REPORTS/`. Chỉ khi đạt `PASS`, Antigravity mới trình người dùng nghiệm thu (`ACCEPTED`).

### 7.4. Cơ chế bảo vệ chức năng đã `PASS` / `ACCEPTED`
1. **Git Checkpoint bắt buộc** trước mọi thay đổi lớn (ghi nhãn tag/commit chuẩn + lưu bản ghi checkpoint vào `06_CHECKPOINTS/`).
2. **Nguyên tắc sửa đúng phạm vi (Scoped Change):** Không refactor lan rộng sang module đã `ACCEPTED` nếu không có yêu cầu thay đổi được duyệt.
3. **Kiểm thử hồi quy bắt buộc:** Mọi thay đổi tác động tới luồng dùng chung (ví dụ: auth, mapping Excel, sync) đều phải chạy lại bộ test hồi quy các chức năng đã `PASS`.
4. **Sẵn sàng Rollback:** Mỗi đợt thay đổi/cập nhật dữ liệu hoặc phiên bản đều phải có kịch bản quay lui được kiểm chứng trước khi nghiệm thu.

---

## 8. CƠ CHẾ QUẢN LÝ CONTEXT, TOKEN VÀ FILE EXCEL DUNG LƯỢNG LỚN

Để tránh lãng phí Token, tránh mất ngữ cảnh khi dự án kéo dài qua 7 giai đoạn (P0–P6) và tránh nạp đi nạp lại các file Excel nặng (`HTMV1`, `HTMV2`, `Thẻ kho`) vào hội thoại Agent, đề xuất áp dụng kiến trúc quản lý 2 trụ cột sau:

### 8.1. Quản lý Context & Token theo mô hình 4 tầng (Tiered Context)

| Tầng | Nội dung lưu trữ | Quy mô mục tiêu | Quy tắc nạp vào Agent |
|---|---|---|---|
| **Tầng L0 – Trạng thái sống (Hot State)** | `PROJECT_STATE.md` (giai đoạn hiện tại, trạng thái từng task, điểm nghẽn, checkpoint mới nhất) | `< 1–2 trang` (~500–1.000 token) | **Luôn nạp** ở đầu phiên làm việc của mọi Agent |
| **Tầng L1 – Quyết định & Hợp đồng (Frozen Specs)** | `DECISION_LOG.md`, `ARCHITECTURE_SUMMARY.md`, `API_CONTRACT.md`, `BUSINESS_RULES_P1.md` | Tóm tắt cấu trúc bảng, ngắn gọn | Nạp **đúng tài liệu thuộc phạm vi** của Agent (BE / FE / Tester) |
| **Tầng L2 – Tài liệu chi tiết theo giai đoạn** | Chi tiết thiết kế từng phase P0–P6, Test Plan chi tiết, báo cáo QC | Đọc theo mục/dòng cụ thể | **Chỉ đọc theo yêu cầu** (đọc từng đoạn/mục cần thiết, không nạp toàn bộ dự án) |
| **Tầng L3 – Dữ liệu thô & Log lớn (Cold Data)** | File Excel gốc (`03_EXCEL_DATA`), dump DB, log dài hàng nghìn dòng | Dung lượng lớn (MB+) | **CẤM nạp trực tiếp** vào prompt Agent; chỉ đọc qua bản trích xuất/tóm tắt có chọn lọc |

**Nguyên tắc tiết kiệm Token vận hành:**
- **Cắt lát ngữ cảnh theo vai trò (Role-Scoped Context):** FE chỉ nạp thiết kế UX + API Contract + bảng thuật ngữ; BE chỉ nạp Kiến trúc + Schema + Quy tắc nghiệp vụ + Profile Excel; Tester chỉ nạp Yêu cầu đã duyệt + RTM + Báo cáo lỗi.
- **Cập nhật theo thay đổi (Delta-Only Handover):** Bàn giao giữa các Agent tham chiếu bằng `ID quyết định / đường dẫn file / số dòng / tên checkpoint`, không sao chép lại toàn bộ tài liệu cũ vào nội dung trao đổi.
- **Đóng gói Checkpoint định kỳ:** Kết thúc mỗi mốc (ví dụ cuối P0, cuối P1), chốt một bản tóm tắt chuẩn trong `06_CHECKPOINTS/` để phiên làm việc mới khởi động gọn nhẹ mà không cần đọc lại toàn bộ lịch sử hội thoại cũ.

### 8.2. Cơ chế xử lý file Excel dung lượng lớn ("Parse Once – Profile Forever")
Áp dụng ngay khi người dùng cung cấp 3 workbook mẫu vào `03_EXCEL_DATA/` (và sau này trong quy trình P1):

1. **Tách biệt file gốc bất biến (Immutable Raw Baseline):**
   - Lưu nguyên bản file người dùng cung cấp theo quy ước thư mục/phiên bản trong `03_EXCEL_DATA/` (không sửa trực tiếp lên file gốc).
   - Tính mã băm `SHA-256` cho mỗi file; nếu mã băm không đổi thì **tuyệt đối không đọc lại/phân tích lại file gốc**.
2. **Trích xuất Hồ sơ cấu trúc nhẹ 1 lần (One-Time Schema & Anomaly Profile):**
   - Dùng công cụ đọc cấu trúc một lần duy nhất (không cần nạp toàn bộ file vào LLM) để sinh ra 2 tệp nhẹ (vài KB):
     - `EXCEL_SCHEMA_PROFILE.json` / `.md`: danh sách sheet, dòng tiêu đề, danh sách cột theo đúng tên tiêu đề, kiểu dữ liệu thống kê từng cột, tổng số dòng, danh sách vùng gộp ô (merged cells), công thức mẫu, các cột ngoài phạm vi cần giữ nguyên.
     - `EXCEL_EDGE_CASES_SAMPLE.md`: trích xuất mẫu nhỏ (ví dụ 5–10 dòng bình thường + tối đa 5–10 dòng đại diện cho mỗi loại bất thường: ô trống, số 0, thiếu mã vật tư, mã trùng, lệch giữa `HTMV1`/`HTMV2` và `Thẻ kho`).
3. **Agent chỉ làm việc trên Hồ sơ cấu trúc & Mẫu biên:**
   - BE, FE, Tester đọc `EXCEL_SCHEMA_PROFILE` và `EXCEL_EDGE_CASES_SAMPLE` (dung lượng rất nhỏ) thay vì nạp cả file Excel nhiều nghìn dòng vào Context.
4. **Truy vấn & QC bằng chương trình phân trang / gom nhóm (ở giai đoạn P1):**
   - Mọi thao tác đối chiếu, lọc trùng, kiểm tra QC và tính toán chạy bằng mã xử lý theo luồng (streaming/chunked reading) trên máy chủ/cục bộ, **không** dùng LLM để tính toán hay duyệt từng dòng dữ liệu.
   - Kết quả QC xuất ra báo cáo tóm tắt phân nhóm lỗi (`05_QC_REPORTS/`) kèm số lượng từng nhóm lỗi và danh sách lỗi chi tiết lưu riêng dạng tệp cấu trúc (CSV/JSON/Excel), giúp con người và Agent xem nhanh mà không tràn Token.

---

## 9. ĐỀ XUẤT CẤU TRÚC TÀI LIỆU QUẢN LÝ DỰ ÁN

Thiết kế dưới đây **giữ nguyên hoàn toàn 7 thư mục cấp 1 hiện có** trong Workspace, chỉ đề xuất quy hoạch tài liệu bên trong từng thư mục (chỉ tạo các file/thư mục con mới sau khi người dùng phê duyệt).

### 9.1. Quy hoạch tài liệu trong `00_PROJECT_DOCUMENTS/` (Nguồn chân lý quản lý dự án)

| Tên tài liệu đề xuất | Mục đích | Chủ sở hữu chính | Thời điểm lập |
|---|---|---|---|
| `WMS_MASTER_ROADMAP.xlsx` *(hiện là `.xlsx.xlsx`)* | Lộ trình tổng thể cấp cao P0–P6 (tài liệu gốc của người dùng) | Người dùng | Đã có |
| `P0_INITIAL_ASSESSMENT.md` | Báo cáo đánh giá khởi tạo & kế hoạch khảo sát P0 *(tài liệu này)* | Antigravity | P0 (Khởi tạo) |
| `PROJECT_STATE.md` | Tầng L0 – Bảng điều khiển trạng thái sống của dự án (phase, task, blocker, checkpoint) | Antigravity | Sau khi duyệt P0 Init |
| `DECISION_LOG.md` | Sổ theo dõi toàn bộ quyết định kỹ thuật & nghiệp vụ đã được người dùng duyệt (`ID`, ngày, quyết định, tác động) | Antigravity + Người dùng | Xuyên suốt P0–P6 |
| `P0_SURVEY_QUESTIONNAIRE.md` | Bộ câu hỏi khảo sát chi tiết gửi IT, nhà cung cấp `Mas-aio`, Quản lý kho HTMV1/HTMV2, Admin | Antigravity + BE + FE + Tester | P0 (Khảo sát) |
| `P0_ARCHITECTURE_AND_INFRA.md` | Báo cáo hiện trạng 3 máy chủ, mạng `Mas-aio`, sơ đồ kiến trúc, phân vùng mạng, đồng bộ offline/xung đột, Backup/Restore & chi phí lưu trữ | Back-End | P0 (Thiết kế) |
| `P0_EXCEL_AND_BUSINESS_RULES.md` | Hồ sơ cấu trúc 3 file Excel, quy tắc QC, công thức ưu tiên/làm tròn, quy tắc trùng/gộp, mẫu báo cáo P1 & khung nghiệp vụ P2–P4 | Back-End + Front-End | P0 (Thiết kế) |
| `P0_UX_AND_CLIENT_SURVEY.md` | Khảo sát PC/Laptop, luồng màn hình P1 (Preview/duyệt gộp), trạng thái Offline/Sync, yêu cầu đầu vào P6 | Front-End | P0 (Thiết kế) |
| `MASTER_TEST_STRATEGY.md` | Chiến lược kiểm thử độc lập P1–P6, ma trận truy vết (RTM), kịch bản biên Excel & kịch bản bắt buộc P5 | Tester | P0 (Thiết kế) |
| `MASTER_IMPLEMENTATION_PLAN.md` | Kế hoạch triển khai chi tiết từng giai đoạn (chỉ lập sau khi hoàn tất khảo sát P0 và chốt các mục `OPEN`) | Antigravity + 3 Agent | Cuối P0 (Cổng vào P1) |

### 9.2. Quy ước sử dụng 6 thư mục còn lại (chưa tạo nội dung ở bước này)

| Thư mục hiện có | Vai trò đề xuất theo vòng đời dự án |
|---|---|
| `01_SOURCE_CODE/` | Chứa mã nguồn Backend, Frontend, cấu hình triển khai và script đóng gói (chỉ tạo từ P1 sau khi PLAN được duyệt). |
| `02_DATABASE/` | Chứa sơ đồ ERD, migration scripts, tài liệu mô hình dữ liệu và cấu hình đồng bộ (từ P1/P2 sau khi thiết kế được duyệt). |
| `03_EXCEL_DATA/` | Chứa bản gốc bất biến của 3 file Excel mẫu (`HTMV1`, `HTMV2`, `Thẻ kho`) và các tệp trích xuất cấu trúc nhẹ (`EXCEL_SCHEMA_PROFILE`, `EXCEL_EDGE_CASES_SAMPLE`). |
| `04_BACKUP/` | Lưu bản sao lưu mẫu, quy trình Backup/Restore và kết quả diễn tập khôi phục. |
| `05_QC_REPORTS/` | Lưu báo cáo thẩm định độc lập, kết quả chạy QC dữ liệu Excel, báo cáo kiểm thử `PASS/FAILED`, biên bản nghiệm thu `ACCEPTED`. |
| `06_CHECKPOINTS/` | Lưu bản ghi Git Checkpoint, tóm tắt ngữ cảnh đóng giai đoạn (L0/L1 snapshot) và hướng dẫn rollback từng mốc. |

### 9.3. Quy ước đặt tên & phiên bản tài liệu
- **Phiên bản nháp:** `v0.x (Draft)` → **Sau khi người dùng duyệt:** `v1.0 (Approved)` → Thay đổi sau duyệt tăng `v1.1` kèm dòng ghi nhận trong `DECISION_LOG.md`.
- **Trạng thái bắt buộc ở đầu mỗi tài liệu:** ghi rõ `Trạng thái duyệt`, `Căn cứ`, và phân tách phần `Đã xác nhận` / `Chưa xác minh`.

---

## 10. RỦI RO ĐÃ NHẬN DIỆN & PHƯƠNG ÁN KIỂM SOÁT

| Mã rủi ro | Nhóm | Mô tả rủi ro | Mức độ ảnh hưởng | Phương án kiểm soát / giảm thiểu |
|---|---|---|---|---|
| **RSK-01** | Hạ tầng mạng | Mạng `Mas-aio` chưa rõ loại kết nối/SLA; Internet tại nhà máy thường mất; thiết bị Router/Firewall/Switch/AP chưa khảo sát → nguy cơ thiết kế đồng bộ không khớp thực tế hoặc bị IT từ chối cô lập mạng. | **Cao** | Khảo sát trực tiếp với IT và nhà cung cấp `Mas-aio` ngay đầu P0; không chốt kiến trúc mạng khi chưa có sơ đồ thực tế và đồng thuận của IT. |
| **RSK-02** | Đồng bộ dữ liệu | Mô hình 1 Central + 2 Local hoạt động độc lập khi mất kết nối có nguy cơ xung đột dữ liệu, ghi đè sai hoặc trùng giao dịch khi nối mạng lại. | **Rất cao** | Chốt rõ quyền sở hữu dữ liệu (Data Ownership) theo nhà máy ngay ở P0; thiết kế cơ chế Idempotency, hàng đợi đồng bộ có thứ tự và hàng đợi xử lý xung đột (không tự ghi đè im lặng); kiểm thử bắt buộc ở P5. |
| **RSK-03** | Dữ liệu Excel | Chưa có 3 workbook thực tế (`HTMV1`, `HTMV2`, `Thẻ kho`) trong `03_EXCEL_DATA` → nguy cơ phát sinh cấu trúc phức tạp (nhiều dòng tiêu đề, merged cells, công thức ẩn, file dung lượng lớn, sai định dạng) làm vỡ thiết kế P1. | **Cao** | Yêu cầu cung cấp bộ 3 file mẫu thực tế (hoặc bản ẩn danh giữ nguyên cấu trúc & dung lượng) ngay trong P0; áp dụng quy tắc ánh xạ theo tiêu đề, giữ nguyên cột ngoài phạm vi và đọc lại file sau ghi. |
| **RSK-04** | Nghiệp vụ P1 | Công thức ưu tiên mức 2, quy tắc làm tròn, xử lý ô trống vs số 0 và quy tắc gộp dòng còn `OPEN` → nguy cơ tính sai đề xuất mua vật tư. | **Cao** | Khóa nguyên tắc không bật tính toán nếu chưa có văn bản chốt công thức & ví dụ tính tay đã được Quản lý kho/Admin xác nhận. |
| **RSK-05** | Môi trường phát triển | Máy hiện tại không có Python/Node/.NET/Java/Docker trong `PATH` và Workspace chưa có Git → có thể làm chậm tiến độ khi chuyển sang P1 và thiếu cơ chế checkpoint. | **Trung bình** | Xác minh sớm môi trường phát triển mục tiêu; xin phép người dùng khởi tạo Git và chỉ cài đúng bộ công cụ sau khi Tech Stack được duyệt ở cuối P0. |
| **RSK-06** | Chi phí | Mục tiêu 2–4 triệu VNĐ/năm cho lưu trữ dài hạn nhưng chưa rõ dung lượng tăng trưởng Audit/phiên bản Excel/Backup và yêu cầu RPO/RTO → nguy cơ vượt ngân sách hoặc thiếu lưu trữ. | **Trung bình** | Đo kích thước file Excel thực tế và ước tính tăng trưởng 3–5 năm trong P0; tách rõ chi phí lưu trữ với chi phí thiết bị/đường truyền/điện để người dùng duyệt trước khi mua. |
| **RSK-07** | Quản trị & Context | Dự án dài 7 giai đoạn với 3 Agent độc lập dễ xảy ra lệch yêu cầu, tốn Token do nạp lại tài liệu/Excel nhiều lần hoặc sửa phá chức năng đã `PASS`. | **Trung bình** | Áp dụng bắt buộc Context 4 tầng (L0–L3), "Parse Once – Profile Forever" cho Excel, Task Contract, Git Checkpoint và kiểm thử hồi quy độc lập. |
| **RSK-08** | Tài liệu gốc | Tên file roadmap bị lặp đuôi (`WMS_MASTER_ROADMAP.xlsx.xlsx`) và Sheet 4 ghi `P0–P5` trong khi thực tế có `P0–P6` → dễ gây nhầm lẫn cho script tự động hoặc thành viên mới. | **Thấp** | Đã ghi nhận minh bạch trong báo cáo; chờ người dùng quyết định đổi tên file và thống nhất bản chuẩn. |

---

## 11. DANH MỤC CÁC NỘI DUNG CẦN NGƯỜI DÙNG QUYẾT ĐỊNH

Để chính thức khởi động giai đoạn khảo sát P0 mà không vi phạm giới hạn quyền và không suy diễn, kính đề nghị người dùng xem xét và quyết định các mục sau:

| STT | Nội dung cần quyết định | Đề xuất của Antigravity | Ảnh hưởng nếu chưa quyết định |
|---|---|---|---|
| **DEC-01** | **Phê duyệt báo cáo `P0_INITIAL_ASSESSMENT.md`** và cho phép triển khai bước tiếp theo của P0 (lập bộ câu hỏi khảo sát chi tiết `P0_SURVEY_QUESTIONNAIRE.md` và tạo các tài liệu theo dõi `PROJECT_STATE.md`, `DECISION_LOG.md`). | **Duyệt** để chuyển từ bước Khởi tạo sang bước Khảo sát P0. | Dự án tạm dừng tại điểm đánh giá khởi tạo. |
| **DEC-02** | **Xác nhận hiện trạng Code/DB cũ (`GAP-01`)**: Dự án xây dựng mới hoàn toàn hay có mã nguồn/DB hiện hữu ở nơi khác cần đưa vào khảo sát? | Người dùng xác nhận rõ "Xây mới" hoặc cung cấp đường dẫn/tài liệu hệ thống cũ. | Back-End không thể hoàn tất mục "Kiểm tra code/DB hiện tại" của P0. |
| **DEC-03** | **Cung cấp bộ 3 file Excel mẫu thực tế** (`HTMV1`, `HTMV2`, `Thẻ kho`) vào `03_EXCEL_DATA/`. | Người dùng chép bản mẫu thực tế (hoặc bản đã che dữ liệu nhạy cảm nhưng giữ nguyên cấu trúc, công thức, dung lượng). | Chưa thể khảo sát dữ liệu P1, chưa thiết kế được bộ QC và cơ chế xử lý file lớn. |
| **DEC-04** | **Xác nhận đầu mối cung cấp thông tin khảo sát** cho các nhóm: IT hạ tầng (3 máy chủ, thiết bị mạng), nhà cung cấp/quản trị `Mas-aio`, Quản lý kho HTMV1 & HTMV2, Admin phê duyệt. | Chỉ định rõ người trả lời hoặc kênh tổng hợp câu trả lời qua người dùng. | Các mục `VM-01` đến `VM-11` không thể đóng trạng thái `OPEN`. |
| **DEC-05** | **Phạm vi tham gia của Front-End Agent trong P0**: Có đồng ý bổ sung Front-End tham gia khảo sát UX/môi trường client & mẫu báo cáo P1 ngay từ P0 (bổ sung cho Sheet 1 vốn ghi Antigravity + BE + Tester)? | **Đồng ý** để đảm bảo thiết kế tổng thể Phương án A và chốt sớm màn hình Preview/Báo cáo P1. | Nếu không, phần UX/báo cáo P1 sẽ do Antigravity + BE khảo sát sơ bộ và FE chỉ vào từ P1. |
| **DEC-06** | **Quy chuẩn Workspace**: (a) Có cho phép đổi tên `WMS_MASTER_ROADMAP.xlsx.xlsx` → `WMS_MASTER_ROADMAP.xlsx` không? (b) Có cho phép khởi tạo Git repository (`git init`) trong Workspace để thực hiện quy định Git Checkpoint của Sheet 3 không? | **Đồng ý cả (a) và (b)** (hoặc người dùng tự đổi tên file để giữ nguyên nguyên tắc chỉ đọc file gốc). | Giữ nguyên tên `.xlsx.xlsx` và chưa có Git checkpoint tự động cho đến khi được phép. |
| **DEC-07** | **Phê duyệt Quy trình phối hợp 3 Agent ([Mục 7](#7-đề-xuất-quy-trình-phối-hợp-bàn-giao-và-nghiệm-thu-giữa-3-agent)), Cơ chế quản lý Context/Excel ([Mục 8](#8-cơ-chế-quản-lý-context-token-và-file-excel-dung-lượng-lớn)) và Cấu trúc tài liệu ([Mục 9](#9-đề-xuất-cấu-trúc-tài-liệu-quản-lý-dự-án))**. | **Duyệt áp dụng** làm quy chuẩn làm việc chính thức từ P0 đến P6. | Chưa có khung chuẩn để vận hành 3 Agent khi bước vào khảo sát chi tiết và thiết kế. |

---

*Hết báo cáo `P0_INITIAL_ASSESSMENT.md`. Đang dừng lại chờ người dùng xem xét và phê duyệt trước khi thực hiện bất kỳ hành động tiếp theo nào.*
