# EXCEL EDGE CASES & ANOMALIES SAMPLE – `HTMV2_v20261125_f9798838`

- **Nhãn nguồn:** `HTMV2` | **SHA-256:** `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` | **Nguyên tắc:** Chỉ trích xuất mẫu biên giới hạn (tối đa 10–15 mẫu/loại), không nạp bảng dữ liệu đầy đủ.

## Sheet: `Tổng` (`visible`)
### 1. Phân tích các cột ứng viên Mã vật tư / Định danh (PENDING xác nhận khóa chính ở P0-T04)
| Cột | Tiêu đề R1–R10 | Ô có DL | Distinct | Khóa trùng | Dòng trùng dư | Text `0...` | NumFmt `0...` | Dư khoảng trắng | Trộn Text+Số |
|---|---|---:|---:|---:|---:|---:|---:|---:|---|
| `B` | R4: 1 / R5: Mã vật tư / R7: 01-01-2634 / R8: 05-03-162 | 6592 | 3928 | 54 | 2664 | 3934 | 0 | 6 | `True` |
| `C` | R1: BẢNG VẬT TƯ DỰ PHÒNG SỬA CHỮA THIẾT BỊ HTMV2 CẬP NHẬT: 05-11... / R4: 6 / R5: Tên vật tư / R7: Ắc quy/ Battery | 6594 | 3698 | 707 | 2847 | 0 | 0 | 836 | `True` |
| `D` | R4: 7 / R5: Đặc điểm kỹ thuật / R7: Mã: J305P-AC Hãng Trojan / R8: L-125 6V 240Ah  Xuất xứ Hàn Quốc | 6592 | 6097 | 115 | 208 | 2 | 0 | 238 | `True` |
| `F` | R4: 9 / R5: Tổng thiết bị sử dụng / R7: xe giáo nâng / R8: 02 máy lau sàn E65 | 6505 | 2099 | 638 | 4019 | 1 | 0 | 386 | `True` |
| `X` | R1: Mã số: / R2: Lần ban hành: Lần 03 / R3: Ngày ban hành: 22/4/2018 / R4: 28 | 5344 | 63 | 32 | 5281 | 0 | 0 | 0 | `True` |
| `Y` | R4: 29 / R5: Mức độ ưu tiên của VT / R7: 2 / R8: 2 | 6210 | 7 | 5 | 6203 | 0 | 0 | 0 | `True` |
- **Mẫu trùng cột `B` (PENDING phân loại trùng hợp lệ vs cần gộp DEC-15):** `Mã mới` (x2291, R:17,18,19,20,21); `Mã mới T10L2` (x75, R:1499,1510,1517,1518,1522); `Mã mới - T7L1` (x51, R:369,1981,2030,2047,2048); `Mã mới T8L2` (x50, R:6350,6351,6352,6353,6354); `MÃ mới T10L1` (x26, R:6506,6507,6508,6509,6510); `Mã mới-T6L1` (x25, R:741,742,912,950,1523); `Mã mới-T3L2` (x24, R:767,768,1056,1233,1422); `Mã mới-T7L2` (x18, R:882,924,925,1051,1250)
- **Mẫu trùng cột `C` (PENDING phân loại trùng hợp lệ vs cần gộp DEC-15):** `Vòng bi /
Bearings` (x159, R:); `Xilanh` (x117, R:); `Aptomat` (x68, R:34,35,36,37,41); `Gioăng` (x66, R:); `Contactor` (x61, R:1841,1842,1843,1844,1845); `Holder` (x56, R:); `Van điện từ` (x50, R:); `XILANH` (x48, R:)
- **Mẫu trùng cột `D` (PENDING phân loại trùng hợp lệ vs cần gộp DEC-15):** `Theo bản vẽ` (x34, R:285,319,320,321,322); `Theo mẫu` (x11, R:1753,1947,3291,3346,3690); `Thông số theo bản vẽ đính kèm` (x7, R:918,919,920,5325,5326); `Gia công theo bản vẽ` (x6, R:219,325,5304,6374,6375); `Ø34 uPVC
Hãng Tiền Phong` (x6, R:3121,3937,4799,4800,4988); `DN50` (x6, R:5429,5445,5453,5467,5486); ` - Theo bản vẽ đính kèm` (x5, R:3624,3625,5125,5126); `Theo bản vẽ trong Catalog` (x4, R:335,348,359)
- **Mẫu trùng cột `F` (PENDING phân loại trùng hợp lệ vs cần gộp DEC-15):** `Tủ điều khiển` (x155, R:87,88,89,90,91); `THIẾT BỊ KIỂM TRA ĐỘ CHỤM BÁNH XE & ÁNH SÁNG` (x142, R:46,48,50,129,140); `Dây chuyền bơm keo kính-Final` (x134, R:173,174,175,189,212); `máy xịt cao áp CE40 Denjet` (x104, R:210,242,268,384,905); `THIẾT BỊ KIỂM TRA PHANH & TỐC ĐỘ` (x80, R:217,596,826,893,906); `GCCK` (x63, R:222,223,224,225,226); `Máy nạp dầu phanh và máy nạp nước làm mát` (x59, R:365,504,505,509,510); `Máy nạp ga ĐH và nạp nước rửa kính` (x59, R:367,506,511,517,532)
- **Mẫu trùng cột `X` (PENDING phân loại trùng hợp lệ vs cần gộp DEC-15):** `30` (x2213, R:17,18,19,20,21); `0` (x2139, R:8,9,24,29,40); `#N/A` (x784, R:13,14,15,23,35); `10-12 tuần` (x33, R:2029,2030,2066,2067,2068); `170` (x17, R:4511,4512,4513,4514,4515); `4-6 tuần` (x14, R:3434,3435,4528,6077,6078); `5 tháng` (x13, R:875,877,878,879,884); `#VALUE!` (x12, R:4492,4493,4495,4496,4497)
- **Mẫu trùng cột `Y` (PENDING phân loại trùng hợp lệ vs cần gộp DEC-15):** `2` (x3267, R:8,9,10,24,26); `1` (x2213, R:13,14,15,16,17); `3` (x566, R:119,133,144,153,171); `0` (x133, R:542,559,566,590,595); `#N/A` (x29, R:182,183,184,285,500)
- **Mẫu Text có số `0` ở đầu (bảo toàn nguyên văn):** `B7`=`01-01-2634` (string_shared); `B8`=`05-03-162` (string_shared); `F8`=`02 máy lau sàn E65` (string_shared); `B9`=`05-03-006` (string_shared); `B10`=`05-03-127` (string_shared); `B11`=`05-03-169` (string_shared); `B12`=`01-18-1398` (string_shared); `B13`=`01-18-1403` (string_shared); `B14`=`01-18-1400` (string_shared); `B15`=`01-18-1399` (string_shared)
- **Mẫu lỗi công thức:** `Y3794`=`#N/A` (`VLOOKUP(B3794,'[3]T4L2 - H2'!$B$6:$AC$520,28,0)`)
- **Mẫu chuỗi dư khoảng trắng đầu/cuối:** `F9`=`[đèn dẫn hướng lối thoát hiểm ]`; `K9`=`[đèn dẫn hướng lối thoát hiểm ]`; `H10`=`[ UPS tủ vận hành robot UBS ]`; `D11`=`[Model: TH6-260
Tahapo 6V-260Ah
hãng: TAHAPO
Xuất xứ: Trung Quốc ]`; `C31`=`[Ampe kìm ]`; `F107`=`[Tủ HFR foam power ]`; `H107`=`[Tủ HFR foam power ]`; `F108`=`[Tủ HFR foam power ]`
- **Mẫu ô số `0` nhập cứng (PENDING quy tắc DEC-14):** `T7`=`0`; `X7`=`0`; `X8`=`0`; `T9`=`0`; `X9`=`0`; `T11`=`0`; `T12`=`0`; `T13`=`0`
- **Mẫu ô công thức trả về `0` (PENDING quy tắc DEC-14):** `AB7`=`0` (`IFERROR(VLOOKUP(B7,'[1]Tồn kho tháng 11.2026'!B$5:L$4184,11,0),0)`); `AC7`=`0` (`IFERROR(VLOOKUP(B7,'[2]Tồn kho T11'!B$6:I$5522,8,0),0)`); `AB8`=`0` (`IFERROR(VLOOKUP(B8,'[1]Tồn kho tháng 11.2026'!B$5:L$4184,11,0),0)`); `AC8`=`0` (`IFERROR(VLOOKUP(B8,'[2]Tồn kho T11'!B$6:I$5522,8,0),0)`); `AB9`=`0` (`IFERROR(VLOOKUP(B9,'[1]Tồn kho tháng 11.2026'!B$5:L$4184,11,0),0)`); `AB10`=`0` (`IFERROR(VLOOKUP(B10,'[1]Tồn kho tháng 11.2026'!B$5:L$4184,11,0),0)`); `AB11`=`0` (`IFERROR(VLOOKUP(B11,'[1]Tồn kho tháng 11.2026'!B$5:L$4184,11,0),0)`); `AC11`=`0` (`IFERROR(VLOOKUP(B11,'[2]Tồn kho T11'!B$6:I$5522,8,0),0)`)

