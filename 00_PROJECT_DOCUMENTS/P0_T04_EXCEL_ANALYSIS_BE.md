# BÁO CÁO PHÂN TÍCH KỸ THUẬT BACK-END – 3 FILE EXCEL HIỆN TẠI (`P0-T04`)

> **CẬP NHẬT HIỆU LỰC CHÍNH THỨC (`DEC-23` – `2026-11-26` – ĐÓNG `INC-P0-001`):** Nội dung `v1.2` bên dưới được bảo lưu lịch sử; phần **Bảng ánh xạ cột tồn kho (`Spare H2!AB = TỒN KHO H2`, `Spare H2!AC = TỒN KHO H1 tham khảo`, `Spare H1!AC = TỒN KHO H1 + ES [HOLD_ES_PENDING]`, `Spare H1!AD = TỒN KHO H2 tham khảo`)**, nguyên tắc tra cứu độc lập theo `Mã VT` và bộ **16 quy tắc ngoại lệ `EX-01` – `EX-16`** đã được thay thế chính thức bởi **`WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.2 – APPROVED`)**, `06_CHECKPOINTS/P0_ROWTRACE_FULL_20261126/P0_ROWTRACE_FULL_ANALYSIS_BE.md` (`QC PASS`) và `06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/P0_DEEP_AUDIT_4ITEMS_BE.md` (`QC PASS`). Mọi thiết kế `Phase 1` trở đi **chỉ sử dụng ánh xạ chuẩn `v1.2`**.

- **Mã tài liệu:** `WMS-P0-T04-BE-001` | **Task ID:** `P0-T04-SYNC-V1.2-BE` (`EXL-BE-01` + `EXL-BE-02`)
- **Phiên bản:** `v1.2 (Đồng bộ Đính chính chính thức Owner 2026-11-25 20:46+07:00 – WMS-REQ-EXL-001 v1.1; giữ nguyên 100% fix BUG-P0-004)`
- **Ngày lập:** `2026-11-25` | **Đơn vị thực hiện:** `BACK-END – WMS` (`wms-backend`)
- **Căn cứ đầu vào đã khóa:**
  - Yêu cầu & Quyết định: `WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.1 – Đính chính chính thức Owner 2026-11-25 20:46+07:00`), `DECISION_LOG.md` (`v1.1`), `PROJECT_STATE.md` (`v1.1`)
  - Hồ sơ nhẹ `P0-T05 = ACCEPTED`: `06_CHECKPOINTS/EXCEL_PROFILE_20261125/DATA_PROFILE_CHECKPOINT_20261125.md`, 3 Schema Profile (`.md`/`.json`), 3 Formula Profile (`.md`), 3 Edge Cases Sample (`.md`)
- **Giới hạn tuân thủ:** Không đọc lại hay sửa 3 file Excel gốc (`03_EXCEL_DATA/`); không tự thiết kế Database chính thức (không DDL/SQL) và không viết mã nguồn WMS; mọi số liệu chưa trích trong `P0-T05` và quy tắc chưa chốt được gắn nhãn **`PENDING`** minh bạch.

---

## 1. TỔNG QUAN CẤU TRÚC 3 WORKBOOK & BẢNG ÁNH XẠ CỘT THEO TIÊU ĐỀ

### 1.1. Thông số định lượng tổng quan (khớp 100% hồ sơ `P0-T05`)

| Chỉ tiêu | `Spare H1.xlsx` (`HTMV1`) | `Spare H2.xlsx` (`HTMV2`) | `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` (`THEKHO`) |
|---|---|---|---|
| **Mã phiên bản bất biến** | `HTMV1_v20261125_1b767e42` | `HTMV2_v20261125_f9798838` | `THEKHO_v20261125_5e25c936` |
| **`SHA-256` file gốc** | `1B767E42...5B83BC922` | `F9798838...7405443089` | `5E25C936...5F253E24AC` |
| **Structure Fingerprint** | `30e56dce...8a0f8bb32` | `7aebedf0...259b1beefe` | `84e3adb0...478302975d9` |
| **Dung lượng (XML giải nén)** | `4,17 MB` (`24,49 MB`) | `2,22 MB` (`13,89 MB`) | `6,88 MB` (`53,74 MB`) |
| **Sheet `visible` (ẩn=0)** | 1 sheet: `Tổng` | 1 sheet: `Tổng` | 2 sheet: `Mã vật tư` & `Tồn kho tháng 11` |
| **Dimension & Số dòng có DL** | `A1:AN7881` \| `7.817` dòng (`1–7817`) | `A1:BJ6723` \| `6.597` dòng (`1–6597`) | S1: `A1:D24788` (`24.786` dòng); S2: `A1:AS12340` (`12.340` dòng) |
| **Số cột có DL (Max)** | `37` (`A–AK`) | `36` (`A–AJ`) | S1: `4` (`A–D`); S2: `34` (`A–AI`, cột `S` trống) |
| **Vùng Header & Dòng bắt đầu DL** | Header `R4–R5` (`R1–R3` metadata/STT cột) \| DL từ `R6` | Header `R5–R6` (`R1–R4` metadata/STT cột) \| DL từ `R7` | S1: Header `R4`, DL từ `R5` \| S2: Header `R2–R3`, dòng tổng `R4`, DL từ `R5` |
| **Merge / AutoFilter / Freeze** | `27` merge \| `A5:AK7817` \| `A6` | `28` merge \| `A6:AJ6597` \| `F7` | S1: `2` merge, `A4:D24788`, `-` \| S2: `12` merge, `A3:AS12288`, `A12328` |
| **CondFmt / DataVal / VBA** | `18` / `0` / `False` | `5` / `0` / `False` | S1: `0`/`0` \| S2: `17`/`0` \| `VBA=False` |
| **Công thức (Lỗi CT)** | `21.997` (`5.416` lỗi CT) | `19.520` (`1` lỗi CT) | S1: `0` \| S2: `183.265` (`0` lỗi CT) |
| **External Links / DefinedNames** | `4` / `2` (`MA_VT=#REF!`) | `3` / `1` | `3` / `2` |

> **Nhận xét kỹ thuật cho Backend Parser (`EXL-BE-01`):** Không thể đọc dữ liệu theo chỉ số cột cố định (column letter/index) vì `Spare H1` (`37` cột, dữ liệu từ `R6`) và `Spare H2` (`36` cột, dữ liệu từ `R7`) bị **lệch cả dòng tiêu đề lẫn vị trí cột** kể từ cột `M`/`O` trở đi. Backend bắt buộc ánh xạ theo **tiêu đề chuẩn hóa 2 tầng (`Header R4+R5` của H1, `R5+R6` của H2, `R2+R3` của THEKHO S2)** kết hợp xử lý vùng `MergeCells` (ví dụ `H4:L4`, `AC4:AD4` ở H1; `G5:K5`, `N5:S5`, `AB5:AC5` ở H2; `G2:J2`, `L2:R2`, `T2:Y2`, `Z2:AF2` ở THEKHO S2).

---

### 1.2. Bảng ánh xạ cột theo tiêu đề giữa 3 Workbook & Phân vùng phạm vi WMS

> **Quy ước trạng thái cột:**
> - **Đã chốt `DEC-21 (4b)`:** Hai cột tồn kho chéo (`AD: H2` trên `Spare H1` và `AB: H1` trên `Spare H2`) giữ nguyên trong dữ liệu nguồn, chỉ hiển thị tham khảo, không tính vào tồn kho quản lý, không tự sửa/đồng bộ.
> - **Đề xuất – chờ Owner chốt:** Phân vùng `Trong phạm vi WMS` vs `Ngoài phạm vi giữ nguyên` trình Owner phê duyệt khi đóng `P0-T04`.

#### A. Bảng ánh xạ đối chiếu giữa `Spare H1` (`A–AK`), `Spare H2` (`A–AJ`) và `THEKHO` (`S1` & `S2`)

| Nhóm nghiệp vụ | `Spare H1` (Cột \| Header `R4/R5` \| Ô DL) | `Spare H2` (Cột \| Header `R5/R6` \| Ô DL) | `THEKHO` (Sheet/Cột \| Header \| Ô DL) | Phân vùng phạm vi & Ghi chú BE |
|---|---|---|---|---|
| **STT** | `A` \| `TT` (`7.182`) | `A` \| `STT` (`6.593`) | S1:`A` (`23.756`), S2:`A` (`12.338`) | **Ngoài phạm vi đồng bộ nội dung / Giữ thứ tự dòng gốc** *(Đề xuất)* |
| **Khóa chính – Mã VT** | `B` \| `Mã vật tư` (`7.815`) | `B` \| `Mã vật tư` (`6.592`) | S1:`B` (`24.785`), S2:`B` (`12.337`) | **Trong phạm vi WMS – Khóa đối chiếu chính (`DEC-21`)** |
| **Tên vật tư** | `C` \| `Part name Tên vật tư (sửa đúng)` (`7.815`) | `C` \| `Tên vật tư` (`6.594`) | S1:`C` (`24.786`), S2:`C` (`12.338`, VLOOKUP S1) | **Trong phạm vi đối chiếu cảnh báo – KHÔNG TỰ SỬA** *(sai khác chỉ cảnh báo Admin, `WMS-REQ-EXL-001 v1.1`)* |
| **Đặc điểm kỹ thuật** | `D` \| `Đặc điểm kỹ thuật sửa chuẩn` (`7.815`) | `D` \| `Đặc điểm kỹ thuật` (`6.592`) | *(Không có)* | **Trong phạm vi WMS (Master Data) – KHÔNG TỰ SỬA** *(Đề xuất)* |
| **Hãng / Nhà SX** | `E` \| `Hãng/ Nhà SX` (`1.825`) | `E` \| `Nhà SX` (`2.870`) | *(Không có)* | **Trong phạm vi WMS (Master Data) – KHÔNG TỰ SỬA** *(Đề xuất)* |
| **Tổng TB sử dụng** | `F` (`7.525`) + `G` (`2.495`, không header) | `F` \| `Tổng thiết bị sử dụng` (`6.505`) | *(Không có)* | **Trong phạm vi WMS / Cột `G` H1 cần làm rõ với HTMV1** *(Đề xuất)* |
| **TB sử dụng theo xưởng** | `H:L` (`BS`, `PS`, `Ass+QC`, `ME`, `ES` \| `1.169/1.965/1.188/970/3`) | `G:K` (`BS`, `PS`, `ASS`, `QC`, `ME` \| `1.010/1.807/1.217/545/448`) | *(Không có)* | **Ngoài phạm vi đối chiếu THEKHO – Giữ nguyên** (`H:K` của H1 có VLOOKUP link `[3]`) *(Đề xuất)* |
| **Trạm làm việc** | `M` \| `Trạm làm việc` (`2.238`) | *(Không có)* | *(Không có)* | **Ngoài phạm vi đồng bộ THEKHO – Giữ nguyên đặc thù H1** *(Đề xuất)* |
| **Xưởng / Phòng ban** | `N` \| `Xưởng/ Phòng ban` (`7.773`) | `L` \| `Xưởng` (`6.563`) | S2:`W` (`Nhóm` H1), `AC` (`Nhóm` H2) | **Trong phạm vi WMS (Tham chiếu nguồn báo cáo – KHÔNG TỰ SỬA)** |
| **Đơn vị tính (ĐVT)** | `O` \| `Unit Đơn vị` (`7.809`) | `M` \| `Unit Đơn vị` (`6.320`) | S1:`D` (`24.781`), S2:`D` (`12.337`, VLOOKUP S1) | **Trong phạm vi đối chiếu cảnh báo – KHÔNG TỰ SỬA** (`REQ-EXL-PEND-03`) |
| **SL thực tế trên TB** | `P:T` (`BS, PS, Ass+QC, ME, ES`) + `U` (`Tổng = SUM(P:T)`, `7.554` CT) | `N:R` (`BS, PS, ASS, QC, ME`) + `S` (`Tổng = SUM(N:R)`, `6.325` CT) | *(Không có)* | **Ngoài phạm vi THEKHO – Giữ nguyên giá trị & công thức `U`/`S`** *(Đề xuất)* |
| **Sử dụng SC (2025/2026)** | `V` (`2025`: `7.624`), `W` (`2026`: `7.623`) | `T` (`2025`: `6.319`), `U` (`2026`: `1`) | *(Không có)* | **Ngoài phạm vi THEKHO – Giữ nguyên** *(Đề xuất)* |
| **Chi phí / Thành tiền** | `X` \| `Chi phí mua SP` (`7.623`, `1.921` CT, `16` `#REF!`) | `V` \| `Chi phí (Đơn giá)` (`4.499`, `823` `#N/A`), `W` \| `Thành tiền` (`4.391`, `823` `#N/A`) | *(Không có)* | **Ngoài phạm vi đối chiếu THEKHO – Giữ nguyên (kế thừa P2)** *(Đề xuất)* |
| **Thời gian đáp ứng** | `Y` \| `Thời gian đáp ứng (NCC...)` (`7.612`, `2.511` lỗi tĩnh) | `X` \| `Thời gian đáp ứng (ngày)` (`5.344`, `796` lỗi tĩnh) | *(Không có)* | **Ngoài phạm vi đối chiếu THEKHO – Giữ nguyên** *(Đề xuất)* |
| **Mức độ ưu tiên VT** | `Z` \| `Mức độ ưu tiên của VT` (`6.593`, `R2=A`) | `Y` \| `Mức độ ưu tiên của VT` (`6.210`, `11` CT, `29` `#N/A`) | *(Không có)* | **Trong phạm vi WMS (Giữ nguyên / Tham khảo `DEC-13`)** |
| **Ngưỡng `MIN` / `MAX` cố định** | `AA` (`Min`: `7.580`), `AB` (`Max`: `7.581`, `1` `#N/A`) | `Z` (`Min`: **`186`**), `AA` (`Max`: **`184`**) | *(Không có)* | **BẤT BIẾN 100% (`WMS-REQ-EXL-001 v1.1`): KHÔNG lấy từ THEKHO, tuyệt đối KHÔNG ghi đè; `MIN` dùng tính `SL cần đặt`** |
| **Tồn kho sở tại (ĐÍCH)** | `AC` \| `Tồn kho 16.11.26 / H1+ES` (`7.744`, `R2=B`) | `AC` \| `Tồn kho / H2` (`6.593`, `6.591` CT link `[2]`) | S2:`E` (`H1 = SUM(G:J)`), `F` (`H2 = SUM(L:R)`) | **CỘT ĐÍCH DUY NHẤT ĐƯỢC CẬP NHẬT** từ `THEKHO` (`E`→H1 `AC`; `F`→H2 `AC`) sau khi Admin duyệt |
| **Tồn kho chéo (Cross-Plant)** | **`AD` \| `H2` (`7.741`, `6.963` số 0)** | **`AB` \| `H1` (`6.594`, `6.591` CT link `[1]`)** | S2:`F` (cho H1 xem) / `E` (cho H2 xem) | **ĐÃ CHỐT `DEC-21 (4b)`: Giữ nguyên, chỉ hiển thị tham khảo, không tính vào tồn quản lý, không tự sửa/đồng bộ** |
| **Ghi chú** | `AE` \| `Note Ghi chú` (`717`, `1` CT) | `AD` \| `Note Ghi chú` (`645`) | *(Không có)* | **Trong phạm vi WMS (Tham khảo / Ghi chú đề xuất)** *(Đề xuất)* |
| **Auto Min/Max & Tồn DP / Tồn < Min** | `AF` \| `Tồn DP` (`4.645`, `4.643` CT link `[1]`, **`2.700` lỗi**) | `AE` \| `Auto min max duyệt chạy` (`201`)<br>`AF` \| `Tồn < min` (`3` ô, `R1`: âm/dương) | *(Không có)* | **Trong phạm vi WMS** – `AF` trên H1 là link cũ lỗi `2.700` ô (không dùng thay `AC`); trên H2 là vùng kiểm tra dưới `MIN` |
| **Cụm 5 cột đỏ Đặt hàng** | `AG:AK` (`SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng`, `Thông tin cần sửa`) | `AG:AJ` (`SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng` – **thiếu `Thông tin cần sửa`**) | *(Nguồn báo cáo: `T:Y` H1 & `Z:AF` H2)* | **Trong phạm vi WMS – ĐẦU RA BẮT BUỘC `WMS-REQ-EXL-001 v1.1` (8 nhóm cột báo cáo)** |

#### B. Các cột đặc thù chỉ có trên `THEKHO` Sheet 2 (`Tồn kho tháng 11` – `34` cột `A–AI`)

| Nhóm cột `THEKHO` S2 | Cột | Tiêu đề `R2 / R3` | Số ô DL | Vai trò trong luồng xử lý Backend |
|---|---|---|---|---|
| **Tồn chi tiết H1** | `G:J` | `TỒN CÁC KHO H1`: `Kho CĐ`, `Kho BS`, `Kho E9`, `Kho mới` | `12.338–12.339` | Thành phần cấu thành `E = SUM(G:J)`; dùng phân luồng & đối chiếu chi tiết H1 (`REQ-EXL-PEND-01`). |
| **Cột trung gian `K`** | `K` | *(Không có tiêu đề R2/R3; `K4=SUM(K5:K12322)=17`)* | `1.018` (`1.015` CT `=C{R}`) | **Bất thường cấu trúc:** đang chen giữa khối H1 (`G:J`) và khối H2 (`L:R`), cần **bỏ qua** khi cộng tồn và giữ nguyên nếu bảo toàn layout. |
| **Tồn chi tiết H2** | `L:R` | `TỒN CÁC KHO H2`: `ASS`, `BS`, `PS`, `Động lực`, `Hạ tầng`, `Cũ`, `Mới` | `12.338–12.339` | Thành phần cấu thành `F = SUM(L:R)`; dùng phân luồng & đối chiếu chi tiết H2 (`REQ-EXL-PEND-01`). |
| **Cột trống `S`** | `S` | *(Không có dữ liệu)* | `0` | Cột ngăn cách giữa `TỒN CÁC KHO H2` (`L:R`) và `NỘI DUNG H1` (`T:Y`). |
| **Khối `NỘI DUNG H1`** | `T:Y` | `Vị trí`, `Mục đích`, `Người đặt`, `Nhóm`, `PHÂN LOẠI`, `Thời gian nhập` | `12.319–12.320` *(~6.683–6.684 ô `" "`)* | Thuộc luồng **H1**; nguồn cho báo cáo `Mục đích sử dụng` (`U`), `Người đặt` (`V`), `Xưởng/Nhóm` (`W`). |
| **Khối `NỘI DUNG H2`** | `Z:AF` | `Vị trí`, `Mục đích`, `Người đặt`, `Nhóm`, `MĐ`, `PHÂN LOẠI`, `Thời gian nhập` | `12.337–12.338` *(~8.144–8.170 ô `" "`)* | Thuộc luồng **H2**; nguồn cho báo cáo `Mục đích sử dụng` (`AA`), `Người đặt` (`AB`), `Xưởng/Nhóm` (`AC`) *(có thêm `AD: MĐ`; `AE: PHÂN LOẠI` mới có `1` ô header)*. |
| **Cột kiểm tra tạm** | `AG:AI` | *(Không tiêu đề; chỉ có dữ liệu ở dòng `10090`)* | `1` mỗi cột | Công thức đối chiếu tạm `VLOOKUP` sang `[3]Tổng!`, `AG=E`, `E-AG` → **Ngoài phạm vi WMS**, bỏ qua khi đối chiếu. |

### 1.3. Bảng ánh xạ chính xác chuẩn trình Owner duyệt (`Workbook → Sheet → Mã VT → Cột H1/H2 nguồn → Cột tồn kho đích → Cột MIN/MAX cố định`)

| Workbook | Sheet (`visible`) | Vùng DL thực tế | Cột `Mã vật tư` | Cột `H1`/`H2` nguồn (`THEKHO`) | Cột `Tồn kho đích` (Chỉ cập nhật cột này) | Cột `Tồn chéo` (Tham khảo `4b`) | Cột `MIN` cố định (Bất biến) | Cột `MAX` cố định (Bất biến) | Nguồn cột báo cáo (`Mục đích / Người đặt / Xưởng / Cần sửa`) |
|---|---|---|---|---|---|---|---|---|---|
| **`6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx`** (`THEKHO`) | `Tồn kho tháng 11` *(nguồn chính; S1 `Mã vật tư` chỉ tham khảo)* | `R5–R12340` (`12.336` dòng DL; bỏ qua tổng `R4`) | **`B`** (`Mã VT`, `12.337` ô, `0` trùng, `11.660` Text `0...`) | • **H1 nguồn:** **`E`** (`H1 = SUM(G:J)`)<br>• **H2 nguồn:** **`F`** (`H2 = SUM(L:R)`) | *(File nguồn – Read-Only)* | *(Bỏ qua cột `K`)* | *(Không có – KHÔNG lấy MIN từ Thẻ kho)* | *(Không có – KHÔNG lấy MAX từ Thẻ kho)* | • H1: `U` (Mục đích), `V` (Người đặt), `W` (Nhóm)<br>• H2: `AA` (Mục đích), `AB` (Người đặt), `AC` (Nhóm) |
| **`Spare H1.xlsx`** (`HTMV1`) | `Tổng` | `R6–R7817` (`7.812` dòng DL; header `R4–R5`) | **`B`** (`Mã vật tư`, `7.815` ô, `5.947` Text `0...`, `386+` `"Mã mới"`) | Nhận từ `THEKHO` S2 cột **`E` (`H1`)** | **`AC`** (`Tồn kho 16.11.26 / H1+ES`) *(Xem cảnh báo `a`)* | **`AD`** (`H2` – giữ nguyên, không tính/không sửa) | **`AA`** (`Min`, `7.580` ô – **KHÔNG GHI ĐÈ**) | **`AB`** (`Max`, `7.581` ô – **KHÔNG GHI ĐÈ**) | `AH` (Mục đích), `AI` (Người đặt), `AJ` (Xưởng / nền `N`), `AK` (Thông tin cần sửa); kết hợp `AG` (`SL cần đặt`) |
| **`Spare H2.xlsx`** (`HTMV2`) | `Tổng` | `R7–R6597` (`6.591` dòng DL; header `R5–R6`) | **`B`** (`Mã vật tư`, `6.592` ô, `3.934` Text `0...`, `2.291` `"Mã mới"`) | Nhận từ `THEKHO` S2 cột **`F` (`H2`)** | **`AC`** (`Tồn kho / H2`) *(Xem cảnh báo `b`)* | **`AB`** (`H1` – giữ nguyên, không tính/không sửa) *(Xem cảnh báo `b`)* | **`Z`** (`Min`, mới có **`186`** ô – **KHÔNG GHI ĐÈ**) | **`AA`** (`Max`, mới có **`184`** ô – **KHÔNG GHI ĐÈ**) | `AH` (Mục đích), `AI` (Người đặt), `AJ` (Xưởng / nền `L`), **Bổ sung `Thông tin cần sửa`** khi xuất báo cáo; kết hợp `AG` (`SL cần đặt`) |

> **2 CẢNH BÁO BẰNG CHỨNG TỪ `P0-T05` BẮT BUỘC TRÌNH OWNER XÁC NHẬN:**
> - **(a) `Spare H1.xlsx` (`AC` vs `AF`):** Cột **`AC`** (`R3: Lấy từ thẻ kho hàng ngày`, `R5: H1+ES`) là **cột tồn kho đích duy nhất**, phân biệt rõ với **`AF`** (`Tồn DP` – công thức `VLOOKUP` sang file T10.2026 đang lỗi `2.700` ô).
> - **(b) `Spare H2.xlsx` – CẢNH BÁO ĐẢO LINK CŨ (`AB` vs `AC`):** Theo **tiêu đề dòng `R6`**, cột **`AB` = `H1`** (tồn chéo tham khảo `4b`) và cột **`AC` = `H2`** (cột tồn kho đích của `HTMV2`). Tuy nhiên, bằng chứng trong `EXCEL_FORMULA_PROFILE_HTMV2` (`P0-T05`) chứng minh các công thức `VLOOKUP` cũ trong file gốc `Spare H2.xlsx` đang **trỏ ngược link ngoài**: ô `AB7` (header `H1`) lại VLOOKUP vào `[1] = HTMV2/1.THẺ KHO TỔNG ME HTMV2-THÁNG 11.2026.xlsx`, còn ô `AC7` (header `H2`) lại VLOOKUP vào `[2] = HTMV1/1.THẺ KHO TỔNG T11.2026-HTMV1.xlsx`! **WMS mới đi theo tiêu đề chuẩn `THEKHO S2 cột F (H2) → Spare H2 cột AC (H2)`**, giữ `AB (H1)` chỉ để tham khảo (`4b`), chấm dứt triệt để lỗi đảo kho cũ.

---

## 2. KIẾN TRÚC LUỒNG ĐỐI CHIẾU & PHÂN LUỒNG CỨNG `H1` / `H2`

### 2.1. Cơ chế dữ liệu nền ghi nhớ (`Baseline Memory`)
- Khi nạp `Spare H1.xlsx` và `Spare H2.xlsx`, Backend không chỉ lưu bảng tồn kho phẳng mà ghi nhớ **Baseline Snapshot** bất biến gồm:
  1. `workbook_meta`: `SHA-256`, `Structure Fingerprint`, phiên bản, vị trí dòng header & dòng bắt đầu dữ liệu (`R6` cho H1, `R7` cho H2).
  2. `row_records`: toàn bộ các dòng gốc (kể cả dòng trùng mã và dòng `"Mã mới"`), gắn `source_row_index` bất biến để bảo toàn thứ tự và phục vụ nhóm gần / rollback.
  3. `formula_map & preserved_columns`: lưu công thức nội bộ (`U`, `AF`, `AG` của H1; `S` của H2), danh sách cột ngoài phạm vi và **2 cột tồn chéo `AD` (H1) / `AB` (H2)**.

### 2.2. Sơ đồ phân luồng cứng (Cross-Plant Isolation) từ `THEKHO`

```text
                       [File mới: THẺ KHO TỔNG H1+H2]
                                     │
                 Kiểm tra SHA-256 & Structure Fingerprint
                 Đọc Sheet 2 "Tồn kho tháng 11" (R5..LastRow, bỏ qua dòng tổng R4)
                                     │
         ┌───────────────────────────┴───────────────────────────┐
         ▼ (Luồng H1: E, G:J, T:Y)                               ▼ (Luồng H2: F, L:R, Z:AF)
  ┌─────────────────────────┐                             ┌─────────────────────────┐
  │  TÁCH LUỒNG CỨNG HTMV1  │                             │  TÁCH LUỒNG CỨNG HTMV2  │
  │  Khoá: (HTMV1, Mã VT)   │                             │  Khoá: (HTMV2, Mã VT)   │
  └────────────┬────────────┘                             └────────────┬────────────┘
               │                                                       │
     Đối chiếu Baseline Spare H1                             Đối chiếu Baseline Spare H2
     (CẬP NHẬT ĐÚNG CỘT ĐÍCH AC;                              (CẬP NHẬT ĐÚNG CỘT ĐÍCH AC;
      GIỮ NGUYÊN AA/AB MIN-MAX; KHÔNG CHẠM AD:H2)              GIỮ NGUYÊN Z/AA MIN-MAX; KHÔNG CHẠM AB:H1)
               │                                                       │
   ┌───────────┴───────────┐                               ┌───────────┴───────────┐
   ▼                       ▼                               ▼                       ▼
[Đã có mã]             [Mã mới]                        [Đã có mã]             [Mã mới]
- Chỉ cập nhật AC      - Đề xuất thêm                  - Chỉ cập nhật AC      - Đề xuất thêm
- Giữ nguyên & nhóm      xuống cuối H1                   - Giữ nguyên & nhóm      xuống cuối H2
  gần cùng mã          - KHÔNG tự điền MIN/MAX           gần cùng mã          - KHÔNG tự điền MIN/MAX
- Cảnh báo 6 yếu tố    - Manager đề xuất               - Cảnh báo 6 yếu tố    - Manager đề xuất
  (KHÔNG sửa Tên/Mã)     Admin duyệt (4a)                (KHÔNG sửa Tên/Mã)     Admin duyệt (4a)
```

### 2.3. Quy tắc bảo toàn & xử lý ca biên phân luồng bắt buộc (`WMS-REQ-EXL-001 v1.1`)
1. **Quy tắc bất biến `MIN`/`MAX` & Chỉ cập nhật cột tồn kho đích:**
   - **`MIN` (`AA` trên H1 / `Z` trên H2) và `MAX` (`AB` trên H1 / `AA` trên H2) giữ nguyên 100%**, tuyệt đối không lấy từ `THEKHO` và không bị cập nhật/ghi đè.
   - Luồng đồng bộ **chỉ cập nhật đúng cột tồn kho đích (`AC`)** sau khi Admin phê duyệt; **tuyệt đối không sửa `Tên vật tư`, `Mã vật tư` hay bất kỳ trường nào khác** (nếu khác ở trường khác thì chỉ phát cảnh báo 6 yếu tố).
2. **Mã có dữ liệu ở cả H1 và H2 (`DEC-21`):** Tách thành **2 luồng đối chiếu độc lập hoàn toàn** theo cặp định danh `(plant_code='HTMV1', item_code)` và `(plant_code='HTMV2', item_code)`. Cấm gộp số tồn `E + F`, cấm đối chiếu `E` vào `Spare H2` hoặc `F` vào `Spare H1`.
3. **Bảo toàn cột tồn chéo `AD`/`AB` (`DEC-21 / 4b`):** Khi hiển thị chi tiết vật tư của HTMV1, Backend trả về trường `cross_plant_stock_ref` (lấy từ `AD` hoặc nguồn tham khảo read-only) với cờ `is_readonly=true, exclude_from_managed_stock=true`; tương tự cho `AB` ở HTMV2. Tuyệt đối không đưa vào công thức tính `SL cần đặt` của kho sở tại và không tự đồng bộ giá trị vào `AD`/`AB`.
4. **Lệch phạm vi `SUM` và `AutoFilter` trên `THEKHO` Sheet 2:**
   - **Dòng tổng `R4` (`E4:R4`):** Công thức hiện tại là `SUM(E5:E12322)`..`SUM(R5:R12322)`, bị thiếu **`18` dòng cuối** (`12323–12340`). Backend **không** tin cậy dòng `R4`; bắt buộc duyệt toàn bộ từ `R5` đến `lastNonEmptyRow` (`12340`) và phát cảnh báo QC `WARN` đối chiếu tổng tự tính vs `R4`.
   - **`AutoFilter` (`A3:AS12288`):** Dừng sớm hơn dữ liệu thực **`52` dòng** (`12289–12340`). Backend đọc trực tiếp phần tử `<row>` trong XML (`sheet2.xml`), không giới hạn theo `_xlnm._FilterDatabase`.
5. **Dữ liệu giả lập / khoảng trắng trong `T:Y` & `Z:AF`:** Có tới `6.683` ô chỉ chứa khoảng trắng `" "` ở cột `T`/`V`/`W`/`X` và `6.684` ô ở cột `Y` (`6.682` `blank_string` ở `U`) cùng `8.144–8.170` ô `" "` ở `Z:AF`, cộng thêm `1.349` số `0` cứng ở cột ngày `Y` và `133` số `0` cứng ở cột ngày `AF`. Do đó **không được kiểm tra `cell != empty`** để suy ra dòng thuộc H1 hay H2; phải dùng tiêu chí định lượng sạch tại `REQ-EXL-PEND-01`.

### 2.4. 8 Tiêu chí kiểm soát độ chính xác bắt buộc trong Backend (`Owner Mục 7`)
Trước khi cho phép Admin phê duyệt ghi nhận phiên bản tồn kho mới và sinh báo cáo, Backend chạy cổng kiểm định tự động đủ **8 tiêu chí**:
1. **Đúng mã vật tư:** Khớp nguyên văn dạng `TEXT`, bảo toàn 100% số `0` ở đầu.
2. **Đúng dòng nguồn:** Đọc đủ dải `R5..R12340` (`12.336` dòng dữ liệu) trên `THEKHO` S2, không bị cắt bởi `SUM R4` hay `AutoFilter`.
3. **Đúng cột `H1`/`H2` nguồn:** Chỉ lấy `E` cho luồng H1 và `F` cho luồng H2.
4. **Đúng cột tồn kho đích:** Chỉ ghi nhận cập nhật vào `AC` của `Spare H1` và `AC` của `Spare H2`.
5. **Giá trị số lượng không thay đổi:** Bảo toàn đúng giá trị số từ nguồn (không tự nhân/chia/cộng chéo hoặc mất số lẻ).
6. **`MIN`/`MAX` không bị thay đổi:** Kiểm tra `checksum/diff` xác nhận `AA`/`AB` (H1) và `Z`/`AA` (H2) bất biến 100%.
7. **Không có dữ liệu `H1`/`H2` bị đảo:** Đối chiếu chéo chặn tuyệt đối tình trạng đảo link cũ như `AB`/`AC` trên `Spare H2.xlsx`.
8. **Mọi mã không khớp đều có cảnh báo:** Không bỏ sót im lặng bất kỳ mã mới hoặc mã lệch giữa `THEKHO` và `Spare H1`/`H2`.

---

## 3. PHÂN TÍCH KHÓA ĐỐI CHIẾU `MÃ VẬT TƯ` & TOÀN VẸN DỮ LIỆU

### 3.1. Thực trạng định lượng khóa `Mã vật tư` (cột `B` trên cả 3 Workbook)

| Nguồn | Ô có DL cột `B` | Distinct | Khóa trùng | Dòng trùng dư | Text `0...` cột `B` (toàn sheet) | Dư khoảng trắng/NBSP | Trộn Text+Số |
|---|---:|---:|---:|---:|---:|---:|---|
| **`HTMV1` (`Tổng`)** | `7.815` | `7.019` | `34` | `757` | `5.947` (`5.964`) | `43` | `True` |
| **`HTMV2` (`Tổng`)** | `6.592` | `3.928` | `54` | `2.664` | `3.934` (`3.937`) | `6` | `True` |
| **`THEKHO` S1 (`Mã vật tư`)** | `24.785` | `24.762` | `23` | `23` | `23.815` (`23.818`) | `39` *(có NBSP)* | `True` |
| **`THEKHO` S2 (`Tồn kho T11`)** | `12.337` | `12.337` | `0` | `0` | `11.660` (`15.850`) | `4` | `False` |

*(Ghi chú: Tỷ lệ giao thoa/khớp chính xác giữa `THEKHO` ↔ `Spare H1` ↔ `Spare H2` và số mã mới thực tế chưa được trích xuất trong `P0-T05` → **`PENDING – chưa đo trong P0-T05`**.)*

### 3.2. Các rủi ro toàn vẹn dữ liệu & Cơ chế kiểm soát Backend
1. **Bảo toàn tuyệt đối mã dạng Text có số `0` ở đầu (`DEC-21`):**
   - Chiếm tỷ trọng lớn (`5.947/7.815` ở H1, `3.934/6.592` ở H2, `11.660/12.337` ở THEKHO S2), ví dụ `05-03-127`, `01-01-2634`, `01-18-2958`, hoặc mã thuần số có số `0` đầu nếu phát sinh.
   - Hiện tượng **`Trộn Text+Số = True`** (ví dụ `2563103750` lưu dạng `number` ở THEKHO S1) dễ làm các thư viện đọc Excel mặc định tự ép kiểu hoặc sinh `.0` ở cuối số (`2563103750.0`).
   - **Quy tắc BE:** Tầng parser bắt buộc đọc `Mã VT` (và các cột vị trí có số `0` đầu như `T` `1.153` ô, `Z` `2.998` ô) ở chế độ **chuỗi nguyên văn (`string`)**, loại bỏ hậu tố `.0` chỉ khi xác nhận kiểu nguyên thủy trong XML là integer không format thập phân, tuyệt đối **không** cắt số `0` đầu.
2. **Xử lý khoảng trắng thừa & ký tự `NBSP` (`\u00A0`):**
   - Có `43 + 6 + 39 + 4 = 92` ô cột `B` bị dư khoảng trắng đầu/cuối hoặc NBSP (ví dụ `B6 = [ 04-18-609]` chứa NBSP `\u00A0`).
   - **Quy tắc BE:** Lưu song song `raw_item_code` (bảo toàn nguyên văn theo `DEC-21`, tuyệt đối không tự sửa `Mã VT`) và `match_key = normalize(raw_item_code)` (loại bỏ `\u00A0`, trim đầu/cuối). Nếu khớp qua `match_key` mà `raw_item_code` lệch khoảng trắng → phát cảnh báo ở cột `Thông tin cần sửa / cảnh báo` để Admin xem xét (`REQ-EXL-PEND-03`).
3. **Phân tách nhóm `"Mã mới..."` với nhóm mã thật trùng nhiều dòng:**
   - **Nhóm `"Mã mới..."`:** Chiếm phần lớn dòng trùng dư (`HTMV1`: `Mã mới` x`386`, `MÃ mới T10L2` x`72`, `MÃ mới T10L1` x`59`, `MÃ mới - T8L1` x`38`, `Mã mới T9L2` x`32`, `Mã mới T9L1` x`32`, `Mã mới - T6L1` x`24`, `MÃ mới -T7L1` x`23`...; `HTMV2`: `Mã mới` x`2.291`, `Mã mới T10L2` x`75`, `Mã mới - T7L1` x`51`, `Mã mới T8L2` x`50`, `MÃ mới T10L1` x`26`, `Mã mới-T6L1` x`25`, `Mã mới-T3L2` x`24`, `Mã mới-T7L2` x`18`...). Nhóm này **chưa phải mã định danh duy nhất**, không dùng làm khóa đối chiếu VLOOKUP với `THEKHO` (`REQ-EXL-PEND-04`).
   - **Nhóm mã thật nhiều dòng:** Giữ nguyên từng dòng, **không tự động gộp**; sắp xếp hiển thị/xuất các dòng cùng mã đứng liền kề nhau (`DEC-21`, khóa phụ theo `REQ-EXL-PEND-06`); chỉ Admin được quyền gộp dòng.
   - **Đề xuất bổ sung mã mới từ `THEKHO`:** Khi mã trên `THEKHO` chưa tồn tại ở `Spare H1` (hoặc `Spare H2`), gắn trạng thái `NEW_ITEM_PROPOSAL` đưa xuống cuối đúng Workbook tương ứng chờ Manager đề xuất / Admin duyệt (`DEC-21 / 4a`); **tuyệt đối không tự điền `MIN`/`MAX` và không tự suy đoán thông tin còn thiếu**.
4. **Xung đột `23` mã trùng trên `THEKHO` Sheet 1 (`Mã vật tư`):**
   - Sheet 1 có `23` mã thật lặp `x2` (như `01-01-1042`, `01-08-048`, `05-17-273`, `05-18-332`...), còn Sheet 2 duy nhất 100% (`0` trùng). Vì `C` và `D` của Sheet 2 dùng `VLOOKUP(B, 'Mã vật tư'!$B$5:$D$26707, ..., 0)` nên VLOOKUP Excel chỉ lấy dòng đầu tiên tìm thấy ở Sheet 1. Backend cần lấy **Sheet 2 là nguồn đối chiếu tồn kho chính** và cảnh báo QC nếu phát hiện `23` mã trùng ở Sheet 1 khác Tên/ĐVT (`REQ-EXL-PEND-05`).

---

## 4. PHÂN TÍCH CÔNG THỨC, LỖI `#N/A / #REF!` & `10 EXTERNAL LINKS`

### 4.1. Phân tách Lỗi công thức (`Formula Errors`) vs Ô lỗi tĩnh (`Static Errors`)

| Workbook | Tổng CT | Lỗi CT thực sự | Phân bố lỗi CT theo cột | Ô lỗi tĩnh (`formulaCount=0`) | Tác động đến đối chiếu & tính toán |
|---|---:|---:|---|---|---|
| **`HTMV1`** | `21.997` | **`5.416`** | `X` (`16` `#REF!`), `AF` (`2.698` `#N/A`, `2` `#REF!`), `AG` (`2.697` `#N/A`, `2` `#REF!`, `1` `#VALUE!`) | **`2.513`** ô: `Y` (`2.501` `#N/A`, `10` `#VALUE!`), `AB` (`1` `#N/A`), `E` (`1` `#REF!`) | Cột `AF` (`Tồn DP`) lỗi `2.700` ô kéo theo `AG = AB - AF` (`SL cần đặt`) lỗi dây chuyền `2.700` ô. Defined Name `MA_VT` đang `#REF!`. |
| **`HTMV2`** | `19.520` | **`1`** | `Y3794` (`#N/A` VLOOKUP link `[3]`) | **`2.474`** ô: `V` (`823` `#N/A`), `W` (`823` `#N/A`), `X` (`784` `#N/A`, `12` `#VALUE!`), `Y` (`28` `#N/A`), `F` (`2` `#N/A`), `G` (`1` `#N/A`), `H` (`1` `#N/A`) | Cột `AB`/`AC` dùng `IFERROR(...,0)` nên che giấu lỗi không tìm thấy thành `0`, khiến khó phân biệt "hết tồn = 0" với "thiếu mã trong file nguồn". |
| **`THEKHO` S2** | `183.265` | **`0`** | Không có lỗi CT | S2: `0` ô<br>S1 (`Mã vật tư`): **`7`** ô lỗi Excel thực sự (`error`, `t="e"`): `C` (`3` `#N/A`), `D` (`4` `#N/A`) | `G:J`, `L:R` dùng `IFERROR(...,"0")` trả chuỗi text `"0"`; `T:Y`, `Z:AF` dùng `IFERROR(...," ")` trả khoảng trắng `" "`; `7` ô `#N/A` ở Sheet 1 cần xử lý khi đồng bộ Tên/ĐVT. |

### 4.2. Kiểm kê `10 External Links` & Chiến lược tách phụ thuộc

Cả 3 workbook đang phụ thuộc **`10` đường dẫn ngoài** (gồm đường dẫn ổ cục bộ `/3. DỮ LIỆU (D)/...`, chia sẻ SMB `\\BD9DC7F3\...`, và SharePoint/OneDrive cá nhân `hangnt1_htmv_vn`):
1. **`HTMV1` (`4` links – `9.781` ô CT):** `[1]` `10.10.THẺ KHO MỚI HTMV1 T10.2026.xlsx` (`AF`: `4.643` ô); `[2]` `Bảng giá 2018-2026.xlsx` (`X`: `1.903` ô); `[3]` `4. SPARE PART NHÀ MÁY 1- 2023.xlsx` (`H:K`: `3.235` ô); `[4]` SharePoint `1. SPARE PART NHÀ MÁY HTMV1- 10.2026.xlsx`.
2. **`HTMV2` (`3` links – `13.193` ô CT):** `[1]` SharePoint `1.THẺ KHO TỔNG T11.2026-HTMV1.xlsx` (`AB`: `6.591` ô); `[2]` SharePoint `1.THẺ KHO TỔNG ME HTMV2-THÁNG 11.2026.xlsx` (`AC`: `6.591` ô); `[3]` SMB `\\BD9DC7F3\10. 02MEYCMH0526-HTMV2 (T4L2).xlsx` (`Y`: `11` ô).
3. **`THEKHO` (`3` links – `135.721` ô CT):** `[1]` `/personal/.../1.THẺ KHO TỔNG T11.2026-HTMV1.xlsx`; `[2]` `/personal/.../1.THẺ KHO TỔNG ME HTMV2-THÁNG 11.2026.xlsx`; `[3]` OneDrive `1.THẺ KHO TỔNG ME T12.2025-HTMV1.xlsx`.

**Kiến trúc xử lý của Backend:**
- **Khi đọc/đối chiếu (P1):** Tuyệt đối không cố mở `10` đường dẫn ngoài trên máy chủ WMS (không khả dụng từ server). Hệ thống đọc `cached value` của công thức kèm ghi nhận cờ lỗi nguyên thủy (`#N/A`, `#REF!`, `#VALUE!`), đồng thời thay thế vai trò tra cứu tồn kho của link `[1]`/`[2]` bằng luồng nạp trực tiếp `THEKHO` vào `Baseline Memory`.
- **Bảo toàn công thức nội bộ:** Các công thức nội bộ hợp lệ gồm `U = SUM(P:T)` (`7.554` ô) trên H1, `S = SUM(N:R)` (`6.325` ô) trên H2, và `E = SUM(G:J)` / `F = SUM(L:R)` / `C,D = VLOOKUP('Mã vật tư')` trên THEKHO phải được ghi nhận trong `Formula Profile` để không bị ghi đè thành số cứng sai lệch khi xuất file mới (`REQ-EXL-PEND-07`, `REQ-EXL-PEND-10`).

---

## 5. CƠ CHẾ TỰ TÍNH `SL CẦN ĐẶT = MAX(0, MIN CỐ ĐỊNH - TỒN KHO MỚI)` & BÁO CÁO EXCEL 8 NHÓM CỘT

### 5.1. Đối chiếu thực tế các cột liên quan trên `Spare H1` và `Spare H2`

| Hạng mục | Thực tế trên `Spare H1.xlsx` (`HTMV1`) | Thực tế trên `Spare H2.xlsx` (`HTMV2`) | Đánh giá khoảng trống kỹ thuật BE |
|---|---|---|---|
| **Mức độ ưu tiên** | `Z` (`6.593` ô: `1`, `2`, `3`, `0`) | `Y` (`6.210` ô: `1`, `2`, `3`, `0`, `29` `#N/A`) | Một phần vật tư chưa có mức ưu tiên chuẩn (`Z` H1: `6.593`/`7.815` ô cột `B`; `Y` H2: `6.210`/`6.592` ô cột `B`, kèm `29` `#N/A`). |
| **Ngưỡng `MIN` / `MAX` cố định** | `AA` (`Min`: `7.580`, `1.882` số `0`), `AB` (`Max`: `7.581`, `1` `#N/A`) | `Z` (`Min`: **`186`** ô, `35` số `0`), `AA` (`Max`: **`184`** ô) | **Khoảng trống lớn nhất:** `HTMV2` mới có **`186`/`6.592` (~2,8%)** ô có `Min` (~`6.406` dòng chưa có `MIN`, không được tự gán `MIN=0`, phải đưa vào cảnh báo). |
| **Tồn kho đích dùng tính toán** | `AC` (`Tồn H1+ES`: `7.744` ô); khác biệt với `AF` (`Tồn DP`: `4.645` VLOOKUP, **`2.700` lỗi**) | `AC` (`Tồn H2`: `6.593`, `6.591` CT đang **trỏ ngược link `[2]` sang HTMV1**) | H1 không dùng `AF` lỗi dây chuyền; H2 phải **sửa luồng về đúng `THEKHO S2 F → Spare H2 AC`**, chấm dứt lỗi đảo link cũ. |
| **Công thức `SL cần đặt`** | `AG` cũ dùng `AB{R}-AF{R}` (`Max - Tồn DP`) từ `R2975–7629`, **`2.700` lỗi** | `AG` (`SL cần đặt`: **chưa có công thức**, mới có `3` ô tiêu đề/số TT) | **ĐÃ CHỐT CÔNG THỨC MỚI (`WMS-REQ-EXL-001 v1.1`):** **`SL cần đặt = MAX(0, MIN cố định - Tồn kho mới)`** (thay cho công thức cũ `Max - Tồn DP` của H1). |
| **Form 5 cột đỏ & 8 nhóm cột báo cáo** | Có đủ 5 cột `AG:AK` tại `R5`: `SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng`, `Thông tin cần sửa` | Chỉ có **4 cột** `AG:AJ` tại `R5`: `SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng` (**THIẾU `Thông tin cần sửa`**) | Bắt buộc bổ sung cột thứ 5 **`Thông tin cần sửa`** trong Engine xuất Excel của `HTMV2` để đủ **8 nhóm cột bắt buộc**. |

### 5.2. Công thức chính thức, điều kiện lọc & Cấu trúc Báo cáo Excel (`WMS-REQ-EXL-001 v1.1`)
1. **Công thức chính thức đã được Owner chốt (`2026-11-25 20:46+07:00`):**
   - **Công thức:** **`SL cần đặt = MAX(0, MIN cố định - Tồn kho mới)`** *(ví dụ: `MIN cố định = 20`, `Tồn kho mới = 12` → `SL cần đặt = 8`)*.
   - **Cô lập phép tính theo kho:**
     - **Kho `H1`:** Chỉ tính bằng `AA` (`MIN` cố định `Spare H1`) và `AC` (`Tồn kho mới H1` từ `THEKHO` cột `E`).
     - **Kho `H2`:** Chỉ tính bằng `Z` (`MIN` cố định `Spare H2`) và `AC` (`Tồn kho mới H2` từ `THEKHO` cột `F`).
     - Tuyệt đối không lấy cột tồn chéo (`AD`/`AB`) vào phép tính.
   - *(Lưu ý `PENDING` phụ tại `REQ-EXL-PEND-11`: cần chốt thêm quy tắc làm tròn nếu `Tồn kho mới` là số thập phân như `83190.394` ở `THEKHO`, mối liên hệ với Mức ưu tiên 2 bước `1%` ở `DEC-13`, và cách hiển thị các dòng thiếu `MIN` trên `HTMV2`.)*
2. **Điều kiện lọc xuất danh sách cần đặt (ĐÃ CHỐT):**
   - **Chỉ đưa vật tư có `Tồn kho mới < MIN cố định` (`SL cần đặt > 0`) vào danh sách cần đặt.**
   - Các vật tư có dòng trống `MIN` (như ~97% dòng trên `Spare H2`) **không tự gán `MIN = 0`** mà đưa vào mục/cảnh báo thiếu `MIN` để Admin/Kho bổ sung.
3. **8 nhóm cột bắt buộc trong Báo cáo Excel xuất ra (riêng cho H1 & H2):**
   - `1. Mã vật tư` *(dạng TEXT, bảo toàn số `0` đầu)* | `2. Tồn kho mới H1/H2` | `3. MIN cố định tương ứng` | `4. Số lượng cần đặt` (`SL cần đặt`) | `5. Mục đích sử dụng H1 và H2` | `6. Người đặt H1 và H2` | `7. Xưởng H1 và H2` | `8. Thông tin cần sửa / cảnh báo`.
   - Khớp 5 cột tiêu đề đỏ có `AutoFilter` (`SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng`, `Thông tin cần sửa`), lấy nguồn tham khảo từ `THEKHO` S2 (`U, V, W` cho H1; `AA, AB, AC` cho H2) và `Spare H1`/`H2` (`AH, AI, AJ/N` & `AH, AI, AJ/L`), bổ sung đủ cột `Thông tin cần sửa` cho `HTMV2`.

---

## 6. CƠ CHẾ CẢNH BÁO SAI KHÁC 6 YẾU TỐ, RBAC (`4a`) & AUDIT TRAIL 4 YẾU TỐ TRÊN 3 MÁY CHỦ

### 6.1. Cấu trúc dữ liệu Cảnh báo sai khác (`6 yếu tố bắt buộc – DEC-21`)
Mỗi sai khác phát hiện khi đối chiếu `THEKHO` với `Spare H1`/`Spare H2` sinh ra 1 bản ghi `DiscrepancyAlert` gồm đủ 6 yếu tố:
1. **`item_code`**: Mã vật tư (dạng `TEXT` nguyên bản, bảo toàn số `0` đầu).
2. **`item_name`**: Tên vật tư (từ nguồn đối chiếu).
3. **`plant_code` (`H1` / `H2`)**: Chỉ rõ kho (`HTMV1` hoặc `HTMV2`) + `source_reference` (file, sheet, số dòng).
4. **`current_value` vs `incoming_value`**: Dữ liệu hiện tại (trên Baseline `Spare`) đối chiếu với Dữ liệu mới (trên `THEKHO`), kèm kiểu dữ liệu gốc (`empty` vs `0` cứng vs `"0"` vs `" "` vs `#N/A`).
5. **`diff_field`**: Tên trường dữ liệu bị khác (theo bảng ánh xạ tiêu đề chuẩn).
6. **`suggested_action`**: Đề xuất phương án xử lý (ví dụ: *Cập nhật cột tồn kho đích `AC`*, *Cảnh báo sai khác Tên VT / ĐVT ở cột Thông tin cần sửa — giữ nguyên không tự sửa*, *Bổ sung mã mới xuống cuối kho H1/H2 — không tự điền MIN/MAX*, *Kiểm tra lỗi nguồn*) + mức độ (`BLOCK` / `WARN` / `INFO`), **tuyệt đối không tự động ghi đè**.

### 6.2. Ma trận Phân quyền RBAC Backend (`DEC-21 / 4a`)

| Vai trò | Xem dữ liệu & Cảnh báo (gồm cột chéo `AD`/`AB`) | Gửi đề xuất thêm mã mới / điều chỉnh | Thực thi **5 quyền Admin**: Sửa, Gộp dòng, Phê duyệt bổ sung, Cập nhật, Quyết định sai khác | Xuất báo cáo Excel 5 cột đỏ |
|---|---|---|---|---|
| **Admin** | Toàn hệ thống (H1 & H2) | Có | **CÓ – DUY NHẤT (Kiểm soát cứng tại Backend API)** | H1 & H2 |
| **Manager** | Trong phạm vi nhà máy (`HTMV1` hoặc `HTMV2`) | **CÓ** (gửi vào hàng đợi duyệt của Admin) | **CẤM (`HTTP 403 Forbidden`)** – Không tự bổ sung/sửa/gộp/cập nhật | Theo quyền nhà máy *(chờ chốt)* |
| **Nhân viên** | Trong phạm vi quyền được cấp | Không *(hoặc chỉ nhập yêu cầu đặt hàng theo phân quyền)* | **CẤM (`HTTP 403 Forbidden`)** | Chỉ xem/xuất theo phân quyền |

### 6.3. Audit Trail 4 yếu tố & Cơ chế vận hành trên 3 Máy chủ
- **Cấu trúc Audit Trail (Append-only, bất biến):** Mọi quyết định phê duyệt và mọi thay đổi dữ liệu bắt buộc lưu: **(1) Giá trị Trước & Sau** (`before_snapshot`, `after_snapshot`), **(2) Người thực hiện** (`actor_user_id`, `role`, `device_id`), **(3) Người phê duyệt** (`approver_admin_id`), **(4) Thời điểm** (`executed_at`, `approved_at`), gắn liền **`AdminDecisionLog`** (`decision_type`, `reason`, `batch_id`, `version_id` phục vụ rollback).
- **Phân bổ luồng trên kiến trúc 3 máy chủ (`1 Central HTMV2 + 1 Local HTMV1 + 1 Local HTMV2`):**
  - **Tách biệt dữ liệu:** Dữ liệu vận hành của `HTMV1` đặt tại `Local HTMV1` & phân vùng `HTMV1` trên `Central HTMV2`; dữ liệu `HTMV2` đặt tại `Local HTMV2` & phân vùng `HTMV2` trên `Central HTMV2`.
  - **Khi mất kết nối `Mas-aio` / Internet:** `Local HTMV1` và `Local HTMV2` vẫn phục vụ tra cứu vật tư, xem tham khảo cột chéo `AD`/`AB` theo snapshot gần nhất, và cho phép Manager tạo **đề xuất cục bộ (`PENDING_SYNC`)**; tuy nhiên các thao tác **phê duyệt chính thức của Admin** tạo phiên bản dữ liệu chuẩn mới cần đồng bộ về Central có kiểm soát xung đột (`idempotency_key` + `version_vector`, không tự ghi đè theo `DEC-10`) để tránh 2 nơi duyệt lệch phiên bản.

---

## 7. ĐÁNH GIÁ CHUYỂN ĐỔI SANG DATABASE MỚI & ĐỀ XUẤT CHỐT 9 MỤC `REQ-EXL-PEND`

### 7.1. Đánh giá khả năng chuyển đổi sang Database mới (Định hướng – Chưa thiết kế DDL/SQL)
- **Kết luận định hướng:** **KHẢ THI CAO (`HIGH FEASIBILITY`)** để chuyển đổi sang mô hình Database quan hệ chuẩn hóa kết hợp kho lưu thuộc tính mở rộng, **NHƯNG CẤM đổ thẳng dữ liệu thô 1-1** từ 3 file Excel vì 5 lý do kỹ thuật đã chứng minh từ `P0-T05`:
  1. **Kiểu dữ liệu `Mã VT` không đồng nhất (`Text + Số`, số `0` đầu, `NBSP`):** Bắt buộc chuẩn hóa kiểu chuỗi văn bản (`TEXT/VARCHAR`) ngay khi import và lưu đồng thời `raw_code` + `normalized_key`.
  2. **Không có khóa chính tự nhiên duy nhất ở `Spare H1`/`H2`:** Do có `386+` dòng `"Mã mới"` ở H1, `2.291` dòng `"Mã mới"` ở H2 và nhiều dòng cùng mã thật → DB mới bắt buộc dùng khóa định danh dòng riêng (surrogate key) gắn với `(plant_code, source_row_no)` và cho phép nhiều dòng cùng mã cùng tồn tại độc lập theo `DEC-21`.
  3. **Bất đối xứng cấu trúc cột H1 (`37` cột) vs H2 (`36` cột) & cột ngoài phạm vi:** Cần tách thành **khối trường lõi chuẩn hóa** (dùng chung cho đối chiếu, tính `SL cần đặt`, giao dịch P2–P3) và **khối thuộc tính đặc thù / bảo toàn nguyên trạng** để xuất ngược Excel không mất dữ liệu hay công thức ngoài phạm vi.
  4. **Dữ liệu bẩn & lỗi tính toán sẵn có:** `5.416` lỗi CT ở H1, `2.513` / `2.474` ô lỗi tĩnh ở H1/H2 (cùng `7` ô `#N/A` ở THEKHO S1), `6.683–6.684` / `8.144–8.170` ô `" "`, `1.482` số `0` trong cột ngày `Y`/`AF` của THEKHO, và `10 External Links` → Bắt buộc thiết kế **tầng Staging (vùng đệm import & QC)** tách khỏi **tầng Dữ liệu chuẩn đã duyệt** (chỉ ghi sau khi Admin duyệt) nhằm làm sạch dữ liệu trước khi sang P2–P4.
  5. **Yêu cầu truy vết & rollback P1:** Mô hình lưu trữ cần hỗ trợ `Baseline Version`, `Reconciliation Batch`, `Admin Approval Queue`, và `Audit Log 4 yếu tố` đồng bộ an toàn giữa 1 Central + 2 Local Server.

### 7.2. Các chỉ số thực địa còn thiếu (`PENDING – chưa đo trong P0-T05`)
Các chỉ số sau cần 1 script thống kê nhẹ bổ sung (chỉ khi được Owner cho phép) hoặc chốt trong giai đoạn thử nghiệm P1, tuyệt đối không suy đoán:
1. Tỷ lệ khớp chính xác mã vật tư giữa `THEKHO` ↔ `Spare H1` ↔ `Spare H2` (bao nhiêu mã khớp 1-1, khớp nhiều dòng, mã mới).
2. Phân bố định lượng dòng trên `THEKHO` Sheet 2: bao nhiêu dòng chỉ có dữ liệu H1, chỉ H2, có ở cả H1 & H2, và có tồn `= 0` nhưng có nội dung `T:Y`/`Z:AF`.
3. Danh sách đầy đủ các biến thể mã chờ cấp ngoài top 8 mẫu `"Mã mới..."` trên cột `B` của `Spare H1` và `Spare H2`.

### 7.3. Bảng đề xuất Phương án A / B & Khuyến nghị cho 9 mục `REQ-EXL-PEND` còn mở

| Mã `PENDING` | Nội dung cần chốt | Phương án A (Khuyến nghị BE) | Phương án B (Thay thế) |
|---|---|---|---|
| **REQ-EXL-PEND-01** *(DEC-21)* | Tiêu chí xác định dòng `THEKHO` S2 thuộc luồng **H1**, **H2**, hay **cả hai** | **PA-A (Khuyến nghị):** Dòng thuộc luồng H1 khi `(E > 0 hoặc có ít nhất 1 kho con G:J > 0 hoặc khối T:Y khác rỗng sau khi strip " " & loại "0" ngày mặc định)` **HOẶC** mã đã tồn tại trong `Spare H1` (tương tự với H2 cho `F`, `L:R`, `Z:AF`, `Spare H2`). | **PA-B:** Chỉ căn cứ đơn thuần theo `E > 0` (H1) và `F > 0` (H2) — *rủi ro bỏ sót vật tư tồn = 0 nhưng có cập nhật vị trí/mục đích/người đặt ở `T:Y`/`Z:AF`.* |
| **REQ-EXL-PEND-03** *(DEC-14, 16)* | Quy tắc chuẩn hóa so khớp mã (`NBSP`/khoảng trắng) & trường ngoài tồn kho sinh cảnh báo | **PA-A (Khuyến nghị):** Khi đối chiếu sai khác các trường ngoài tồn kho (`Tên VT`, `ĐVT`, `Vị trí/Nhóm`), **tuyệt đối không tự sửa** mà chỉ sinh cảnh báo 6 yếu tố vào cột `Thông tin cần sửa / cảnh báo`; so khớp `Mã VT` sau khi trim `\u00A0`/khoảng trắng đầu-cuối (bảo toàn `raw_item_code` nguyên văn). | **PA-B:** Chỉ cảnh báo sai khác `Tên VT` + `ĐVT` (nguyên văn tuyệt đối, không trim `\u00A0`/khoảng trắng). |
| **REQ-EXL-PEND-04** *(DEC-14, 15)* | Xử lý `386+` dòng `"Mã mới..."` (H1) và `2.291` dòng `"Mã mới..."` (H2) | **PA-A (Khuyến nghị):** Phân loại là `UNASSIGNED_CODE` (không tham gia đối chiếu tự động theo cột `B`), tách vào hàng đợi rà soát riêng để kho cấp mã chính thức hoặc ghép thủ công theo `Tên VT + Đặc điểm KT` và chờ Admin duyệt. | **PA-B:** Bỏ qua hoàn toàn các dòng `"Mã mới..."` khi đối chiếu `THEKHO`, chỉ giữ nguyên vị trí dòng trong file. |
| **REQ-EXL-PEND-05** *(DEC-14)* | Vai trò Sheet 1 vs Sheet 2 `THEKHO`; `23` mã trùng S1; `18` dòng cuối ngoài `SUM` | **PA-A (Khuyến nghị):** Sheet 2 (`Tồn kho tháng 11`) là **nguồn đối chiếu chính**; Sheet 1 chỉ dùng tham khảo/cảnh báo `WARN` `23` mã trùng (`7` lỗi `#N/A` S1); BE tự đọc `R5..R12340` bỏ qua `R4` và `AutoFilter` bị cắt ngắn. | **PA-B:** Bắt buộc file `THEKHO` sửa sạch `23` mã trùng S1 & lỗi `SUM`/`AutoFilter` trước khi cho phép import (`BLOCK`). |
| **REQ-EXL-PEND-06** *(DEC-15)* | Thứ tự sắp xếp phụ khi nhóm gần nhiều dòng cùng mã & phạm vi áp dụng | **PA-A (Khuyến nghị):** Khi nhóm gần các dòng cùng mã, giữ thứ tự ưu tiên theo `STT gốc / thứ tự dòng gốc` trong file nguồn; áp dụng trên **UI Preview, DB hiển thị và file Excel xuất mới** (không sửa file gốc). | **PA-B:** Sắp xếp phụ theo `Xưởng / Thiết bị` tăng dần; chỉ nhóm trên giao diện web. |
| **REQ-EXL-PEND-07** *(DEC-16)* | Bộ trường điền sẵn & giữ trống khi thêm mã mới xuống cuối `Spare H1`/`H2` | **PA-A (Khuyến nghị):** Chỉ điền sẵn các trường có từ `THEKHO` (`Mã VT`, `Tên VT`, `ĐVT`, `Tồn kho mới` vào `AC`, `Xưởng/Nhóm`, `Mục đích`, `Người đặt`); **bắt buộc giữ trống `MIN` (`AA`/`Z`), `MAX` (`AB`/`AA`) — tuyệt đối không tự điền hay suy đoán**, để trống trường đặc thù (`Đặc điểm KT`, `Mức ưu tiên`) chờ Manager đề xuất & Admin duyệt (`4a`). | **PA-B:** Yêu cầu Manager nhập bổ sung thủ công `Đặc điểm KT` & `MIN` (nếu có văn bản duyệt) ngay trên phiếu đề xuất trước khi trình Admin, vẫn cấm hệ thống tự điền. |
| **REQ-EXL-PEND-09** *(DEC-14)* | Ma trận phân biệt `trống` / `0` cứng / `"0"` / `" "` / `#N/A / #REF!` | **PA-A (Khuyến nghị):** (1) `ô trống` = `NULL (Chưa nhập)` ≠ `0` (`WARN`, không tự coi là 0); (2) `" "` (`whitespace_only`) = `NULL`; (3) `"0"` chuỗi từ `IFERROR` = cảnh báo *không tìm thấy/cần xác minh* chứ không coi là số `0` an toàn; (4) `0` cứng ở cột ngày (`Y`/`AF`) = `NULL (Chưa có ngày)`; (5) `#N/A/#REF!/#VALUE!` = gắn cờ `ERROR_SOURCE` để hiển thị cảnh báo, không tự ép về `0`. | **PA-B:** Quy chuẩn `"0"` và `" "` về `0` / trống im lặng; chỉ báo lỗi `#N/A`/`#REF!`. |
| **REQ-EXL-PEND-10** *(DEC-11, 13)* | Lưu trữ sau duyệt Admin, xuất file & xử lý `10 External Links` | **PA-A (Khuyến nghị):** **WMS Database là nguồn chân lý** sau khi Admin duyệt; mọi xuất Excel tạo **file phiên bản mới** bảo toàn cột ngoài phạm vi & giữ snapshot để rollback; cắt bỏ dần phụ thuộc `10 External Links` cá nhân bằng liên kết nội bộ WMS. | **PA-B:** Ghi kết quả xuất thẳng thành bản sao file Excel làm kho chính, chỉ dùng DB làm bảng log trung gian. |
| **REQ-EXL-PEND-11** *(ĐÃ CHỐT PHẦN LÕI – còn 2 điểm phụ)* | Form báo cáo 8 nhóm cột, lọc `Tồn < MIN`, công thức `MAX(0, MIN - Tồn mới)` & **2 điểm phụ** | **Đã chốt:** `SL cần đặt = MAX(0, MIN cố định - Tồn mới)`; lọc `Tồn mới < MIN`; đủ **8 nhóm cột / 5 cột đỏ**.<br>**PA-A cho 2 điểm phụ (Khuyến nghị):** **(a)** Làm tròn số nguyên lên (`CEIL`) nếu `Tồn kho mới` là số thập phân (`83190.394`) & áp dụng `MAX(0, MIN - Tồn mới)` làm công thức lõi mặc định cho đến khi Owner chốt thêm ngoại lệ Mức ưu tiên 2 (`DEC-13`); **(b)** Các dòng trống `MIN` trên `HTMV2` (`Z` mới có `186` ô / `6.592` ô cột `B`) tuyệt đối không gán `MIN=0`, tách vào tab/mục cảnh báo `Thiếu MIN cố định`. | **PA-B cho 2 điểm phụ:** Giữ số thập phân nguyên văn cho `SL cần đặt` và xuất chung trong bảng chính với ghi chú `Chưa có MIN` tại cột `Thông tin cần sửa`. |
