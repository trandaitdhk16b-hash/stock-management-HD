# EXCEL EDGE CASES & ANOMALIES SAMPLE – `THEKHO_v20261125_5e25c936`

- **Nhãn nguồn:** `THEKHO` | **SHA-256:** `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` | **Nguyên tắc:** Chỉ trích xuất mẫu biên giới hạn (tối đa 10–15 mẫu/loại), không nạp bảng dữ liệu đầy đủ.

## Sheet: `Mã vật tư` (`visible`)
### 1. Phân tích các cột ứng viên Mã vật tư / Định danh (PENDING xác nhận khóa chính ở P0-T04)
| Cột | Tiêu đề R1–R10 | Ô có DL | Distinct | Khóa trùng | Dòng trùng dư | Text `0...` | NumFmt `0...` | Dư khoảng trắng | Trộn Text+Số |
|---|---|---:|---:|---:|---:|---:|---:|---:|---|
| `B` | R4: Mã vật tư / Item No  / R5: 2563103750 / R6:  04-18-609 / R7: 01-01-001 | 24785 | 24762 | 23 | 23 | 23815 | 0 | 39 | `True` |
| `C` | R1: MÃ VẬT TƯ / R4: Tên vật tư / Item  / R5: Fitting-Coolant Inlet 2563103750 / R6: Máy tính Dell Vostro 3668MT PWVK41 Core i5 + màn hình Dell E... | 24786 | 23550 | 142 | 147 | 3 | 0 | 682 | `False` |
- **Mẫu trùng cột `B` (PENDING phân loại trùng hợp lệ vs cần gộp DEC-15):** `01-01-1042` (x2, R:24763); `01-08-048` (x2, R:24777); `05-17-273` (x2, R:24778); `05-18-332` (x2, R:24774); `01-01-354` (x2, R:24787); `01-18-1829` (x2, R:23767); `02-16-313` (x2, R:15593); `05-18-3085` (x2, R:24775)
- **Mẫu trùng cột `C` (PENDING phân loại trùng hợp lệ vs cần gộp DEC-15):** `Chổi than máy mài` (x4, R:6662,6663,6664); `Bút chì đánh dấu lỗi sơn (Bút chì sáp)` (x3, R:10841,10845); `Băng keo 2 mặt 3M 55256` (x3, R:10853,19785); `#N/A` (x3, R:24611,24643); `Khẩu trang diệt kim (60% cottion, 40%PE)` (x2, R:5043); `Bulong ecu M10x120` (x2, R:835); `Lọc gió máy nén khí SA-K7302/1A` (x2, R:20485); `Dây điện 1x2.5` (x2, R:20584)
- **Mẫu Text có số `0` ở đầu (bảo toàn nguyên văn):** `B7`=`01-01-001` (string_shared); `B8`=`01-01-005` (string_shared); `B9`=`01-01-006` (string_shared); `B10`=`01-01-008` (string_shared); `B11`=`01-01-008-34HF` (string_shared); `B12`=`01-01-010` (string_shared); `B13`=`01-01-011` (string_shared); `B14`=`01-01-013` (string_shared); `B15`=`01-01-014` (string_shared); `B16`=`01-01-019` (string_shared)
- **Mẫu chuỗi dư khoảng trắng đầu/cuối:** `B4`=`[Mã vật tư / Item No ]`; `C4`=`[Tên vật tư / Item ]`; `D5`=`[Chiếc ]`; `B6`=`[ 04-18-609]`; `D6`=`[Bộ ]`; `D15`=`[Chiếc ]`; `D16`=`[Bộ ]`; `D65`=`[Chiếc ]`

## Sheet: `Tồn kho tháng 11` (`visible`)
### 1. Phân tích các cột ứng viên Mã vật tư / Định danh (PENDING xác nhận khóa chính ở P0-T04)
| Cột | Tiêu đề R1–R10 | Ô có DL | Distinct | Khóa trùng | Dòng trùng dư | Text `0...` | NumFmt `0...` | Dư khoảng trắng | Trộn Text+Số |
|---|---|---:|---:|---:|---:|---:|---:|---:|---|
| `B` | R2: Mã VT / R5: 01-18-2958 / R6: 05-17-130 / R7: 05-18-4096 | 12337 | 12337 | 0 | 0 | 11660 | 0 | 4 | `False` |
| `C` | R1: THẺ KHO TỔNG HTMV1+ HTMV2 THÁNG 11-2026 / R2: Tên vật tư / R5:  Bánh xe khóa xoay GH-200-BSF-HUD  / R6:  Bơm dầu Suntec AL75C | 12338 | 11494 | 6 | 6 | 0 | 0 | 43 | `False` |
| `T` | R2: NỘI DUNG H1 / R3: Vị trí / R5:   / R6: 15-T2-22 | 12320 | 2518 | 1169 | 9802 | 1153 | 0 | 57 | `True` |
| `Y` | R3: Thời gian nhập / R5:   / R6: 44268 / R7: 45888 | 12319 | 1229 | 668 | 11090 | 33 | 0 | 2 | `False` |
| `Z` | R2: NỘI DUNG H2 / R3: Vị trí / R5: 05-T1-047 / R6:   | 12338 | 1564 | 785 | 10774 | 2998 | 0 | 4 | `True` |
| `AF` | R3: Thời gian nhập / R5: 45721 / R6:   / R7:   | 12337 | 607 | 383 | 11730 | 6 | 0 | 1 | `False` |
- **Mẫu trùng cột `C` (PENDING phân loại trùng hợp lệ vs cần gộp DEC-15):** `Bộ tua vít sao lỗ 8 chi tiết TOPTUL GAAT0807` (x2, R:12214); `Chi tiết số 142 đầu nén Graco N65LN2 P/n: 104130 (máy bơm keo)` (x2, R:2569); `Chổi quét tiếp điện 3 pha 60A` (x2, R:2814); `Đầu nối hộp điện PG11` (x2, R:3951); `Dây điện 1x2.5` (x2, R:4503); `Packing O-Ring-156698` (x2, R:8461)
- **Mẫu trùng cột `T` (PENDING phân loại trùng hợp lệ vs cần gộp DEC-15):** ` ` (x6683, R:8,9,17,20,21); `0` (x635, R:36,38,44,45,79); `ES` (x93, R:722,903,1066,1067,1068); `Tủ  CCDC 01` (x73, R:1024,1302,1306,1359,1387); `Kho sắt` (x70, R:240,6390,6434,6436,6893); `19-T4-05` (x46, R:); `30-T2-10.1` (x21, R:); ` Tủ TL 1-T2` (x17, R:436,908,1150,1153,1163)
- **Mẫu trùng cột `Y` (PENDING phân loại trùng hợp lệ vs cần gộp DEC-15):** ` ` (x6683, R:8,9,17,20,21); `0` (x1349, R:18,19,22,23,24); `46022` (x72, R:1067,1068,1069,1070,1072); `46303` (x67, R:134,676,679,1514,1566); `46342` (x51, R:2097,4885,4907,4926,4929); `45672` (x50, R:); `43831` (x49, R:131,278,282,824,970); `44504` (x41, R:255,275,2529,2572,2584)
- **Mẫu trùng cột `Z` (PENDING phân loại trùng hợp lệ vs cần gộp DEC-15):** ` ` (x8144, R:7,9,10,11,12); `0` (x907, R:45,47,48,50,53); `Kho sắt` (x67, R:); `Tủ 01-T3` (x34, R:910,1287,2426,7575,7576); `Khu nhập hàng` (x24, R:538,2599,3253,4216,4231); `Tủ HC 03` (x15, R:); `Tủ HC 02` (x15, R:); `Tủ 01-T4` (x14, R:878,887,1291,1326,2298)
- **Mẫu trùng cột `AF` (PENDING phân loại trùng hợp lệ vs cần gộp DEC-15):** ` ` (x8169, R:7,9,10,11,12); `44805` (x699, R:45,47,48,50,53); `44774` (x352, R:244,528,544,635,640); `0` (x133, R:113,114,149,168,223); `44994` (x122, R:180,797,817,1103,1171); `46311` (x55, R:692,1379,1483,1844,1880); `44932` (x49, R:1368,1369,1395,1883,1884); `44944` (x48, R:1012,1013,1014,1015,1016)
- **Mẫu Text có số `0` ở đầu (bảo toàn nguyên văn):** `B5`=`01-18-2958` (string_shared); `Z5`=`05-T1-047` (string_formula_result); `B6`=`05-17-130` (string_shared); `B7`=`05-18-4096` (string_shared); `B8`=`01-18-3388` (string_shared); `Z8`=`07-T1-013` (string_shared); `B9`=`02-03-133` (string_shared); `B10`=`05-17-003` (string_shared); `B11`=`01-01-429` (string_shared); `B12`=`01-18-537` (string_shared)
- **Mẫu chuỗi dư khoảng trắng đầu/cuối:** `V12`=`[Thắng ]`; `V13`=`[Thắng ]`; `U16`=`[Dùng chung Robot ]`; `AA49`=`[Dự phòng cho súng hàn Robot ]`; `AB61`=`[  Tám    ]`; `AB62`=`[  Tám    ]`; `D63`=`[Chiếc ]`; `AA100`=`[Dự phòng cơ sở hạ tầng,thiết bị ]`
- **Mẫu ô số `0` nhập cứng (`PENDING` quy tắc `DEC-14`):** `V10`=`0`; `V14`=`0`; `V15`=`0`; `Y15`=`0`; `V16`=`0`; `AB17`=`0`; `V18`=`0`; `Y18`=`0`
- **Mẫu ô công thức trả về `0` (`PENDING` quy tắc `DEC-14`):** `E5`=`0` (`SUM(G5:J5)`); `F5`=`0` (`SUM(L5:R5)`); `F6`=`0` (`[shared-slave of F5: SUM(L5:R5)]`); `G6`=`0` (`IFERROR(VLOOKUP(B6,'[1]Tồn kho T11'!$B$6:$H$5706,4,0),"0")`); `H6`=`0` (`IFERROR(VLOOKUP(B6,'[1]Tồn kho T11'!$B$6:$H$5706,6,0),"0")`); `I6`=`0` (`IFERROR(VLOOKUP(B6,'[1]Tồn kho T11'!$B$6:$H$5706,7,0),"0")`); `V6`=`0` (`IFERROR(VLOOKUP(B6,'[1]Tồn kho T11'!$B$6:$O$5750,11,0)," ")`); `F7`=`0` (`[shared-slave of F5: SUM(L5:R5)]`)

