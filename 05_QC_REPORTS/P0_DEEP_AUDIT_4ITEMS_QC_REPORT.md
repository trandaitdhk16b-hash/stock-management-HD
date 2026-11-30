# BÁO CÁO KIỂM ĐỊNH ĐỘC LẬP `P0-DEEP-AUDIT-4ITEMS-QC` (VÒNG 1)

- **Người ghi hồ sơ:** `BOSS – WMS` (theo cơ chế Mode A `DEC-20` – `TESTER – WMS` Read-Only tuyệt đối, `0` file sửa/tạo/xóa)
- **Đơn vị kiểm định độc lập:** `TESTER – WMS` (`a120b2aa-b2f3-47e7-ad37-b4497b437a20`)
- **Task ID:** `P0-DEEP-AUDIT-4ITEMS-QC` (Vòng 1 – đối chiếu trực tiếp 3 Workbook gốc bằng OpenXML)
- **Thời điểm tiếp nhận:** `2026-11-26T13:19:51+07:00` (`2026-11-26T06:19:51Z`)
- **Hậu kiểm Mode A của BOSS:** `PASS` (`git status --ignored -s`, `git diff --stat`, `Get-FileHash SHA256` xác nhận `0` file bị Tester thay đổi, `3/3` Workbook gốc giữ nguyên `SHA-256`)

---

## VÒNG 1 – NGUYÊN VĂN BÁO CÁO TỪ `TESTER – WMS` (`FAILED` – `BUG-P0-007`, `BUG-P0-008`)

- **Kết luận QC (Vòng 1):** **`FAILED`** *(Cả 3 file CSV đầu ra khớp 100% với OpenXML gốc, NHƯNG báo cáo `P0_DEEP_AUDIT_4ITEMS_BE.md` mắc **`2` lỗi thực tế (`BUG-P0-007` [Major], `BUG-P0-008` [Minor])**: trích dẫn sai địa chỉ ô/giá trị tồn kho của `4` ví dụ và phân tích sai cấu trúc XML/bỏ sót `12` lỗi `#VALUE!` cột `X` trên `Spare H2.xlsx`.)*
- **Danh sách file đã sửa:** Không có – Read-Only (Mode A) (`0` file sửa/tạo/xóa; chạy OpenXML `ZipFile.OpenRead` + `XmlReader` trực tiếp trên RAM).

### 1. Xác minh Toàn vẹn 3 Workbook gốc (`SHA-256` trước == sau)

| Workbook | SHA-256 trước & sau kiểm định | Kết luận |
| :--- | :--- | :--- |
| `Spare H1.xlsx` | `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922` | NGUYÊN VẸN (`100%`) |
| `Spare H2.xlsx` | `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` | NGUYÊN VẸN (`100%`) |
| `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` | `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` | NGUYÊN VẸN (`100%`) |

### 2. Kết quả Kiểm chứng Độc lập 4 Mục

#### MỤC 1 – Nguyên nhân chênh lệch `05-11`/`16-11`/`25-11` & `INVENTORY_DIFF_ROOT_CAUSE.csv`
- **Metadata `docProps/core.xml` & `externalLinks` (`PASS 100%`):**
  - `Spare H1.xlsx`: `creator/lastModifiedBy = Nguyen Thi Hang-BP.CoDien`, `created = 2026-11-23T03:45:47Z`, `modified = 2026-11-23T06:51:24Z`; `4` External Links (`Link[1]` T10 `maxR=3.158`, `Link[2]` Bảng giá `maxR=32.135`, `Link[3]` Tồn min 2023 `maxR=4.301`, `Link[4]` `maxR=3`).
  - `Spare H2.xlsx`: `created = 2026-11-23T04:48:22Z`, `modified = 2026-11-23T06:10:08Z`; `3` External Links (`Link[1]` HTMV2 `cachedRows=4.180, maxR=4.184`, `Link[2]` HTMV1 `cachedRows=5.517, maxR=5.522`, `Link[3]` `T4L2 - H2` `cachedRows=57, maxR=63`); `AB`/`AC` giữ VLOOKUP giới hạn `$4184`/`$5522`.
  - `THEKHO`: `creator = ADMIN`, `lastModifiedBy = Nguyen Bich Phuong`, `created = 2023-03-02T02:51:33Z`, `modified = 2026-11-20T04:12:27Z`; `3` External Links (`Link[1]` HTMV1 `cachedRows=5.637, maxR=5642`, `Link[2]` HTMV2 `cachedRows=4.212, maxR=4.216`, `Link[3]` `maxR=6.688`).
- **`INVENTORY_DIFF_ROOT_CAUSE.csv` (`PASS 100%` ở CSV / `FAILED` ở ví dụ văn bản MD -> `BUG-P0-007`):**
  - Parser RFC 4180: **`240`** dòng dữ liệu, `0` lỗi cột, `0` trùng khóa, `SetEquals == Union(49, 17, 112, 117) = True`, `rcQtyMismatch = 0`.
  - Phân bố nhóm `primary_root_cause` khớp 100%: `RC2A=105`, `RC2E=40`, `RC1A=31` (`31/31` mã xác minh trong `TKe1 > 5522` hoặc `TKe2 > 4184`, `bad=0`), `RC2D=26`, `RC4=14`, `RC1B=12`, `RC2C=8`, `RC3=2`, `RC2B=1`, `RC5=1` (tổng `= 240`), giữ cứng `ES = PENDING`.
  - **Sai sót trong `P0_DEEP_AUDIT_4ITEMS_BE.md` (`BUG-P0-007`):** Dòng 35 ghi `01-08-680: TK!F7091=1` (thực tế `TK!R7091` là `01-01-3002`; `01-08-680` ở `TK!F4793=2`), dòng 43 ghi `01-18-2689: H2!B1202 (AB=2,AC=1)` (thực tế XML `AC1202=23.5`).

#### MỤC 2 – Lỗi công thức, vùng `SUM`, `AutoFilter` & `10 External Links`
- **Tổng hợp lỗi động/tĩnh (`PASS` tổng bảng / `FAILED` chi tiết XML cột `V/W/X/Y` của `H2` -> `BUG-P0-008`):**
  - Tổng hợp toàn cục khớp 100%: `Spare H1 = 5.416 + 2.513 = 7.929`; `Spare H2 = 1 [Y3794] + 2.474 = 2.475`; `TK S1 = 7`; `TK S2 = 0`.
  - Mọi ô ví dụ trích dẫn (`H1!E274, X5722, Y6, Y402, AB4296, AF2975, AF3002, AG2975, AG3002, AG6329`; `H2!F762, G762, H1605, V122, W147, X12, Y134, Y3794`; `TK1!C24609, D972`) khớp XML gốc 100%.
  - **Sai sót chi tiết XML (`BUG-P0-008`):** Trong `Spare H2!Tổng!V, W, X, Y`, toàn bộ các ô lỗi đều là `<c t="e"><v>...</v></c>` (`0` ô `<c t="e"/>` rỗng), KHÔNG có sự tách `804+19` (`V/W`), `785+11` (`X`), `26+2` (`Y`); đặc biệt cột **`X` có `784` ô `#N/A` và `12` ô `#VALUE!`** (vd `X686`), nhưng BE chỉ ghi `#N/A / static err` và bỏ sót hoàn toàn `12` lỗi `#VALUE!`.
- **Vùng `SUM`, `<autoFilter>`, `10 External Links` (`PASS 100%`):**
  - `TK S2 R4` (`E4..R4 = SUM(5:12322)`): `18` dòng cuối `R12323–R12340` có `E=0`, `F=1.071`, `R=1.071`; `F4 = 46.548,27` vs thực `47.619,27`, `R4 = 12.514` vs thực `13.585`; đối khớp đủ `18/18` mã & giá trị từ `02-18-971 (F=2)` đến `01-10-523 (F=3)`.
  - `Spare H1!U` có `7.554` `SUM`, `Spare H2!S` có `6.325` `SUM`.
  - `<autoFilter>`: `H1 A5:AK7817` (`colId=28`, `sortState A10:AK7816`); `H2 A6:AJ6597`; `TK1 A4:D24788` (`colId=2` lọc 2 đèn tháp ẩn `24.782` dòng); `TK2 A3:AS12288` sót **`52`** dòng `R12289–R12340` (`29 E>0` tổng `299`, `18 F>0` tổng `1.071`, `5` bằng `0`).
  - `10 External Links`: khớp `H1:4, H2:3, TK:3` & toàn bộ dải công thức.

#### MỤC 3 – Phân loại `1.924` mã `H1` & `1.473` mã `H2`
- **Toàn vẹn 2 CSV (`PASS 100%` ở CSV / `FAILED` ở 2 ví dụ trong MD -> `BUG-P0-007`):**
  - `CLASSIFICATION_1924_NEW_H1.csv`: `1.924` mã (`badCols=0`, `setEqual=True`, `h1QtyMismatch=0`), phân bố: Nhóm 1 = `1.791`, Nhóm 2 = `2` (`2B=1`, `2C=1`), Nhóm 3 = `131` (`3A=9`, `3B=19`, `3C=103`).
  - `CLASSIFICATION_1473_NEW_H2.csv`: `1.473` mã (`badCols=0`, `setEqual=True`, `h2QtyMismatch=0`), phân bố: Nhóm 1 = `1.269`, Nhóm 2 = `0`, Nhóm 3 = `204` (`3A=5`, `3B=20`, `3C=179`).
  - **Quét độc lập Nhóm 2 (`2a/2b/2c`):**
    - Trong `766` (H1) & `2.651` (H2) dòng `"Mã mới..."`/trống: `2a = 0` (H1), `0` (H2) — không bỏ sót mã nhúng nào.
    - Quét biến thể chuỗi cột `B` (`alnum`): H1 bắt đúng `05-18-430.1` (`H1!B7430="05-18-4301"`); phát hiện thêm cặp `01-08-126 đỏ` (`TK!R8117: Ống ghen co nhiệt Ø 30 đỏ`) vs `01-08-126` (`H1!R6613: Ống ghen co nhiệt Ø 50`) nhưng đây là **2 vật tư khác kích thước hoàn toàn** nên giữ ở Nhóm 1 là đúng. H2: `2b = 0`.
    - Quét cột khác (`C..AK`/`AJ`): H1 bắt đúng `01-18-1606` trong `H1!AE4330`; H2: `2c = 0`.
  - Kiểm chứng Nhóm 3: `01-17-144` khớp tên dòng trống `H2!B141`, cùng `01-18-505`, `01-ASS85-CĐ`, `01-ME-137`, `01-ME-615`, `01-ME-865`, `01-18-4848` (`S1!B24762;B24782`), `ME1235`.. đều khớp XML.
  - **Sai sót văn bản MD (`BUG-P0-007`):** Dòng 117 ghi `05-18-430.1 (E3638=2)` và `B7430 (AC7430=0)` trong khi XML thực tế là **`E3638=4`** và **`AC7430=1`**; dòng 118 ghi `01-18-1606 (E1993=1)` trong khi XML & CSV thực tế là **`E1993=2`**.

#### MỤC 4 – Bảng `EX-01` – `EX-16`
- Kiểm chứng trực tiếp trên XML gốc toàn bộ mã & địa chỉ ô trong `EX-01`..`EX-16`: đều khớp XML và tuân thủ `DEC-21/4a` (Admin duyệt), `4b` (tồn kho chéo Read-Only), `MIN/MAX` bất biến (`88` mã `H1_MISSING_MIN`, `3.328` mã `H2_MISSING_MIN`), giữ cứng `ES = PENDING`. *(Riêng `01-18-2689` ở `EX-02` chỉ nêu địa chỉ `B1202, B1204`, không dính lỗi `AC=1` như Mục 1.2 dòng 43.)*

### 3. Phiếu Lỗi Độc Lập (`BUG-P0-007` & `BUG-P0-008`)

#### `BUG-P0-007`
- **ID:** `BUG-P0-007`
- **Severity:** `Major`
- **Module / Location:** `06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/P0_DEEP_AUDIT_4ITEMS_BE.md` — Mục 1.2 (dòng 35, dòng 43) và Mục 3 (dòng 117, dòng 118)
- **Steps to Reproduce:**
  1. Đọc trực tiếp từ XML gốc `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` (`Tồn kho tháng 11`), `Spare H1.xlsx` (`Tổng`), `Spare H2.xlsx` (`Tổng`) tại các ô được BE trích dẫn ở dòng 35, 43, 117, 118 của `P0_DEEP_AUDIT_4ITEMS_BE.md`.
  2. Đối chiếu thêm với chính file `INVENTORY_DIFF_ROOT_CAUSE.csv` và `CLASSIFICATION_1924_NEW_H1.csv` do BE xuất ra.
- **Expected Result:** Mọi địa chỉ ô và giá trị ví dụ trích dẫn trong báo cáo `P0_DEEP_AUDIT_4ITEMS_BE.md` phải chính xác tuyệt đối 100% so với XML gốc và nhất quán 100% với các tệp CSV đi kèm.
- **Actual Result:** Có `4` mã ví dụ bị ghi sai địa chỉ ô hoặc sai giá trị tồn kho trong văn bản báo cáo `P0_DEEP_AUDIT_4ITEMS_BE.md`:
  1. `01-08-680` (dòng 35): BE ghi `TK!F7091=1` -> sai cả dòng lẫn số (XML `TK2!R7091` là mã `01-01-3002`, `F7091=0`; mã `01-08-680` thực tế ở **`TK2!R4793`** với **`F4793 = 2`**).
  2. `01-18-2689` (dòng 43): BE ghi `H2!B1202 (AB=2,AC=1)` -> thực tế XML **`H2!AC1202 = 23.5`** (khớp `TK2!E1938 = 23.5`).
  3. `05-18-430.1` (dòng 117): BE ghi `E3638=2` và `AC7430=0` -> thực tế XML **`TK2!E3638 = 4`** và **`H1!AC7430 = 1`** (đồng thời nên ghi chú `05-18-430.1` và `05-18-4301` khác hẳn nhau về mô tả kỹ thuật).
  4. `01-18-1606` (dòng 118): BE ghi `E1993=1` -> thực tế XML & CSV là **`TK2!E1993 = 2`** (khớp chữ `"Tồn 2"` trong `H1!AE4330`).
- **Evidence:** OpenXML gốc: `TK2!R4793` (`F4793=2`), `TK2!R7091` (`01-01-3002, F7091=0`); `H2!AC1202=23.5`; `TK2!E3638=4`, `H1!AC7430=1`; `TK2!E1993=2`; và chính `INVENTORY_DIFF_ROOT_CAUSE.csv` + `CLASSIFICATION_1924_NEW_H1.csv` cũng đang lưu các giá trị đúng này (`rcQtyMismatch=0`, `h1QtyMismatch=0`).

#### `BUG-P0-008`
- **ID:** `BUG-P0-008`
- **Severity:** `Minor`
- **Module / Location:** `06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/P0_DEEP_AUDIT_4ITEMS_BE.md` — Mục 2.1 (dòng 67, 68, 69)
- **Steps to Reproduce:**
  1. Đọc trực tiếp từng phần tử `<c ...>` thuộc các cột `V`, `W`, `X`, `Y` trong `xl/worksheets/sheet1.xml` của `Spare H2.xlsx`.
  2. Thống kê kiểu ô `t`, sự tồn tại của `<v>`, và giá trị chuỗi lỗi thực tế (`#N/A` vs `#VALUE!`).
- **Expected Result:** Bảng lỗi Mục 2.1 phải ghi đúng loại lỗi thực tế (tách riêng `#VALUE!` nếu có) và không mô tả sai cấu trúc thẻ XML `<c t="e"/>` rỗng.
- **Actual Result:**
  1. **Cột `X` (dòng 68):** XML gốc có **`784` ô `#N/A`** và **`12` ô `#VALUE!`** (tổng `796` ô, đều dạng `<c t="e"><v>...</v></c>`, `0` ô rỗng `<c t="e"/>`), nhưng BE chỉ ghi loại lỗi `#N/A / static err`, bỏ sót hoàn toàn `12` lỗi `#VALUE!` (vd `X686: <c r="X686" s="47" t="e"><v>#VALUE!</v></c>`, `X4492`, `X4493`) và mô tả sai `785 ô <c t="e"/> + 11 ô <v>#N/A</v>`.
  2. **Cột `V`, `W`, `Y` (dòng 67, 69):** BE ghi `804 ô <c t="e"/> + 19 ô <v>#N/A</v>` (`V, W`) và `26 <c t="e"/> + 2 #N/A` (`Y`), trong khi XML gốc có `0` ô `<c t="e"/>` rỗng ở cả 3 cột (`V`: `823/823`, `W`: `823/823`, `Y`: `28` tĩnh + `1` động `Y3794` đều là `<c t="e"><v>#N/A</v></c>`).
- **Evidence:** Trích XML gốc `Spare H2.xlsx`: `V122: <c r="V122" s="64" t="e"><v>#N/A</v></c>`, `X12: <c r="X12" s="47" t="e"><v>#N/A</v></c>`, `X686: <c r="X686" s="47" t="e"><v>#VALUE!</v></c>`. Đếm toàn cột `X`: `#N/A = 784`, `#VALUE! = 12`; `selfClosing t="e" = 0` trên cả 4 cột `V, W, X, Y`.

---

## RETEST 1 – NGUYÊN VĂN BÁO CÁO TỪ `TESTER – WMS` (`PASS` – `BUG-P0-007` & `BUG-P0-008` CLOSED)

- **Task ID:** `P0-DEEP-AUDIT-4ITEMS-QC-RETEST1`
- **Thời điểm tiếp nhận:** `2026-11-26T13:43:12+07:00` (`2026-11-26T06:43:12Z`)
- **Đơn vị thực hiện:** `TESTER – WMS` (`a120b2aa-b2f3-47e7-ad37-b4497b437a20`) – Mode A Read-Only tuyệt đối (`DEC-20`)
- **Hậu kiểm Mode A của BOSS (sau Retest 1):** `PASS` (`git status --ignored -s`, `git diff --stat`, `Get-FileHash SHA256` xác nhận `0` file bị Tester thay đổi, `3/3` Workbook gốc giữ nguyên `SHA-256`)
- **Kết luận Retest 1:** **`PASS (100% đối chiếu độc lập khớp tuyệt đối, 0 regression)`**
  - `BUG-P0-007` (`Major`): **`CLOSED (VERIFIED)`**
  - `BUG-P0-008` (`Minor`): **`CLOSED (VERIFIED)`**
- **Danh sách file đã sửa:** Không có – Read-Only (Mode A) (`0` file sửa/tạo/xóa; đối chiếu OpenXML `ZipFile.OpenRead` + `XmlReader` & parser RFC 4180 trực tiếp trên RAM).

### 1. Xác minh Toàn vẹn 3 Workbook gốc (`SHA-256` trước == sau)

| Workbook | SHA-256 trước & sau Retest 1 | Kết luận |
| :--- | :--- | :--- |
| `Spare H1.xlsx` | `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922` | NGUYÊN VẸN (`100%`) |
| `Spare H2.xlsx` | `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` | NGUYÊN VẸN (`100%`) |
| `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` | `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` | NGUYÊN VẸN (`100%`) |

### 2. Xác minh chi tiết từng hạng mục Retest 1

#### (1) Xác minh đóng `BUG-P0-007` (`Major`) — **`CLOSED (VERIFIED)`**
Kiểm tra trực tiếp `06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/P0_DEEP_AUDIT_4ITEMS_BE.md` đối chiếu XML gốc & 3 CSV:
- **Dòng 35 (`01-08-680`):** Đã sửa thành `TK!F4793=2 (TKe2!B4190 > $4184) vs H2!AB2467=0; AB6476=0` -> **Khớp 100%** XML & `INVENTORY_DIFF_ROOT_CAUSE.csv`.
- **Dòng 43 (`01-18-2689`):** Đã sửa thành `H2!B1202 (AB1202=2, AC1202=23.5)` vs `H2!B1204=" 01-18-2689" (AB1204=0, AC1204=0)` vs `TK!E1938=23.5, F1938=2` -> **Khớp 100%** XML & `INVENTORY_DIFF_ROOT_CAUSE.csv`.
- **Dòng 117 (`05-18-430.1`):** Đã sửa thành `TK!B3638, E3638=4` & `Spare H1!Tổng!B7430="05-18-4301" (AC7430=1)` + ghi chú rõ khác mô tả kỹ thuật hoàn toàn (`"Đầu bịt làm kín..."` vs `H1!C7430='Van điện từ thuỷ lực'`, `H1!D7430='R900551703 4WE6J6X/EW110N9K4. Hãng: Bosch Rexroth '`) -> **Khớp 100%** XML & CSV.
- **Dòng 118 (`01-18-1606`):** Đã sửa thành `TK!B1993, E1993=2` trong `H1!AE4330="Tồn 2 ,mã 01-18-1606"` -> **Khớp 100%** XML & `CLASSIFICATION_1924_NEW_H1.csv`.

#### (2) Xác minh đóng `BUG-P0-008` (`Minor`) — **`CLOSED (VERIFIED)`**
Kiểm tra trực tiếp dòng 67–73 của `P0_DEEP_AUDIT_4ITEMS_BE.md` đối chiếu OpenXML `Spare H2.xlsx` & toàn bộ 3 file:
- **Dòng 67 (`V, W`):** `823 + 823 = 1.646` lỗi tĩnh `#N/A` dạng `<c t="e"><v>#N/A</v></c>`, `0` ô `<c t="e"/>` rỗng -> **Khớp 100%**.
- **Dòng 68 (`X`):** `784` `#N/A` + `12` `#VALUE!` (đã verify trực tiếp `X686`, `X4492`, `X4493` đều `<c ... t="e"><v>#VALUE!</v></c>`) = `796` -> **Khớp 100%**.
- **Dòng 69 (`Y`):** `1` động (`Y3794`) + `28` tĩnh = `29` `#N/A` -> **Khớp 100%**.
- **Dòng 70 (`Cộng H2`):** `2.463 #N/A` (`1` động + `2.462` tĩnh) + `12 #VALUE!` = **`2.475`** -> **Khớp 100%**.
- **Dòng 73 (`Toàn bộ 3 file`):** `10.367 #N/A` (`7.897 + 2.463 + 7 + 0`) + `21 #REF!` (`H1`) + `23 #VALUE!` (`11 H1 + 12 H2`) = **`10.411`** -> **Khớp 100%**.

#### (3) Xác minh Dòng 93 (`Spare H1.xlsx`) & Regression (`0` lỗi phát sinh)
- **Dòng 93 (`Spare H1.xlsx`):** Kiểm chứng trực tiếp OpenXML cho thấy `autoFilter ref="A5:AK7817"`, `sortState ref="A10:AK7816"`, `sortCondition ref="N5:N7817"` -> dòng 93 của `P0_DEEP_AUDIT_4ITEMS_BE.md` **khớp 100%**.
- **3 tệp CSV (`0` regression):** Parser RFC 4180 đọc lại toàn bộ `INVENTORY_DIFF_ROOT_CAUSE.csv` = **`240`** dòng (`bad=0`), `CLASSIFICATION_1924_NEW_H1.csv` = **`1.924`** dòng (`bad=0`), `CLASSIFICATION_1473_NEW_H2.csv` = **`1.473`** dòng (`bad=0`).

### 3. Kết luận bàn giao
- Bộ 4 tệp tại `06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/` đã **ĐẠT CHUẨN QC (`PASS`)** toàn diện.
- **Danh sách file đã sửa:** Không có – Read-Only (Mode A) (`0` file sửa/tạo/xóa).
