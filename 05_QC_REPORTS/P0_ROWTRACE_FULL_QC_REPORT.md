# BÁO CÁO KIỂM ĐỊNH ĐỘC LẬP `P0-ROWTRACE-FULL-QC` (VÒNG 1)

- **Người ghi hồ sơ:** `BOSS – WMS` (theo cơ chế Mode A `DEC-20` – `TESTER – WMS` Read-Only tuyệt đối, `0` file sửa/tạo/xóa)
- **Đơn vị kiểm định độc lập:** `TESTER – WMS` (`a120b2aa-b2f3-47e7-ad37-b4497b437a20`)
- **Task ID:** `P0-ROWTRACE-FULL-QC` (Vòng 1 – đối chiếu trực tiếp 3 Workbook gốc bằng OpenXML)
- **Thời điểm tiếp nhận:** `2026-11-26T10:13:53+07:00` (`2026-11-26T03:13:53Z`)
- **Hậu kiểm Mode A của BOSS:** `PASS` (`git status --ignored -s`, `git diff --stat`, `Get-FileHash SHA256` xác nhận `0` file bị Tester thay đổi, `3/3` Workbook gốc giữ nguyên `SHA-256`)

---

## VÒNG 1 – NGUYÊN VĂN BÁO CÁO TỪ `TESTER – WMS` (`FAILED` – 2 LỖI CẦN VÁ)

- **Kết luận QC (Vòng 1):** **`FAILED`** *(Không cấp `PASS` theo quy tắc kiểm định nghiêm ngặt: dù bảo toàn dòng `100%` & kiểm tra `111/111` cột khớp `0` sai lệch, phát hiện **`2` lỗi thực tế (`BUG-P0-005`, `BUG-P0-006`)** về thiếu gắn cờ/số liệu lệch tồn kho nhóm mã trùng và biến đổi ký tự xuống dòng `\n` trong cột `raw_code` của 2 CSV).*
- **Danh sách file đã sửa:** Không có – Read-Only (Mode A) (`0` file sửa/tạo/xóa; toàn bộ script chạy trực tiếp trên RAM từ OpenXML `ZipFile.OpenRead` + `XmlReader`).

### 1. Toàn vẹn 3 Workbook gốc (`SHA-256` trước == sau)

| Workbook | SHA-256 trước & sau kiểm định | Kết luận |
| :--- | :--- | :--- |
| `Spare H1.xlsx` | `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922` | NGUYÊN VẸN (`100%`) |
| `Spare H2.xlsx` | `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` | NGUYÊN VẸN (`100%`) |
| `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` | `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` | NGUYÊN VẸN (`100%`) |

### 2. Kết quả kiểm định theo 5 Hạng mục bắt buộc

#### Hạng mục 1 – Bảo toàn 100% dòng & toàn vẹn 2 file CSV (`FULL_ITEM_TRACE_INDEX.csv` & `UNASSIGNED_MAMOI_AND_BLANK_ROWS.csv`)
- **Đối khớp tổng số dòng (XML vs CSV):** **`PASS (100%)`**
  - `Spare H1!Tổng` (`R6–R7817`): `7.812` dòng = `766` unassigned (`765` `"Mã mới..."` + `1` `"Mẫ mới - T11L1"` tại `B2956`) + `7.026` mã duy nhất + `20` dòng trùng phụ (`20` mã × `2` = `40` dòng).
  - `Spare H2!Tổng` (`R7–R6597`): `6.591` dòng = `2.651` unassigned (`2.650` `"Mã mới..."` + `1` dòng trống `B141`) + `3.898` mã duy nhất + `42` dòng trùng phụ (`39` × `2` + `01-01-3252` × `4` = `82` dòng).
  - `THEKHO!Tồn kho tháng 11` (`R5–R12340`): `12.336` dòng = `0` unassigned + `12.334` mã duy nhất + `2` dòng trùng phụ sau trim (`01-18-2723`, `05-18-2654`).
  - Tổng hợp CSV: `FULL_ITEM_TRACE_INDEX.csv` = **`14.537`** mã duy nhất (`0` trùng khóa, `0` rơi dòng, bảo toàn `0` ở đầu trên `12.804` mã); `UNASSIGNED_MAMOI_AND_BLANK_ROWS.csv` = **`3.417`** dòng (`766` H1 + `2.651` H2, `setEqual=True`).
- **Kiểm chứng mã trùng nhiều dòng & đối chiếu từng ô (`>= 35` mã thực tế):** **`PASS (địa chỉ ô & giá trị)` / `FAILED ở raw_codes_found (\n)`**
  - Tất cả `2` mã `THEKHO S2`, `20` mã `Spare H1`, `40` mã `Spare H2` (kể cả `01-01-3252` 4 dòng `B5037; B5042; B5043; B5045`) đều liệt kê đầy đủ `List<CellAddress>`, không tự chọn 1 dòng đại diện, gắn đúng `MULTI_ROW_HOLD` ở cột action/order. *(Lưu ý: `22` mã chỉ trùng ở `THEKHO S1 (Mã vật tư)` — gồm `05-17-273` — vẫn có `multi_row_flag=TK_S1(2)` mang tính thông tin và vẫn tính bình thường khi `count<=1` ở S2/H1/H2.)*
  - Đối chiếu trực tiếp từng ô `35/35` mã đại diện có mặt trong chỉ mục 3 bảng (`05-17-273`, `01-18-4255`, `01-01-3252`, `01-18-2723`, `05-18-2654`, `05-17-720`, `05-18-3245`, `01-01-2054`, `01-03-077`, `01-03-094`, `01-05-065`, `01-05-283`, `01-18-1520`, `01-18-1220`, `05-18-1625`, `02-08-134`, `01-18-2689`, `05-18-4170`, `01-07-662`, `01-07-663`, `01-08-600`, `05-18-830-2Z`, `02-18-338`, `01-18-2493`, `05-18-3397`, `20`, `206`, `01-ASS05-CĐ`, `05-17-003`, `01-18-3236`, `05-18-2457`, `05-03-169`, `05-17-366`, `01-01-003`, `01-01-011`) + `H1!B2956` + `H2!B141` (`2563103750` chỉ nằm ở `THEKHO S1` nên không thuộc `14.537`): **0 sai lệch địa chỉ/giá trị tồn** (`refBad = 0`, `stockValBad = 0`, `orderBad = 0`), **TRỪ lỗi làm phẳng `\n` thành `' '` ở `raw_codes_found`/`raw_code` (`111` ô H1 + `1` ô H2 `B2589`) -> Lập `BUG-P0-006`**.

#### Hạng mục 2 – Kiểm chứng độc lập TOÀN BỘ 111 cột (Mục 2 của `P0_ROWTRACE_FULL_ANALYSIS_BE.md`)
- **Kết quả đối chiếu tự động 111/111 cột (sau khi xử lý đầy đủ Shared Formulas OpenXML `<f t="shared" si="..."/>`):** **`PASS (111/111 cột, 0 sai lệch)`**
  - Checked: `37` cột `Spare H1!Tổng` + `36` cột `Spare H2!Tổng` + `4` cột `THEKHO!Mã vật tư` + `34` cột `THEKHO!Tồn kho tháng 11` = **`111` cột** (`diffs = 0` trên toàn bộ `Ẩn/Hiện`, `Ô DL`, `CT Nội bộ | Ext`, `Lỗi`, `Âm`).
  - Xác minh đặc biệt các cột nhạy cảm:
    - `Spare H1`: `AA` (`7.579` ô), `AB` (`7.580` ô, `1` lỗi), `AC` (`7.744` ô, `0` CT, `TỒN KHO H1 + ES`, giữ `ES = PENDING`, nhóm `(1)` có điều kiện), `AD` (`7.741` ô, tham khảo `H2`, nhóm `(2)+(5)`), `AF` (`4.645` ô, `4.643` ExtCT, `2.700` lỗi), `AG` (`4.664` ô, `4.643` CT, `2.700` lỗi, `343` âm), `AH:AK` (`3/2/2/1` ô).
    - `Spare H2`: `E` (`2.711`), `X` (`5.344`, `796` lỗi, `4` âm), `Z` (`186`), `AA` (`184`), `AB` (`6.594`, `6.591` ExtCT, **`TỒN KHO H2`** dù nhãn R6 ghi `'H1'`), `AC` (`6.593`, `6.591` ExtCT, **`TỒN KHO H1 tham khảo`** dù nhãn R6 ghi `'H2'`), `AD:AJ` (`645/201/3/3/3/2/2`).
    - `THEKHO S1` (`Mã vật tư`): `A:D` (`23.756 / 24.785 / 24.786 [3 #N/A] / 24.781 [4 #N/A]`, `24.782` dòng ẩn AutoFilter).
    - `THEKHO S2` (`Tồn kho tháng 11`): `B` (`12.337`), `E` (`12.338`, `12.337` CT nội bộ, `1` âm `E8364=-1`), `F` (`12.338`, `12.337` CT nội bộ), `I` (`12.338`, `12.337` ExtCT, `1` âm `I8364=-1`), `K` (`1.018`, `1.016` CT = `1.015` `=C{R}` + `K4=SUM(K5:K12322)=17` + `2` số cứng `R3534=14, R3537=3`), `U` (`5.637`), `T:AF` (đều đúng gồm cả các ô chứa 1 khoảng trắng `" "`).

#### Hạng mục 3 – Kiểm chứng Mục 3, Mô phỏng `SL cần đặt` H2 & Số đếm lệch tồn kho (`single-row` vs `all matched rows`)
- **Mô phỏng `h2_order_qty_calc = MAX(0, MIN - F)`:** **`PASS (100%)`** — Kiểm tra độc lập từng dòng của `14.537` mã khớp tuyệt đối `58 > 0` (`01-01-2054=20`, `01-03-077=3`, `01-03-094=1`, `01-05-065=16`, `01-05-283=2`), `94 = 0`, `3.328` `MISSING_MIN_WARN`, `37` `MULTI_ROW_HOLD`, `0` `NEGATIVE_STOCK_HOLD` trên `H2` (`01-18-4255` nằm bên H1 nên được chặn qua `NEGATIVE_STOCK_TK_E` & `h1_target_action_and_expected = NEGATIVE_STOCK_HOLD`), `1.473` `NEW_ITEM_NO_MIN`.
- **Đối chiếu số đếm lệch tồn kho (`single-row` vs `all matched rows`):** **`FAILED -> Lập BUG-P0-005`**
  - **Đơn dòng theo cặp (`TK==1 && Target==1`):** `47` (`H1!AC!=E`) / `16` (`H1!AD!=F`) / `101` (`H2!AB!=F`) / `110` (`H2!AC!=E`). *(Nếu đơn dòng toàn cục cả 3 file thì `H1!AC!=E` là `46`, vì `01-05-038` trùng `H2(2)` nhưng đơn dòng ở `H1`/`TK`).*
  - **Toàn bộ dòng khớp (`all matched rows`, gồm mã trùng `>= 2` dòng):** **`48`** (`H1!AC!=E`) / **`16`** (`H1!AD!=F`) / **`118`** (`H2!AB!=F`) / **`121`** (`H2!AC!=E`) — tương ứng **`49 / 17 / 112 / 117` mã duy nhất** có ít nhất 1 dòng lệch.
  - Báo cáo BE (Mục 4 Nhóm 8) chỉ nêu `47 / 16 / 101 / 110` mà bỏ sót `48 / 16 / 118 / 121`, đồng thời CSV không gắn cờ `H1_AC_NEQ_TK_E`/`H2_AB_NEQ_TK_F`/`H2_AC_NEQ_TK_E` cho các mã `MULTI_ROW` đang lệch thực tế (`02-08-134`, `01-18-2689`, `05-18-4170`, `01-10-224`, `01-18-1775`, `05-18-2654`).

#### Hạng mục 4 – Kiểm chứng Mục 4 (Đầy đủ 9 nhóm ngoại lệ)
- Nhóm 1 (`1.115 / 4.028 / 2.402 / 4.789 / 1.822 / 61 / 320` = `14.537`), Nhóm 2 (`2` TK S2 + `20` H1 + `40` H2, `23` dup exact / `38` dup trim trên TK S1 với `24` trong tập `14.537`), Nhóm 3 (`51` whitespace/NBSP), Nhóm 4 (`12.804` số `0` đầu, `71` thuần số, `0` case diff, `766 + 2.650`), Nhóm 5 (`1.924` E>0 mới H1, `1.473` F>0 mới H2), Nhóm 6 (`01-18-4255` `I8364=-1, E8364=-1`, `343` âm `H1!AG`, `4` âm `H2!X`), Nhóm 7 (`H1`: `5.416` lỗi CT + `2.513` tĩnh = `7.929`; `H2`: `1` CT `Y3794` + `2.474` tĩnh = `2.475`; `TK S1`: `7` `#N/A`, `24.782` dòng ẩn; `TK S2`: `18` dòng ngoài `SUM R4`, `52` dòng ngoài `AutoFilter`), Nhóm 9 (`8.950` `ES_PENDING`, `560` dòng H1 liên quan ES với `348` khớp TK: `345 / 2 / 1`): **Khớp 100% với OpenXML gốc.**
- Nhóm 8 & Nhóm 3/4 bị ảnh hưởng bởi `BUG-P0-005` & `BUG-P0-006` dưới đây.

### 3. Phiếu Lỗi Độc Lập (`BUG-P0-005` & `BUG-P0-006`)

#### `BUG-P0-005`
- **ID:** `BUG-P0-005`
- **Severity:** `Major`
- **Module / Location:** `06_CHECKPOINTS/P0_ROWTRACE_FULL_20261126/FULL_ITEM_TRACE_INDEX.csv` (cột `exception_flags`) và `06_CHECKPOINTS/P0_ROWTRACE_FULL_20261126/P0_ROWTRACE_FULL_ANALYSIS_BE.md` (Mục 4 – Nhóm 8, dòng 202)
- **Steps to Reproduce:**
  1. Đọc trực tiếp 3 workbook gốc bằng OpenXML, dựng chỉ mục đầy đủ `Mã vật tư -> List<RowNumber>` và kiểm tra sai khác tồn kho trên mọi cặp dòng khớp (`H1!AC vs TK!E`, `H1!AD vs TK!F`, `H2!AB vs TK!F`, `H2!AC vs TK!E`).
  2. Đối chiếu với số liệu công bố trong `P0_ROWTRACE_FULL_ANALYSIS_BE.md` dòng 202 và đếm các cờ `H1_AC_NEQ_TK_E`, `H1_AD_NEQ_TK_F`, `H2_AB_NEQ_TK_F`, `H2_AC_NEQ_TK_E` trong `FULL_ITEM_TRACE_INDEX.csv`.
- **Expected Result:** Báo cáo phải phân tách và ghi nhận đầy đủ cả 2 góc đếm: theo cặp đơn dòng (`47 / 16 / 101 / 110`) **và** theo toàn bộ dòng khớp (`48 / 16 / 118 / 121` — hoặc `49 / 17 / 112 / 117` mã duy nhất có ít nhất 1 dòng lệch). Trong CSV, mọi mã có dòng lệch tồn kho (kể cả mã `MULTI_ROW` như `02-08-134`, `01-18-2689`, `05-18-4170`, `01-10-224`, `01-18-1775`) phải được gắn cờ cảnh báo sai khác tương ứng hoặc có quy tắc rõ ràng nhất quán (không gắn nửa vời).
- **Actual Result:** Mục 4 Nhóm 8 chỉ ghi `47 / 16 / 101 / 110` mà không công bố số đếm toàn bộ dòng khớp (`48 / 16 / 118 / 121`). Trong CSV, mọi mã trùng ở kho đang xét đều bị bỏ qua không gắn cờ lệch (`multi=0` trên `H2_AB_NEQ_TK_F` và `H2_AC_NEQ_TK_E`), nhưng riêng `01-05-038` (`multi=H2(2)`) vẫn gắn `H1_AC_NEQ_TK_E`, dẫn tới lọc `exception_flags` bỏ sót thực tế `17` dòng (`11` mã) lệch trên H2 và `2` mã lệch trên H1.
- **Evidence:** Kiểm chứng OpenXML trên 3 file gốc: `02-08-134` (`H1!AC1128=0 != TK!E4861=6`, CSV thiếu `H1_AC_NEQ_TK_E`); `01-18-2689` (`H2!AB1204=0 != TK!F1938=2`, CSV thiếu `H2_AB_NEQ_TK_F`); `05-18-4170` (`H2!AB3549=0 != TK!F6480=1`); `01-10-224` (`H2!AB5374=0 != TK!F10837=10`); `01-18-1775` (`H2!AC2024=72, AC2025=72 != TK!E3487=67`, CSV thiếu `H2_AC_NEQ_TK_E`); trong khi `01-05-038` có `flags = MULTI_ROW_H2; H1_AC_NEQ_TK_E; ES_PENDING`.

#### `BUG-P0-006`
- **ID:** `BUG-P0-006`
- **Severity:** `Minor`
- **Module / Location:** `06_CHECKPOINTS/P0_ROWTRACE_FULL_20261126/FULL_ITEM_TRACE_INDEX.csv` (cột `raw_codes_found`, `normalized_code`) và `UNASSIGNED_MAMOI_AND_BLANK_ROWS.csv` (cột `raw_code`)
- **Steps to Reproduce:**
  1. Đọc giá trị chuỗi gốc cột `B` từ `xl/sharedStrings.xml` của `Spare H1.xlsx` (`R6–R7817`) và `Spare H2.xlsx` (`R7–R6597`).
  2. So sánh từng ký tự với cột `raw_codes_found` của `FULL_ITEM_TRACE_INDEX.csv` và `raw_code` của `UNASSIGNED_MAMOI_AND_BLANK_ROWS.csv`.
- **Expected Result:** Cột `raw_codes_found` và `raw_code` phải bảo toàn nguyên văn 100% giá trị trong XML (bao gồm ký tự xuống dòng `\n`, đúng như BE nêu ở Mục 4 Nhóm 3: *"Bảo toàn `raw_code` nguyên văn"*); đồng thời nhóm mã chứa `\n` cần được nhận diện trong cờ sai khác định dạng/khoảng trắng.
- **Actual Result:** **`111` dòng** cột `B` của `Spare H1` (`93` mã duy nhất) và **`1` dòng** của `Spare H2` (`R2589`) có ký tự xuống dòng `\n` trong XML đã bị thay thế `\n` thành `' '` ngay trong `raw_codes_found` và `raw_code` (ví dụ `UNASSIGNED` dòng `1794`: `Mã mới -  '01-ME-389` thay vì `Mã mới - \n'01-ME-389`), trong khi cột `item_name` vẫn giữ nguyên `\n`.
- **Evidence:** XML `Spare H1!Tổng!B157` = `"Biến áp NOK-500/1250VA\nIn: 415V 380V 220VAC\nOut: 220 110 48  36  24 12 VAC"` -> trong `FULL_ITEM_TRACE_INDEX.csv` cột `raw_codes_found` thành chuỗi 1 dòng cách bởi `' '`; XML `Spare H2!Tổng!B2589` = `"Mã mới - \n'01-ME-389"` -> trong `UNASSIGNED_MAMOI_AND_BLANK_ROWS.csv` dòng `1794` thành `"Mã mới -  '01-ME-389"`. Tổng `raw H1 multiline B rows mutated = 111`, `H2 B2589 mutated = 1`.

---

## RETEST 1 – NGUYÊN VĂN BÁO CÁO TỪ `TESTER – WMS` (`PASS` – `BUG-P0-005` & `BUG-P0-006` CLOSED)

- **Task ID:** `P0-ROWTRACE-FULL-QC-RETEST1`
- **Thời điểm tiếp nhận:** `2026-11-26T10:43:35+07:00` (`2026-11-26T03:43:35Z`)
- **Đơn vị thực hiện:** `TESTER – WMS` (`a120b2aa-b2f3-47e7-ad37-b4497b437a20`) – Mode A Read-Only tuyệt đối (`DEC-20`)
- **Hậu kiểm Mode A của BOSS (sau Retest 1):** `PASS` (`git status --ignored -s`, `git diff --stat`, `Get-FileHash SHA256` xác nhận `0` file bị Tester thay đổi, `3/3` Workbook gốc giữ nguyên `SHA-256`)
- **Kết luận Retest 1:** **`PASS (100% đối chiếu độc lập khớp tuyệt đối, 0 regression)`**
  - `BUG-P0-005` (`Major`): **`CLOSED (VERIFIED)`**
  - `BUG-P0-006` (`Minor`): **`CLOSED (VERIFIED)`**
- **Danh sách file đã sửa:** Không có – Read-Only (Mode A) (`0` file sửa/tạo/xóa; đối chiếu trực tiếp từ 3 file Excel gốc qua OpenXML `ZipFile.OpenRead` + `XmlReader` và parser RFC 4180 trên RAM).

### 1. Xác minh Toàn vẹn 3 Workbook gốc (`SHA-256` trước == sau)

| Workbook | SHA-256 trước & sau Retest 1 | Kết luận |
| :--- | :--- | :--- |
| `Spare H1.xlsx` | `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922` | NGUYÊN VẸN (`100%`) |
| `Spare H2.xlsx` | `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` | NGUYÊN VẸN (`100%`) |
| `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` | `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` | NGUYÊN VẸN (`100%`) |

### 2. Xác minh chi tiết từng hạng mục Retest 1

#### (1) Xác minh đóng `BUG-P0-005` (`Major`) — **`CLOSED (VERIFIED)`**
- Đối chiếu tập hợp trực tiếp giữa OpenXML gốc và cột `exception_flags` của `FULL_ITEM_TRACE_INDEX.csv` (kiểm tra khớp tập hợp `SetEquals = True`):
  - `H1_AC_NEQ_TK_E`: **`49`** (`setEq = True`)
  - `H1_AD_NEQ_TK_F`: **`17`** (`setEq = True`)
  - `H2_AB_NEQ_TK_F`: **`112`** (`setEq = True`)
  - `H2_AC_NEQ_TK_E`: **`117`** (`setEq = True`)
- Kiểm chứng các mã trùng đại diện:
  - `02-08-134`: giữ `h1_target_action = MULTI_ROW_HOLD`, `flags = MULTI_ROW_H1; WHITESPACE_OR_NBSP_DIFF; ES_PENDING; H1_AC_NEQ_TK_E`.
  - `01-18-2689`: giữ `h2_target_action = MULTI_ROW_HOLD`, `h2_order_qty_calc = MULTI_ROW_HOLD`, `flags = MULTI_ROW_H2; WHITESPACE_OR_NBSP_DIFF; NEW_FOR_H1_E_GT0; ES_PENDING; H2_AB_NEQ_TK_F; H2_AC_NEQ_TK_E`.
  - `05-18-4170`: giữ `MULTI_ROW_HOLD`, thêm `H2_AB_NEQ_TK_F`.
  - `01-10-224`: giữ `MULTI_ROW_HOLD`, thêm `H2_AB_NEQ_TK_F`.
  - `01-18-1775`: giữ `MULTI_ROW_HOLD`, thêm `H2_AC_NEQ_TK_E`.
  - `05-18-2654`: giữ `MULTI_ROW_HOLD` ở cả H1/H2/`h2_order_qty_calc`, mang đủ 4 cờ lệch `H1_AC_NEQ_TK_E; H1_AD_NEQ_TK_F; H2_AB_NEQ_TK_F; H2_AC_NEQ_TK_E`.
- Xác minh `P0_ROWTRACE_FULL_ANALYSIS_BE.md` (Mục 4 Nhóm 8 dòng 202 + Mục 5 dòng 212–222): đã tách bạch chính xác cả 3 góc đếm (`47 / 16 / 101 / 110` theo cặp đơn dòng [`46` đơn dòng toàn cục cho `H1!AC!=E`], `48 / 16 / 118 / 121` toàn bộ dòng khớp, `49 / 17 / 112 / 117` mã duy nhất khớp CSV) và giải thích rõ mã trùng nguồn `THEKHO!05-18-2654` (`R6317` vs `R6323`).

#### (2) Xác minh đóng `BUG-P0-006` (`Minor`) & Làm rõ độc lập `111` vs `93` — **`CLOSED (VERIFIED)`**
- **Kết quả kiểm tra trực tiếp trên XML gốc (`xl/sharedStrings.xml` + `sheet1.xml`):**
  - Trên `Spare H1!Tổng!B` (`R6–R7817`): có đúng **`111` dòng** mã thật chứa ký tự xuống dòng `\n`, **`uniqueRaw = 111`**, **`uniqueNorm = 111`**, `0` dòng `"Mã mới..."` chứa `\n`. Toàn bộ **`111` dòng đều ánh xạ `1–1` sang `111` mã duy nhất** — xác nhận con số **`111` dòng / `111` mã duy nhất** của BACK-END (`MULTILINE_RAW_CODE = 111`) là **chính xác 100%** *(con số `93` ở Vòng 1 phát sinh từ bước đếm trung gian lệch chuỗi khi script Vòng 1 ban đầu chưa gộp bước chuẩn hóa `\n`, nay đã tự kiểm chứng trực tiếp lại trên XML gốc khẳng định là `111`)*.
  - Trên `Spare H2!Tổng!B` (`R7–R6597`): có **`0`** dòng mã thật chứa `\n` và **`1`** dòng unassigned chứa `\n` (`B2589`).
  - Trên `THEKHO!Tồn kho tháng 11!B` (`R5–R12340`): **`0`** dòng chứa `\n`.
- **Đối khớp nguyên văn từng ký tự XML vs 2 file CSV:**
  - `FULL_ITEM_TRACE_INDEX.csv`: **`111 / 111`** mã mang `\n` giữ nguyên văn trong `raw_codes_found` (`bad = 0`), gắn đủ **`111`** cờ `MULTILINE_RAW_CODE` (`Spare H1!Tổng!B157` khớp từng ký tự `len = 74`, `verbatim match = True`).
  - `UNASSIGNED_MAMOI_AND_BLANK_ROWS.csv`: **`3.417 / 3.417`** bản ghi (`bad = 0`) khớp nguyên văn 100% với `sharedStrings.xml`, bao gồm `Spare H2!Tổng!B2589 = "Mã mới - \n'01-ME-389"` (`verbatim == True`).

#### (3) Regression tổng thể (`0` lỗi phát sinh)
- **Parser CSV chuẩn RFC 4180:**
  - `FULL_ITEM_TRACE_INDEX.csv`: **`14.537`** bản ghi dữ liệu, **`20` cột**, **`0` dòng vỡ cột/rơi dòng** (`badColCountRows = 0`).
  - `UNASSIGNED_MAMOI_AND_BLANK_ROWS.csv`: **`3.417`** bản ghi dữ liệu, **`10` cột**, **`0` dòng vỡ cột/rơi dòng** (`badColCountRows = 0`).
- **Mô phỏng `h2_order_qty_calc`:** `>0 = 58`, `==0 = 94`, `MISSING_MIN_WARN = 3.328`, `MULTI_ROW_HOLD = 37`, `NEGATIVE_STOCK_HOLD = 0`, `NEW_ITEM_NO_MIN = 1.473`, **`orderBad = 0`**.
- **Bảng `111` cột (`P0_ROWTRACE_FULL_ANALYSIS_BE.md` Mục 2):** kiểm lại toàn bộ **`111 / 111` cột**, **`diffs = 0`**.

### 3. Khuyến nghị bước tiếp theo
- Bộ artifact tại `06_CHECKPOINTS/P0_ROWTRACE_FULL_20261126/` (`FULL_ITEM_TRACE_INDEX.csv`, `UNASSIGNED_MAMOI_AND_BLANK_ROWS.csv`, `P0_ROWTRACE_FULL_ANALYSIS_BE.md`) **ĐẠT CHUẨN QC (`PASS`)**, sẵn sàng để BOSS tổng hợp trình **Owner / Admin** xem xét quy tắc `ES = PENDING` và thực hiện luồng duyệt (`4a`).
- **Danh sách file đã sửa:** Không có – Read-Only (Mode A) (`0` file sửa/tạo/xóa).
