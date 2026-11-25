# HỒ SƠ YÊU CẦU NGHIỆP VỤ CỐT LÕI – ĐỐI CHIẾU, ĐỒNG BỘ EXCEL & BÁO CÁO ĐẶT VẬT TƯ (`WMS-REQ-EXL-001`)

- **Mã tài liệu:** `WMS-REQ-EXL-001` | **Tầng ngữ cảnh:** `L1 – Frozen Core Business Requirements`
- **Phiên bản:** `v1.0 (APPROVED theo DEC-21, kèm 9 mục chi tiết kỹ thuật PENDING)` | **Cập nhật:** `2026-11-25`
- **Nguồn yêu cầu:** Yêu cầu nghiệp vụ cốt lõi & quyết định chốt trực tiếp từ **Owner** (`2026-11-25`, bao gồm bổ sung form báo cáo xuất Excel sau cập nhật và tính `SL cần đặt >= MIN`)
- **Tài liệu đối chiếu:** `PROJECT_STATE.md` (`v1.1`), `DECISION_LOG.md` (`v1.1`), `P0_INITIAL_ASSESSMENT.md` (`v0.1`), `06_CHECKPOINTS/EXCEL_PROFILE_20261125/DATA_PROFILE_CHECKPOINT_20261125.md` (`P0-T05 – ACCEPTED`)
- **Kiến trúc nền tảng bảo toàn:** **1 Central Server HTMV2 + 1 Local Server HTMV1 + 1 Local Server HTMV2**

---

## 1. BÀI TOÁN NGHIỆP VỤ CỐT LÕI (ĐÃ ĐƯỢC OWNER PHÊ DUYỆT TẠI `DEC-21`)

### 1.1. Hai file dữ liệu gốc làm nền đối chiếu (`Baseline Reference Data`)
- **`Spare H1.xlsx`:** Dữ liệu vật tư kho **HTMV1**.
- **`Spare H2.xlsx`:** Dữ liệu vật tư kho **HTMV2**.
- **Yêu cầu:** Hệ thống phải đọc, phân tích và ghi nhớ đầy đủ cấu trúc, dữ liệu, mã vật tư, công thức, và **quan hệ giữa các sheet / liên kết file** của `Spare H1` và `Spare H2` để làm dữ liệu nền đối chiếu các file `THẺ KHO TỔNG` cung cấp sau này.

### 1.2. File cập nhật `THẺ KHO TỔNG H1+H2` & Nguyên tắc phân luồng cứng
- Khi nhận phiên bản mới của **`THẺ KHO TỔNG H1+H2`**, hệ thống tự động đọc và đối chiếu với dữ liệu nền đã ghi nhớ từ `Spare H1` và `Spare H2`.
- **Nguyên tắc phân luồng bắt buộc (Cross-Plant Isolation):**
  1. Dữ liệu thuộc cột **H1** phải đi vào luồng xử lý **`Spare H1`**.
  2. Dữ liệu thuộc cột **H2** phải đi vào luồng xử lý **`Spare H2`**.
  3. **Nếu một mã vật tư có dữ liệu ở cả H1 và H2 thì xử lý riêng độc lập cho từng kho.**
  4. **Mã vật tư là khóa đối chiếu chính.**
  5. **Tuyệt đối không đưa nhầm dữ liệu giữa hai kho H1 và H2.**
- **Chính sách 2 cột tồn kho chéo hiện hữu (`REQ-EXL-PEND-02` – ĐÃ CHỐT theo quyết định Owner `4b`):**
  - Hai cột tồn kho chéo trên file nguồn (`AD: H2` trên `Spare H1.xlsx` và `AB: H1` trên `Spare H2.xlsx`) **được giữ nguyên trong dữ liệu nguồn**.
  - **Cho phép hiển thị để tham khảo** khi xem vật tư.
  - **Không lấy số tồn kho chéo làm số tồn của kho đang quản lý.**
  - **Không tự động sửa hoặc đồng bộ hai cột này.**
  - Mọi thay đổi dữ liệu vẫn phải tuân thủ quyền **Admin**.

### 1.3. Quy tắc đối chiếu mã vật tư
1. **Mã đã tồn tại:** Tìm và đối chiếu đúng mã vật tư tương ứng trong file Spare của kho đó.
2. **Một mã vật tư có nhiều dòng:** Giữ nguyên từng dòng, sắp xếp các dòng cùng mã gần nhau để thuận tiện quản lý.
3. **Không tự động gộp dòng.**
4. **Mã mới chưa có trong `Spare H1` hoặc `Spare H2`:** Xác định đúng kho (`H1` hay `H2`), sau đó **đề xuất bổ sung xuống cuối file tương ứng**.
5. **Không tự ý đổi mã vật tư hoặc tạo mã khác.**

### 1.4. Quy tắc phát hiện sai khác (Đủ 6 yếu tố bắt buộc)
Khi dữ liệu mới (`THẺ KHO TỔNG`) và dữ liệu hiện tại (`Spare H1`/`Spare H2`) khác nhau, hệ thống phải:
1. Hiển thị **Mã vật tư** và **Tên vật tư**.
2. Chỉ rõ **kho `H1` hoặc `H2`** (kèm nguồn đối chiếu).
3. Hiển thị rõ **Dữ liệu hiện tại** và **Dữ liệu mới**.
4. Chỉ rõ **Trường dữ liệu bị khác**.
5. Đưa ra **Cảnh báo** và **Đề xuất phương án xử lý**.
6. **Không tự động ghi đè hoặc sửa dữ liệu.**

### 1.5. Quyền quyết định duy nhất của Admin & Phân quyền (`REQ-EXL-PEND-08` – ĐÃ CHỐT theo quyết định Owner `4a`)
- **Chỉ Admin mới được quyền thực hiện 5 hành động:**
  1. Sửa dữ liệu.
  2. Gộp các dòng vật tư.
  3. Phê duyệt bổ sung (bao gồm mã vật tư mới).
  4. Cập nhật dữ liệu.
  5. Quyết định xử lý các trường hợp sai khác.
- **Ranh giới quyền Manager & Nhân viên (`DEC-21` / `4a`):**
  - **Manager gửi đề xuất (bổ sung mã mới / điều chỉnh trong phạm vi nhà máy); chỉ sau khi Admin phê duyệt mới được bổ sung/cập nhật chính thức.**
  - **Nhân viên thông thường chỉ được thao tác trong phạm vi quyền được cấp.**
- **Truy vết kiểm toán (Audit Trail – Đủ 4 yếu tố bắt buộc):**
  - Mọi thay đổi phải lưu đầy đủ: **(1) Dữ liệu trước và sau khi sửa**, **(2) Người thực hiện**, **(3) Người phê duyệt**, **(4) Thời điểm thay đổi**, kèm **lịch sử quyết định** của Admin.

### 1.6. Nguyên tắc bảo toàn dữ liệu (Bắt buộc)
1. Quá trình đọc và đối chiếu **tuyệt đối không làm thay đổi dữ liệu gốc**.
2. **Không tự ý xóa, sửa, ghi đè, gộp hoặc di chuyển dữ liệu.**
3. **Mã vật tư phải được bảo toàn chính xác tuyệt đối, bao gồm các mã dạng text có số `0` ở đầu** *(bằng chứng `P0-T05`: `5.947` mã ở `Spare H1`, `3.934` ở `Spare H2`, `23.815`/`11.660` ở `THEKHO`)*.
4. Mọi thay đổi dữ liệu phải có quyền Admin, được Admin phê duyệt và có truy vết trước–sau.

### 1.7. Tính toán số lượng cần đặt (`>= MIN`) & Xuất báo cáo Excel sau cập nhật *(Bổ sung từ Owner `2026-11-25`)*
- **Luồng sau cập nhật:** Khi nạp file `THẺ KHO TỔNG H1+H2` và hoàn tất cập nhật có phê duyệt cho 2 luồng **H1** và **H2**, hệ thống **tự động tính toán số lượng vật tư cần đặt (`SL cần đặt`) để tồn kho sau đặt `= hoặc > MIN`**, sau đó **xuất báo cáo kết quả ra file Excel theo form chuẩn** (riêng từng nhà máy HTMV1 / HTMV2).
- **Cấu trúc cột form báo cáo theo ảnh đính kèm của Owner (5 cột vùng tiêu đề đỏ có AutoFilter):**
  1. `SL cần đặt`
  2. `Mục đích sử dụng`
  3. `Người đặt`
  4. `Xưởng`
  5. `Thông tin cần sửa`
- **Đối chiếu bằng chứng thực tế từ hồ sơ `P0-T05`:**
  - Trên `Spare H1.xlsx`: 5 cột này khớp nguyên văn 100% với cụm cột `AG:AK` dòng tiêu đề `R5` (`AG: SL cần đặt`, `AH: Mục đích sử dụng`, `AI: Người đặt`, `AJ: Xưởng`, `AK: Thông tin cần sửa`); hiện cột `AG` có công thức `AB{R}-AF{R}` (`Max - Tồn DP`) ở dòng `2975–7629` (đang bị lỗi `#N/A` do external link ở `AF`) và số cứng ở các dòng trên; ô `AH1` có ghi chú mức 1 / mức 2.
  - Trên `Spare H2.xlsx`: hiện có 4 cột `AG:AJ` (`AG: SL cần đặt`, `AH: Mục đích sử dụng`, `AI: Người đặt`, `AJ: Xưởng`), **chưa có cột `Thông tin cần sửa`**, chưa có công thức tự tính ở `AF`/`AG`, và cột `Z` (`Min`) hiện mới có `186`/`6.592` dòng có dữ liệu.
  - Các chi tiết còn thiếu về bộ cột định danh bên trái đi kèm 5 cột đỏ này, điều kiện lọc dòng xuất báo cáo và công thức chuẩn hóa tính `SL cần đặt` (`>= MIN`, mức ưu tiên 1/2/3, làm tròn) được theo dõi tại **`REQ-EXL-PEND-11`** & **`DEC-13`**.

---

## 2. ĐỐI CHIẾU VỚI MASTER PLAN, `DECISION_LOG.md` & KIẾN TRÚC HIỆN TẠI

| Nhóm đối chiếu | Nội dung chi tiết | Tham chiếu tài liệu hiện hành |
|---|---|---|
| **A. Đã đồng bộ & Đã chốt (`DEC-21`)** | • Phạm vi 3 workbook (`HTMV1`, `HTMV2`, `Thẻ kho`), kiến trúc 3 máy chủ (**1 Central HTMV2 + 1 Local HTMV1 + 1 Local HTMV2**).<br>• Cơ chế dữ liệu nền ghi nhớ (`Baseline Memory`) của `Spare H1` & `Spare H2`; phân luồng cứng `H1 → Spare H1`, `H2 → Spare H2`, xử lý riêng khi mã có ở cả 2 kho.<br>• Chốt chính sách cột tồn chéo `AD`/`AB` (`4b`: giữ nguyên, chỉ tham khảo, không tính vào tồn kho quản lý, không tự sửa/đồng bộ).<br>• Chốt ranh giới quyền Manager vs Admin (`4a`: Manager gửi đề xuất, Admin duyệt mới được bổ sung).<br>• Giữ nguyên & nhóm gần dòng trùng mã (không tự gộp), đề xuất bổ sung mã mới xuống cuối file tương ứng, bảo toàn mã text số `0` đầu.<br>• Cảnh báo sai khác đủ 6 yếu tố, 5 quyền duy nhất của Admin, Audit Trail đủ 4 yếu tố.<br>• Tự tính `SL cần đặt` (`>= MIN`) sau cập nhật & xuất báo cáo Excel theo form 5 cột đỏ đính kèm. | `DECISION_LOG.md` (`DEC-02`, `DEC-03`, `DEC-11`, `DEC-13`, `DEC-15`, `DEC-21`), `PROJECT_STATE.md` (`v1.1`). |
| **B. Đang phân tích trong `P0-T04`** | • Kiểm chứng định lượng 5 nhóm dữ liệu trên hồ sơ nhẹ `P0-T05` (`EXCEL_PROFILE_20261125/`) + đối chiếu công thức hiện hữu ở `AG`/`AF`/`AA`/`AB` (`HTMV1`) và `Z`/`AA`/`AE`/`AF`/`AG` (`HTMV2`). | `P0-T04` (`EXL-BE-01/02`, `EXL-FE-01`, `EXL-QC-01`). |
| **C. Còn `PENDING` kỹ thuật/nghiệp vụ chi tiết** | • `9` mục `REQ-EXL-PEND-01`, `03..07`, `09..11` (đã đóng `PEND-02` và `PEND-08`) + `DEC-08`..`DEC-16`. | Xem bảng Mục 4 bên dưới. |

---

## 3. THÔNG TIN CẦN KIỂM CHỨNG KHI PHÂN TÍCH 3 FILE EXCEL (`P0-T04`)

1. **Định nghĩa thực tế của "cột H1" và "cột H2" trong `THẺ KHO TỔNG H1+H2`:**
   - Đối chiếu 3 nhóm cột trên Sheet 2 (`Tồn kho tháng 11`): tổng tồn `E`/`F`, tồn kho con `G:J`/`L:R`, khối phụ trợ `T:Y`/`Z:AF`; phân loại dòng riêng H1, riêng H2, có ở cả H1 & H2 (xử lý riêng từng kho), và dòng tồn `= 0` nhưng có nội dung phụ trợ hoặc `" "` / `"0"`.
2. **Quan hệ giữa Sheet 1 (`Mã vật tư` – `24.786` dòng, `23` mã trùng) và Sheet 2 (`Tồn kho tháng 11` – `12.340` dòng, `0` mã trùng):**
   - Xác minh nguồn đối chiếu chính, xử lý `23` mã trùng Sheet 1, `18` dòng cuối ngoài `SUM E4:R4` (`12323–12340`) và `52` dòng cuối ngoài `AutoFilter` (`A3:AS12288`).
3. **Chất lượng & bảo toàn khóa đối chiếu `Mã vật tư` (cột `B`):**
   - Bảo toàn tuyệt đối text số `0` đầu (`5.947` / `3.934` / `23.815` / `11.660`), phân tích trộn Text+Số, khoảng trắng/NBSP (`43+6+39+4` ô), và tách nhóm trùng mã thật với nhóm `"Mã mới"` (`386+` ở `HTMV1`, `2.291` ở `HTMV2`).
4. **Bảng ánh xạ cột lệch header & so sánh sai khác 6 yếu tố:**
   - Ánh xạ theo tiêu đề giữa `Spare H1` (`37` cột `A–AK`, header `R4–R5`, dữ liệu `R6`), `Spare H2` (`36` cột `A–AJ`, header `R5–R6`, dữ liệu `R7`) và `THEKHO`; xác minh vai trò `10 External Links` và `5.416` lỗi công thức `#N/A`/`#REF!` trên `HTMV1`.
5. **Cơ chế tính `SL cần đặt` (`>= MIN`) & Form báo cáo xuất Excel sau cập nhật:**
   - Kiểm chứng các cột liên quan tính đặt hàng trên `Spare H1` (`Z: Mức độ ưu tiên`, `AA: Min`, `AB: Max`, `AC: Tồn H1+ES`, `AF: Tồn DP`, `AG:AK`) và `Spare H2` (`Y: Mức độ ưu tiên`, `Z: Min` mới có `186` dòng, `AA: Max`, `AC: Tồn H2`, `AE: Auto min max`, `AF: Tồn < min`, `AG:AJ`), đối chiếu độ lệch giữa công thức cũ `Max - Tồn DP` (`AG` của H1) với yêu cầu mới `>= MIN` + `DEC-13` (mức ưu tiên 2), và đối chiếu form 5 cột đỏ (`SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng`, `Thông tin cần sửa`).

---

## 4. DANH SÁCH QUY TẮC NGHIỆP VỤ CHI TIẾT (`RESOLVED` vs `PENDING`)

| Mã mục | Liên kết `DEC`/`VM` | Nội dung quy tắc cần chốt | Trạng thái |
|---|---|---|---|
| **REQ-EXL-PEND-02** | `DEC-21` (`4b`) | Chính sách 2 cột tồn kho chéo (`AD: H2` trên `Spare H1`; `AB: H1` trên `Spare H2`): giữ nguyên trong dữ liệu nguồn, cho phép hiển thị tham khảo khi xem vật tư, không lấy làm tồn kho đang quản lý, không tự động sửa/đồng bộ, mọi thay đổi tuân thủ quyền Admin. | **`RESOLVED`** |
| **REQ-EXL-PEND-08** | `DEC-12`, `DEC-16`, `DEC-21` (`4a`) | Ranh giới quyền Admin vs Manager: **Manager gửi đề xuất, chỉ Admin phê duyệt mới được bổ sung/cập nhật chính thức.** Nhân viên thông thường chỉ thao tác theo quyền được cấp. | **`RESOLVED`** |
| **REQ-EXL-PEND-01** | `DEC-21` | Tiêu chí định lượng xác định dòng trên `THẺ KHO TỔNG` có dữ liệu thuộc luồng `H1`, luồng `H2`, hay cả hai (`E`/`F > 0`, kho con `G:J`/`L:R`, hay khối `NỘI DUNG H1/H2` `T:Y`/`Z:AF`). *(Đã chốt: nếu có ở cả hai thì xử lý riêng từng kho.)* | `PENDING` |
| **REQ-EXL-PEND-03** | `DEC-14`, `DEC-16` | Danh sách chính xác các trường dữ liệu tham gia đối chiếu phát hiện sai khác 6 yếu tố và quy tắc chuẩn hóa chuỗi (khoảng trắng thừa/NBSP/hoa-thường). | `PENDING` |
| **REQ-EXL-PEND-04** | `DEC-14`, `DEC-15` | Quy tắc xử lý các dòng chưa có mã chính thức (`Mã mới`, `MÃ mới T10L1/T10L2`... — `386+` dòng ở `HTMV1`, `2.291` dòng ở `HTMV2`) khi đối chiếu theo khóa `Mã vật tư`. | `PENDING` |
| **REQ-EXL-PEND-05** | `DEC-14` | Vai trò đối chiếu giữa Sheet 1 (`Mã vật tư`) và Sheet 2 (`Tồn kho tháng 11`) của `THẺ KHO TỔNG`; xử lý `23` mã trùng Sheet 1 và `18` dòng cuối ngoài `SUM` ở Sheet 2. | `PENDING` |
| **REQ-EXL-PEND-06** | `DEC-15` (`VM-07`) | Quy tắc sắp xếp phụ khi giữ nguyên & nhóm gần nhiều dòng cùng mã (theo `STT` gốc, xưởng, thiết bị hay ngày cập nhật) và phạm vi áp dụng (UI/DB/file xuất). | `PENDING` |
| **REQ-EXL-PEND-07** | `DEC-16` (`VM-08`) | Bộ trường điền sẵn và trường để trống khi đề xuất bổ sung mã mới xuống cuối luồng `Spare H1`/`Spare H2`; cách kế thừa công thức cột tính toán (`U`, `AF`, `AG` của H1; `S`, `AB`, `AC` của H2). | `PENDING` |
| **REQ-EXL-PEND-09** | `DEC-14` (`VM-06`) | Ma trận phân loại cảnh báo sai khác giữa `ô trống`, `số 0 cứng` (`1.482` ô `0` ở cột ngày `Y`/`AF`), `chuỗi "0"` (`IFERROR`), `khoảng trắng " "`, và `lỗi #N/A / #REF!` (`5.416` ô trên `HTMV1`). | `PENDING` |
| **REQ-EXL-PEND-10** | `DEC-11`, `DEC-13` | Cơ chế lưu trữ & xuất file phiên bản mới sau khi Admin phê duyệt (WMS DB là nguồn chân lý + xuất file bảo toàn cột ngoài phạm vi & rollback) và cách xử lý `10 External Links` cũ. | `PENDING` |
| **REQ-EXL-PEND-11** | `DEC-13`, `DEC-16` (`VM-05`, `VM-09`) | **Form báo cáo xuất Excel sau cập nhật & Công thức `SL cần đặt >= MIN`:** (a) Danh sách đầy đủ các cột định danh bên trái đi kèm 5 cột đỏ (`SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng`, `Thông tin cần sửa`) cho cả `HTMV1` & `HTMV2` (bao gồm bổ sung cột `Thông tin cần sửa` cho `HTMV2`); (b) Điều kiện lọc dòng xuất báo cáo (chỉ dòng có `SL cần đặt > 0` / tồn `< Min` hay toàn bộ); (c) Công thức chính xác tính `SL cần đặt` (`Min - Tồn`, `Max - Tồn` hay theo mức ưu tiên 1/2/3 & quy tắc làm tròn `DEC-13`), và xử lý các dòng `Min` đang trống (`HTMV2` mới có `186` dòng có `Min`). | `PENDING` |

---

## 5. PHÂN BỔ GIAI ĐOẠN TRIỂN KHAI (P0 → P6)

| Giai đoạn | Vai trò đối với bài toán đối chiếu, duyệt Admin & báo cáo đặt hàng Excel | Đầu ra chính dự kiến |
|---|---|---|
| **P0** *(Hiện tại)* | Thực hiện `P0-T04`, `P0-T06`, `P0-T07`, `P0-T08`, kiểm chứng 5 nhóm dữ liệu Mục 3, đóng `9` mục `REQ-EXL-PEND` còn lại & `DEC-08`..`16`, lập `MASTER_IMPLEMENTATION_PLAN.md`. | `P0_T04_EXCEL_ANALYSIS_{BE,FE}.md`, `05_QC_REPORTS/P0_T04_EXCEL_QC_REPORT.md`, đặc tả đã duyệt. |
| **P1** *(Lõi chính)* | Triển khai trọn bộ luồng: Ghi nhớ nền `Spare H1`/`H2` → Nạp & đối chiếu `THẺ KHO TỔNG` phân luồng cứng H1/H2 (xử lý riêng mã có ở cả 2 kho, giữ nguyên/tham khảo cột chéo `AD`/`AB`) → Giữ nguyên & nhóm gần dòng trùng mã, đề xuất bổ sung mã mới xuống cuối → Cảnh báo sai khác 6 yếu tố → Hàng đợi phê duyệt duy nhất Admin (Manager đề xuất) → Audit Trail 4 yếu tố → Tự tính `SL cần đặt >= MIN` & Xuất báo cáo Excel theo form chuẩn riêng H1/H2 + Rollback. | Module Import/Baseline, Reconciliation Engine, Discrepancy & Admin Approval UI, Auto Order-Qty & Excel Export Engine, Audit Log P1. |
| **P2–P4** | Chuẩn hóa danh mục vật tư cốt lõi 2 nhà máy trên DB (P2), vận hành nhập/xuất/chuyển kho HTMV1↔HTMV2 (P3), trung tâm Audit Trail & kiểm soát RBAC Backend (P4). | Hệ thống vận hành kho & quản trị kiểm soát toàn diện. |
| **P5** | Kiểm thử độc lập đủ 7 nhóm chất lượng (chống chéo H1↔H2, bảo toàn số `0` đầu, chặn vượt quyền non-Admin, đúng công thức `SL cần đặt >= MIN` & form xuất Excel, 30–50+ user, đứt mạng 3 server) & nghiệm thu **Web Demo**. | Biên bản nghiệm thu Web Demo (`ACCEPTED`). |
| **P6** *(Khóa 5 bước)* | Chỉ đóng gói & cài đặt lên 1 Central Server + 2 Local Server + PC/Laptop sau chuỗi `Web Demo → Người dùng kiểm thử → Người dùng nghiệm thu → Người dùng ra lệnh rõ ràng → P6`. | Bộ cài/triển khai chính thức có versioning & rollback. |

---

## 6. CHANGE LOG (`v0.1 → v1.0`)

| Phiên bản | Ngày | Nội dung thay đổi |
|---|---|---|
| `v0.1` | 2026-11-25 | Bản nháp ban đầu ghi nhận yêu cầu nghiệp vụ cốt lõi từ Owner + 10 mục `REQ-EXL-PEND-01`..`10`. |
| `v1.0` | 2026-11-25 | **Phê duyệt chính thức theo `DEC-21`:** Bổ sung 4 điểm chi tiết hóa từ Owner (xử lý riêng mã có ở cả H1 & H2; cảnh báo sai khác đủ 6 yếu tố; 5 quyền duy nhất Admin + 4 yếu tố Audit Trail; bảo toàn mã text số `0` đầu & quan hệ sheet/liên kết); đóng **`REQ-EXL-PEND-02 = RESOLVED`** (`4b`) và **`REQ-EXL-PEND-08 = RESOLVED`** (`4a`); bổ sung Mục 1.7 về **tự tính `SL cần đặt >= MIN` & xuất báo cáo Excel theo form 5 cột đỏ đính kèm** và mở **`REQ-EXL-PEND-11`** (`PENDING`). |
