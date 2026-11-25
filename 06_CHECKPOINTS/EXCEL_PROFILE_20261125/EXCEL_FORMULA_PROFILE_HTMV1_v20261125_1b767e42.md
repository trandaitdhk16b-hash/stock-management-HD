# EXCEL FORMULA PROFILE – `HTMV1_v20261125_1b767e42`

- **Nhãn nguồn:** `HTMV1` | **SHA-256:** `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922` | **VBA/Macro:** `False` | **External Links:** `4` | **Defined Names:** `2`
- **Danh sách External Links (PENDING xác minh nguồn ngoài):**
  - `xl/externalLinks/externalLink1.xml` → `/3.%20DỮ%20LIỆU%20(D)/5.%20DỮ%20LIỆU%20NĂM/26.%202026/3.%20BÁO%20CÁO/T10/10.10.THẺ%20KHO%20MỚI%20HTMV1%20T10.2026.xlsx`
  - `xl/externalLinks/externalLink2.xml` → `/3.%20DỮ%20LIỆU%20(D)/1.%20VẬT%20TƯ/14.%20CHI%20PHÍ/2.%20Đơn%20giá/Bảng%20giá%202018-2026.xlsx`
  - `xl/externalLinks/externalLink3.xml` → `/3.%20DỮ%20LIỆU%20(D)/1.%20VẬT%20TƯ/10.%20DỰ%20PHÒNG-%20TỒN%20MIN%20MAX/2023/4.%20SPARE%20PART%20NHÀ%20MÁY%201-%202023.xlsx`
  - `xl/externalLinks/externalLink4.xml` → `https://htmvvn-my.sharepoint.com/personal/hangnt1_htmv_vn/Documents/4.%20QUẢN%20LÝ%20VẬT%20TƯ/7.%20Spare%20part/1.%20SPARE%20PART%20NHÀ%20MÁY%20HTMV1-%2010.2026.xlsx`
- **Defined Names (mẫu tối đa 15):**
  - `_xlnm._FilterDatabase` (hidden=True): `Tổng!$A$5:$AK$7817`
  - `MA_VT` (hidden=False): `#REF!`

## 1. TỔNG HỢP CÔNG THỨC THEO SHEET

| Sheet | Trạng thái | Tổng CT | Normal | Shared (Master/Slave) | Array | Cached OK / Missing | Cached=0 | Cached='' | Lỗi CT | Nội sheet | Liên sheet | Liên file ngoài |
|---|---|---:|---:|---|---:|---|---:|---:|---:|---:|---:|---:|
| `Tổng` | `visible` | 21997 | 21997 | 0/0 | 0 | 21997/0 | 5586 | 0 | 5416 | 12216 | 0 | 9781 |

## 2. MẪU CÔNG THỨC (FORMULA PATTERNS) THEO CỘT

### Sheet: `Tổng` (Tổng: 21997 ô công thức)
- **Tham chiếu liên workbook (PENDING):** `[3]Xây dựng tồn min T6'!, [2]Sheet1!, [1]Tồn cuối'!`

| Cột | Mẫu công thức (Pattern) | Số ô | Dải dòng | Ô mẫu | Công thức nguyên bản | Cached Value |
|---|---|---:|---|---|---|---|
| `H` | `IFERROR(VLOOKUP(B{R},'[3]Xây dựng tồn min T{R}'!C${R}:N${R},7,0),0)` | 936 | 19-7610 | `H19` | `IFERROR(VLOOKUP(B19,'[3]Xây dựng tồn min T6'!C$8:N$4302,7,0),0)` | `Tủ điều khiển nóc ADHC, Tủ điều khiển Robot HS220: Hi5a-N00` |
| `I` | `IFERROR(VLOOKUP(B{R},'[3]Xây dựng tồn min T{R}'!C${R}:N${R},8,0),0)` | 1169 | 6-7568 | `I6` | `IFERROR(VLOOKUP(B6,'[3]Xây dựng tồn min T6'!C$8:N$4302,8,0),0)` | `Hệ thống báo Gas xưởng Sơn` |
| `J` | `IFERROR(VLOOKUP(B{R},'[3]Xây dựng tồn min T{R}'!C${R}:N${R},9,0),0)` | 766 | 10-7574 | `J10` | `IFERROR(VLOOKUP(B10,'[3]Xây dựng tồn min T6'!C$8:N$4302,9,0),0)` | `Động cơ băng tải final` |
| `K` | `IFERROR(VLOOKUP(B{R},'[3]Xây dựng tồn min T{R}'!C${R}:N${R},10,0),0)` | 364 | 46-7571 | `K46` | `IFERROR(VLOOKUP(B46,'[3]Xây dựng tồn min T6'!C$8:N$4302,10,0),0)` | `TBA1 2 3 5` |
| `U` | `SUM(P{R}:T{R})` | 7554 | 6-7629 | `U6` | `SUM(P6:T6)` | `16` |
| `X` | `IFERROR(VLOOKUP(B{R},[2]Sheet1!J${R}:N${R},5,0),0)` | 1902 | 10-7626 | `X10` | `IFERROR(VLOOKUP(B10,[2]Sheet1!J$10483:N$32136,5,0),0)` | `0` |
| `X` | `#REF!` | 16 | 5722-7602 | `X5722` | `#REF!` | `#REF!` |
| `X` | `IFERROR(VLOOKUP(#REF!,[2]Sheet1!J${R}:N${R},5,0),0)` | 1 | 3518-3518 | `X3518` | `IFERROR(VLOOKUP(#REF!,[2]Sheet1!J$10483:N$32136,5,0),0)` | `0` |
| `X` | `220*22000` | 1 | 4282-4282 | `X4282` | `220*22000` | `4840000` |
| `X` | `211.2*22000` | 1 | 5020-5020 | `X5020` | `211.2*22000` | `4646400` |
| `AE` | `COUNTIF($B${R}:$B${R},B{R})` | 1 | 4669-4669 | `AE4669` | `COUNTIF($B$7:$B$7631,B4669)` | `1` |
| `AF` | `VLOOKUP(B{R},'[1]Tồn cuối'!B${R}:AI${R},34,0)` | 4641 | 2975-7629 | `AF2975` | `VLOOKUP(B2975,'[1]Tồn cuối'!B$7:AI$3158,34,0)` | `#N/A` |
| `AF` | `VLOOKUP(#REF!,'[1]Tồn cuối'!B${R}:AI${R},34,0)` | 2 | 3002-3518 | `AF3002` | `VLOOKUP(#REF!,'[1]Tồn cuối'!B$7:AI$3158,34,0)` | `#REF!` |
| `AG` | `AB{R}-AF{R}` | 4643 | 2975-7629 | `AG2975` | `AB2975-AF2975` | `#N/A` |

