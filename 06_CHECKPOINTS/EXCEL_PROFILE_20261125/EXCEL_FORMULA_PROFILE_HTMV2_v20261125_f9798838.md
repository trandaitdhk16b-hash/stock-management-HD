# EXCEL FORMULA PROFILE – `HTMV2_v20261125_f9798838`

- **Nhãn nguồn:** `HTMV2` | **SHA-256:** `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` | **VBA/Macro:** `False` | **External Links:** `3` | **Defined Names:** `1`
- **Danh sách External Links (PENDING xác minh nguồn ngoài):**
  - `xl/externalLinks/externalLink1.xml` → `https://htmvvn-my.sharepoint.com/personal/hangnt1_htmv_vn/Documents/4.%20QUẢN%20LÝ%20VẬT%20TƯ/1.%20Thẻ%20kho/HTMV2/1.THẺ%20KHO%20TỔNG%20ME%20HTMV2-THÁNG%2011.2026.xlsx`
  - `xl/externalLinks/externalLink2.xml` → `https://htmvvn-my.sharepoint.com/personal/hangnt1_htmv_vn/Documents/4.%20QUẢN%20LÝ%20VẬT%20TƯ/1.%20Thẻ%20kho/HTMV1/1.THẺ%20KHO%20TỔNG%20T11.2026-HTMV1.xlsx`
  - `xl/externalLinks/externalLink3.xml` → `file:///\\BD9DC7F3\10.%2002MEYCMH0526-HTMV2%20(T4L2).xlsx`
- **Defined Names (mẫu tối đa 15):**
  - `_xlnm._FilterDatabase` (hidden=True): `Tổng!$A$6:$AJ$6597`

## 1. TỔNG HỢP CÔNG THỨC THEO SHEET

| Sheet | Trạng thái | Tổng CT | Normal | Shared (Master/Slave) | Array | Cached OK / Missing | Cached=0 | Cached='' | Lỗi CT | Nội sheet | Liên sheet | Liên file ngoài |
|---|---|---:|---:|---|---:|---|---:|---:|---:|---:|---:|---:|
| `Tổng` | `visible` | 19520 | 13195 | 159/6166 | 0 | 19520/0 | 10725 | 0 | 1 | 6327 | 0 | 13193 |

## 2. MẪU CÔNG THỨC (FORMULA PATTERNS) THEO CỘT

### Sheet: `Tổng` (Tổng: 19520 ô công thức)
- **Tham chiếu liên workbook (PENDING):** `[1]Tồn kho tháng 11.2026'!, [2]Tồn kho T11'!, [3]T4L2 - H2'!`

| Cột | Mẫu công thức (Pattern) | Số ô | Dải dòng | Ô mẫu | Công thức nguyên bản | Cached Value |
|---|---|---:|---|---|---|---|
| `O` | `4+32` | 1 | 3161-3161 | `O3161` | `4+32` | `36` |
| `O` | `33+100` | 1 | 6049-6049 | `O6049` | `33+100` | `133` |
| `S` | `SUM(N{R}:R{R})` | 6325 | 7-6504 | `S7` | `SUM(N7:R7)` | `4` |
| `Y` | `VLOOKUP(B{R},'[3]T{R}L{R} - H{R}'!$B${R}:$AC${R},28,0)` | 11 | 298-6114 | `Y298` | `VLOOKUP(B298,'[3]T4L2 - H2'!$B$6:$AC$520,28,0)` | `1` |
| `AB` | `IFERROR(VLOOKUP(B{R},'[1]Tồn kho tháng 11.2026'!B${R}:L${R},11,0),0)` | 6591 | 7-6597 | `AB7` | `IFERROR(VLOOKUP(B7,'[1]Tồn kho tháng 11.2026'!B$5:L$4184,11,0),0)` | `0` |
| `AC` | `IFERROR(VLOOKUP(B{R},'[2]Tồn kho T{R}'!B${R}:I${R},8,0),0)` | 6591 | 7-6597 | `AC7` | `IFERROR(VLOOKUP(B7,'[2]Tồn kho T11'!B$6:I$5522,8,0),0)` | `0` |

