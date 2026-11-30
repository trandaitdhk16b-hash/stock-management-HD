# BÁO CÁO KIỂM TOÁN CHUYÊN SÂU 4 MỤC TỪ OPENXML GỐC (`P0-DEEP-AUDIT-4ITEMS-BE`)

- **Task ID:** `P0-DEEP-AUDIT-4ITEMS-BE` *(đã vá QC Vòng 1 tại `P0-DEEP-AUDIT-4ITEMS-BE-FIX1`: `BUG-P0-007`, `BUG-P0-008`)* | **Đơn vị thực hiện:** `BACK-END – WMS` (`wms-backend`)
- **Ngày lập:** `2026-11-26` | **Chế độ dữ liệu:** `READ-ONLY 100%` *(không sửa 3 file Excel gốc, không sửa `00_PROJECT_DOCUMENTS/*`, không sửa `06_CHECKPOINTS/P0_ROWTRACE_FULL_20261126/*`, giữ cứng `ES = PENDING`, không ghi DB, không chạy Sync/Export)*
- **Bộ 4 tệp đầu ra hợp lệ trong `06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/`:**
  1. `P0_DEEP_AUDIT_4ITEMS_BE.md` *(báo cáo tổng hợp 4 mục này)*
  2. `INVENTORY_DIFF_ROOT_CAUSE.csv` *(UTF-8 BOM – **`240`** mã duy nhất bị lệch tồn kho ở ít nhất 1 trong 4 cặp đối chiếu)*
  3. `CLASSIFICATION_1924_NEW_H1.csv` *(UTF-8 BOM – phân loại đầy đủ **`1.924`** mã mới cho `Spare H1`)*
  4. `CLASSIFICATION_1473_NEW_H2.csv` *(UTF-8 BOM – phân loại đầy đủ **`1.473`** mã mới cho `Spare H2`)*
- **Xác minh toàn vẹn `SHA-256` 3 Workbook gốc (Trước == Sau, bất biến 100%):**
  - `Spare H1.xlsx`: `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922`
  - `Spare H2.xlsx`: `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089`
  - `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx`: `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC`

---

## MỤC 1 – PHÂN TÍCH NGUYÊN NHÂN CHÊNH LỆCH TỒN KHO GIỮA CÁC MỐC `05-11`, `16-11` VÀ `25-11`

### 1.1. Bằng chứng OpenXML xác định nguồn gốc 3 mốc dữ liệu (`docProps/core.xml`, tiêu đề `C1`, `xl/externalLinks/`)

| Workbook gốc | Tiêu đề `Tổng!C1` / `S2!C1` | Metadata `docProps/core.xml` (UTC) | External Links & Cơ chế lấy tồn kho thực tế |
|---|---|---|---|
| **`Spare H2.xlsx`** *(Mốc `05-11`)* | `BẢNG VẬT TƯ DỰ PHÒNG SỬA CHỮA THIẾT BỊ HTMV2 CẬP NHẬT: 05-11-2026` | `creator` & `lastModifiedBy`: `Nguyen Thi Hang-BP.CoDien`<br>`created`: `2026-11-23T04:48:22Z`<br>`modified`: `2026-11-23T06:10:08Z` | • `AB` (`TỒN KHO H2`, nhãn R6 ghi nhầm `'H1'`): `6.591` CT `=IFERROR(VLOOKUP(B..,'[1]Tồn kho tháng 11.2026'!B$5:L$4184,11,0),0)` (`externalLink1.xml` trỏ `1.THẺ KHO TỔNG ME HTMV2-THÁNG 11.2026.xlsx`, `cachedRows=4.180`, **`maxR=4.184`**).<br>• `AC` (`TỒN KHO H1 ref`, nhãn R6 ghi nhầm `'H2'`): `6.591` CT `=IFERROR(VLOOKUP(B..,'[2]Tồn kho T11'!B$6:I$5522,8,0),0)` (`externalLink2.xml` trỏ `1.THẺ KHO TỔNG T11.2026-HTMV1.xlsx`, `cachedRows=5.517`, **`maxR=5.522`**).<br>• Dữ liệu `AB/AC` phản ánh ảnh chụp từ ngày `05-11-2026` *(file được lưu lại bản đóng gói ngày `23-11` mà không cập nhật lại link)*. |
| **`Spare H1.xlsx`** *(Mốc `16-11`)* | `BẢNG VẬT TƯ DỰ PHÒNG SỬA CHỮA THIẾT BỊ HTMV1 CẬP NHẬT: 16-11- 2026` | `creator` & `lastModifiedBy`: `Nguyen Thi Hang-BP.CoDien`<br>`created`: `2026-11-23T03:45:47Z`<br>`modified`: `2026-11-23T06:51:24Z` | • `AC` (`H1+ES`, giữ `ES = PENDING`) và `AD` (`H2 ref`): lưu **giá trị số cứng (`0` công thức)** chốt tại mốc `16-11-2026`.<br>• Chỉ có `AF` (`Tồn DP`) link cũ sang `externalLink1` (`10.10.THẺ KHO MỚI HTMV1 T10.2026.xlsx`, `maxR=3.158`, gây `2.700` `#N/A`/`#REF!`). |
| **`6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx`** *(Mốc `25-11`)* | `THẺ KHO TỔNG HTMV1+ HTMV2 THÁNG 11-2026` | `creator`: `ADMIN`<br>`lastModifiedBy`: `Nguyen Bich Phuong`<br>`created`: `2023-03-02T02:51:33Z`<br>`modified`: `2026-11-20T04:12:27Z` | • `G:J` (`H1`: Kho CĐ, BS, E9, Kho mới): VLOOKUP `'[1]Tồn kho T11'!$B$6:$H$5706` (`externalLink1.xml` `cachedRows=5.637`, **`maxR=5.642`** — dài hơn bản `H2` **`120` dòng**).<br>• `L:R` (`H2`: ASS, BS, PS, ĐL, HT, Cũ, Mới): VLOOKUP `'[2]Tồn kho tháng 11.2026'!$B$5:$K$4347` (`externalLink2.xml` `cachedRows=4.212`, **`maxR=4.216`** — dài hơn bản `H2` **`32` dòng**).<br>• Nguồn tồn kho tổng hợp mới nhất được Owner chốt làm chuẩn đối chiếu đầu vào (`25-11`). |

### 1.2. Tổng hợp & phân tách định lượng toàn bộ **`240`** mã lệch tồn kho (`INVENTORY_DIFF_ROOT_CAUSE.csv`)

- **Đối khớp chuẩn với bộ `P0-ROWTRACE-FULL` (đã QC PASS):**
  - `H1_AC_NEQ_TK_E`: **`49`** mã | `H1_AD_NEQ_TK_F`: **`17`** mã | `H2_AB_NEQ_TK_F`: **`112`** mã | `H2_AC_NEQ_TK_E`: **`117`** mã.
  - **Tổng hợp (Union) mã duy nhất lệch ở ít nhất `1/4` cặp:** **`240`** mã (`0` trùng khóa, khớp `100%` trong `INVENTORY_DIFF_ROOT_CAUSE.csv`).

| Nhóm nguyên nhân gốc (`primary_root_cause`) | Số mã (`240`) | Tỷ lệ | Cơ chế gây lệch & Bằng chứng OpenXML thực tế | Ví dụ mã & Địa chỉ ô thật |
|---|---:|---:|---|---|
| **`RC1A_VLOOKUP_CUTOFF_OVER_4184_5522`** *(Cắt dải VLOOKUP `$4184`/`$5522` + `IFERROR->0`)* | **`31`** *(cộng 1 mã trùng H2 thành **`32`** nếu tính `01-08-680`)* | `12,92%` | `Spare H2!AB` chỉ tra đến `$4184` (thiếu `R4185..4216`), `Spare H2!AC` chỉ tra đến `$5522` (thiếu `R5523..5642`). `IFERROR(VLOOKUP(...),0)` ép toàn bộ mã nằm ngoài dải về **`0`** dù `THEKHO` tồn `>0` (`14` mã ở cặp `AB/F` — gồm `6` mã vượt `$4184`; `24` mã ở cặp `AC/E` vượt `$5522` trong tập `RC1A`, tổng **`25`** mã vượt `$5522` trên toàn tập `30` mã `AC=0, TK_E>0`). | • `01-01-2034`: `TK!F10396=12` (`TKe2!B4193 > $4184`) vs `H2!AB5178=0`<br>• `01-01-152`: `TK!E8330=12` (`TKe1!B5626 > $5522`) vs `H2!AC4416=0`<br>• `01-08-680` (`RC4`): `TK!F4793=2` (`TKe2!B4190 > $4184`) vs `H2!AB2467=0; AB6476=0` |
| **`RC1B_H2_EXTLINK_ZERO_OR_IFERROR`** *(H2=`0` do ExtLink cũ/chưa có dòng trong `$4184/$5522`, `TK>0`)* | **`12`** | `5,00%` | Trong tổng `43` mã có `H2!AB=0 & TK!F>0` và `30` mã có `H2!AC=0 & TK!E>0`: ngoài nhóm bị cắt dải `RC1A`, có `12` mã đơn dòng vắng/bằng `0` trong cache `05-11` (`externalLink1/2` của `H2`) nhưng `THEKHO` có tồn `>0` (ví dụ mới phát sinh nhập sau `05-11` hoặc cache `H2` chưa cập nhật). | • `01-01-3356`: `TK!F2414=3` vs `H2!AB1453=0` *(chỉ có ở TK & H2)* |
| **`RC2A_TIMELINE_H2_STALE_05_11_VS_16_25`** *(Biến động `05-11 → 16-11`, sau đó `16-11 == 25-11`)* | **`105`** | `43,75%` | Nhóm lớn nhất trong `142` mã đơn dòng có mặt ở cả 3 file (`ALL_3_TK_H1_H2`): giá trị trên `Spare H2` (`05-11`) khác `Spare H1` (`16-11`), còn `Spare H1` (`16-11`) và `THEKHO` (`25-11`) **khớp nhau hoàn toàn** → chứng tỏ biến động nhập/xuất đã diễn ra trong nửa đầu tháng 11 (`05-11 → 16-11`) và ổn định từ `16-11` đến `25-11`. *(Lưu ý: theo góc nhìn timeline thuần trên `ALL_3`, `130` mã thỏa `H2!=H1==TK` gồm cả `25` mã có hiệu ứng cắt dải/biến thể `RC1A` đã tách riêng lên nhóm `RC1A` ở trên).* | • `01-01-096`: `H2!AC5167=168` (`05-11`) → `H1!AC7176=90` (`16-11`) == `TK!E10369=90` (`25-11`) |
| **`RC2B_TIMELINE_MOVED_16_11_TO_25_11`** *(Biến động thực tế `16-11 → 25-11`)* | **`1`** | `0,42%` | `05-11 == 16-11` nhưng đổi ở `25-11`: nhập kho/điều chỉnh phát sinh riêng giai đoạn cuối (`16-11 → 25-11`). | • `01-16-004`: `H2!AB3629=0`, `H1!AD1618=0` → `TK!F6661=330` |
| **`RC2C_TIMELINE_MULTI_PHASE_CHANGE`** *(Biến động cả 2 chặng `05-11 → 16-11 → 25-11`)* | **`8`** *(11 theo timeline thuần nếu gồm `3` mã có tag khác)* | `3,33%` | Tồn kho thay đổi liên tục qua nhiều mốc (cả `H2 != H1` và `H1 != TK`). | • `01-01-1333`: `H2!AB6327=20`, `H1!AD5135=20`... riêng chặng `H1!AC=30, TK!E=30`, `TK!F1557=100` (nhập thêm ở H2) |
| **`RC2D_H1_VS_TK_SNAPSHOT_DIFF`** *(Chỉ có ở `H1` & `TK`, chênh giữa `16-11` và `25-11`)* | **`26`** | `10,83%` | Xuất/nhập phát sinh trên mã chỉ quản lý ở HTMV1 (`TK_AND_H1_ONLY`), không tồn tại trên `Spare H2` và không có dấu hiệu `ES`. | • `01-01-3372`: `H1!AC5633=400` (`16-11`) vs `TK!E3720=300` (`25-11`) |
| **`RC2E_H2_VS_TK_SNAPSHOT_DIFF`** *(Chỉ có ở `H2` & `TK`, chênh giữa `05-11` và `25-11`)* | **`40`** | `16,67%` | Xuất/nhập phát sinh trên mã chỉ có ở HTMV2 (`TK_AND_H2_ONLY`, không phải trường hợp `H2=0 & TK>0` của `RC1`). | • `01-01-183`: `H2!AB2646=1` (`05-11`) vs `TK!F5075=0` (`25-11`) |
| **`RC3_ES_COMPONENT_PENDING`** *(Khác biệt bản chất `H1+ES` vs `H1`)* | **`2`** *(cộng **`1`** ở `RC5` = **`3`** mã/49)* | `0,83%` | `Spare H1!AC` bao gồm tồn `ES` (`PENDING`), còn `THEKHO!E` chỉ tính 4 kho (`CĐ, BS, E9, Mới`). Trong **`49`** mã `H1_AC_NEQ_TK_E`: **`38`** mã `AC > E`, **`11`** mã `AC < E`; có đúng **`3`** mã mang dấu vết `ES` trực tiếp trên `H1` (`N~ES` / `T>0`): `02-18-338`, `05-18-830-2Z`, và `01-18-4255` (đã xếp ưu tiên vào `RC5` do `TK!E=-1`). **Giữ cứng `ES = PENDING`**. | • `05-18-830-2Z`: `H1!N7577="PS, ASS, ES"`, `T7577=30`, `AC7577=11` vs `TK!E11802=9`<br>• `02-18-338`: `H1!N2778="ME, ES"`, `T2778=2`, `AC2778=0` vs `TK!E10905=4` |
| **`RC4_MULTI_ROW_OR_SPACE_CONFLICT`** *(Mã trùng nhiều dòng & khoảng trắng/NBSP)* | **`14`** *(toàn bộ 240 có `6` mã dính tag `WHITESPACE`)* | `5,83%` | Mã xuất hiện `>=2` dòng với tồn kho khác nhau hoặc 1 dòng dính khoảng trắng đầu/cuối làm trượt VLOOKUP (`02-08-134`, `01-18-2689`), hoặc `THEKHO S2` trùng `2` dòng khác nhau (`05-18-2654`). Giữ `MULTI_ROW_HOLD`. | • `05-18-2654`: `TK!R6317 (E=1,F=1)` vs `TK!R6323 (E=0,F=0)` (`"05-18-2654 "`) vs `H1!AC3878=1, H2!AB3509=1`<br>• `02-08-134`: `H1!B1127` (`AC=6`) vs `H1!B1128=" 02-08-134"` (`AC=0`) vs `TK!E4861=6`<br>• `01-18-2689`: `H2!B1202` (`AB1202=2, AC1202=23.5`) vs `H2!B1204=" 01-18-2689"` (`AB1204=0, AC1204=0`) vs `TK!E1938=23.5, F1938=2`<br>• `05-18-4170`, `01-10-224`, `01-18-1775`, `01-05-038` |
| **`RC5_NEGATIVE_SOURCE_STOCK`** *(Tồn âm tại nguồn `THEKHO`)* | **`1`** | `0,42%` | Tồn âm duy nhất ở `Kho E9` (`I8364=-1`) kéo `SUM` tổng `E8364=-1`. Bị chặn tuyệt đối (`NEGATIVE_STOCK_HOLD`). | • `01-18-4255`: `TK!I8364=-1 -> E8364=-1` vs `H1!AC6678=0` (`N6678="ES"`) |
| **Tổng cộng (`INVENTORY_DIFF_ROOT_CAUSE.csv`)** | **`240`** | **`100,00%`** | Bảo toàn đủ `240/240` mã lệch (`105+1+8+26+40+31+12+2+14+1 = 240`) | — |

---

## MỤC 2 – KIỂM TRA TOÀN BỘ LỖI CÔNG THỨC, VÙNG `SUM`, `AUTOFILTER` & `VLOOKUP` BỊ THIẾU

### 2.1. Bảng tổng hợp 100% lỗi công thức động (`<f>`) và lỗi giá trị tĩnh (không có `<f>`)

| Workbook | Sheet | Cột | Loại lỗi (`t="e"`) | Lỗi động (`<f>`) | Lỗi tĩnh (không `<f>`) | Tổng | Ví dụ ô & Công thức / Bằng chứng XML |
|---|---|---|---|---:|---:|---:|---|
| `Spare H1.xlsx` | `Tổng` | `E` | `#REF!` | `0` | `1` | `1` | `E274`: `<c t="e"><v>#REF!</v></c>` |
| `Spare H1.xlsx` | `Tổng` | `X` | `#REF!` | `16` | `0` | `16` | `X5722`: `<f>#REF!</f>` |
| `Spare H1.xlsx` | `Tổng` | `Y` | `#N/A` | `0` | `2.501` | `2.501` | `Y6`: giá trị lỗi tĩnh |
| `Spare H1.xlsx` | `Tổng` | `Y` | `#VALUE!` | `0` | `10` | `10` | `Y402`: giá trị lỗi tĩnh |
| `Spare H1.xlsx` | `Tổng` | `AB` | `#N/A` | `0` | `1` | `1` | `AB4296`: giá trị lỗi tĩnh ở cột `MAX` |
| `Spare H1.xlsx` | `Tổng` | `AF` | `#N/A` | `2.698` | `0` | `2.698` | `AF2975`: `=VLOOKUP(B2975,'[1]Tồn cuối'!B$7:AI$3158,34,0)` |
| `Spare H1.xlsx` | `Tổng` | `AF` | `#REF!` | `2` | `0` | `2` | `AF3002`: `=VLOOKUP(#REF!,'[1]Tồn cuối'!B$7:AI$3158,34,0)` |
| `Spare H1.xlsx` | `Tổng` | `AG` | `#N/A` | `2.697` | `0` | `2.697` | `AG2975`: `=AB2975-AF2975` *(kéo lỗi từ `AF`)* |
| `Spare H1.xlsx` | `Tổng` | `AG` | `#REF!` | `2` | `0` | `2` | `AG3002`: `=AB3002-AF3002` |
| `Spare H1.xlsx` | `Tổng` | `AG` | `#VALUE!` | `1` | `0` | `1` | `AG6329`: `=AB6329-AF6329` |
| **Cộng `H1`** | `Tổng` | — | — | **`5.416`** | **`2.513`** | **`7.929`** | `7.897` `#N/A` + `21` `#REF!` + `11` `#VALUE!` = **`7.929`** *(khớp `100%` QC)* |
| `Spare H2.xlsx` | `Tổng` | `F`, `G`, `H` | `#N/A` | `0` | `4` | `4` | `F`: `2` (`F762`), `G`: `1` (`G762`), `H`: `1` (`H1605`) — đều `<c t="e"><v>#N/A</v></c>` |
| `Spare H2.xlsx` | `Tổng` | `V`, `W` | `#N/A` | `0` | `1.646` | `1.646` | Mỗi cột **`823`** lỗi tĩnh `#N/A` dạng `<c t="e"><v>#N/A</v></c>` (`0` ô `<c t="e"/>` rỗng; vd `V122`, `V147`, `W122`, `W147`) |
| `Spare H2.xlsx` | `Tổng` | `X` | `#N/A` + `#VALUE!` | `0` | `796` | `796` | **`784`** lỗi tĩnh `#N/A` (vd `X12`, `X135`) + **`12`** lỗi tĩnh `#VALUE!` (vd `X686`, `X4492`, `X4493`) — toàn bộ dạng `<c t="e"><v>...</v></c>` |
| `Spare H2.xlsx` | `Tổng` | `Y` | `#N/A` | `1` | `28` | `29` | **1 lỗi động duy nhất H2:** `Y3794 = VLOOKUP(B3794,'[3]T4L2 - H2'!$B$6:$AC$520,28,0)` + **`28`** lỗi tĩnh `#N/A` dạng `<c t="e"><v>#N/A</v></c>` (vd `Y134`) |
| **Cộng `H2`** | `Tổng` | — | — | **`1`** | **`2.474`** | **`2.475`** | `2.463` `#N/A` (`1` động + `2.462` tĩnh) + `12` `#VALUE!` (tĩnh cột `X`) = **`2.475`** *(khớp `100%` QC)* |
| `THEKHO` | `Mã vật tư` | `C`, `D` | `#N/A` | `0` | `7` | `7` | `C`: `3` (`C24609`), `D`: `4` (`D972`) — tĩnh |
| `THEKHO` | `Tồn kho T11` | — | — | `0` | `0` | `0` | Đã bọc `IFERROR(..., "0")` ở mọi ô `G:J`, `L:R` *(che giấu `#N/A` nếu không khớp VLOOKUP)* |
| **Toàn bộ 3 file** | **4 sheet** | — | — | **`5.417`** | **`4.994`** | **`10.411`** | `10.367` `#N/A` + `21` `#REF!` + `23` `#VALUE!` = **`10.411`** (`#DIV/0! = 0`, `#NAME? = 0`, `#NUM! = 0`) |

### 2.2. Kiểm tra toàn bộ công thức `SUM(...)` trên cả 3 Workbook

1. **`THEKHO!Tồn kho tháng 11` – Dòng tổng hợp `R4` (`E4:R4`) thiếu 18 dòng cuối (`R12323–R12340`):**
   - Toàn bộ `14` cột `E4..R4` dùng công thức `=SUM(<Col>5:<Col>12322)` (bỏ sót `R12323–R12340`). Đồng thời dòng chi tiết từ `R5` trở đi có `E = SUM(G:J)` và `F = SUM(L:R)` *(lưu ý OpenXML: các ô dòng cuối `199` ô dùng shared/inline `SUM` đúng phạm vi ngang hàng `G:J` / `L:R`, không thiếu cột)*.
   - **Tổng giá trị thực tế bị bỏ sót ở `18` dòng `R12323–R12340`:**
     - **Cột `E` (`H1`) & kho con `G:J` & cột trung gian `K`:** tổng bị bỏ sót = **`0`** (`E4 = 83.190,394 == SUM(E5:E12340)`).
     - **Cột `F` (`H2`) & cột `R` (`Kho Mới` H2):** tổng bị bỏ sót = **`+1.071`** đơn vị! Cụ thể:
       - `F4` báo cáo **`46.548,27`** vs thực tế `SUM(F5:F12340)` = **`47.619,27`** *(sai lệch `-1.071`)*;
       - `R4` báo cáo **`12.514`** vs thực tế `SUM(R5:R12340)` = **`13.585`** *(sai lệch `-1.071`)*; các kho `L..Q` có phần bỏ sót = `0`.
   - **Danh sách đủ 18/18 dòng có tồn `> 0` bị bỏ sót ngoài `SUM R4` (`100%` thuộc `Kho Mới` HTMV2):** `R12323` (`02-18-971`, `F=2`), `R12324` (`01-17-557`, `F=4`), `R12325` (`01-03-128`, `F=1`), `R12326` (`01-18-5261`, `F=60`), `R12327` (`01-16-373`, `F=12`), `R12328` (`01-16-374`, `F=12`), `R12329` (`01-07-1018`, `F=6`), `R12330` (`01-07-1019`, `F=24`), `R12331` (`01-07-1020`, `F=6`), `R12332` (`01-07-1021`, `F=6`), `R12333` (`01-07-1022`, `F=6`), `R12334` (`01-07-1023`, `F=4`), `R12335` (`01-07-1024`, `F=6`), `R12336` (`01-07-1025`, `F=2`), `R12337` (`01-01-3485`, `F=165`), `R12338` (`01-01-3486`, `F=750`), `R12339` (`01-18-5262`, `F=2`), `R12340` (`01-10-523`, `F=3`). *(Cộng: `2+4+1+60+12+12+6+24+6+6+6+4+6+2+165+750+2+3 = 1.071`).*
2. **`Spare H1.xlsx` & `Spare H2.xlsx`:**
   - `Spare H1!Tổng`: có đúng **`7.554`** ô `SUM` ở cột `U` (`U6..` `=SUM(P{r}:T{r})`), **không** có dòng `SUM` dọc thiếu dòng.
   - `Spare H2!Tổng`: có công thức `SUM` ở cột `S` (`=SUM(N{r}:R{r})`, **`6.325`** ô tổng gồm `159` master/mẫu shared), **không** có dòng `SUM` dọc thiếu dòng.

### 2.3. Kiểm tra toàn bộ `<autoFilter>` & Dòng ẩn

| Workbook / Sheet | Vùng dữ liệu | `<autoFilter ref="...">` | Filter đang bật | Dòng ẩn XML | Số dòng nằm NGOÀI `AutoFilter` & Tác động thực tế |
|---|---|---|---|---:|---|
| `Spare H1.xlsx` (`Tổng`) | `R6–R7817` (`7.812` dòng) | `A5:AK7817` | `<filterColumn colId="28" showButton="0"/>` + `<sortState ref="A10:AK7816">` (`<sortCondition ref="N5:N7817"/>`) *(không ẩn dòng)* | `0` | **`0`** dòng dữ liệu nằm ngoài (`R7818..R7881` là dòng style trống). |
| `Spare H2.xlsx` (`Tổng`) | `R7–R6597` (`6.591` dòng) | `A6:AJ6597` | Không lọc | `0` | **`0`** dòng dữ liệu nằm ngoài (`R6598..R6723` là dòng style trống). |
| `THEKHO` S1 (`Mã vật tư`) | `R5–R24788` (`24.784` dòng) | `A4:D24788` | **`colId=2` (cột `C` Tên VT)** lọc 2 giá trị *Đèn tháp HY-TWBN-220-1* & *HY-TWBN-24-1* | **`24.782`** *(chỉ hiện 6 dòng: R1–R4 + 2 dòng)* | **`0`** dòng ngoài ref, nhưng UI Excel chỉ hiển thị `2/24.784` mã nếu người dùng không bỏ lọc trước khi đọc/export. |
| `THEKHO` S2 (`Tồn kho tháng 11`) | `R5–R12340` (`12.336` dòng) | **`A3:AS12288`** | Không lọc (`filterCols` rỗng) | `0` | **BỎ SÓT `52` DÒNG CUỐI (`R12289–R12340`):** gồm **`29`** dòng có `E > 0` (**tổng `sumE = 299`** ở H1, vd `R12289 ME1235 E=1`, `R12295 01-18-5258 E=4`, `R12296 01-18-5259 E=20`), **`18`** dòng có `F > 0` (**tổng `sumF = 1.071`** ở H2 — trùng đúng `18` dòng ngoài `SUM R4`), và **`5`** dòng `E=0, F=0` (`29 + 18 + 5 = 52`). |

### 2.4. Toàn bộ `10 External Links` & Dải `VLOOKUP` giới hạn

- **Tổng cộng đủ `10` External Links** across 3 workbooks (`H1: 4`, `H2: 3`, `TK: 3`):
  - `H1`: `[1] 10.10.THẺ KHO MỚI HTMV1 T10.2026.xlsx` (`AF`: `4.643` VLOOKUP `B$7:AI$3158` -> lỗi T10 cũ `2.700` ô); `[2] Bảng giá 2018-2026.xlsx` (`X`: `1.903` VLOOKUP `J$10483:N$32136`); `[3] 4. SPARE PART NHÀ MÁY 1- 2023.xlsx` (`H/I/J/K`: `3.235` VLOOKUP `C$8:N$4302`); `[4] 1. SPARE PART NHÀ MÁY HTMV1- 10.2026.xlsx` (`cachedRows=1`).
  - `H2`: `[1] 1.THẺ KHO TỔNG ME HTMV2-THÁNG 11.2026.xlsx` (`AB`: `6.591` VLOOKUP cắt dải **`B$5:L$4184`**); `[2] 1.THẺ KHO TỔNG T11.2026-HTMV1.xlsx` (`AC`: `6.591` VLOOKUP cắt dải **`B$6:I$5522`**); `[3] 10. 02MEYCMH0526-HTMV2 (T4L2).xlsx` (`Y`: `11` VLOOKUP `$B$6:$AC$520`, lỗi `Y3794`).
  - `TK S2`: `[1] 1.THẺ KHO TỔNG T11.2026-HTMV1.xlsx` (`G:J` `$B$6:$H$5706`, `T:Y` `$B$6:$O$5750`); `[2] 1.THẺ KHO TỔNG ME HTMV2-THÁNG 11.2026.xlsx` (`L:R` `$B$5:$K$4347`, `Z:AF` `$B$5:$R$4347`); `[3] 1.THẺ KHO TỔNG ME T12.2025-HTMV1.xlsx` (`AG` tham chiếu cũ/tạm), cộng nội bộ `C/D` -> `'Mã vật tư'!$B$5:$D$26707`.

---

## MỤC 3 – PHÂN LOẠI ĐẦY ĐỦ `1.924` MÃ MỚI `H1` VÀ `1.473` MÃ MỚI `H2` THÀNH 3 NHÓM BẮT BUỘC

- **Thứ tự ưu tiên loại trừ lẫn nhau (`mutually exclusive & collectively exhaustive`):** `Nhóm 2 (2a > 2b > 2c) > Nhóm 3 (3a > 3b > 3c) > Nhóm 1`.
- **Tệp dữ liệu chi tiết:** [CLASSIFICATION_1924_NEW_H1.csv](file:///e:/0000.%20PH%E1%BA%A6N%20M%E1%BB%80M%20KHO/1.%20WMS_PROJECT/06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/CLASSIFICATION_1924_NEW_H1.csv) (`1.924` dòng) & [CLASSIFICATION_1473_NEW_H2.csv](file:///e:/0000.%20PH%E1%BA%A6N%20M%E1%BB%80M%20KHO/1.%20WMS_PROJECT/06_CHECKPOINTS/P0_DEEP_AUDIT_4ITEMS_20261126/CLASSIFICATION_1473_NEW_H2.csv) (`1.473` dòng).

| Nhóm / Nhánh phân loại (`classification_group` / `sub_reason`) | Tập `H1` (`1.924`) | Tập `H2` (`1.473`) | Ý nghĩa & Ví dụ mã + Địa chỉ ô bằng chứng thực tế từ OpenXML |
|---|---:|---:|---|
| **NHÓM 1 (`THUC_SU_CAN_BO_SUNG` – `1_CLEAN_NEW_ITEM`)** | **`1.791`** (`93,09%`) | **`1.269`** (`86,15%`) | Mã sạch, đơn dòng `THEKHO S2`, có tồn `>0`, đủ Tên/ĐVT, `0` trùng biến thể/tên trên Spare đích & không có ở kho đối diện → đủ điều kiện Manager đề xuất nối cuối bảng (`MIN/MAX=TRỐNG`) chờ Admin duyệt (`4a`).<br>• Vd H1: `01-01-023` (`TK!B224`, `E224=2`)<br>• Vd H2: `01-01-004` (`TK!B9803`, `F9803=32`) |
| **NHÓM 2 (`DA_TON_TAI`) – Tổng cộng** | **`2`** (`0,10%`) | **`0`** (`0,00%`) | Đã có mặt dưới dạng biến thể trên chính `Spare` đích (*lưu ý H2: 3 mã nhúng trong `UNASSIGNED` là `01-07-662`, `01-07-663`, `01-ME-389` không nằm trong tập `1.473`*). |
| — `2A_EMBEDDED_IN_UNASSIGNED_MAMOI` | `0` | `0` | Đã quét toàn bộ `766` (H1) / `2.651` (H2) dòng `"Mã mới..."`, `0` mã thuộc `1.924`/`1.473` xuất hiện trong chuỗi `"Mã mới..."`. |
| — `2B_FORMAT_VARIANT_IN_COL_B` | **`1`** | `0` | • Vd H1: **`05-18-430.1`** (`TK!B3638`, **`E3638=4`**) trùng sâu sau khi bỏ dấu `.` với **`Spare H1!Tổng!B7430 = "05-18-4301"`** (**`AC7430=1`**). *Lưu ý đối chiếu Admin: 2 mã khác mô tả kỹ thuật hoàn toàn (`"Đầu bịt làm kín..."` vs `"Van điện từ thuỷ lực R900551703..."`), cần Admin kiểm tra trước khi quyết định gộp hay giữ riêng.* |
| — `2C_MENTIONED_IN_OTHER_COLS` | **`1`** | `0` | • Vd H1: **`01-18-1606`** (`TK!B1993`, **`E1993=2`**) được ghi chú trực tiếp trong **`Spare H1!Tổng!AE4330 = "Tồn 2 ,mã 01-18-1606"`**. |
| **NHÓM 3 (`CHUA_DU_CAN_CU`) – Tổng cộng** | **`131`** (`6,81%`) | **`204`** (`13,85%`) | Cần Admin rà soát trước khi cho bổ sung mới để tránh tạo mã trùng hoặc nhập dữ liệu lỗi từ `THEKHO`. |
| — `3A_EXACT_NAME_MATCH_ON_SPARE` *(khớp tên VT chuẩn trên Spare đích)* | **`9`** | **`5`** | • Vd H1: `01-18-505` (`TK!B9847`, `"Sứ cách điện"`) trùng tên với `H1!B7026 ("01-18-4800")`; `01-ASS85-CĐ` (`TK!B11977`) trùng `H1!B3192..3194`.<br>• Vd H2: **`01-17-144`** (`TK!B117`, `"Aptomat 2P nổi LS 15A, ABS 32C"`) khớp tên ngay dòng **trống mã `Spare H2!Tổng!B141`**; `01-ME-137`, `01-ME-615`, `01-ME-865` khớp các dòng `"Mã mới"` `B3614`, `B5087`, `B1700` trên H2! |
| — `3B_THEKHO_SOURCE_ANOMALY` *(bất thường `THEKHO` / ngoài `SUM`/`AutoFilter`)* | **`19`** | **`20`** | • H1 (`19`): `18` mã nằm ở `R12289..R12322` ngoài `AutoFilter` (vd `ME1235` `R12289`, `01-01-3475` `R12308`) + `1` mã `WHITESPACE` (`01-18-2689`).<br>• H2 (`20`): toàn bộ `18` mã nằm ở `R12323..R12340` ngoài `SUM R4` & `AutoFilter` (vd `02-18-971` `R12323`, `01-01-3485` `R12337`) + `1` `MULTI_ROW_TK_S1` (`01-18-4848` `S1!B24762;B24782`) + `1` `WHITESPACE` (`05-17-1152`). |
| — `3C_EXISTS_IN_OPPOSITE_SPARE` *(đã quản lý tại kho đối diện)* | **`103`** | **`179`** | • Vd H1: `01-01-011` (`TK!B593`, `E=2.3, F=1`) đang có trên `Spare H2!Tổng!B400`.<br>• Vd H2: `01-01-003` (`TK!B10090`, `E=0, F=11`) đang có trên `Spare H1!Tổng!B7108`. |
| **ĐỐI SOÁT TỔNG (`Nhóm 1 + Nhóm 2 + Nhóm 3`)** | **`1.924`** (`100%`) | **`1.473`** (`100%`) | `1.791 + 2 + 131 = 1.924` (H1) \| `1.269 + 0 + 204 = 1.473` (H2) — **`0` mã rơi, `0` trùng lặp** |

---

## MỤC 4 – ĐỀ XUẤT QUY TẮC XỬ LÝ NGOẠI LỆ CHUẨN TRIỂN KHAI WMS (`EX-01` – `EX-16`)

| Mã QT | Nhóm ngoại lệ | Điều kiện phát hiện tự động (Backend) | Quy tắc xử lý Backend & Hiển thị UI | Thẩm quyền duyệt | Ví dụ mã VT & Địa chỉ ô thực tế |
|---|---|---|---|---|---|
| **`EX-01`** | **Mã trùng ở nguồn `THEKHO` S2** | `count(TK S2, normalized_code) >= 2` | Không tự cộng/chọn dòng; giữ `MULTI_ROW_HOLD`; vẫn đánh dấu mọi cặp `(TK, Spare)` có chênh tồn bằng cờ `*_NEQ_*` đưa lên màn hình Preview Admin. | **Admin** | `05-18-2654`: `TK!B6317` (`E=1,F=1`) vs `TK!B6323="05-18-2654 "` (`E=0,F=0`); `01-18-2723` (`TK!R1254,R1255`) |
| **`EX-02`** | **Mã trùng nhiều dòng ở `Spare H1/H2`** | `count(Spare, normalized_code) >= 2` (trừ `"Mã mới..."`) | Bảo toàn `List<RowNumber>`, khóa tự ghi đè & `h2_order_qty_calc = MULTI_ROW_HOLD`; hiển thị cảnh báo nếu `>=1` dòng lệch `THEKHO` để Admin chọn giữ dòng/gộp dòng. | **Admin** | `01-01-3252` (`H2!B5037,B5042,B5043,B5045`); `02-08-134` (`H1!B1127,B1128`); `01-18-2689` (`H2!B1202,B1204`) |
| **`EX-03`** | **Tồn kho âm (`< 0`) tại nguồn** | `TK!E < 0` hoặc `TK!F < 0` hoặc kho con `< 0` | Gắn `NEGATIVE_STOCK_HOLD`; **chặn tuyệt đối** cập nhật đích & chặn tính `SL cần đặt`; phát cảnh báo đỏ khẩn yêu cầu kiểm kê lại kho con. | **Admin + Thủ kho** | `01-18-4255`: `THEKHO!I8364 = -1` (`Kho E9`) -> `E8364 = -1` vs `H1!AC6678 = 0` |
| **`EX-04`** | **Nhãn header dòng `R6` đảo ngược trên `Spare H2`** | Config mapping cố định cho workbook `Spare H2` (`AB=H2`, `AC=H1 ref`) | Backend đọc theo schema Profile v1.1 (`AB` -> `TỒN KHO H2`, `AC` -> `H1 tham khảo`), không phụ thuộc text tiêu đề `H2!AB6="H1"`, `AC6="H2"`; UI hiện chú thích rõ. | **System Profile (Admin khóa)** | `Spare H2!Tổng!AB6="H1"` nhưng thực chất tra `[1]HTMV2`; `AC6="H2"` nhưng tra `[2]HTMV1` (vd `01-18-1520`: `AB383=3`, `AC383=8`) |
| **`EX-05`** | **Thành phần `ES` chưa xác định (`H1+ES`)** | Mọi mã có đích `Spare H1!AC` khi cấu hình `ES_RULE = PENDING` | Gắn `ES_PENDING` & `HOLD_ES_PENDING`; hiển thị số `TK!E` đối chiếu cạnh `H1!AC` ở chế độ cảnh báo, **cấm tuyệt đối** ghi đè `H1!AC` hoặc xuất `SL đặt H1` tự động. | **Owner / Admin** *(chờ chốt quy tắc `ES`)* | `05-18-830-2Z`: `H1!N7577="PS, ASS, ES", T7577=30, AC7577=11` vs `TK!E11802=9`; `02-18-338`: `H1!AC2778=0` vs `TK!E10905=4` |
| **`EX-06`** | **`VLOOKUP` cắt dải (`$4184`/`$5522`) & `IFERROR -> 0`** | Engine parse XML trực tiếp (bỏ đọc cache `VLOOKUP` khi sync từ `THEKHO`) | Backend đọc trực tiếp sheet `Tồn kho tháng 11` bằng khóa `Mã VT` không giới hạn dòng; gắn cảnh báo `H2_EXTLINK_ZERO` nếu giá trị cũ trên `Spare` là `0` do cắt dải. | **Manager xem / Admin duyệt cập nhật** | `01-01-2034` (`TKe2!B4193 > $4184`: `H2!AB5178=0` vs `TK!F10396=12`); `01-01-152` (`TKe1!B5626 > $5522`: `H2!AC4416=0` vs `TK!E8330=12`) |
| **`EX-07`** | **Lỗi công thức & lỗi giá trị tĩnh (`#N/A, #REF!, #VALUE!`)** | XML `<c t="e">` hoặc `<v>` chứa chuỗi lỗi Excel | Không ép lỗi về `0`; gắn `ERROR_SOURCE`; chặn tính toán ở cột bị lỗi nếu thuộc trường lõi (`MIN/MAX/Tồn`), giữ nguyên dữ liệu tham khảo khác. | **Admin** | `H1!AF2975=#N/A`, `X5722=#REF!`, `AB4296=#N/A` (cột MAX); `H2!Y3794=#N/A`, `F762=#N/A`; `TK S1!D972=#N/A` |
| **`EX-08`** | **Vùng `SUM R4` & `AutoFilter` bỏ sót dòng cuối / S1 ẩn lọc** | Quét toàn bộ `<row>` thực tế trong `<sheetData>` XML | Parser bỏ qua dòng tổng `R4`, bỏ qua giới hạn `<autoFilter ref>` và trạng thái `<row hidden="1">`; cảnh báo quản trị khi `SUM R4` lệch thực tế. | **System Parser (tự động) / Admin** | `TK S2!F4:R4 = SUM(5:12322)` sót `18` dòng (`R12323..12340 = +1.071`); `AutoFilter A3:AS12288` sót `52` dòng (`29 E>0=299`, `18 F>0=1.071`); `S1` ẩn `24.782` dòng |
| **`EX-09`** | **Khoảng trắng đầu/cuối & `NBSP` (`\u00A0`)** | `raw_code != normalized_code` (khác space/NBSP/whitespace) | Giữ nguyên `raw_code` trong DB/export; dùng `normalized_code` làm khóa tra cứu; gắn `WHITESPACE_OR_NBSP_DIFF` đưa vào cột `Thông tin cần sửa`. | **Admin duyệt chuẩn hóa** | `02-08-134` (`H1!B1128=" 02-08-134"`); `05-18-3397` (`TK!B671="05-18-3397 "`); `05-17-1152` (`TK!B6523`) |
| **`EX-10`** | **Mã chứa ký tự xuống dòng (`\n`) – Multiline** | `raw_code.Contains("\n") \|\| Contains("\r")` | Bảo toàn nguyên văn `\n` theo chuẩn CSV RFC 4180; gắn cờ `MULTILINE_RAW_CODE` (`111` mã H1 + `B2589` H2) để Admin tách tên VT khỏi cột Mã VT. | **Admin** | `H1!B157` (`"Biến áp NOK-500/1250VA\nIn: 415V..."`); `H2!B2589` (`"Mã mới - \n'01-ME-389"`) |
| **`EX-11`** | **Mã số `0` đầu (`12.804` mã) & Mã thuần số (`71` mã)** | Đọc cell XML qua SharedStrings/Raw String, ép `TEXT 100%` | Cấm parse cột `B` qua kiểu `Number`/`float` làm rơi số `0` đầu (`05-03-127`) hoặc thêm `.0`; xuất Excel giữ `CellType = String`/`@`. | **System Parser (cứng)** | `H1!B6="05-03-127"`, `H2!B7="01-01-2634"`, `H1!B2451="20"`, `H1!B2834="206"` |
| **`EX-12`** | **Dòng `"Mã mới..."`, gõ nhầm `"Mẫ mới"` & dòng trống** | Regex phát hiện `mã mới` / `mẫ mới` / `ma moi` / chuỗi rỗng | Tách riêng vào tập `UNASSIGNED` (`766` H1 + `2.651` H2), không ghép làm khóa tồn kho; đối chiếu tên VT để cảnh báo trùng với mã mới từ `THEKHO` (`Nhóm 3a`). | **Admin** | `H1!B2956="Mẫ mới - T11L1"`; `H2!B141=""` (khớp tên `01-17-144`); `H2!B4158="01-07-662- mã mới"` |
| **`EX-13`** | **Mã mới từ `THEKHO` chưa có trên `Spare` (3 nhóm)** | `NOT IN Spare` & `TK Stock > 0` (`1.924` H1 / `1.473` H2) | Áp thứ tự `Nhóm 2 > Nhóm 3 > Nhóm 1`: **Nhóm 1** → hàng đợi Manager đề xuất nối cuối (`MIN/MAX=TRỐNG`); **Nhóm 2** → đề xuất hợp nhất/sửa mã tại ô sẵn có; **Nhóm 3** → giữ chờ Admin xác minh (`3a/3b/3c`). | **Manager đề xuất → Admin duyệt (`4a`)** | **N1:** `01-01-023` (`TK!B224`); **N2:** `05-18-430.1` vs `H1!B7430`, `01-18-1606` vs `H1!AE4330`; **N3:** `01-17-144` vs `H2!B141`, `01-01-011` (`H2!B400`) |
| **`EX-14`** | **Thiếu ngưỡng `MIN` khi tính `SL cần đặt`** | `MIN` rỗng / null / lỗi (`88` mã H1, **`3.328`** mã H2) | Gắn `H1_MISSING_MIN` / `H2_MISSING_MIN`; **không được tự gán `MIN = 0`**, trả `h2_order_qty_calc = MISSING_MIN_WARN` (nếu đơn dòng) hoặc `NEW_ITEM_NO_MIN`. | **Admin** *(thiết lập `MIN/MAX`)* | `01-01-009` (`H2!Z4043=""`); `01-01-011` (`H2!Z400=""`) — `3.328` dòng H2 khớp |
| **`EX-15`** | **Chênh lệch tồn kho do mốc ngày cập nhật (`05-11`/`16-11`/`25-11`)** | `Abs(Spare_Stock - TK_Stock) > 1e-6` trên mã khớp (`240` mã) | Sinh danh sách đối chiếu **đủ 6 yếu tố** (giá trị cũ, giá trị mới từ `THEKHO`, chênh lệch, nguồn gốc mốc/nguyên nhân `RC1..RC5`) trong màn hình Preview; chỉ cập nhật sau Admin bấm Duyệt (`4a`). | **Admin duyệt (`4a`)** | `01-01-2054` (`H2!AB932=70` vs `TK!F1342=0` → `SL đặt=20`); `01-01-096` (`H2!AC5167=168` → `H1=90 == TK=90`) |
| **`EX-16`** | **Tồn kho chéo tham khảo (`4b`) & Ngưỡng `MIN/MAX` + Danh mục `Tên/ĐVT`** | Áp dụng toàn cục theo `DEC-21 / 4a / 4b` | Cấm tự ghi đè `Spare H1!AD`, `Spare H2!AC`, `MIN/MAX`, `Mã VT`, `Tên VT`, `ĐVT`. Sai khác `Tên VT`/`ĐVT` chỉ xuất vào cột `Thông tin cần sửa` của báo cáo đặt hàng; cột `4b` chỉ hiển thị Read-Only. | **Admin** *(chỉ qua luồng quản trị danh mục riêng)* | `01-18-1520` (`H1!AD2244=3`, `H2!AC383=8`, `H2!Z383=4, AA383=8`); `05-17-273` (lệch mô tả `H1!C3318` vs `TK!C125`) |
