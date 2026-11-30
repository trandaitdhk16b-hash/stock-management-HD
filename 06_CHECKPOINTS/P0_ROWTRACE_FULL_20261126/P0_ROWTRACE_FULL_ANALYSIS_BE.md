# BÁO CÁO PHÂN TÍCH TRUY VẾT TOÀN BỘ MÃ VẬT TƯ, 111 CỘT & 9 NHÓM NGOẠI LỆ (`P0-ROWTRACE-FULL-BE`)

- **Task ID:** `P0-ROWTRACE-FULL-BE` *(đã vá QC Vòng 1 tại `P0-ROWTRACE-FULL-BE-FIX1`: `BUG-P0-005`, `BUG-P0-006`)* | **Đơn vị thực hiện:** `BACK-END – WMS` (`wms-backend`)
- **Ngày lập:** `2026-11-26` | **Chế độ dữ liệu nguồn:** `READ-ONLY 100%` *(không sửa 3 file Excel gốc, không sửa `00_PROJECT_DOCUMENTS/*`, không ghi DB, không chạy Sync thật)*
- **Bộ 3 tệp đầu ra hợp lệ trong `06_CHECKPOINTS/P0_ROWTRACE_FULL_20261126/`:**
  1. `FULL_ITEM_TRACE_INDEX.csv` (UTF-8 BOM – `14.537` mã vật tư thực duy nhất, `20` cột chuẩn)
  2. `UNASSIGNED_MAMOI_AND_BLANK_ROWS.csv` (UTF-8 BOM – `3.417` dòng `"Mã mới..."` & dòng trống cột `B`)
  3. `P0_ROWTRACE_FULL_ANALYSIS_BE.md` *(tệp báo cáo này)*
- **Xác minh toàn vẹn `SHA-256` (Trước = Sau, bất biến 100%):**
  - `Spare H1.xlsx`: `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922`
  - `Spare H2.xlsx`: `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089`
  - `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx`: `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC`

---

## 1. KIỂM KÊ BẢO TOÀN 100,00% SỐ DÒNG DỮ LIỆU (`0` DÒNG BỊ RƠI)

- **Công cụ trích xuất tất định:** PowerShell + .NET `ZipFile.OpenRead` + `XmlReader` + `List<string>` đọc trực tiếp `xl/workbook.xml`, `xl/sharedStrings.xml`, `xl/worksheets/sheet*.xml` (bảo toàn 100% mã dạng text có số `0` ở đầu).
- **Quy tắc ý nghĩa cột bất biến:**
  - `Spare H1.xlsx!Tổng!AC` = **`TỒN KHO H1 + ES`** *(thành phần `ES` giữ **`PENDING`**, không tự suy luận)*; `AD` = **`TỒN KHO H2 (tham khảo chéo)`**.
  - `Spare H2.xlsx!Tổng!AB` = **`TỒN KHO H2`**; `AC` = **`TỒN KHO H1 (tham khảo chéo)`**.
  - `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx!Tồn kho tháng 11!E` = **`TỒN KHO H1`**; `F` = **`TỒN KHO H2`**.

| Workbook / Sheet | Dải dòng DL | Tổng dòng DL | Đưa vào `UNASSIGNED_MAMOI_AND_BLANK_ROWS.csv` | Mã thật duy nhất (`FULL_ITEM_TRACE_INDEX.csv`) | Dòng trùng phụ (`count >= 2`) | Đối soát tổng (`Unassigned + Unique + DupExtra`) |
|---|---|---:|---:|---:|---:|---|
| **`Spare H1.xlsx` (`Tổng`)** | `R6–R7817` | **`7.812`** | **`766`** (`765` chuẩn `"Mã mới..."` + `1` gõ nhầm `"Mẫ mới - T11L1"` tại `R2956`) | **`7.026`** | **`20`** (`20` mã × `2` = `40` dòng) | `766 + 7.026 + 20 = 7.812` (**`100,00%`**) |
| **`Spare H2.xlsx` (`Tổng`)** | `R7–R6597` | **`6.591`** | **`2.651`** (`2.650` `"Mã mới..."` gồm `R4158`/`R4159`/`R2589`/`R4464` + `1` trống `R141`) | **`3.898`** | **`42`** (`39` mã × `2` + `01-01-3252` × `4` = `82` dòng) | `2.651 + 3.898 + 42 = 6.591` (**`100,00%`**) |
| **`THEKHO` (`Tồn kho tháng 11`)** | `R5–R12340` | **`12.336`** | `0` | **`12.334`** | **`2`** (`2` mã × `2` = `4` dòng sau trim) | `0 + 12.334 + 2 = 12.336` (**`100,00%`**) |
| **Tổng hợp chỉ mục toàn cục** | Hợp 3 bảng | — | **`3.417` dòng** | **`14.537` mã** | — | **`0` dòng bị rơi** |

- **Thống kê kết quả `h2_order_qty_calc` trong `FULL_ITEM_TRACE_INDEX.csv`:**
  - `SL cần đặt = MAX(0, MIN - F) > 0`: **`58`** mã *(ví dụ: `01-01-2054` `SL=20`, `01-03-077` `SL=3`, `01-03-094` `SL=1`, `01-05-065` `SL=16`, `01-05-283` `SL=2`)*.
  - `SL cần đặt = 0`: **`94`** mã | `MISSING_MIN_WARN`: **`3.328`** mã | `MULTI_ROW_HOLD`: **`37`** mã (`36` mã trùng H2 khớp TK + `05-18-2654` trùng bên TK S2) | `NEGATIVE_STOCK_HOLD`: **`0`** | `NEW_ITEM_NO_MIN`: **`1.473`** mã.

---

## 2. PHÂN TÍCH TOÀN BỘ 111 CỘT CÓ DỮ LIỆU CỦA CẢ 3 WORKBOOK

> **5 nhóm phân loại bắt buộc (Owner):** **(1)** `Cột được phép cập nhật` *(chỉ sau khi chốt quy tắc & Admin duyệt)*; **(2)** `Cột chỉ tham khảo`; **(3)** `Cột chứa công thức` *(tách rõ Nội bộ vs External Link)*; **(4)** `Cột cố định`; **(5)** `Cột không được phép ghi đè`. Một cột có thể vừa thuộc nhóm `(3)` vừa mang tính chất `(2)`/`(5)`.

### 2.1. `Spare H1.xlsx` – Sheet `Tổng` (`37` cột `A–AK`, `0` dòng ẩn)

| Cột | Tiêu đề gốc đầy đủ (`R1–R5`) | Ẩn/Hiện | Ô DL / CT (Nội bộ \| Ext) / Lỗi / Âm | Ý nghĩa nghiệp vụ & Bằng chứng XML | Phân loại (5 nhóm) |
|---|---|---|---|---|---|
| `A` | `R1: CÔNG TY... / R4: TT` | Hiện | `7.182` / `0` / `0` / `0` | Số thứ tự dòng vật tư gốc trong bảng H1 | (4) Cột cố định, (5) Không được phép ghi đè |
| `B` | `R2: Mã mới để nguyên... / R3: 1 / R4: Mã vật tư` | Hiện | `7.815` / `0` / `0` / `0` | **Khóa đối chiếu chính** (`5.947` text số `0` đầu; `766` dòng `"Mã mới..."`) | (4) Cột cố định, (5) Không được phép ghi đè |
| `C` | `R1: BẢNG VẬT TƯ... 16-11- 2026 / R3: 4 / R4: Part name Tên vật tư (sửa đúng)` | Hiện | `7.815` / `0` / `0` / `0` | Tên vật tư chuẩn trên Spare H1 (chỉ cảnh báo nếu lệch THEKHO) | (4) Cột cố định, (5) Không được phép ghi đè |
| `D` | `R2: R900561288 / R3: 5 / R4: Đặc điểm kỹ thuật sửa chuẩn` | Hiện | `7.815` / `0` / `0` / `0` | Thông số kỹ thuật vật tư tại HTMV1 | (4) Cột cố định, (5) Không được phép ghi đè |
| `E` | `R3: 9 / R4: Hãng/ Nhà SX` | Hiện | `1.825` / `0` / `1` (`#REF!`) / `0` | Hãng sản xuất vật tư | (4) Cột cố định, (5) Không được phép ghi đè |
| `F` | `R3: 10 / R4: Tổng thiết bị sử dụng` | Hiện | `7.525` / `0` / `0` / `0` | Danh sách thiết bị sử dụng tổng hợp của HTMV1 | (4) Cột cố định, (5) Không được phép ghi đè |
| `G` | `R3: 11` | **Ẩn** | `2.495` / `0` / `0` / `0` | Cột phụ tổng hợp thiết bị (đang bị ẩn trong Excel gốc) | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `H` | `R3: 12 / R4: Tổng TB sử dụng / R5: BS` | **Ẩn** | `1.169` / `936` (`0` \| `936`) / `0` / `0` | Thiết bị xưởng BS (`VLOOKUP [3]Xây dựng tồn min T6`) | (3) Công thức (ExtLink `[3]`), (5) Không ghi đè |
| `I` | `R3: 13 / R5: PS` | **Ẩn** | `1.965` / `1.169` (`0` \| `1.169`) / `0` / `0` | Thiết bị xưởng PS (`VLOOKUP [3]`) | (3) Công thức (ExtLink `[3]`), (5) Không ghi đè |
| `J` | `R3: 14 / R5: Ass+QC` | **Ẩn** | `1.188` / `766` (`0` \| `766`) / `0` / `0` | Thiết bị xưởng Ass+QC (`VLOOKUP [3]`) | (3) Công thức (ExtLink `[3]`), (5) Không ghi đè |
| `K` | `R3: 15 / R5: ME` | **Ẩn** | `970` / `364` (`0` \| `364`) / `0` / `0` | Thiết bị xưởng ME (`VLOOKUP [3]`) | (3) Công thức (ExtLink `[3]`), (5) Không ghi đè |
| `L` | `R3: 16 / R5: ES` | **Ẩn** | `3` / `0` / `0` / `0` | Thiết bị xưởng ES (chỉ có 3 ô tiêu đề/DL) | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `M` | `R3: 17 / R4: Trạm làm việc` | **Ẩn** | `2.238` / `0` / `0` / `0` | Trạm làm việc tại HTMV1 | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `N` | `R3: 18 / R4: Xưởng/ Phòng ban` | Hiện | `7.773` / `0` / `0` / `0` | Xưởng/Phòng ban phụ trách tại HTMV1 (có chứa `ES`) | (4) Cột cố định, (5) Không được phép ghi đè |
| `O` | `R3: 19 / R4: Unit Đơn vị` | Hiện | `7.809` / `0` / `0` / `0` | Đơn vị tính vật tư | (4) Cột cố định, (5) Không được phép ghi đè |
| `P` | `R3: 20 / R5: BS` | Hiện | `4.664` / `0` / `0` / `0` | SL thực tế trên thiết bị xưởng BS | (4) Cột cố định, (5) Không được phép ghi đè |
| `Q` | `R3: 21 / R4: SL thực tế trên TB / R5: PS` | Hiện | `4.808` / `0` / `0` / `0` | SL thực tế trên thiết bị xưởng PS | (4) Cột cố định, (5) Không được phép ghi đè |
| `R` | `R3: 22 / R5: Ass+QC` | Hiện | `4.589` / `0` / `0` / `0` | SL thực tế trên thiết bị xưởng Ass+QC | (4) Cột cố định, (5) Không được phép ghi đè |
| `S` | `R3: 23 / R5: ME` | Hiện | `860` / `0` / `0` / `0` | SL thực tế trên thiết bị xưởng ME | (4) Cột cố định, (5) Không được phép ghi đè |
| `T` | `R3: 24 / R5: ES` | Hiện | `300` / `0` / `0` / `0` | SL thực tế trên thiết bị xưởng ES (`298` ô DL số ở `R6..7817`) | (4) Cột cố định, (5) Không được phép ghi đè |
| `U` | `R3: 25 / R4: Tổng` | Hiện | `7.744` / `7.554` (`7.554` \| `0`) / `0` / `0` | Tổng SL thực tế trên TB (`=SUM(P6:T6)`) | (3) Công thức nội bộ, (5) Không được phép ghi đè |
| `V` | `R3: 28 / R4: Sử dụng SC / R5: 2025` | Hiện | `7.624` / `0` / `0` / `0` | Số lượng sử dụng sửa chữa năm 2025 | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `W` | `R3: 29 / R5: 2026` | Hiện | `7.623` / `0` / `0` / `0` | Số lượng sử dụng sửa chữa năm 2026 | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `X` | `R3: 30 / R4: Chi phí mua SP` | Hiện | `7.623` / `1.921` (`18` \| `1.903`) / `16` / `0` | Đơn giá/Chi phí mua SP (`VLOOKUP [2]Bảng giá`) | (3) Công thức (`[2]`), (5) Không được phép ghi đè |
| `Y` | `R3: 31 / R4: Thời gian đáp ứng (NCC xác nhận- giao)` | Hiện | `7.612` / `0` / `2.511` / `0` | Thời gian đáp ứng NCC (lỗi tĩnh `#N/A`/`#VALUE!`) | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `Z` | `R2: A / R3: Cảnh báo từ B-H1 / R4: Mức độ ưu tiên của VT` | Hiện | `6.593` / `0` / `0` / `0` | Mức độ ưu tiên (1/2/3/0) tham chiếu `DEC-13` | (4) Cột cố định, (5) Không được phép ghi đè |
| `AA` | `R4: Min` | Hiện | `7.579` / `0` / `0` / `0` | **Ngưỡng `MIN` cố định của HTMV1** (`7.578` ô DL `R6..7817`) | (4) **Cột cố định**, (5) **Không được phép ghi đè** |
| `AB` | `R3: 36 / R4: Max` | Hiện | `7.580` / `0` / `1` / `0` | **Ngưỡng `MAX` cố định của HTMV1** (`7.578` ô DL `R6..7817`) | (4) **Cột cố định**, (5) **Không được phép ghi đè** |
| `AC` | `R2: B / R3: Lấy từ thẻ kho... / R4: Tồn kho 16.11.26 / R5: H1+ES` | Hiện | `7.744` / `0` / `0` / `0` | **`TỒN KHO H1 + ES`** (`7.740` số cứng; **`ES` đang `PENDING`**) | (1) **Được phép cập nhật** *(CHỈ sau khi chốt `ES` & Admin duyệt)* |
| `AD` | `R5: H2` | Hiện | `7.741` / `0` / `0` / `0` | **`TỒN KHO H2 (tham khảo chéo)`** (`7.740` số cứng) | (2) **Chỉ tham khảo**, (5) **Không được phép ghi đè** |
| `AE` | `R3: 39 / R4: Note Ghi chú` | Hiện | `717` / `1` (`1` \| `0`) / `0` / `0` | Ghi chú nghiệp vụ (`AE4669=COUNTIF(...)`) | (2) Chỉ tham khảo / (3) CT nội bộ, (5) Không ghi đè |
| `AF` | `R3: 48 / R4: Tồn DP` | Hiện | `4.645` / `4.643` (`0` \| `4.643`) / `2.700` / `0` | Tồn dự phòng link T10 cũ (`VLOOKUP [1]Tồn cuối`, lỗi `2.700`) | (3) Công thức (ExtLink `[1]`), (2) Tham khảo lỗi thời, (5) Không ghi đè |
| `AG` | `R2: C / R4: Người cần đặt... / R5: SL cần đặt` | Hiện | `4.664` / `4.643` (`4.643` \| `0`) / `2.700` / `343` | SL cần đặt cũ `AB-AF` (`R2975..7629`); báo cáo mới dùng công thức Owner | (3) Công thức nội bộ / (1) Đầu ra báo cáo sau cập nhật |
| `AH` | `R1: Đối với vật tư... / R3: Dựa và A, B... / R5: Mục đích sử dụng` | Hiện | `3` / `0` / `0` / `0` | Cột form đỏ 2/5: Mục đích sử dụng | (1) Đầu ra báo cáo đặt hàng *(theo quy trình duyệt)* |
| `AI` | `R5: Người đặt` | Hiện | `2` / `0` / `0` / `0` | Cột form đỏ 3/5: Người đặt hàng | (1) Đầu ra báo cáo đặt hàng |
| `AJ` | `R5: Xưởng` | Hiện | `2` / `0` / `0` / `0` | Cột form đỏ 4/5: Xưởng đặt hàng | (1) Đầu ra báo cáo đặt hàng |
| `AK` | `R5: Thông tin cần sửa` | Hiện | `1` / `0` / `0` / `0` | Cột form đỏ 5/5: Cảnh báo sai khác / thông tin cần sửa | (1) Đầu ra báo cáo đặt hàng & cảnh báo 6 yếu tố |

### 2.2. `Spare H2.xlsx` – Sheet `Tổng` (`36` cột `A–AJ`, `0` cột ẩn, `0` dòng ẩn)

| Cột | Tiêu đề gốc đầy đủ (`R1–R6`) | Ẩn/Hiện | Ô DL / CT (Nội bộ \| Ext) / Lỗi / Âm | Ý nghĩa nghiệp vụ & Bằng chứng XML | Phân loại (5 nhóm) |
|---|---|---|---|---|---|
| `A` | `R1: CÔNG TY... / R5: STT` | Hiện | `6.593` / `0` / `0` / `0` | Số thứ tự dòng vật tư gốc trong bảng H2 | (4) Cột cố định, (5) Không được phép ghi đè |
| `B` | `R4: 1 / R5: Mã vật tư` | Hiện | `6.592` / `0` / `0` / `0` | **Khóa đối chiếu chính** (`3.934` text số `0` đầu; `2.650` `"Mã mới"`, `R141` trống) | (4) Cột cố định, (5) Không được phép ghi đè |
| `C` | `R1: BẢNG VẬT TƯ... 05-11-2026 / R4: 6 / R5: Tên vật tư` | Hiện | `6.594` / `0` / `0` / `0` | Tên vật tư chuẩn trên Spare H2 | (4) Cột cố định, (5) Không được phép ghi đè |
| `D` | `R4: 7 / R5: Đặc điểm kỹ thuật` | Hiện | `6.592` / `0` / `0` / `0` | Thông số kỹ thuật vật tư tại HTMV2 | (4) Cột cố định, (5) Không được phép ghi đè |
| `E` | `R4: 8 / R5: Nhà SX` | Hiện | `2.711` / `0` / `0` / `0` | Nhà sản xuất vật tư | (4) Cột cố định, (5) Không được phép ghi đè |
| `F` | `R4: 9 / R5: Tổng thiết bị sử dụng` | Hiện | `6.503` / `0` / `2` / `0` | Danh sách thiết bị sử dụng tổng hợp HTMV2 | (4) Cột cố định, (5) Không được phép ghi đè |
| `G` | `R4: 10 / R5: Thiết bị sử dụng các xưởng / R6: BS` | Hiện | `1.010` / `0` / `1` / `0` | Thiết bị xưởng BS tại HTMV2 | (4) Cột cố định, (5) Không được phép ghi đè |
| `H` | `R4: 11 / R6: PS` | Hiện | `1.807` / `0` / `1` / `0` | Thiết bị xưởng PS tại HTMV2 | (4) Cột cố định, (5) Không được phép ghi đè |
| `I` | `R4: 12 / R6: ASS` | Hiện | `1.217` / `0` / `0` / `0` | Thiết bị xưởng ASS tại HTMV2 | (4) Cột cố định, (5) Không được phép ghi đè |
| `J` | `R4: 13 / R6: QC` | Hiện | `545` / `0` / `0` / `0` | Thiết bị xưởng QC tại HTMV2 | (4) Cột cố định, (5) Không được phép ghi đè |
| `K` | `R4: 14 / R6: ME` | Hiện | `448` / `0` / `0` / `0` | Thiết bị xưởng ME tại HTMV2 | (4) Cột cố định, (5) Không được phép ghi đè |
| `L` | `R4: 15 / R5: Xưởng` | Hiện | `6.563` / `0` / `0` / `0` | Xưởng phụ trách tại HTMV2 | (4) Cột cố định, (5) Không được phép ghi đè |
| `M` | `R4: 36 / R5: Unit Đơn vị` | Hiện | `6.320` / `0` / `0` / `0` | Đơn vị tính vật tư | (4) Cột cố định, (5) Không được phép ghi đè |
| `N` | `R4: 16 / R5: Actual quantity used SL thực tế / R6: BS` | Hiện | `1.138` / `0` / `0` / `0` | SL thực tế trên thiết bị xưởng BS | (4) Cột cố định, (5) Không được phép ghi đè |
| `O` | `R4: 17 / R6: PS` | Hiện | `2.275` / `2` (`2` \| `0`) / `0` / `0` | SL thực tế trên thiết bị xưởng PS (`O3161=4+32`, `O6049=33+100`) | (3) Công thức nội bộ, (4) Cố định, (5) Không ghi đè |
| `P` | `R4: 18 / R6: ASS` | Hiện | `1.290` / `0` / `0` / `0` | SL thực tế trên thiết bị xưởng ASS | (4) Cột cố định, (5) Không được phép ghi đè |
| `Q` | `R4: 19 / R6: QC` | Hiện | `597` / `0` / `0` / `0` | SL thực tế trên thiết bị xưởng QC | (4) Cột cố định, (5) Không được phép ghi đè |
| `R` | `R4: 20 / R6: ME` | Hiện | `775` / `0` / `0` / `0` | SL thực tế trên thiết bị xưởng ME | (4) Cột cố định, (5) Không được phép ghi đè |
| `S` | `R4: 21 / R6: Tổng` | Hiện | `6.436` / `6.325` (`6.325` \| `0`) / `0` / `0` | Tổng SL thực tế trên TB (`=SUM(N7:R7)`) | (3) Công thức nội bộ, (5) Không được phép ghi đè |
| `T` | `R4: 25 / R5: Sử dụng SC / R6: 2025` | Hiện | `6.319` / `0` / `0` / `0` | Số lượng sử dụng sửa chữa năm 2025 | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `U` | `R6: 2026` | Hiện | `1` / `0` / `0` / `0` | Tiêu đề năm 2026 (chưa có dữ liệu) | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `V` | `R4: 26 / R5: Chi phí (Đơn giá)` | Hiện | `4.499` / `0` / `823` / `0` | Đơn giá vật tư | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `W` | `R4: 27 / R5: Thành tiền` | Hiện | `4.391` / `0` / `823` / `0` | Thành tiền | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `X` | `R1..R3: Mã số/Ban hành / R4: 28 / R5: Thời gian đáp ứng (ngày)` | Hiện | `5.344` / `0` / `796` / **`4`** | Thời gian đáp ứng ngày (`X2406=-40`, `X2408=-50`, `X2409=-20`, `X4647=-1`) | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `Y` | `R4: 29 / R5: Mức độ ưu tiên của VT` | Hiện | `6.210` / `11` (`0` \| `11`) / `29` / `0` | Mức độ ưu tiên (`11` CT `VLOOKUP [3]T4L2 - H2`, `29` `#N/A`) | (3) Công thức (`[3]`) / (4) Cố định, (5) Không ghi đè |
| `Z` | `R4: 32 / R5: Min` | Hiện | **`186`** / `0` / `0` / `0` | **Ngưỡng `MIN` cố định của HTMV2** (`184` ô DL `R7..6597`, `144` ô `>0`) | (4) **Cột cố định**, (5) **Không được phép ghi đè** |
| `AA` | `R4: 33 / R5: Max` | Hiện | **`184`** / `0` / `0` / `0` | **Ngưỡng `MAX` cố định của HTMV2** (`182` ô DL `R7..6597`) | (4) **Cột cố định**, (5) **Không được phép ghi đè** |
| `AB` | `R4: 34 / R5: Tồn kho / R6: H1` *(nhãn R6 ngược)* | Hiện | `6.594` / `6.591` (`0` \| `6.591`) / `0` / `0` | **`TỒN KHO H2` THỰC TẾ** (`VLOOKUP [1]HTMV2`, `2.338` >0, khớp `THEKHO!F` `96,68%`) | (1) **Được phép cập nhật** *(sau Admin duyệt)* + (3) ExtLink `[1]` |
| `AC` | `R4: 35 / R6: H2` *(nhãn R6 ngược)* | Hiện | `6.593` / `6.591` (`0` \| `6.591`) / `0` / `0` | **`TỒN KHO H1 (tham khảo chéo)`** (`VLOOKUP [2]HTMV1`, `792` >0, khớp `THEKHO!E` `96,59%`) | (2) **Chỉ tham khảo**, (3) ExtLink `[2]`, (5) **Không ghi đè** |
| `AD` | `R4: 44 / R5: Note Ghi chú` | Hiện | `645` / `0` / `0` / `0` | Ghi chú nghiệp vụ HTMV2 | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `AE` | `R4: 47 / R5: Auto min max duyệt chạy` | Hiện | `201` / `0` / `0` / `0` | Cờ/thông số duyệt Auto Min/Max | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `AF` | `R1: số âm nhỏ hơn min... / R4: 49 / R5: Tồn < min` | Hiện | `3` / `0` / `0` / `0` | Cột kiểm tra `Tồn < min` (chưa có dữ liệu dòng) | (2) Chỉ tham khảo / Đầu ra kiểm tra báo cáo |
| `AG` | `R3: trích xuất ĐH / R4: 51 / R5: SL cần đặt` | Hiện | `3` / `0` / `0` / `0` | Cột form đỏ 1/5: SL cần đặt `=MAX(0, MIN - Tồn mới)` | (1) Đầu ra báo cáo đặt hàng *(theo quy trình duyệt)* |
| `AH` | `R4: 52 / R5: Mục đích sử dụng` | Hiện | `3` / `0` / `0` / `0` | Cột form đỏ 2/5: Mục đích sử dụng | (1) Đầu ra báo cáo đặt hàng |
| `AI` | `R4: 53 / R5: Người đặt` | Hiện | `2` / `0` / `0` / `0` | Cột form đỏ 3/5: Người đặt hàng | (1) Đầu ra báo cáo đặt hàng |
| `AJ` | `R4: 54 / R5: Xưởng` | Hiện | `2` / `0` / `0` / `0` | Cột form đỏ 4/5: Xưởng *(Lưu ý: thiếu cột thứ 5 `Thông tin cần sửa` so với H1)* | (1) Đầu ra báo cáo đặt hàng *(bổ sung cột 5 khi xuất)* |

### 2.3. `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` – Sheet 1 `Mã vật tư` (`4` cột `A–D`, `24.782` dòng ẩn do AutoFilter)

| Cột | Tiêu đề gốc (`R1–R4`) | Ẩn/Hiện | Ô DL / CT / Lỗi / Âm | Ý nghĩa nghiệp vụ & Bằng chứng XML | Phân loại (5 nhóm) |
|---|---|---|---|---|---|
| `A` | `R1: Công ty... / R4: STT` | Hiện | `23.756` / `0` / `0` / `0` | STT danh mục vật tư tổng hợp | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `B` | `R4: Mã vật tư / Item No ` | Hiện | `24.785` / `0` / `0` / `0` | Danh mục khóa mã tổng (`23` mã trùng; `23.815` text số `0` đầu) | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `C` | `R1: MÃ VẬT TƯ / R4: Tên vật tư / Item ` | Hiện | `24.786` / `0` / **`3`** (`#N/A`) / `0` | Danh mục tên vật tư dùng để Sheet 2 `VLOOKUP` | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `D` | `R4: ĐVT / Unit` | Hiện | `24.781` / `0` / **`4`** (`#N/A`) / `0` | Danh mục đơn vị tính dùng để Sheet 2 `VLOOKUP` | (2) Chỉ tham khảo, (5) Không được phép ghi đè |

### 2.4. `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` – Sheet 2 `Tồn kho tháng 11` (`34` cột `A–AI`, `0` dòng ẩn)

| Cột | Tiêu đề gốc (`R1–R4`) | Ẩn/Hiện | Ô DL / CT (Nội bộ \| Ext) / Lỗi / Âm | Ý nghĩa nghiệp vụ & Bằng chứng XML | Phân loại (5 nhóm) |
|---|---|---|---|---|---|
| `A` | `R1: CÔNG TY... / R2: STT` | Hiện | `12.338` / `0` / `0` / `0` | STT dòng trong Thẻ kho tổng (`R5..R12340`) | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `B` | `R2: Mã VT` | Hiện | `12.337` / `0` / `0` / `0` | **Khóa tra cứu nguồn** (`12.336` dòng DL, `2` mã trùng sau trim) | (2) Nguồn tra cứu cố định, (5) Không được phép ghi đè |
| `C` | `R1: THẺ KHO... THÁNG 11-2026 / R2: Tên vật tư` | Hiện | `12.338` / `10.920` (`10.920` \| `0`) / `0` / `0` | Tên vật tư (`VLOOKUP` sang Sheet 1 `'Mã vật tư'`) | (2) Chỉ tham khảo cảnh báo, (3) CT nội bộ, (5) Không ghi đè |
| `D` | `R2: ĐVT` | Hiện | `12.337` / `10.921` (`10.921` \| `0`) / `0` / `0` | Đơn vị tính (`VLOOKUP` sang Sheet 1 `'Mã vật tư'`) | (2) Chỉ tham khảo cảnh báo, (3) CT nội bộ, (5) Không ghi đè |
| `E` | `R2: H1 / R4: 83190.394` | Hiện | `12.338` / `12.337` (`12.337` \| `0`) / `0` / **`1`** | **`TỒN KHO H1` NGUỒN** (`=SUM(G{R}:J{R})`; `E8364=-1`; `R4` thiếu 18 dòng) | (2) **Nguồn tồn kho H1**, (3) CT nội bộ, (5) Không ghi đè |
| `F` | `R2: H2 / R4: 46548.27` | Hiện | `12.338` / `12.337` (`12.337` \| `0`) / `0` / `0` | **`TỒN KHO H2` NGUỒN** (`=SUM(L{R}:R{R})`; `R4` thiếu 18 dòng) | (2) **Nguồn tồn kho H2**, (3) CT nội bộ, (5) Không ghi đè |
| `G` | `R2: TỒN CÁC KHO H1 / R3: Kho CĐ / R4: 32222.384` | Hiện | `12.339` / `12.337` (`1` \| `12.336`) / `0` / `0` | Tồn kho con H1: Kho CĐ (`IFERROR(VLOOKUP [1], "0")`) | (2) Nguồn chi tiết H1, (3) CT ExtLink `[1]`, (5) Không ghi đè |
| `H` | `R3: Kho BS / R4: 2632.4` | Hiện | `12.338` / `12.337` (`1` \| `12.336`) / `0` / `0` | Tồn kho con H1: Kho BS (`VLOOKUP [1]`) | (2) Nguồn chi tiết H1, (3) CT ExtLink `[1]`, (5) Không ghi đè |
| `I` | `R3: Kho E9 / R4: 12036.33` | Hiện | `12.338` / `12.337` (`1` \| `12.336`) / `0` / **`1`** | Tồn kho con H1: Kho E9 (`VLOOKUP [1]`; `I8364=-1`) | (2) Nguồn chi tiết H1, (3) CT ExtLink `[1]`, (5) Không ghi đè |
| `J` | `R3: Kho mới / R4: 36299.28` | Hiện | `12.338` / `12.337` (`1` \| `12.336`) / `0` / `0` | Tồn kho con H1: Kho mới (`VLOOKUP [1]`) | (2) Nguồn chi tiết H1, (3) CT ExtLink `[1]`, (5) Không ghi đè |
| `K` | `R4: 17` *(không tiêu đề R2/R3)* | Hiện | `1.018` / `1.016` (`1.016` \| `0`) / `0` / `0` | Cột trung gian chen giữa H1 & H2 (`=C{R}`, `K4=SUM(K5:K12322)`) | (2) Bỏ qua khi cộng tồn, (3) CT nội bộ, (5) Không ghi đè |
| `L` | `R2: TỒN CÁC KHO H2 / R3: ASS / R4: 3787` | Hiện | `12.339` / `12.337` (`1` \| `12.336`) / `0` / `0` | Tồn kho con H2: ASS (`IFERROR(VLOOKUP [2], "0")`) | (2) Nguồn chi tiết H2, (3) CT ExtLink `[2]`, (5) Không ghi đè |
| `M` | `R3: BS / R4: 2434` | Hiện | `12.338` / `12.337` (`1` \| `12.336`) / `0` / `0` | Tồn kho con H2: BS (`VLOOKUP [2]`) | (2) Nguồn chi tiết H2, (3) CT ExtLink `[2]`, (5) Không ghi đè |
| `N` | `R3: PS / R4: 4351` | Hiện | `12.338` / `12.337` (`1` \| `12.336`) / `0` / `0` | Tồn kho con H2: PS (`VLOOKUP [2]`) | (2) Nguồn chi tiết H2, (3) CT ExtLink `[2]`, (5) Không ghi đè |
| `O` | `R3: Động lực / R4: 494` | Hiện | `12.338` / `12.337` (`1` \| `12.336`) / `0` / `0` | Tồn kho con H2: Động lực (`VLOOKUP [2]`) | (2) Nguồn chi tiết H2, (3) CT ExtLink `[2]`, (5) Không ghi đè |
| `P` | `R3: Hạ tầng / R4: 7` | Hiện | `12.338` / `12.337` (`1` \| `12.336`) / `0` / `0` | Tồn kho con H2: Hạ tầng (`VLOOKUP [2]`) | (2) Nguồn chi tiết H2, (3) CT ExtLink `[2]`, (5) Không ghi đè |
| `Q` | `R3: Cũ / R4: 22961.27` | Hiện | `12.338` / `12.337` (`1` \| `12.336`) / `0` / `0` | Tồn kho con H2: Cũ (`VLOOKUP [2]`) | (2) Nguồn chi tiết H2, (3) CT ExtLink `[2]`, (5) Không ghi đè |
| `R` | `R3: Mới / R4: 12514` | Hiện | `12.338` / `12.337` (`1` \| `12.336`) / `0` / `0` | Tồn kho con H2: Mới (`VLOOKUP [2]`) | (2) Nguồn chi tiết H2, (3) CT ExtLink `[2]`, (5) Không ghi đè |
| `T` | `R2: NỘI DUNG H1 / R3: Vị trí` | Hiện | `12.320` / `2` (`0` \| `2`) / `0` / `0` | Vị trí lưu kho H1 (`6.683` ô `" "`; `100` ô chứa `"ES"`) | (2) Tham khảo thông tin H1, (5) Không ghi đè |
| `U` | `R3: Mục đích` | Hiện | `5.637` / `2` (`0` \| `2`) / `0` / `0` | Mục đích sử dụng H1 (nguồn tham khảo báo cáo đặt hàng H1) | (2) Nguồn tham khảo báo cáo H1, (5) Không ghi đè |
| `V` | `R3: Người đặt` | Hiện | `12.319` / `2` (`0` \| `2`) / `0` / `0` | Người đặt H1 (nguồn tham khảo báo cáo đặt hàng H1) | (2) Nguồn tham khảo báo cáo H1, (5) Không ghi đè |
| `W` | `R3: Nhóm` | Hiện | `12.319` / `2` (`0` \| `2`) / `0` / `0` | Nhóm/Xưởng H1 (`663` ô chứa `"ES"`) | (2) Nguồn tham khảo báo cáo H1, (5) Không ghi đè |
| `X` | `R3: PHÂN LOẠI` | Hiện | `12.319` / `2` (`0` \| `2`) / `0` / `0` | Phân loại vật tư H1 | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `Y` | `R3: Thời gian nhập` | Hiện | `12.319` / `2` (`0` \| `2`) / `0` / `0` | Thời gian nhập H1 (`6.684` ô `" "`, `1.349` số `0` cứng) | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `Z` | `R2: NỘI DUNG H2 / R3: Vị trí` | Hiện | `12.338` / `2` (`0` \| `2`) / `0` / `0` | Vị trí lưu kho H2 (`8.144` ô `" "`, `2.998` text `0...`) | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `AA` | `R3: Mục đích` | Hiện | `12.337` / `2` (`0` \| `2`) / `0` / `0` | Mục đích sử dụng H2 (nguồn tham khảo báo cáo đặt hàng H2) | (2) Nguồn tham khảo báo cáo H2, (5) Không ghi đè |
| `AB` | `R3: Người đặt` | Hiện | `12.337` / `2` (`0` \| `2`) / `0` / `0` | Người đặt H2 (nguồn tham khảo báo cáo đặt hàng H2) | (2) Nguồn tham khảo báo cáo H2, (5) Không ghi đè |
| `AC` | `R3: Nhóm` | Hiện | `12.337` / `2` (`0` \| `2`) / `0` / `0` | Nhóm/Xưởng H2 (nguồn tham khảo báo cáo đặt hàng H2) | (2) Nguồn tham khảo báo cáo H2, (5) Không ghi đè |
| `AD` | `R3: MĐ` | Hiện | `12.337` / `2` (`0` \| `2`) / `0` / `0` | Mức độ / MĐ H2 | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `AE` | `R3: PHÂN LOẠI` | **Ẩn** | `1` / `0` / `0` / `0` | Tiêu đề cột ẩn (chưa có dữ liệu) | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `AF` | `R3: Thời gian nhập` | Hiện | `12.337` / `2` (`0` \| `2`) / `0` / `0` | Thời gian nhập H2 (`133` số `0` cứng) | (2) Chỉ tham khảo, (5) Không được phép ghi đè |
| `AG` | *(Không tiêu đề)* | Hiện | `1` / `1` (`0` \| `1`) / `0` / `0` | Ô kiểm tra tạm dòng `10090` (`VLOOKUP [3]Tổng!`) | (3) Công thức (`[3]`), (5) Bỏ qua & không ghi đè |
| `AH` | *(Không tiêu đề)* | Hiện | `1` / `1` (`1` \| `0`) / `0` / `0` | Ô kiểm tra tạm `AG10090=E10090` (`TRUE`) | (3) Công thức nội bộ, (5) Bỏ qua & không ghi đè |
| `AI` | *(Không tiêu đề)* | Hiện | `1` / `1` (`1` \| `0`) / `0` / `0` | Ô kiểm tra tạm `E10090-AG10090` (`0`) | (3) Công thức nội bộ, (5) Bỏ qua & không ghi đè |

*(Tổng xác minh đủ **`37 + 36 + 4 + 34 = 111` cột** có dữ liệu trên cả 3 Workbook.)*

---

## 3. BẢN ĐỒ LUỒNG DỮ LIỆU NGUỒN – ĐÍCH (8 TRƯỜNG BẮT BUỘC)

| Loại dữ liệu | Nguồn lấy dữ liệu | Cách tìm mã vật tư | Dòng thực tế trong từng workbook | Cột nguồn | Cột đích | Giá trị hiện tại → Sau dự kiến (ví dụ mã thật + địa chỉ ô) | Điều kiện cho phép cập nhật |
|---|---|---|---|---|---|---|---|
| **1. Tồn kho `H1 + ES` (`PENDING`)** | `THEKHO` (`Tồn kho tháng 11`) + *(nguồn `ES` chưa xác định)* | Chỉ mục độc lập theo `Mã VT` (`TEXT`, trim `\u00A0`/space, giữ `0` đầu) | `THEKHO` S2: `R5–R12340` \| `Spare H1`: `R6–R7817` | `THEKHO!Tồn kho tháng 11!E` *(chưa có cột `ES`)* | `Spare H1!Tổng!AC` (`TỒN KHO H1 + ES`) | Vd **`01-18-1220`**: `TK!E2660=1` → `H1!AC2287=2` → **Giữ `HOLD_ES_PENDING`** *(cảnh báo lệch `2` vs `1`, không tự ghi đè)* | **CHỜ** chốt nguồn/công thức `ES` (`PENDING`) + Admin phê duyệt (`4a`) + đơn dòng |
| **2. Tồn kho `H2`** | `THEKHO` (`Tồn kho tháng 11`) | Chỉ mục độc lập theo `Mã VT` (`TEXT`, trim `\u00A0`/space) | `THEKHO` S2: `R5–R12340` \| `Spare H2`: `R7–R6597` | `THEKHO!Tồn kho tháng 11!F` (`SUM(L:R)`) | `Spare H2!Tổng!AB` (`TỒN KHO H2`) | Vd **`01-01-2054`**: `TK!F1342=0` → `H2!AB932: 70 → 0` *(chờ Admin duyệt)*; Vd **`01-18-1520`**: `TK!F2619=3` → `H2!AB383: 3 → 3` | Mã khớp 1 dòng (`count=1`), `F >= 0`, không lỗi nguồn, và **Admin phê duyệt chính thức (`4a`)** |
| **3. Tồn kho chéo tham khảo (`4b`)** | Hiển thị từ `Spare H1!AD` / `Spare H2!AC` (Read-Only) | Tra cứu theo `Mã VT` tại từng kho | `Spare H1`: `R6–R7817` \| `Spare H2`: `R7–R6597` | `Spare H1!Tổng!AD` (`H2 ref`) / `Spare H2!Tổng!AC` (`H1 ref`) | **KHÔNG CÓ ĐÍCH GHI** *(Chỉ hiển thị UI Read-Only)* | Vd **`01-18-1520`**: `H1!AD2244=3` (giữ nguyên); `H2!AC383=8` (giữ nguyên, không cộng vào H2) | **CẤM tự động sửa/đồng bộ** (`DEC-21/4b`); không tính vào tồn quản lý hay `SL cần đặt` |
| **4. `MIN` / `MAX` cố định** | Dữ liệu cố định thiết lập sẵn trong `Spare H1`/`H2` | Theo từng dòng gốc của `Spare H1`/`H2` | `H1`: `R6–R7817` \| `H2`: `R7–R6597` | Nội bộ `Spare H1` (`AA`/`AB`), `Spare H2` (`Z`/`AA`) | **BẤT BIẾN – KHÔNG GHI ĐÈ** | Vd **`01-18-1520`**: `H1!AA2244=4, AB2244=10`; `H2!Z383=4, AA383=8` (giữ nguyên 100%) | **Cấm ghi đè khi đồng bộ**; chỉ Admin sửa qua luồng quản trị danh mục riêng + Audit 4 yếu tố |
| **5. Danh mục `Tên VT` / `ĐVT` / `Đặc điểm KT`** | Đối chiếu `Spare` vs `THEKHO` (`S1` & `S2`) | Theo `Mã VT` độc lập | `THEKHO` S1: `R5–24788`, S2: `R5–12340` \| `H1`: `R6–7817` \| `H2`: `R7–6597` | `THEKHO` S2 `C`, `D` (`S1 B, C, D`) | **KHÔNG TỰ SỬA** *(Chỉ xuất cảnh báo 6 yếu tố vào `Thông tin cần sửa`)* | Vd **`05-17-273`**: `H1!C3318="Aptomat 3 pha chân cài"` vs `TK!C125="...20A, EZ9F34320"` vs `S1!C24778="...hãng: Schneider"` → Cảnh báo sai khác | Chỉ **Admin** quyết định sửa danh mục (`4a`); luồng sync tuyệt đối không sửa `Tên VT`/`Mã VT` |
| **6. `SL cần đặt = MAX(0, MIN - Tồn mới)`** | Tính từ `MIN` cố định của `Spare` & Tồn kho mới của kho sở tại | Theo từng dòng đơn, tách độc lập H1 vs H2 | `H2`: `R7–R6597` *(H1 chờ `ES`)* | `H2!Z` (`MIN`) & `TK!F` (`Tồn mới H2`) | Báo cáo Excel xuất ra (`AG` / cột `SL cần đặt`) | Vd **`01-01-2054`**: `Z932=20, F1342=0 → SL = MAX(0, 20-0) = 20`; Vd **`01-18-1520`**: `Z383=4, F2619=3 → SL = 1` | Chỉ tính với mã đơn dòng, `MIN` hợp lệ (không trống), tồn `>= 0`, sau cập nhật đã Admin duyệt (`H1` chờ `ES`) |
| **7. `Mục đích / Người đặt / Xưởng / Thông tin cần sửa`** | `THEKHO` (`T:Y` cho H1; `Z:AF` cho H2) & `Spare` (`AH:AK` H1 / `AH:AJ` H2) | Theo `Mã VT` độc lập | `THEKHO` S2: `R5–12340` \| `H1`: `R6–7817` \| `H2`: `R7–6597` | `TK`: `U,V,W` (H1) / `AA,AB,AC` (H2); `Spare`: `AH,AI,AJ/N/L` | Báo cáo Excel 8 nhóm cột / 5 cột đỏ *(bổ sung `Thông tin cần sửa` cho H2)* | Vd **`05-17-273`**: `TK!AA125="Dự phòng các quạt..."`, `AB125="Thịnh"`, `AC125="PS"` → xuất sang báo cáo H2 | Chỉ xuất sau bước đối chiếu/cập nhật có kiểm soát; cảnh báo nếu trường nguồn là `" "` |
| **8. Mã vật tư mới bổ sung cuối file** | `THEKHO` (`Tồn kho tháng 11`) | Mã có trên `THEKHO` S2 nhưng `0` dòng trong `Spare H1`/`H2` | `THEKHO` S2: `R5–12340` | `THEKHO` S2 `B, C, D, E` (H1) / `F` (H2) | Đề xuất nối **cuối `Spare H1` (sau `R7817`)** / **cuối `Spare H2` (sau `R6597`)** | Vd **`05-17-003`**: `TK!B10, E10=1` → cuối `Spare H1`; **`01-18-3236`**: `TK!B17, F17=1` → cuối `Spare H2`; **`MIN/MAX = TRỐNG`** | **Manager gửi đề xuất → bắt buộc Admin duyệt (`DEC-21/4a`)**; cấm tự điền `MIN`/`MAX` |

---

## 4. BẢNG QUY TẮC XỬ LÝ ĐẦY ĐỦ 9 NHÓM NGOẠI LỆ (SỐ LIỆU THỰC TẾ 100%)

| # | Nhóm ngoại lệ | Số lượng thực tế đo từ 3 file | Ví dụ địa chỉ ô thật | Quy tắc xử lý Backend bắt buộc |
|---|---|---|---|---|
| **1** | **Mã không tồn tại ở 1 hoặc nhiều file** (`presence_group`) | Tổng `14.537` mã:<br>• `ALL_3_TK_H1_H2`: **`1.115`**<br>• `TK_AND_H1_ONLY`: **`4.028`**<br>• `TK_AND_H2_ONLY`: **`2.402`**<br>• `TK_ONLY`: **`4.789`**<br>• `H1_ONLY_NO_TK`: **`1.822`**<br>• `H1_AND_H2_NO_TK`: **`61`**<br>• `H2_ONLY_NO_TK`: **`320`** | • Có `TK`, thiếu `H1`: `TK!B10="05-17-003"` (`E10=1`)<br>• Có `TK`, thiếu `H2`: `TK!B17="01-18-3236"` (`F17=1`)<br>• Có `H1`, thiếu `TK`: `H1!B9="05-18-2457"` (`AC9=0`)<br>• Có `H2`, thiếu `TK`: `H2!B11="05-03-169"` (`AB11=0`) | Tách luồng cứng H1/H2: nếu mã có trên `THEKHO` (`E>0`/`F>0`) mà thiếu ở `Spare` → đề xuất bổ sung cuối file (`Manager` đề xuất → `Admin` duyệt); nếu có trên `Spare` mà thiếu ở `THEKHO` → giữ nguyên giá trị cũ, gắn cờ `UNMATCHED_H1`/`UNMATCHED_H2` cảnh báo. |
| **2** | **Mã trùng nhiều dòng** (`count >= 2`, loại trừ `"Mã mới..."`) | • **`THEKHO` S2:** **`2`** mã (`4` dòng)<br>• **`Spare H1`:** **`20`** mã (`40` dòng)<br>• **`Spare H2`:** **`40`** mã (`82` dòng)<br>• `THEKHO` S1 (trong tập hợp): **`24`** mã *(trong đó 23 cặp trùng gốc S1)* | • `TK S2`: **`01-18-2723`** (`R1254`, `R1255`), **`05-18-2654`** (`R6317`: `E=1,F=1` vs `R6323`: `E=0,F=0`)<br>• `H1`: `02-08-134` (`B1127`, `B1128`), `01-18-7103` (`B3002`, `B7538`)<br>• `H2`: `01-01-3252` (**`4` dòng**: `B5037, B5042, B5043, B5045`), `01-18-2689` (`B1202`, `B1204`) | **KHÔNG tự động gộp, KHÔNG tự chọn 1 dòng.** Lưu đầy đủ `List<RowNumber>`, gắn `MULTI_ROW_HOLD` đưa vào hàng đợi **Admin** xem xét giữ nguyên từng dòng (nhóm gần nhau) hoặc duyệt gộp. *(Xem danh sách đầy đủ 2 + 20 + 40 mã ngay dưới bảng này).* |
| **3** | **Mã có khoảng trắng đầu/cuối, NBSP (`\u00A0`) & xuống dòng (`\n`)** | • **`51`** mã mang cờ `WHITESPACE_OR_NBSP_DIFF`<br>• **`111`** dòng **`111` mã duy nhất** `Spare H1!Tổng!B` (`MULTILINE_RAW_CODE`) + **`1`** dòng `Spare H2!Tổng!B2589` (`UNASSIGNED`) chứa `\n` | • `02-08-134`: `H1!B1127="02-08-134"` vs `H1!B1128=" 02-08-134"`<br>• `01-18-2689`: `H2!B1202="01-18-2689"` vs `H2!B1204=" 01-18-2689"`<br>• `05-18-3397`: `H2!B484="05-18-3397"` vs `TK!B671="05-18-3397 "`<br>• `H1!B157`: `"Biến áp NOK-500/1250VA\nIn: 415V..."`<br>• `H2!B2589`: `"Mã mới - \n'01-ME-389"` | Bảo toàn **100% nguyên văn chuỗi XML gốc** trong `raw_codes_found` và `raw_code` (tuân thủ RFC 4180 bọc ngoặc kép `"..."`, **không** thay `\n` thành `' '`); dùng `normalized_code` làm khóa phụ tra cứu, gắn cờ `WHITESPACE_OR_NBSP_DIFF` (`51` mã) và `MULTILINE_RAW_CODE` (`111` mã H1) để Admin duyệt chuẩn hóa. *(Lưu ý: `BUG-P0-006` từng nêu `111` dòng / `93` mã, kiểm tra trực tiếp XML `Spare H1!Tổng!B` xác nhận toàn bộ `111` dòng chứa `\n` đều khác nhau hoàn toàn và ánh xạ `1–1` sang `111` mã duy nhất trong `FULL_ITEM_TRACE_INDEX.csv`.)* |
| **4** | **Mã có định dạng khác nhau** (`Text 0...` vs `Number`, chữ hoa/thường, hậu tố `- mã mới`, multiline `\n`) | • Mã có số `0` đầu: **`12.804`** / `14.537` (`88,08%`)<br>• Mã thuần số (`^\d+$`): **`71`** (`0` mã thuần số có `0` đầu)<br>• Trùng hoa/thường mã thật: **`0`**<br>• Biến thể `"Mã mới"` / hậu tố: **`766`** (H1) + **`2.650`** (H2)<br>• Multiline `\n`: **`111`** (H1) + **`1`** (H2 `B2589`) | • Thuần số: `H1!B2451="20"`, `H1!B2834="206"`, `TK_S1!B5="2563103750"`<br>• Số `0` đầu: `H1!B6="05-03-127"`, `H2!B7="01-01-2634"`<br>• Hậu tố/gõ nhầm: `H1!B2956="Mẫ mới - T11L1"`, `H2!B4158="01-07-662- mã mới"`, `H2!B4159="01-07-663 - mã mới"`, `H2!B2589="Mã mới - \n'01-ME-389"` | Ép kiểu đọc/lưu `TEXT` 100% cho cột `B` (chống mất số `0` đầu hoặc sinh `.0`); bảo toàn `\n` nguyên văn và tách toàn bộ biến thể `"Mã mới"`/`"Mẫ mới"`/`"- mã mới"` vào `UNASSIGNED_MAMOI_AND_BLANK_ROWS.csv` để không ghép nhầm làm mã chính thức. |
| **5** | **Mã mới cần bổ sung** | • Mới với H1 (`E > 0`): **`1.924`** mã<br>• Mới với H2 (`F > 0`): **`1.473`** mã | • Mới H1: `TK!B10="05-17-003"` (`E10=1, F10=0`)<br>• Mới H2: `TK!B17="01-18-3236"` (`E17=0, F17=1`)<br>• Mới cả 2: `TK!B153="05-17-366"` (`E153=2, F153=3`) | Đề xuất nối xuống cuối đúng workbook tương ứng (sau `H1!R7817` / sau `H2!R6597`), **`MIN/MAX` bắt buộc để TRỐNG**, `Manager` gửi đề xuất → chỉ `Admin` duyệt mới bổ sung chính thức (`4a`). |
| **6** | **Tồn kho `= 0` hoặc `< 0`** | • `THEKHO` S2 `< 0`: **`1` mã (`2` ô âm)**<br>• `Spare H1!AG` (`AB-AF` đặt hàng): **`343` ô âm** *(không phải tồn kho)*<br>• `Spare H2!X` (Thời gian đáp ứng): **`4` ô âm** *(không phải tồn kho)* | • **Tồn âm duy nhất (`THEKHO` S2):** **`01-18-4255`** tại `THEKHO!Tồn kho tháng 11!B8364` → **`I8364 = -1`** (`Kho E9`) kéo theo **`E8364 = -1`** (`H1 = SUM(G8364:J8364)`), trong khi `H1!AC6678 = 0`<br>• `AG` âm H1: `AG2977=-2`, `AG4140=-0.5`, `AG5713=-1400`, `AG6615=-148.94`<br>• `X` âm H2: `X2406=-40`, `X2408=-50`, `X2409=-20`, `X4647=-1` | Tồn `= 0` là hợp lệ nếu không phải `"0"` từ `IFERROR` lỗi link (`REQ-EXL-PEND-09`). Với **tồn `< 0` (`E8364=-1`)**: gắn `NEGATIVE_STOCK_HOLD`, **chặn tuyệt đối** cập nhật & tính `SL cần đặt`, xuất cảnh báo khẩn cho Admin/Thủ kho kiểm kê lại `Kho E9`. |
| **7** | **Công thức lỗi & Dải VLOOKUP / SUM / AutoFilter thiếu** | • `H1`: **`5.416`** lỗi CT (`X:16`, `AF:2.700`, `AG:2.700`) + **`2.513`** lỗi tĩnh<br>• `H2`: **`1`** lỗi CT (`Y3794`) + **`2.474`** lỗi tĩnh; VLOOKUP giới hạn `4184`/`5522`<br>• `THEKHO` S1: **`7`** lỗi `#N/A`; S2: **`18`** dòng ngoài `SUM R4`, **`52`** dòng ngoài `AutoFilter` | • `H1!AF2975=#N/A`, `H1!AG2975=#N/A`<br>• `H2!AB298=0, AC298=0` (`01-08-600`) dù `TK!E431=100, F431=200`<br>• `TK!E4:R4 = SUM(5:12322)` bỏ sót `12323..12340`; `AutoFilter A3:AS12288` | Đọc trực tiếp từng dòng `<row>` trong XML (`R5..R12340`), bỏ qua `R4` & `AutoFilter`, bỏ phụ thuộc `10 External Links`, gắn cờ `ERROR_SOURCE` cho `#N/A`/`#REF!`/`#VALUE!`, không ép lỗi về `0`. |
| **8** | **Chênh lệch ngày cập nhật** (`05-11` vs `16-11` vs `25-11`) | Tách bạch 3 góc đếm trên OpenXML:<br>• **(a) Cặp đơn dòng (`TK==1 && Target==1`):** `47` (`H1!AC!=E`) / `16` (`H1!AD!=F`) / `101` (`H2!AB!=F`) / `110` (`H2!AC!=E`) *(đơn dòng toàn cục 3 file thì `H1!AC!=E = 46` do `01-05-038` trùng H2)*<br>• **(b) Toàn bộ dòng khớp (`all matched rows`, gồm mã trùng `>= 2` dòng):** **`48`** / **`16`** / **`118`** / **`121`** *(theo dòng Spare có `TK` đơn/dòng khớp; nếu tính mọi dòng Spare lệch `>= 1` dòng `TK` gồm `05-18-2654` là `49/17/119/122`)*<br>• **(c) Mã duy nhất có `>= 1` tổ hợp `(TK row, Spare row)` lệch (khớp 100% `FULL_ITEM_TRACE_INDEX.csv`):** **`49`** (`H1_AC_NEQ_TK_E`) / **`17`** (`H1_AD_NEQ_TK_F`) / **`112`** (`H2_AB_NEQ_TK_F`) / **`117`** (`H2_AC_NEQ_TK_E`) | • Đơn dòng: `01-01-2054` (`H2!AB932=70` vs `TK!F1342=0`); `01-18-2493` (`H1!AC1490=2`, `H2!AC3415=2` vs `TK!E6080=0`)<br>• Mã trùng Spare: `02-08-134` (`H1!AC1128=0 != TK!E4861=6`), `01-18-2689` (`H2!AB1204=0 != TK!F1938=2`, `AC1204=0 != TK!E1938=1`), `05-18-4170` (`H2!AB3549=0 != TK!F6480=1`), `01-10-224` (`H2!AB5374=0 != TK!F10837=10`), `01-18-1775` (`H2!AC2024/2025=72 != TK!E3487=67`)<br>• Mã trùng `THEKHO` 2 dòng lệch giá trị: **`05-18-2654`** (`TK!R6317: E=1,F=1` vs `TK!R6323: E=0,F=0`, trong khi `H1!R3878: AC=1,AD=1`, `H2!R3509: AB=1,AC=1`) | Sinh phiếu cảnh báo sai khác đủ **6 yếu tố** (giá trị cũ vs mới từ `THEKHO` mới hơn) để **Admin duyệt (`4a`)**, tuyệt đối không tự ghi đè. Với mã trùng `MULTI_ROW` có `>= 1` tổ hợp `(TK, Spare)` lệch: gắn đầy đủ cờ `*_NEQ_*` trong `exception_flags`, đồng thời **giữ nguyên `MULTI_ROW_HOLD`** ở cột hành động & `h2_order_qty_calc` (không tự chọn 1 dòng đại diện). |
| **9** | **Thành phần `ES` chưa xác minh (`H1!AC = H1 + ES`)** | **`8.950`** mã mang cờ `ES_PENDING` (gồm `560` dòng H1 có `T>0`/`N~ES`/`L`, trong đó `348` khớp TK: `345` `AC==E`, `2` `AC>E`, `1` `AC<E`) | • `H1!R7577 ("05-18-830-2Z")`: `N="PS, ASS, ES", T=30, AC=11` vs `TK!E11802=9`<br>• `H1!R2778 ("02-18-338")`: `N="ME, ES", T=2, AC=0` vs `TK!E10905=4` | **GIỮ NGUYÊN `PENDING` (`HOLD_ES_PENDING`).** Cấm tự suy luận công thức `H1 + ES` hoặc tự lấy `THEKHO!E` ghi đè `Spare H1!AC` cho đến khi Owner/HTMV1 xác nhận nguồn số liệu `ES`. |

### Danh sách đầy đủ các mã trùng nhiều dòng trong Nhóm ngoại lệ #2 (`0` mã bị lược bớt)
- **`THEKHO` Sheet 2 (`2` mã, `4` dòng):** `01-18-2723` (`R1254, R1255`), `05-18-2654` (`R6317, R6323`).
- **`Spare H1.xlsx` (`20` mã, `40` dòng):** `01-01-198` (`R4573, R7610`), `01-07-114` (`R6186, R6199`), `01-08-666` (`R6589, R6590`), `01-08-674` (`R5863, R5864`), `01-17-504` (`R6725, R6727`), `01-18-1642` (`R4279, R6973`), `01-18-453` (`R4517, R6948`), `01-18-4676` (`R7392, R7432`), `01-18-5012` (`R6162, R6165`), `01-18-5152` (`R6351, R6352`), `01-18-6181` (`R3518, R7265`), `01-18-7103` (`R3002, R7538`), `01-18-7224` (`R7401, R7403`), `01-ASS05-CĐ` (`R1339, R1348`), `02-08-134` (`R1127, R1128`), `05-17-023` (`R1193, R2831`), `05-18-1625` (`R919, R5599`), `05-18-2629` (`R1722, R6332`), `05-18-4134` (`R5166, R5195`), `05-18-896` (`R7525, R7526`).
- **`Spare H2.xlsx` (`40` mã, `82` dòng):** `01-01-3252` (`R5037, R5042, R5043, R5045`), `01-05-038` (`R4052, R6500`), `01-07-012` (`R2038, R6496`), `01-07-097` (`R6435, R6495`), `01-07-562` (`R2138, R6457`), `01-07-764` (`R2230, R6475`), `01-07-932` (`R1711, R4998`), `01-07-947` (`R3968, R3974`), `01-07-993` (`R3115, R3122`), `01-08-247` (`R2351, R6469`), `01-08-332` (`R2325, R6467`), `01-08-339` (`R2317, R6466`), `01-08-340` (`R2366, R6470`), `01-08-350` (`R2329, R6468`), `01-08-380` (`R2063, R2378`), `01-08-680` (`R2467, R6476`), `01-10-210` (`R3871, R6502`), `01-10-211` (`R3872, R6503`), `01-10-224` (`R5369, R5374`), `01-18-104` (`R4752, R6498`), `01-18-1775` (`R2024, R2025`), `01-18-2451` (`R5865, R6463`), `01-18-2689` (`R1202, R1204`), `01-18-2723` (`R816, R883`), `01-18-3075` (`R3683, R6492`), `01-18-365` (`R5794, R6501`), `01-18-3751` (`R5924, R5954`), `01-18-3934` (`R3928, R6491`), `01-18-4372` (`R5410, R6471`), `01-18-4728` (`R5816, R6483`), `01-18-643` (`R4656, R6461`), `01-18-7113` (`R542, R4922`), `05-07-277` (`R2086, R6477`), `05-16-017` (`R5479, R5718`), `05-18-1105` (`R6428, R6431`), `05-18-1334` (`R5114, R6488`), `05-18-137-SKF` (`R6407, R6480`), `05-18-3244` (`R3906, R6462`), `05-18-3670` (`R3680, R6493`), `05-18-4170` (`R3548, R3549`).

---

## 5. NHẬT KÝ VÁ LỖI QC VÒNG 1 (`P0-ROWTRACE-FULL-BE-FIX1`: `BUG-P0-005` & `BUG-P0-006`)

| Hạng mục / Cờ kiểm tra | Trước vá (Vòng 1) | Sau vá (`FIX1`) | Bằng chứng đối soát OpenXML |
|---|---:|---:|---|
| `H1_AC_NEQ_TK_E` (`FULL_ITEM_TRACE_INDEX.csv`) | `47` | **`49`** | Cộng thêm `02-08-134` (`MULTI_ROW_H1`) và `05-18-2654` (`MULTI_ROW_TK_S2`); giữ nguyên `MULTI_ROW_HOLD` |
| `H1_AD_NEQ_TK_F` (`FULL_ITEM_TRACE_INDEX.csv`) | `16` | **`17`** | Cộng thêm `05-18-2654` (`TK!F6323=0 != H1!AD3878=1`) |
| `H2_AB_NEQ_TK_F` (`FULL_ITEM_TRACE_INDEX.csv`) | `101` | **`112`** | Cộng thêm `10` mã `MULTI_ROW_H2` (gồm `01-18-2689`, `05-18-4170`, `01-10-224`...) + `05-18-2654` |
| `H2_AC_NEQ_TK_E` (`FULL_ITEM_TRACE_INDEX.csv`) | `110` | **`117`** | Cộng thêm `6` mã `MULTI_ROW_H2` (gồm `01-18-2689`, `01-18-1775`...) + `05-18-2654` |
| `MULTILINE_RAW_CODE` & `\n` trong `raw_codes_found` | `0` (`111` dòng bị đổi thành `' '`) | **`111`** (`0` dòng biến đổi) | Khôi phục nguyên văn `\n` chuẩn RFC 4180 cho toàn bộ `111/111` dòng `Spare H1!Tổng!B` (`111` mã duy nhất) |
| `raw_code` chứa `\n` trong `UNASSIGNED_MAMOI_AND_BLANK_ROWS.csv` | `0` (`B2589` bị đổi thành `' '`) | **`1`** (`0` dòng biến đổi) | Khôi phục nguyên văn `Spare H2!Tổng!B2589 = "Mã mới - \n'01-ME-389"` |
| Tổng dòng `FULL_ITEM_TRACE_INDEX` / `UNASSIGNED` / bảng `111` cột | `14.537` / `3.417` / `111` | **`14.537` / `3.417` / `111`** | `0` dòng rơi, `0` sai lệch bảng `111` cột, `SHA-256` 3 Excel gốc giữ nguyên 100% |
