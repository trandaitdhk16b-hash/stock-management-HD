# BÁO CÁO KIỂM ĐỊNH ĐỘC LẬP `P0-T04` – PHÂN TÍCH 3 FILE EXCEL (`EXL-QC-01`)

> **Xác nhận ghi nhận Mode A (`DEC-20`):** Báo cáo do `TESTER – WMS` (`a120b2aa-b2f3-47e7-ad37-b4497b437a20`, Mode A Read-Only) kiểm định độc lập và gửi về `BOSS – WMS` ghi nguyên văn vào `05_QC_REPORTS/`. Hậu kiểm bắt buộc bởi `BOSS` (`git status --ignored -s` & `git diff --stat`) xác nhận `TESTER – WMS` sửa `0` tệp trong cả Vòng 0 và Retest Vòng 1/2.

- **Task ID:** `P0-T04-EXL-QC-01` (`EXL-QC-01` – **Retest Vòng 1/2 + Hồi quy**) | **Ngày kiểm định:** `2026-11-25`
- **Đơn vị kiểm định:** `TESTER – WMS` (`a120b2aa-b2f3-47e7-ad37-b4497b437a20` – Mode A, Read-Only tuyệt đối)
- **Đối tượng kiểm định cố định (`v1.1`):**
  1. `00_PROJECT_DOCUMENTS/P0_T04_EXCEL_ANALYSIS_BE.md` (`v1.1`)
  2. `00_PROJECT_DOCUMENTS/P0_T04_EXCEL_ANALYSIS_FE.md` (`v1.1`)
- **Tài liệu chuẩn đối chiếu:** `WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.0 – DEC-21`), `DECISION_LOG.md` (`v1.1`), `PROJECT_STATE.md` (`v1.1`), `DATA_PROFILE_CHECKPOINT_20261125.md`, `EXCEL_SCHEMA_PROFILE_*.md/.json`, `EXCEL_FORMULA_PROFILE_*.md/.json`, `EXCEL_EDGE_CASES_*.md`, `EXTRACTION_INTEGRITY_*.md`, `reconciliation/RECONCILIATION_EVIDENCE_*.md`.
- **KẾT LUẬN TỔNG THỂ:** **`PASS`** *(Retest Vòng 1/2: Đạt 100% cả 6/6 tiêu chí nghiệm thu; đóng thành công `BUG-P0-003` và `BUG-P0-004`; `0` lỗi mở, `0` lỗi hồi quy)*
- **Danh sách file đã sửa:** **Không có – Read-Only (Mode A)** *(`0` file sửa/tạo/xóa; không đọc 3 file Excel gốc tại `03_EXCEL_DATA/`)*

---

## 1. BẢNG TỔNG HỢP KẾT QUẢ 6 TIÊU CHÍ KIỂM ĐỊNH (SAU RETEST VÒNG 1/2)

| # | Tiêu chí kiểm định | Bằng chứng kiểm chứng & hồi quy trên `BE v1.1` & `FE v1.1` | Trạng thái |
|---|---|---|---|
| 1 | **Độ chính xác định lượng 100% đối chiếu `P0-T05`** | • **Hồ sơ số liệu chung:** 100% chỉ số dòng, cột, MergeCells, AutoFilter, FreezePane, tổng công thức (`21.997` / `19.520` / `0` & `183.265`), tổng lỗi CT (`5.416` / `1` / `0`), số `0` cứng, Text `0...`, trùng/`Mã mới`, `18` dòng `SUM`, `52` dòng `AutoFilter`, `10` External Links và `186` dòng `Min` trên H2 khớp tuyệt đối `P0-T05`.<br>• **Sau khắc phục `BUG-P0-003` & `BUG-P0-004`:** `FE v1.1` (dòng `27`, `28`, `118`) phân biệt chính xác `4.643` tổng ô CT với `2.700` ô lỗi trên `AF` (`2.698 #N/A`, `2 #REF!`) và `2.700` ô lỗi trên `AG` (`2.697 #N/A`, `2 #REF!`, `1 #VALUE!`), tổng `2.700 + 2.700 + 16 = 5.416`; `BE v1.1` (dòng `123`, `163–165`, `238`) khớp đủ lỗi tĩnh `HTMV1 = 2.513`, `HTMV2 = 2.474`, `THEKHO` S1 = `7` (`C:3, D:4`, kiểu `error`, `t="e"`) và `THEKHO` S2 cột `Y = 6.684` `whitespace_only`. | **PASS** |
| 2 | **Tuân thủ 100% yêu cầu `DEC-21` (`WMS-REQ-EXL-001 v1.0`)** | Cả `BE v1.1` & `FE v1.1` tuân thủ đầy đủ: ghi nhớ nền `Spare H1`/`H2` (`Baseline Memory`); tách luồng cứng H1/H2 & xử lý riêng mã có ở cả 2 kho; chốt `4a` (`Manager` gửi đề xuất, `Admin` duyệt mới được bổ sung); chốt `4b` (`AD`/`AB` giữ nguyên, chỉ tham khảo, không tính vào tồn quản lý, không tự sửa/đồng bộ); bảo toàn mã text số `0` đầu; giữ nguyên & nhóm gần dòng trùng (không tự gộp); đề xuất mã mới xuống cuối; cảnh báo sai khác đủ **6 yếu tố**; **5 quyền Admin**; **Audit Trail 4 yếu tố**; và luồng tự tính **`SL cần đặt >= MIN` + xuất báo cáo Excel 5 cột đỏ** (gồm phát hiện H2 thiếu cột `Thông tin cần sửa`). | **PASS** |
| 3 | **Khớp nhất quán chéo giữa BE và FE** | `BE v1.1` và `FE v1.1` khớp 100% về bảng ánh xạ cột lệch header (`H1` R6+ vs `H2` R7+), xử lý cột chéo `AD`/`AB`, phân quyền `4a`, kiến trúc luồng 5 chặng, số lượng lỗi `AF`/`AG`/`X` trên `HTMV1` (`2.700`/`2.700`/`16`), và đồng bộ đầy đủ **9 mục `REQ-EXL-PEND`** còn mở (`01, 03, 04, 05, 06, 07, 09, 10, 11`) ở `BE` Mục 7.3 và `FE` Mục 6. | **PASS** |
| 4 | **Tuân thủ ràng buộc P0 & kiến trúc 3 máy chủ** | Bảo toàn kiến trúc `1 Central HTMV2 + 2 Local HTMV1/HTMV2`; không tự thiết kế Database chính thức (DDL/SQL), không viết code WMS, không bịa số liệu chưa đo trong `P0-T05`, không tự suy diễn quy tắc `PENDING`. | **PASS** |
| 5 | **Phân tích độc lập của `EXL-QC-01`** | Hoàn tất ma trận rủi ro chuyển đổi dữ liệu (Mục 3) và bộ tiêu chí kiểm thử sơ bộ phủ đủ **7 nhóm chất lượng** cho giai đoạn `P1–P5` (Mục 4). | **PASS** |
| 6 | **Chuẩn phiếu lỗi `BUG-ID` & Theo dõi đóng lỗi** | Đầy đủ theo dõi xác minh đóng `2/2` lỗi `BUG-P0-003` và `BUG-P0-004` ở Retest Vòng 1/2 tại Mục 2 bên dưới; `0` lỗi mở. | **PASS** |

---

## 2. THEO DÕI ĐÓNG LỖI & KIỂM THỬ HỒI QUY (RETEST VÒNG 1/2)

| Mã lỗi | Nhóm QA & Mức độ | Agent | Tóm tắt lỗi phát hiện ở Vòng 0 | Bằng chứng khắc phục & hồi quy xác minh trên `v1.1` | Trạng thái |
|---|---|---|---|---|---|
| **`BUG-P0-003`** | Nhóm 5 (`Dữ liệu`) \| **`High`** | `FRONT-END` | `P0_T04_EXCEL_ANALYSIS_FE.md` (`v1.0`) dòng `27`, `28`, `118` ghi nhầm `4.643` tổng công thức thành `4.643` ô lỗi/`#N/A` trên `AF` & `AG` của `HTMV1` (mâu thuẫn nội bộ `9.302 ≠ 5.416` và lệch `BE`); Mục 6 thiếu mã `REQ-EXL-PEND-10`. | Tại `FE v1.1` dòng `27`, `28`, `118` đã sửa chính xác: `AF` có `2.700` ô lỗi (`2.698 #N/A` + `2 #REF!`) trên `4.643` CT (`1.944` ô số, `420` ô `0`); `AG` có `2.700` ô lỗi (`2.697 #N/A`, `2 #REF!`, `1 #VALUE!`) trên `4.643` CT (`1.961` ô số, `922` ô `0`); `X` có `16` `#REF!`; hồi quy tổng **`2.700 + 2.700 + 16 = 5.416`** và khớp 100% `BE` dòng `163`. Mục 6 dòng `183–187` đã đồng bộ đủ `REQ-EXL-PEND-10` cùng toàn bộ `9` mã `REQ-EXL-PEND` còn mở. | **`CLOSED (VERIFIED)`** |
| **`BUG-P0-004`** | Nhóm 5 (`Dữ liệu`) \| **`Medium`** | `BACK-END` | `P0_T04_EXCEL_ANALYSIS_BE.md` (`v1.0`) bỏ sót `E: 1 #REF!` tĩnh trên `HTMV1` (`2.511` vs `2.513`), bỏ sót `F:2/G:1/H:1` `#N/A` tĩnh trên `HTMV2` (`2.470` vs `2.474`), ghi `THEKHO` S1 `C` là chữ `"#N/A"` và sót `D: 4 #N/A`, và gộp `Y` (`6.684`) vào `6.683` `whitespace_only`. | Tại `BE v1.1` đã sửa chuẩn xác: dòng `163` & `238` ghi đủ `HTMV1` lỗi tĩnh **`2.513`** (`Y: 2.511`, `AB: 1`, `E: 1`); dòng `164` & `238` ghi đủ `HTMV2` lỗi tĩnh **`2.474`** (`V: 823`, `W: 823`, `X: 796`, `Y: 28`, `F: 2`, `G: 1`, `H: 1`); dòng `165` & `238` ghi đúng `THEKHO` S1 **`7` ô lỗi Excel thực sự (`error`, `t="e"`):** `C: 3 #N/A`, `D: 4 #N/A`; dòng `123` & `238` tách đúng `T/V/W/X = 6.683` và **`Y = 6.684`** `whitespace_only`. Khớp 100% JSON `P0-T05` và hồi quy toàn bảng đếm không lỗi phát sinh. | **`CLOSED (VERIFIED)`** |

---

## 3. MA TRẬN RỦI RO CHUYỂN ĐỔI DỮ LIỆU ĐỘC LẬP (`EXL-QC-01`)

| Nhóm rủi ro | Mô tả thực tế từ bằng chứng `P0-T05` | Mức độ | Tác động nếu không kiểm soát ở P1–P5 | Biện pháp kiểm thử QC bắt buộc |
|---|---|---|---|---|
| **1. Toàn vẹn khóa & mất số `0` đầu** | `HTMV1` (`5.947` ô `B`), `HTMV2` (`3.934` ô `B`), `THEKHO` S1/S2 (`23.815`/`11.660` ô `B`, `T:1.153`, `Z:2.998`) lưu `string_shared` (`NumFmt 0...=0`), trộn Text+Số (`True` ở 3/4 bảng) và `92` ô cột `B` dư khoảng trắng/NBSP (`[ 04-18-609]`). | **Critical** | Mất số `0` đầu (`05-03-127` → lỗi hoặc sai mã), sinh hậu tố `.0` (`2563103750.0`), hoặc không khớp khi đối chiếu NBSP. | Test round-trip Import → DB → Export `.xlsx` bảo toàn từng ký tự; test khớp nguyên văn vs lệch NBSP. |
| **2. Trùng lặp & `"Mã mới..."`** | `HTMV1` cột `B`: `34` khóa / `757` dòng dư (`Mã mới` x`386`+); `HTMV2` cột `B`: `54` khóa / `2.664` dòng dư (`Mã mới` x`2.291`+); `THEKHO` S1: `23` mã thật lặp `x2` (S2 `0` trùng). | **High** | Tự động gộp làm mất dòng theo thiết bị/xưởng; hoặc dùng `"Mã mới"` làm khóa VLOOKUP gây nhân bản sai lệch hàng loạt. | Test giữ nguyên từng dòng, nhóm liền kề, cấm auto-merge; test tách hàng đợi `UNASSIGNED_CODE` cho `"Mã mới..."`. |
| **3. Thiếu dữ liệu & nhiễu giá trị giả** | `HTMV2` thiếu `Min` ở `~6.406/6.592` dòng (`Z` mới có `186`); `THEKHO` S2 có `6.683–6.684` ô `" "` ở `T:Y`, `8.144–8.170` ô `" "` ở `Z:AF`, `1.482` số `0` ở cột ngày `Y/AF`, chuỗi `"0"` từ `IFERROR`; `HTMV1` `5.416` lỗi CT & `2.513` lỗi tĩnh; `HTMV2` `2.474` lỗi tĩnh; `THEKHO` S1 `7` `#N/A`. | **High** | Coi `" "` hoặc `0` cứng cột ngày là dữ liệu thuộc kho H1/H2; che giấu thiếu mã bằng `"0"`; tự gán `Min=0` làm mất đơn đặt hàng trên H2. | Test ma trận phân biệt `empty` vs `0` cứng vs `"0"` vs `" "` vs `#N/A/#REF!`; test cảnh báo thiếu `Min` trên H2. |
| **4. Lệch cấu trúc, `SUM` & `AutoFilter`** | H1 (`37` cột, R6+) ≠ H2 (`36` cột, R7+); `THEKHO` S2 `E4:R4` thiếu `18` dòng cuối (`12323–12340`), `AutoFilter` thiếu `52` dòng (`12289–12340`), cột `K` chen giữa H1/H2; `10 External Links` cá nhân. | **High** | Đọc theo chỉ số cột làm lệch toàn bộ dữ liệu từ cột `M`/`O`; lọc theo `AutoFilter` hoặc lấy tổng `R4` làm rơi `18–52` vật tư cuối danh sách. | Test parser theo header 2 tầng + MergeCells; test đối chiếu `52` dòng cuối `THEKHO`; test chạy không cần mạng tới `10 ExtLinks`. |
| **5. Trộn chéo `H1 ↔ H2` & cột chéo `AD`/`AB`** | `THEKHO` S2 gộp chung H1 & H2; `Spare H1` có `AD: H2` (`6.963` số `0`), `Spare H2` có `AB: H1` (`6.591` CT link `[1]`) đặt ngược thứ tự `AC`. | **Critical** | Ghi nhầm tồn kho H1 sang H2 hoặc ngược lại; cộng nhầm `AD`/`AB` vào tồn quản lý làm sai số đặt hàng. | Test mã tồn tại đồng thời ở H1 & H2 phải tạo 2 luồng tách biệt; test khóa cứng không tính `AD`/`AB` vào `SL cần đặt`. |
| **6. Vượt quyền RBAC & thiếu Audit Trail** | Ranh giới `4a` (Manager chỉ đề xuất, duy nhất Admin thực thi 5 quyền) & `DEC-12` còn `PENDING`; vận hành 3 máy chủ dễ mất kết nối `Mas-aio`. | **Critical** | Manager/Nhân viên gọi API hoặc thao tác UI tự sửa/gộp/duyệt; mất dấu trước–sau hoặc đồng bộ đè phiên bản khi offline. | Test RBAC cả UI & API (`HTTP 403` cho non-Admin trên 5 hành động); test Audit Trail đủ 4 yếu tố + test Sync Conflict. |
| **7. Tính `SL cần đặt >= MIN` & form 5 cột đỏ** | Công thức cũ H1 tính tới `Max` (`AB-AF`, `2.700` lỗi); H2 **thiếu cột thứ 5 `Thông tin cần sửa`**, thiếu công thức đặt hàng & `97%+` thiếu `Min`. | **High** | Đặt thừa/thiếu so với `MIN` (và mức ưu tiên 2 `DEC-13`); file Excel xuất cho `HTMV2` sai form thiếu cột `Thông tin cần sửa`. | Test công thức `Tồn + SL đặt >= MIN` theo 3 mức ưu tiên; kiểm định file `.xlsx` xuất ra đủ 5 cột đỏ có AutoFilter cho cả H1 & H2. |

---

## 4. KHUNG TIÊU CHÍ KIỂM THỬ SƠ BỘ PHỦ ĐỦ 7 NHÓM CHẤT LƯỢNG (`P1–P5`)

| # | Nhóm kiểm thử (7 nhóm bắt buộc) | Tiêu chí kiểm định trọng tâm cho giai đoạn P1–P5 |
|---|---|---|
| **1** | **Kiểm thử kỹ thuật (Unit / Integration / API / DB)** | • Parser OpenXML đọc đúng theo tiêu đề 2 tầng (`R4–R5` H1, `R5–R6` H2, `R2–R3` THEKHO S2), bỏ qua `AutoFilter` bị cắt ngắn & đọc đủ `12.340` dòng.<br>• API Contract khớp 100% BE↔FE (tách tham số `plant=H1|H2`, `match_key` vs `raw_code`); giao dịch DB giữ khóa toàn vẹn `(plant_code, source_row)` và cô lập dữ liệu H1/H2. |
| **2** | **Kiểm thử giao diện Web App (UI / UX)** | • Phân tách trực quan không gian kho `HTMV1` / `HTMV2`; cột chéo `AD`/`AB` hiển thị badge Read-Only *"Chỉ tham khảo"*.<br>• Cảnh báo sai khác hiển thị rõ đủ **6 yếu tố** & phân biệt `[Trống]`/`[0 cứng]`/`["0"]`/`[" "]`/`[#N/A]`; thanh trạng thái `Local H1` / `Local H2` / `Central H2` & banner `Offline` rõ ràng. |
| **3** | **Kiểm thử nghiệp vụ thực tế (End-to-End)** | • Mô phỏng đầy đủ chu trình: Nạp nền `Spare H1`/`H2` → Nạp `THEKHO` mới → Tách luồng H1/H2 (mã chung xử lý riêng) → Nhóm gần dòng trùng không gộp → Manager gửi đề xuất mã mới xuống cuối → Admin duyệt/xử lý sai khác → Tự tính `SL cần đặt >= MIN` → Xuất báo cáo Excel 5 cột đỏ riêng H1 & H2. |
| **4** | **Kiểm thử phân quyền (RBAC)** | • Xác minh UI ẩn/khóa và Backend API trả `HTTP 403 Forbidden` khi `Manager` hoặc `Nhân viên` cố thực thi bất kỳ hành động nào trong **5 quyền Admin** (`Sửa`, `Gộp`, `Duyệt bổ sung`, `Cập nhật`, `Quyết định sai khác`) hoặc thực hiện `Rollback`. |
| **5** | **Kiểm thử dữ liệu (Integrity, Sync & Audit Trail)** | • `0` mất số `0` đầu qua toàn vòng đời; bảo toàn 100% cột ngoài phạm vi & công thức nội bộ (`U`, `S`, `E`, `F`); `0` trộn chéo `H1↔H2`.<br>• 100% thao tác thay đổi sinh **Audit Trail đủ 4 yếu tố** (`Trước–Sau`, `Người thực hiện`, `Người phê duyệt`, `Thời điểm`) + `AdminDecisionLog` bất biến; kiểm thử `Rollback` và `Sync Conflict` giữa 1 Central + 2 Local Server. |
| **6** | **Kiểm thử hiệu năng & chịu lỗi** | • Nạp và đối chiếu mượt file quy mô lớn (`24.786` + `12.340` + `7.817` + `6.597` dòng) và chạy offline khi ngắt `10 External Links`; ở P5 kiểm thử tải đồng thời **`30–50+` user** và kịch bản đứt/khôi phục mạng `Mas-aio` không mất/hỏng dữ liệu. |
| **7** | **User Acceptance Testing (UAT)** | • Kịch bản nghiệm thu đầu–cuối trên **Web Demo** do người dùng thật (Nhân viên kho, Manager H1/H2, Admin) thực hiện đối chiếu trực tiếp kết quả xuất Excel 5 cột đỏ với bài toán kho thực tế trước khi trình Owner ký `ACCEPTED` mở khóa P6. |

---

## 5. KẾT LUẬN NGHIỆM THU `EXL-QC-01`
- Không còn lỗi mở (`0` lỗi). Hai báo cáo `00_PROJECT_DOCUMENTS/P0_T04_EXCEL_ANALYSIS_BE.md` (`v1.1`) và `00_PROJECT_DOCUMENTS/P0_T04_EXCEL_ANALYSIS_FE.md` (`v1.1`) đủ điều kiện đạt **`PASS`** cho cổng **`P0-T04-EXL-QC-01`**, sẵn sàng chuyển **BOSS** tổng hợp trình **Owner** xem xét nghiệm thu (`ACCEPTED`) và chốt `9` mục `REQ-EXL-PEND` còn mở.


---

# PHỤ LỤC KIỂM ĐỊNH ĐỘC LẬP `v1.2` – ĐÍNH CHÍNH CHÍNH THỨC OWNER & BỘ 14 TEST CASES ĐỒNG BỘ TỒN KHO (`P0-T04-SYNC-V1.2-QC`)

> **Xác nhận ghi nhận Mode A (`DEC-20`):** Phụ lục kiểm định `v1.2` do `TESTER – WMS` (`a120b2aa-b2f3-47e7-ad37-b4497b437a20`, Mode A Read-Only) thực hiện và gửi về `BOSS – WMS` ghi nguyên văn. Hậu kiểm `git status --ignored -s` & `git diff --stat` xác nhận `TESTER – WMS` sửa `0` tệp.

- **Task ID:** `P0-T04-SYNC-V1.2-QC` | **Ngày kiểm định:** `2026-11-25`
- **Đối tượng kiểm định cố định:**
  1. `00_PROJECT_DOCUMENTS/WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.1` – Đính chính chính thức Owner `2026-11-25 20:46+07:00`)
  2. `00_PROJECT_DOCUMENTS/P0_T04_EXCEL_ANALYSIS_BE.md` (`v1.2`)
  3. `00_PROJECT_DOCUMENTS/P0_T04_EXCEL_ANALYSIS_FE.md` (`v1.2`)
- **KẾT LUẬN TỔNG THỂ `v1.2`:** **`PASS`** *(Khớp nhất quán 100% giữa `WMS-REQ-EXL-001 v1.1` ↔ `BE v1.2` ↔ `FE v1.2`; bằng chứng Bảng ánh xạ & cảnh báo đảo link cũ `AB`/`AC` trên `Spare H2.xlsx` chính xác 100%; hồi quy `0` lỗi quay lại đối với `BUG-P0-003` và `BUG-P0-004`)*

## A. XÁC MINH ĐỘC LẬP BẢNG ÁNH XẠ CHÍNH XÁC 3 WORKBOOK & HỒI QUY `v1.2`

| Workbook | Sheet (`visible`) | Vùng DL xác minh (`P0-T05`) | Cột `Mã VT` | Nguồn `THEKHO` | Cột tồn kho đích (Chỉ cập nhật) | Tồn chéo (`4b` – Chỉ tham khảo) | `MIN` cố định (Bất biến) | `MAX` cố định (Bất biến) | Kết quả QC |
|---|---|---|---|---|---|---|---|---|---|
| **`THEKHO`** (`6.THẺ KHO TỔNG...`) | `Tồn kho tháng 11` *(S1 `Mã vật tư` tham khảo)* | `R5–R12340` (`12.336` dòng DL; bỏ `R4` & bỏ qua `AutoFilter` `R12288`) | **`B`** (`12.337` ô, `0` trùng, `11.660` Text `0...`) | • H1: **`E`** (`SUM(G:J)`)<br>• H2: **`F`** (`SUM(L:R)`) *(bỏ `K`)* | *(Nguồn – Read-Only)* | *(Không có)* | *(Không lấy từ Thẻ kho)* | *(Không lấy từ Thẻ kho)* | **KHỚP 100%** |
| **`Spare H1.xlsx`** (`HTMV1`) | `Tổng` | `R6–R7817` (`7.812` dòng DL; Header `R4–R5`) | **`B`** (`7.815` ô, `5.947` Text `0...`) | Từ `THEKHO` S2 **`E` (`H1`)** | **`AC`** (`Tồn kho 16.11.26 / H1+ES`) *(không dùng `AF`)* | **`AD`** (`H2`, `7.741` ô) | **`AA`** (`Min`, `7.580` ô – **KHÔNG GHI ĐÈ**) | **`AB`** (`Max`, `7.581` ô – **KHÔNG GHI ĐÈ**) | **KHỚP 100%** |
| **`Spare H2.xlsx`** (`HTMV2`) | `Tổng` | `R7–R6597` (`6.591` dòng DL; Header `R5–R6`) | **`B`** (`6.592` ô, `3.934` Text `0...`) | Từ `THEKHO` S2 **`F` (`H2`)** | **`AC`** (`Tồn kho / H2`) *(xem bằng chứng đảo link)* | **`AB`** (`H1`, `6.594` ô) | **`Z`** (`Min`, `186` ô – **KHÔNG GHI ĐÈ**) | **`AA`** (`Max`, `184` ô – **KHÔNG GHI ĐÈ**) | **KHỚP 100%** |

- **Bằng chứng kiểm chứng trực tiếp cảnh báo đảo link cũ `AB`/`AC` trên `Spare H2.xlsx`:**
  - Tại `EXCEL_FORMULA_PROFILE_HTMV2_v20261125_f9798838.md` dòng `5–6` và `28–29`: `externalLink1` (`[1]`) trỏ tới `HTMV2/1.THẺ KHO TỔNG ME HTMV2-THÁNG 11.2026.xlsx` nhưng gán vào ô `AB7` (**header `R6 = H1`**); ngược lại `externalLink2` (`[2]`) trỏ tới `HTMV1/1.THẺ KHO TỔNG T11.2026-HTMV1.xlsx` nhưng gán vào ô `AC7` (**header `R6 = H2`**).
  - Ánh xạ WMS mới `THEKHO S2 E → Spare H1 AC` và `THEKHO S2 F → Spare H2 AC` bám theo tiêu đề chuẩn và chặn triệt để lỗi đảo kho cũ.
- **Kiểm tra nhất quán chéo `WMS-REQ-EXL-001 v1.1` ↔ `BE v1.2` ↔ `FE v1.2` & Hồi quy:** Đạt **`PASS` 7/7** hạng mục; `0` lỗi hồi quy trên `BUG-P0-003` và `BUG-P0-004`.

## B. BỘ 14 TRƯỜNG HỢP KIỂM THỬ CHUẨN (`TC-SYNC-01` ĐẾN `TC-SYNC-14`) – TRÌNH OWNER PHÊ DUYỆT

| Mã Test Case | Tiêu chí kiểm soát (Owner) | Dữ liệu / Kịch bản đầu vào | Kết quả mong đợi (Expected Result) |
|---|---|---|---|
| **`TC-SYNC-01`** | **#1 Đúng mã VT (`TEXT` số `0` đầu)** | Nạp `THEKHO`, `Spare H1`, `Spare H2` có mã text `0` đầu (`05-03-127`, `01-01-2634`, `01-18-2958`) và mã số thuần (`2563103750` tại `THEKHO` S1 trộn Text+Số). | 100% mã giữ nguyên kiểu `TEXT` qua Import → Đối chiếu → Lưu → Export `.xlsx`; `0` mã mất số `0` đầu, `0` mã sinh hậu tố `.0`. |
| **`TC-SYNC-02`** | **#1 Đúng mã VT & #8 Cảnh báo lệch khoảng trắng** | Mã bị dư khoảng trắng/NBSP (`\u00A0`) ở cột `B` (ví dụ `THEKHO` S1 `B6 = [ 04-18-609]`, `92` ô cột `B` trong `P0-T05`). | Bảo toàn `raw_item_code` nguyên văn (không tự sửa `Mã VT`); đối chiếu qua `match_key` và sinh cảnh báo sai khác định dạng ở `Thông tin cần sửa / cảnh báo`. |
| **`TC-SYNC-03`** | **#2 Đúng dòng nguồn `THEKHO` S2 (`R5–R12340`)** | Nạp `THEKHO` S2 có tổng `R4` (`SUM(5:12322)`), `AutoFilter A3:AS12288`, cột `K` chen giữa và dữ liệu tới `R12340`. | Hệ thống bỏ qua `R4` & cột `K`, đọc đủ `12.336` dòng (`R5–R12340`), không rơi `52` dòng ngoài `AutoFilter` hay `18` dòng cuối ngoài `SUM`. |
| **`TC-SYNC-04`** | **#3 Nguồn `E`/`F`, #4 Đích `AC`, #7 Chống đảo `H1↔H2`** | Cập nhật tồn kho từ `THEKHO` S2 vào `Spare H1` (cột `AC`, bỏ qua `AF: Tồn DP`) và `Spare H2` (cột `AC`, nơi công thức cũ `AB7`/`AC7` bị trỏ ngược link). | Chỉ lấy `THEKHO E → Spare H1 AC` và `THEKHO F → Spare H2 AC`; `0` dữ liệu bị đảo; cột chéo `AD`/`AB` giữ nguyên chỉ tham khảo (`4b`). |
| **`TC-SYNC-05`** | **#3, #4, #7 Mã tồn tại ở cả `H1` & `H2`** | Một mã vật tư có dữ liệu đồng thời ở cột `E > 0` và `F > 0` trên `THEKHO` S2, và có mặt trên cả `Spare H1` lẫn `Spare H2`. | Tách thành 2 luồng độc lập `(HTMV1, Mã VT) → H1 AC` và `(HTMV2, Mã VT) → H2 AC`; cấm cộng dồn `E + F` hoặc ghi chéo kho. |
| **`TC-SYNC-06`** | **#5 Giá trị số lượng không biến dạng** | Dòng `THEKHO` S2 có tồn kho là số nguyên dương, số `0`, và số thập phân lẻ (ví dụ số lẻ trong `G:J`/`L:R`/`E`/`F` của `THEKHO`). | Giá trị cập nhật vào cột tồn kho đích `AC` khớp chính xác giá trị từ `E`/`F` (chênh lệch `= 0`, không tự cắt lẻ hoặc nhân/chia sai). |
| **`TC-SYNC-07`** | **#6 Bất biến `MIN`/`MAX` & trường ngoài `AC`** | Chạy đối chiếu & Admin duyệt cập nhật tồn kho `AC` khi `THEKHO` có tên vật tư/ĐVT khác với `Spare H1`/`H2`. | `100%` ô `MIN` (`AA`/`Z`), `MAX` (`AB`/`AA`), `Mã VT` (`B`), `Tên VT` (`C`), `ĐVT` và cột ngoài `AC` không đổi (`diff = 0`); sai khác trường khác chỉ ghi cảnh báo 6 yếu tố. |
| **`TC-SYNC-08`** | **Bảo toàn dòng trùng mã & Tách `"Mã mới..."`** | Mã thật xuất hiện nhiều dòng trên `Spare H1`/`H2` và nhóm `386+` dòng `"Mã mới..."` (H1) / `2.291` dòng `"Mã mới..."` (H2). | Mã thật nhiều dòng giữ nguyên đủ từng dòng, nhóm đứng liền kề nhau, **không tự động gộp**; nhóm `"Mã mới..."` tách vào `UNASSIGNED_CODE` không đối chiếu nhầm. |
| **`TC-SYNC-09`** | **#8 Mã mới chưa có trong `Spare H1`/`H2`** | Mã hợp lệ có trên `THEKHO` S2 (thuộc H1 hoặc H2) nhưng chưa tồn tại trong `Spare H1`/`H2` tương ứng. | Đề xuất bổ sung xuống cuối đúng Workbook tương ứng (`NEW_ITEM_PROPOSAL`), **bắt buộc để trống `MIN`/`MAX` (`null`)**, chờ Admin duyệt (`4a`). |
| **`TC-SYNC-10`** | **#8 Cảnh báo 100% mã không khớp & giá trị nhiễu** | Mã chỉ có ở `Spare` (vắng trên `THEKHO`), `23` mã trùng + `7` ô `#N/A` trên `THEKHO` S1, ô `" "` / `"0"` chuỗi / `0` ngày (`Y`/`AF`) / `#N/A`. | 100% trường hợp không khớp hoặc lỗi nguồn đều sinh cảnh báo đủ **6 yếu tố** (`Mã VT`, `Tên VT`, `Kho`, `Hiện tại vs Mới`, `Trường khác`, `Đề xuất`); `0` ca bị bỏ qua im lặng. |
| **`TC-SYNC-11`** | **Công thức `SL cần đặt` & Lọc `Tồn mới < MIN`** | Case A: `MIN cố định=20, Tồn mới=12`; Case B: `MIN=20, Tồn mới=20`; Case C: `MIN=20, Tồn mới=25` (kèm kiểm tra không cộng cột chéo `AD`/`AB`). | Case A: `SL cần đặt = MAX(0, 20-12) = 8` → **đưa vào danh sách cần đặt**; Case B & C: `SL cần đặt = 0` → **lọc loại khỏi danh sách cần đặt**. |
| **`TC-SYNC-12`** | **Ca biên thiếu `MIN` cố định trên `HTMV2`** | Các dòng trên `Spare H2` đang trống `MIN` (cột `Z` thiếu ở ~`6.406`/`6.591` dòng dữ liệu). | Tuyệt đối không tự gán `MIN = 0` hay tính `SL cần đặt` giả định; tách vào mục/cảnh báo `"Thiếu MIN cố định – cần bổ sung"`. |
| **`TC-SYNC-13`** | **Xuất báo cáo Excel tách H1/H2 đủ 8 nhóm cột / 5 cột đỏ** | Xuất file `.xlsx` báo cáo đặt hàng riêng cho `HTMV1` và `HTMV2` sau khi cập nhật tồn kho đã duyệt. | File `.xlsx` tách riêng H1 & H2, đủ **8 nhóm cột bắt buộc**, **5 cột tiêu đề đỏ có AutoFilter** (`SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng`, `Thông tin cần sửa` — đủ cả trên `HTMV2`), `Mã VT` giữ `TEXT`. |
| **`TC-SYNC-14`** | **RBAC (`4a`), Audit Trail 4 yếu tố & 3 Servers** | `Manager`/`Nhân viên` thử gọi UI & API thực thi 5 quyền Admin; `Admin` duyệt cập nhật `AC` / bổ sung mã mới trên mô hình `1 Central + 2 Local`. | Non-Admin bị chặn `HTTP 403` cho cả 5 quyền Admin (`Manager` chỉ gửi được đề xuất); mọi thao tác được Admin duyệt ghi **Audit Trail bất biến đủ 4 yếu tố** (`Trước–Sau`, `Người thực hiện`, `Người phê duyệt`, `Thời điểm`). |


---

# THÔNG BÁO THU HỒI TRẠNG THÁI `PASS` CŨ ĐỐI VỚI BẢNG ÁNH XẠ CỘT (`INC-P0-001` – `REVOKED / HALTED`)

> **Quy tắc bảo toàn lịch sử (theo chỉ thị Owner `2026-11-25 22:19+07:00`):** Toàn bộ nội dung báo cáo `v1.1` và `v1.2` phía trên được **giữ nguyên 100% để lưu lịch sử kiểm toán**, KHÔNG xóa dữ liệu hay tài liệu gốc. Mục này ghi nhận chính thức việc **thu hồi trạng thái `PASS`** đối với phần xác nhận ánh xạ cột tồn kho đang bị nghi ngờ/mâu thuẫn.

- **Mã sự cố:** `INC-P0-001` | **Thời điểm thu hồi:** `2026-11-25 22:20+07:00`
- **Trạng thái hiệu lực mới của ánh xạ cột `P0-T04`:** **`REVOKED / HALTED – HEADER_FORMULA_DATA_CONFLICT (PENDING OWNER)`** *(thay thế kết luận `PASS` tại mục `P0-T04-EXL-QC-01` & `P0-T04-SYNC-V1.2-QC` đối với bảng ánh xạ cột `Spare H2` `AB`/`AC`)*.
- **Nguyên nhân thu hồi:**
  1. Kết luận `PASS` ở bản `v1.1` / `v1.2` đã chấp nhận bảng ánh xạ `Spare H2.xlsx: AC = Tồn kho đích H2, AB = Tồn chéo H1` dựa trên **tiêu đề chữ dòng `R6`** (`AB6="H1"`, `AC6="H2"`) mà **chưa đối chiếu tương quan dữ liệu thực tế** giữa `Spare H2.xlsx` và `THEKHO` Sheet 2 (`E`, `F`).
  2. Kiểm tra độc lập trực tiếp trên file gốc bởi cả `BACK-END` (`24` mã) và `TESTER` (`24` mã) đã chứng minh có **mâu thuẫn đối nghịch giữa tiêu đề (`AB6="H1"`, `AC6="H2"`) với công thức `VLOOKUP` & dữ liệu thực tế (`AB` trỏ `[1] HTMV2` khớp `THEKHO F` `3.435/3.553 = 96,68%`; `AC` trỏ `[2] HTMV1` khớp `THEKHO E` `3.432/3.553 = 96,60%`)**.
  3. Theo nguyên tắc bắt buộc mới của Owner: khi tiêu đề, công thức và dữ liệu mâu thuẫn, hệ thống **phải phát cảnh báo và DỪNG (`HALT`)**, không tự chọn cách hiểu; chỉ cập nhật lại bảng ánh xạ sau khi có đủ bằng chứng độc lập cho cả `Spare H2` & `Spare H1` và được **Owner phê duyệt chính thức**.


### Bổ sung Kết quả Kiểm tra Độc lập Dữ liệu Thực tế (`2026-11-25 22:29+07:00`)
- **`Spare H1.xlsx` (`P0-AUDIT-H1-STOCK-BE` 18 mã & `P0-AUDIT-H1-STOCK-QC` 16 mã – độc lập):** **`CLEAN`** (không có mâu thuẫn `Tiêu đề ↔ Công thức ↔ Dữ liệu`): `AC` (`H1+ES`) khớp `THEKHO E(H1)` `5.115/5.163` (`99,07%`); `AD` (`H2`) khớp `THEKHO F(H2)` `5.147/5.163` (`99,69%`); `48` dòng `AC != E` & `16` dòng `AD != F` là biến động ngày `16/11 → 25/11` (chứng minh qua chuỗi thời gian 3 chiều `05/11 → 16/11 → 25/11`); `AF` (`Tồn DP`) là link tháng 10 lỗi thời (`2.700` lỗi, `725` lệch `E`); `0` dòng ẩn, `7` cột ẩn (`G`, `H:L`, `M` ngoài cụm tồn kho).
- **`Spare H2.xlsx` (`P0-AUDIT-H2-ABAC-BE` 24 mã & `P0-AUDIT-H2-ABAC-QC` 24 mã – độc lập):** **`HALT – HEADER_FORMULA_DATA_CONFLICT`** tại `AB`/`AC` (`AB6="H1"` chứa link `[1] HTMV2` khớp `THEKHO F` `3.435/3.553 = 96,68%`; `AC6="H2"` chứa link `[2] HTMV1` khớp `THEKHO E` `3.432/3.553 = 96,60%`).
- **Quyết định bảo lưu:** Giữ nguyên trạng thái **`REVOKED / HALTED`** đối với bảng ánh xạ cho đến khi **Owner** trực tiếp phê duyệt phương án xử lý chính thức.


---

# ĐÓNG SỰ CỐ `INC-P0-001` & XÁC NHẬN HIỆU LỰC CHÍNH THỨC (`DEC-23` – `2026-11-26`)

- **Quyết định phê duyệt:** **`DEC-23`** (`2026-11-26` – Owner phê duyệt chính thức bộ ánh xạ & quy tắc mới và mở khóa Thiết kế `Phase 1`).
- **Trạng thái sự cố `INC-P0-001`:** **`RESOLVED (CLOSED)`** *(giữ nguyên toàn bộ lịch sử thu hồi `PASS` phía trên để lưu dấu vết kiểm toán)*.
- **Trạng thái `P0-T04`:** **`ACCEPTED`** (căn cứ 2 báo cáo kiểm định độc lập OpenXML `PASS 100%` thay thế hoàn toàn phần ánh xạ cũ):
  1. `05_QC_REPORTS/P0_ROWTRACE_FULL_QC_REPORT.md` — **`PASS`** (Retest 1, `14.537` mã thực + `3.417` unassigned + `111/111` cột + 8 trường luồng dữ liệu + 9 nhóm ngoại lệ; `BUG-P0-005` & `BUG-P0-006` CLOSED).
  2. `05_QC_REPORTS/P0_DEEP_AUDIT_4ITEMS_QC_REPORT.md` — **`PASS`** (Retest 1, `240` mã lệch `05-11/16-11/25-11`, `10.411` lỗi / `SUM R4` thiếu `18` dòng `+1.071` / `AutoFilter` thiếu `52` dòng, phân loại `1.924` H1 & `1.473` H2, bộ quy tắc `EX-01..EX-16`; `BUG-P0-007` & `BUG-P0-008` CLOSED).
- **Ánh xạ chính thức hiệu lực (`WMS-REQ-EXL-001 v1.2`):** `Spare H1!Tổng!AC = TỒN KHO H1 + ES (HOLD_ES_PENDING)`, `Spare H1!Tổng!AD = TỒN KHO H2 (4b Read-Only)`, **`Spare H2!Tổng!AB = TỒN KHO H2`**, **`Spare H2!Tổng!AC = TỒN KHO H1 (4b Read-Only)`**, `THEKHO!Tồn kho tháng 11!E = H1`, `F = H2`.
