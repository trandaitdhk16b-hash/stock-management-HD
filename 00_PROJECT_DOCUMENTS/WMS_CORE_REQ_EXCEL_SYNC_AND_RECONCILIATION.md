# HỒ SƠ YÊU CẦU NGHIỆP VỤ CỐT LÕI – ĐỐI CHIẾU, ĐỒNG BỘ TỒN KHO EXCEL & BÁO CÁO ĐẶT VẬT TƯ (`WMS-REQ-EXL-001`)

- **Mã tài liệu:** `WMS-REQ-EXL-001` | **Tầng ngữ cảnh:** `L1 – Frozen Core Business Requirements`
- **Phiên bản:** `v1.2 (APPROVED theo DEC-23 – Đóng sự cố INC-P0-001, chuẩn hóa ánh xạ Spare H2 AB/AC, nguyên tắc tra cứu độc lập theo Mã VT, bộ EX-01..EX-16 & ES = HOLD_ES_PENDING)` | **Cập nhật:** `2026-11-26`
- **Nguồn yêu cầu:** Quyết định `DEC-21`, Đính chính Owner `2026-11-25`, Xác nhận ý nghĩa cột & nguyên tắc truy vết dòng độc lập Owner `2026-11-26`, và Phê duyệt chính thức **`DEC-23`** (`2026-11-26`)
- **Tài liệu đối chiếu:** `DECISION_LOG.md` (`v1.2`), `PROJECT_STATE.md` (`v1.2`), `06_CHECKPOINTS/P0_ROWTRACE_FULL_20261126/P0_ROWTRACE_FULL_ANALYSIS_BE.md` (`QC PASS`), `06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/P0_DEEP_AUDIT_4ITEMS_BE.md` (`QC PASS`)
- **Kiến trúc nền tảng bảo toàn:** **1 Central Server HTMV2 + 1 Local Server HTMV1 + 1 Local Server HTMV2**

> **HIỆU LỰC CHÍNH THỨC (`DEC-23` – ĐÓNG `INC-P0-001`):** Bảng ánh xạ `v1.2` dưới đây **thay thế hoàn toàn** bảng ánh xạ `v1.1` trước đây (vốn bị thu hồi `PASS` tại `INC-P0-001` do nhầm cột `AB`/`AC` trên `Spare H2.xlsx` theo nhãn tiêu đề đảo `R6`). Mọi quy tắc đều đã được xác minh trực tiếp trên OpenXML gốc qua 2 đợt QC độc lập (`P0-ROWTRACE-FULL` & `P0-DEEP-AUDIT-4ITEMS`, `PASS 100%`).

---

## 1. QUY TẮC NGHIỆP VỤ CHÍNH THỨC (`DEC-21` + `DEC-23`)

### 1.1. Ý nghĩa chính thức các cột tồn kho & `MIN`/`MAX` trong 3 Workbook
1. **`Spare H1.xlsx` (`Tổng`, `R6–R7817`):**
   - **`AC` (`TỒN KHO H1 + ES`):** Cột tồn kho đích của `HTMV1`, mang đầy đủ ý nghĩa **`H1 + ES`** (KHÔNG ghi là tồn H1 đơn thuần; KHÔNG nhầm với `Spare H2!Tổng!AC`). **Chính sách hiện hành (`DEC-23` / Hướng 2B):** thành phần `ES` giữ trạng thái **`HOLD_ES_PENDING`** (chỉ hiển thị đối chiếu `THEKHO!E` cạnh `Spare H1!AC`, tạm khóa ghi đè `H1!AC` cho đến khi Owner bổ sung nguồn/quy tắc `ES`).
   - **`AD` (`TỒN KHO H2 – tham khảo chéo`):** Cột tồn kho chéo (`DEC-21 / 4b`) — chỉ hiển thị Read-Only, không tính vào tồn quản lý, không tự sửa/đồng bộ.
   - **`AA` (`MIN` cố định) & `AB` (`MAX` cố định):** Thiết lập sẵn, **bất biến 100%**, không lấy từ `THEKHO` và tuyệt đối không ghi đè khi đồng bộ.
2. **`Spare H2.xlsx` (`Tổng`, `R7–R6597`):**
   - **`AB` (`TỒN KHO H2` – CỘT ĐÍCH CẬP NHẬT):** Thực tế chứa tồn kho `HTMV2` (`6.591` VLOOKUP trỏ `[1] HTMV2`, khớp `THEKHO!F` `96,68%`). Lưu ý: nhãn gốc tại `R6` (`AB6 = "H1"`) bị đảo tiêu đề — hệ thống khóa schema cố định theo `EX-04`, không phụ thuộc nhãn chữ bị đảo.
   - **`AC` (`TỒN KHO H1 – tham khảo chéo`):** Thực tế chứa tồn kho tham khảo `HTMV1` (`6.591` VLOOKUP trỏ `[2] HTMV1`, khớp `THEKHO!E` `96,60%`, nhãn gốc `AC6 = "H2"` bị đảo). Tuân thủ `DEC-21 / 4b`: chỉ hiển thị Read-Only, không tính vào tồn quản lý H2, không tự sửa/đồng bộ.
   - **`Z` (`MIN` cố định – mới có `184` ô DL / `3.328` dòng khớp bị trống) & `AA` (`MAX` cố định):** **Bất biến 100%**, không lấy từ `THEKHO`, không ghi đè khi đồng bộ, cấm tự ép `MIN = 0` khi trống (`EX-14`).
3. **`6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` (`THEKHO` – nguồn Read-Only):**
   - Sheet chính: **`Tồn kho tháng 11`** (`R5–R12340`, `12.336` dòng DL; bỏ qua dòng tổng `R4` thiếu `18` dòng `+1.071` H2, bỏ qua `<autoFilter A3:AS12288>` thiếu `52` dòng, bỏ qua cột trung gian `K`).
   - **`E` (`=SUM(G:J)`):** Nguồn **`TỒN KHO H1`** (`Kho CĐ, BS, E9, Mới`).
   - **`F` (`=SUM(L:R)`):** Nguồn **`TỒN KHO H2`** (`ASS, BS, PS, ĐL, HT, Cũ, Mới`).
   - Sheet 1 (`Mã vật tư`, `R5–R24788`, đang ẩn `24.782` dòng AutoFilter): chỉ dùng tham khảo danh mục.

### 1.2. Nguyên tắc tra cứu độc lập theo `Mã vật tư` & Phân luồng cứng `H1` / `H2`
1. **KHÔNG giả định cùng dòng hay cùng cột giữa 3 Workbook** (`0,00%` trùng số dòng thực tế):
   - Đọc `Mã vật tư` (`TEXT`, bảo toàn số `0` đầu) trong `THEKHO!Tồn kho tháng 11` → xác định dòng thực tế trên `THEKHO`.
   - Tra cứu độc lập `Mã vật tư` trong `Spare H1!Tổng` → lấy danh sách toàn bộ dòng thực tế `List<RowNumber>`.
   - Tra cứu độc lập `Mã vật tư` trong `Spare H2!Tổng` → lấy danh sách toàn bộ dòng thực tế `List<RowNumber>`.
2. **Phân luồng cứng (Cross-Plant Isolation):**
   - `THEKHO!Tồn kho tháng 11!E` → luồng đối chiếu `Spare H1!Tổng!AC` *(giữ `HOLD_ES_PENDING` cho đến khi chốt `ES`)*.
   - `THEKHO!Tồn kho tháng 11!F` → luồng cập nhật `Spare H2!Tổng!AB` *(sau khi Admin duyệt `4a`)*.
   - Mã tồn tại ở cả `H1` và `H2` xử lý độc lập từng kho; tuyệt đối cấm ghi chéo `H1 ↔ H2`.
3. **Chống gộp mã & chống tự sửa dữ liệu nền:**
   - Mã trùng `>= 2` dòng (`2` mã `THEKHO S2`, `20` mã `Spare H1`, `40` mã `Spare H2`) giữ nguyên đủ `List<RowNumber>`, gắn **`MULTI_ROW_HOLD`** đưa Admin duyệt (`EX-01`, `EX-02`).
   - Tuyệt đối không sửa `MIN`/`MAX`, `Mã VT`, `Tên VT`, `ĐVT` hay cột tồn chéo `4b` trong luồng đồng bộ; mọi sai khác trường nền chỉ sinh cảnh báo đủ **6 yếu tố** vào `Thông tin cần sửa`.

### 1.3. Quy tắc Mã vật tư mới (`1.924` H1 / `1.473` H2 – 3 nhóm theo `EX-13`)
- Phân loại loại trừ lẫn nhau theo ưu tiên **`Nhóm 2 > Nhóm 3 > Nhóm 1`**:
  1. **Nhóm 1 (`THUC_SU_CAN_BO_SUNG`):** Đề xuất nối xuống cuối đúng Workbook tương ứng (sau `H1!R7817` / `H2!R6597`), **bắt buộc để trống `MIN`/`MAX`**, `Manager` đề xuất → `Admin` duyệt (`DEC-21/4a`).
  2. **Nhóm 2 (`DA_TON_TAI` biến thể/ghi chú):** Đưa hàng đợi Admin đối chiếu hợp nhất/chuẩn hóa mã tại ô sẵn có (vd `05-18-430.1` vs `H1!B7430`, `01-18-1606` vs `H1!AE4330`).
  3. **Nhóm 3 (`CHUA_DU_CAN_CU`):** Giữ chờ Admin xác minh (`3a` trùng tên với dòng `"Mã mới"`/trống như `01-17-144` vs `H2!B141`; `3b` bất thường nguồn `THEKHO`; `3c` đang quản lý ở kho đối diện).

### 1.4. Công thức `SL cần đặt` & Xuất Báo cáo Excel
- **Công thức chính thức:**
  $$\text{SỐ LƯỢNG CẦN ĐẶT} = \max(0,\; \text{MIN CỐ ĐỊNH} - \text{TỒN KHO MỚI})$$
- **Điều kiện lọc:** Chỉ đưa vật tư đơn dòng, `Tồn kho mới >= 0`, có `MIN cố định` hợp lệ và `Tồn kho mới < MIN cố định` (`SL cần đặt > 0`) vào danh sách cần đặt. Vật tư thiếu `MIN` (`88` mã H1, `3.328` dòng H2) tách riêng vào cảnh báo `MISSING_MIN_WARN`, cấm tự gán `MIN = 0`.
- **8 nhóm cột bắt buộc trong báo cáo xuất Excel (tách riêng `HTMV1` & `HTMV2`, nổi bật 5 cột đỏ AutoFilter):**
  `Mã vật tư (TEXT)` | `Tồn kho mới H1/H2` | `MIN cố định` | `SL cần đặt` | `Mục đích sử dụng` | `Người đặt` | `Xưởng` | `Thông tin cần sửa / cảnh báo`.
  *(Lưu ý: quyết định chuẩn hóa lại nhãn đảo `AB6/AC6` & bổ sung cột đỏ thứ 5 trên file Export `Spare H2` sẽ trình Owner xác nhận ở bước review thiết kế `Phase 1`.)*

### 1.5. Phân quyền Admin (`4a`), Audit Trail 4 yếu tố & 16 Quy tắc Ngoại lệ (`EX-01`–`EX-16`)
- **5 quyền duy nhất của Admin (`DEC-21/4a`):** `Sửa dữ liệu`, `Gộp dòng`, `Phê duyệt bổ sung`, `Cập nhật dữ liệu`, `Quyết định xử lý sai khác` (`Manager` chỉ gửi đề xuất; non-Admin bị chặn `HTTP 403`).
- **Audit Trail đủ 4 yếu tố:** `Dữ liệu trước & sau`, `Người thực hiện`, `Người phê duyệt`, `Thời điểm thay đổi` + khả năng `Rollback`.
- **Áp dụng bắt buộc đủ 16 quy tắc ngoại lệ chuẩn `EX-01` – `EX-16`** đã QC `PASS` tại `06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/P0_DEEP_AUDIT_4ITEMS_BE.md` (Mục 4).

---

## 2. BẢNG ÁNH XẠ CHÍNH THỨC 3 WORKBOOK (`v1.2 – APPROVED theo DEC-23`)

| Workbook | Sheet (`visible`) | Vùng DL thực tế | Cột `Mã VT` (TEXT) | Nguồn `THEKHO` | Cột `Tồn kho đích` | Cột `Tồn chéo` (`4b` Read-Only) | `MIN` cố định (Bất biến) | `MAX` cố định (Bất biến) | Cột báo cáo đặt hàng |
|---|---|---|---|---|---|---|---|---|---|
| **`THEKHO`** (`6.THẺ KHO TỔNG...`) | `Tồn kho tháng 11` *(S1 `Mã vật tư` tham khảo)* | `R5–R12340` (`12.336` dòng; bỏ `R4` & `AutoFilter`) | **`B`** (`12.334` mã + `2` mã trùng sau trim) | • H1: **`E`** (`SUM(G:J)`)<br>• H2: **`F`** (`SUM(L:R)`) *(bỏ `K`)* | *(Nguồn – Read-Only)* | *(Không có)* | *(Không lấy từ Thẻ kho)* | *(Không lấy từ Thẻ kho)* | H1: `U, V, W` \| H2: `AA, AB, AC` |
| **`Spare H1.xlsx`** (`HTMV1`) | `Tổng` | `R6–R7817` (`7.812` dòng; Header `R4–R5`) | **`B`** (`7.026` mã + `20` dup + `766` unassigned) | Đối chiếu từ `THEKHO S2` **`E`** | **`AC`** (`TỒN KHO H1 + ES` – **`HOLD_ES_PENDING`**; không dùng `AF`) | **`AD`** (`TỒN KHO H2 tham khảo`) | **`AA`** (`7.579` ô – **BẤT BIẾN**) | **`AB`** (`7.580` ô, `1 #N/A` – **BẤT BIẾN**) | `AG:AK` (đủ 5 cột đỏ) |
| **`Spare H2.xlsx`** (`HTMV2`) | `Tổng` | `R7–R6597` (`6.591` dòng; Header `R5–R6`) | **`B`** (`3.898` mã + `40` dup + `2.651` unassigned/trống) | Cập nhật từ `THEKHO S2` **`F`** | **`AB`** (`TỒN KHO H2` – khóa theo `EX-04`, bỏ qua nhãn đảo `AB6="H1"`) | **`AC`** (`TỒN KHO H1 tham khảo` – bỏ qua nhãn đảo `AC6="H2"`) | **`Z`** (`186` ô / `184` DL – **BẤT BIẾN**) | **`AA`** (`184` ô – **BẤT BIẾN**) | `AG:AJ` + cột `Thông tin cần sửa` khi xuất |

---

## 3. TRẠNG THÁI CÁC MỤC QUY TẮC (`REQ-EXL-PEND-*`) SAU `DEC-23`

| Mã mục | Liên kết | Nội dung & Quy tắc đã khóa | Trạng thái |
|---|---|---|---|
| **REQ-EXL-PEND-01** | `DEC-23`, `EX-13` | Phân luồng cứng `H1 (E)` / `H2 (F)` & tách 3 nhóm cho mã mới (`1.924` H1 / `1.473` H2). | **`RESOLVED`** |
| **REQ-EXL-PEND-02** | `DEC-21` (`4b`), `DEC-23` | Cột tồn chéo `Spare H1!AD` & `Spare H2!AC`: giữ nguyên, chỉ hiển thị tham khảo, không tính vào tồn quản lý/đặt hàng. | **`RESOLVED`** |
| **REQ-EXL-PEND-03** | `DEC-23`, `EX-09/10/16` | Bảo toàn `raw_code` (gồm space/NBSP/`\n`), tra bằng `normalized_code`, sai khác trường nền chỉ ghi cảnh báo. | **`RESOLVED`** |
| **REQ-EXL-PEND-04** | `DEC-23`, `EX-12` | Tách toàn bộ `"Mã mới..."`, `"Mẫ mới"`, dòng trống (`766` H1 + `2.651` H2) sang `UNASSIGNED`. | **`RESOLVED`** |
| **REQ-EXL-PEND-05** | `DEC-23`, `EX-08` | Đọc trực tiếp `<sheetData>` S2 `R5–R12340` vượt `SUM R4` (`18` dòng `+1.071`) & `AutoFilter` (`52` dòng); S1 chỉ tham khảo. | **`RESOLVED`** |
| **REQ-EXL-PEND-06** | `DEC-23`, `EX-01/02` | Giữ nguyên `List<RowNumber>` và `MULTI_ROW_HOLD` cho toàn bộ mã trùng (`2` TK S2, `20` H1, `40` H2), chỉ Admin duyệt gộp. | **`RESOLVED`** |
| **REQ-EXL-PEND-07** | `DEC-23`, `EX-13` | Đề xuất bổ sung mã mới xuống cuối Workbook tương ứng, bắt buộc `MIN/MAX = NULL`, phân 3 nhóm `Nhóm 2 > 3 > 1`. | **`RESOLVED`** |
| **REQ-EXL-PEND-08** | `DEC-21` (`4a`) | Manager gửi đề xuất, duy nhất Admin duyệt 5 hành động cốt lõi. | **`RESOLVED`** |
| **REQ-EXL-PEND-09** | `DEC-23`, `EX-03/06/07/14` | Ma trận phân biệt ô trống vs `0` thật vs `IFERROR->0` vs tồn âm (`01-18-4255`) vs `#N/A/#REF!/#VALUE!` vs thiếu `MIN`. | **`RESOLVED`** |
| **REQ-EXL-PEND-10** | `DEC-11`, `P1-DESIGN` | Thiết kế DB nguồn chân lý + Export `.xlsx` tách bỏ `10 External Links` + cơ chế Rollback & lưu trữ (thiết kế chi tiết ở Phase 1). | **`IN_P1_DESIGN`** |
| **REQ-EXL-PEND-11** | `DEC-13`, `P1-DESIGN` | Công thức lõi `MAX(0, MIN - Tồn mới)` & 8 nhóm cột đã chốt; còn quy tắc làm tròn số lẻ, chuẩn hóa header `AB/AC` + cột đỏ thứ 5 khi xuất `Spare H2` (trình chốt trong Review Phase 1). | **`PARTIALLY RESOLVED`** |
| **REQ-EXL-PEND-12** *(Mới)* | `DEC-23`, `EX-05` | Nguồn dữ liệu & công thức thành phần **`ES`** cho `Spare H1!Tổng!AC` (`TỒN KHO H1 + ES`) — giữ cứng `HOLD_ES_PENDING` cho đến khi Owner bổ sung nguồn `ES`. | **`PENDING (HOLD_ES_PENDING)`** |

---

## 4. CHANGE LOG (`v0.1 → v1.2`)

| Phiên bản | Ngày | Nội dung thay đổi |
|---|---|---|
| `v0.1` | 2026-11-25 | Bản nháp ban đầu ghi nhận yêu cầu nghiệp vụ cốt lõi từ Owner + 10 mục `REQ-EXL-PEND-01`..`10`. |
| `v1.0` | 2026-11-25 | Phê duyệt theo `DEC-21`: bổ sung 4 điểm chi tiết hóa, đóng `REQ-EXL-PEND-02/08`, bổ sung Mục 1.7 và mở `REQ-EXL-PEND-11`. |
| `v1.1` | 2026-11-25 | Đính chính chính thức của Owner (`MIN/MAX` cố định, công thức `MAX(0, MIN - Tồn mới)`, 8 nhóm cột báo cáo) — sau đó phần ánh xạ `Spare H2 AB/AC` bị thu hồi `PASS` tại `INC-P0-001`. |
| **`v1.2`** | **2026-11-26** | **Phê duyệt chính thức theo `DEC-23` & Đóng `INC-P0-001`:** Chuẩn hóa ánh xạ thực tế `Spare H2!AB = TỒN KHO H2`, `Spare H2!AC = TỒN KHO H1 (4b)`, `Spare H1!AC = TỒN KHO H1 + ES (HOLD_ES_PENDING)`, `Spare H1!AD = TỒN KHO H2 (4b)`; khóa nguyên tắc tra cứu độc lập theo `Mã VT`; đóng `REQ-EXL-PEND-01..09` theo bộ `EX-01..EX-16` (`P0-ROWTRACE-FULL` & `P0-DEEP-AUDIT-4ITEMS` đều QC `PASS`); mở `REQ-EXL-PEND-12` (`HOLD_ES_PENDING`). |
