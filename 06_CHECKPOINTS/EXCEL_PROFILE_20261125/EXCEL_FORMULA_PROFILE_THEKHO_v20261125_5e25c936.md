# EXCEL FORMULA PROFILE – `THEKHO_v20261125_5e25c936`

- **Nhãn nguồn:** `THEKHO` | **SHA-256:** `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` | **VBA/Macro:** `False` | **External Links:** `3` | **Defined Names:** `2`
- **Danh sách External Links (PENDING xác minh nguồn ngoài):**
  - `xl/externalLinks/externalLink1.xml` → `/personal/hangnt1_htmv_vn/Documents/4.%20QUẢN%20LÝ%20VẬT%20TƯ/1.%20Thẻ%20kho/HTMV1/1.THẺ%20KHO%20TỔNG%20T11.2026-HTMV1.xlsx`
  - `xl/externalLinks/externalLink2.xml` → `/personal/hangnt1_htmv_vn/Documents/4.%20QUẢN%20LÝ%20VẬT%20TƯ/1.%20Thẻ%20kho/HTMV2/1.THẺ%20KHO%20TỔNG%20ME%20HTMV2-THÁNG%2011.2026.xlsx`
  - `xl/externalLinks/externalLink3.xml` → `/OneDrive%20-%20CONG%20TY%20CO%20PHAN%20SAN%20XUAT%20O%20TO%20HYUNDAI%20THANH%20CONG%20VIET%20NAM/1-%204.%20QUẢN%20LÝ%20VẬT%20TƯ%20(Nguyen%20Thi%20Hang's%20files)/1.%20Thẻ%20kho/HTMV1/1.THẺ%20KHO%20TỔNG%20ME%20T12.2025-HTMV1.xlsx`
- **Defined Names (mẫu tối đa 15):**
  - `_xlnm._FilterDatabase` (hidden=True): `'Mã vật tư'!$A$4:$D$24788`
  - `_xlnm._FilterDatabase` (hidden=True): `'Tồn kho tháng 11'!$A$3:$AS$12288`

## 1. TỔNG HỢP CÔNG THỨC THEO SHEET

| Sheet | Trạng thái | Tổng CT | Normal | Shared (Master/Slave) | Array | Cached OK / Missing | Cached=0 | Cached='' | Lỗi CT | Nội sheet | Liên sheet | Liên file ngoài |
|---|---|---:|---:|---|---:|---|---:|---:|---:|---:|---:|---:|
| `Mã vật tư` | `visible` | 0 | 0 | 0/0 | 0 | 0/0 | 0 | 0 | 0 | 0 | 0 | 0 |
| `Tồn kho tháng 11` | `visible` | 183265 | 157767 | 428/25070 | 0 | 183265/0 | 33950 | 0 | 0 | 25703 | 21841 | 135721 |

## 2. MẪU CÔNG THỨC (FORMULA PATTERNS) THEO CỘT

### Sheet: `Mã vật tư` (Tổng: 0 ô công thức)
- *Không có công thức trên sheet này.*

### Sheet: `Tồn kho tháng 11` (Tổng: 183265 ô công thức)
- **Tham chiếu liên sheet:** `'Mã vật tư'`
- **Tham chiếu liên workbook (PENDING):** `[1]Tồn kho T11'!, [2]Tồn kho tháng 11.2026'!, [3]Tổng!`

| Cột | Mẫu công thức (Pattern) | Số ô | Dải dòng | Ô mẫu | Công thức nguyên bản | Cached Value |
|---|---|---:|---|---|---|---|
| `C` | `VLOOKUP(B{R},'Mã vật tư'!$B${R}:$D${R},2,0)` | 10920 | 5-12205 | `C5` | `VLOOKUP(B5,'Mã vật tư'!$B$5:$D$26707,2,0)` | ` Bánh xe khóa xoay GH-200-BSF-HUD ` |
| `D` | `VLOOKUP(B{R},'Mã vật tư'!$B${R}:$D${R},3,0)` | 10921 | 5-12205 | `D5` | `VLOOKUP(B5,'Mã vật tư'!$B$5:$D$26707,3,0)` | ` Chiếc` |
| `E` | `SUM(G{R}:J{R})` | 12336 | 5-12340 | `E5` | `SUM(G5:J5)` | `0` |
| `E` | `SUM(E{R}:E{R})` | 1 | 4-4 | `E4` | `SUM(E5:E12322)` | `83190.394` |
| `F` | `SUM(L{R}:R{R})` | 12336 | 5-12340 | `F5` | `SUM(L5:R5)` | `0` |
| `F` | `SUM(F{R}:F{R})` | 1 | 4-4 | `F4` | `SUM(F5:F12322)` | `46548.27` |
| `G` | `IFERROR(VLOOKUP(B{R},'[1]Tồn kho T{R}'!$B${R}:$H${R},4,0),"0")` | 12336 | 5-12340 | `G5` | `IFERROR(VLOOKUP(B5,'[1]Tồn kho T11'!$B$6:$H$5706,4,0),"0")` | `0` |
| `G` | `SUM(G{R}:G{R})` | 1 | 4-4 | `G4` | `SUM(G5:G12322)` | `32222.383999999998` |
| `H` | `IFERROR(VLOOKUP(B{R},'[1]Tồn kho T{R}'!$B${R}:$H${R},6,0),"0")` | 12336 | 5-12340 | `H5` | `IFERROR(VLOOKUP(B5,'[1]Tồn kho T11'!$B$6:$H$5706,6,0),"0")` | `0` |
| `H` | `SUM(H{R}:H{R})` | 1 | 4-4 | `H4` | `SUM(H5:H12322)` | `2632.4` |
| `I` | `IFERROR(VLOOKUP(B{R},'[1]Tồn kho T{R}'!$B${R}:$H${R},7,0),"0")` | 12336 | 5-12340 | `I5` | `IFERROR(VLOOKUP(B5,'[1]Tồn kho T11'!$B$6:$H$5706,7,0),"0")` | `0` |
| `I` | `SUM(I{R}:I{R})` | 1 | 4-4 | `I4` | `SUM(I5:I12322)` | `12036.33` |
| `J` | `IFERROR(VLOOKUP(B{R},'[1]Tồn kho T{R}'!$B${R}:$H${R},5,0),"0")` | 12336 | 5-12340 | `J5` | `IFERROR(VLOOKUP(B5,'[1]Tồn kho T11'!$B$6:$H$5706,5,0),"0")` | `0` |
| `J` | `SUM(J{R}:J{R})` | 1 | 4-4 | `J4` | `SUM(J5:J12322)` | `36299.280000000006` |
| `K` | `C{R}` | 1015 | 722-11897 | `K722` | `C722` | `Bình tích khí nén SMC VBAT20A1-R (đi kèm bộ van an toàn 10ba...` |
| `K` | `SUM(K{R}:K{R})` | 1 | 4-4 | `K4` | `SUM(K5:K12322)` | `17` |
| `L` | `IFERROR(VLOOKUP(B{R},'[2]Tồn kho tháng 11.2026'!$B${R}:$K${R},4,0),"0")` | 12336 | 5-12340 | `L5` | `IFERROR(VLOOKUP(B5,'[2]Tồn kho tháng 11.2026'!$B$5:$K$4347,4,0),"0")` | `0` |
| `L` | `SUM(L{R}:L{R})` | 1 | 4-4 | `L4` | `SUM(L5:L12322)` | `3787` |
| `M` | `IFERROR(VLOOKUP(B{R},'[2]Tồn kho tháng 11.2026'!$B${R}:$K${R},5,0),"0")` | 12336 | 5-12340 | `M5` | `IFERROR(VLOOKUP(B5,'[2]Tồn kho tháng 11.2026'!$B$5:$K$4347,5,0),"0")` | `0` |
| `M` | `SUM(M{R}:M{R})` | 1 | 4-4 | `M4` | `SUM(M5:M12322)` | `2434` |
| `N` | `IFERROR(VLOOKUP(B{R},'[2]Tồn kho tháng 11.2026'!$B${R}:$K${R},6,0),"0")` | 12336 | 5-12340 | `N5` | `IFERROR(VLOOKUP(B5,'[2]Tồn kho tháng 11.2026'!$B$5:$K$4347,6,0),"0")` | `0` |
| `N` | `SUM(N{R}:N{R})` | 1 | 4-4 | `N4` | `SUM(N5:N12322)` | `4351` |
| `O` | `IFERROR(VLOOKUP(B{R},'[2]Tồn kho tháng 11.2026'!$B${R}:$K${R},7,0),"0")` | 12336 | 5-12340 | `O5` | `IFERROR(VLOOKUP(B5,'[2]Tồn kho tháng 11.2026'!$B$5:$K$4347,7,0),"0")` | `0` |
| `O` | `SUM(O{R}:O{R})` | 1 | 4-4 | `O4` | `SUM(O5:O12322)` | `494` |
| `P` | `IFERROR(VLOOKUP(B{R},'[2]Tồn kho tháng 11.2026'!$B${R}:$K${R},8,0),"0")` | 12336 | 5-12340 | `P5` | `IFERROR(VLOOKUP(B5,'[2]Tồn kho tháng 11.2026'!$B$5:$K$4347,8,0),"0")` | `0` |
| `P` | `SUM(P{R}:P{R})` | 1 | 4-4 | `P4` | `SUM(P5:P12322)` | `7` |
| `Q` | `IFERROR(VLOOKUP(B{R},'[2]Tồn kho tháng 11.2026'!$B${R}:$K${R},9,0),"0")` | 12336 | 5-12340 | `Q5` | `IFERROR(VLOOKUP(B5,'[2]Tồn kho tháng 11.2026'!$B$5:$K$4347,9,0),"0")` | `0` |
| `Q` | `SUM(Q{R}:Q{R})` | 1 | 4-4 | `Q4` | `SUM(Q5:Q12322)` | `22961.27` |
| `R` | `IFERROR(VLOOKUP(B{R},'[2]Tồn kho tháng 11.2026'!$B${R}:$K${R},10,0),"0")` | 12336 | 5-12340 | `R5` | `IFERROR(VLOOKUP(B5,'[2]Tồn kho tháng 11.2026'!$B$5:$K$4347,10,0),"0")` | `0` |
| `R` | `SUM(R{R}:R{R})` | 1 | 4-4 | `R4` | `SUM(R5:R12322)` | `12514` |
| `T` | `IFERROR(VLOOKUP(B{R},'[1]Tồn kho T{R}'!$B${R}:$O${R},9,0)," ")` | 2 | 6-12322 | `T6` | `IFERROR(VLOOKUP(B6,'[1]Tồn kho T11'!$B$6:$O$5750,9,0)," ")` | `15-T2-22` |
| `U` | `IFERROR(VLOOKUP(B{R},'[1]Tồn kho T{R}'!$B${R}:$O${R},10,0),"")` | 2 | 6-12322 | `U6` | `IFERROR(VLOOKUP(B6,'[1]Tồn kho T11'!$B$6:$O$5750,10,0),"")` | `Dự phòng cho đầu đốt dầu RL70` |
| `V` | `IFERROR(VLOOKUP(B{R},'[1]Tồn kho T{R}'!$B${R}:$O${R},11,0)," ")` | 2 | 6-12322 | `V6` | `IFERROR(VLOOKUP(B6,'[1]Tồn kho T11'!$B$6:$O$5750,11,0)," ")` | `0` |
| `W` | `IFERROR(VLOOKUP(B{R},'[1]Tồn kho T{R}'!$B${R}:$O${R},12,0)," ")` | 2 | 6-12322 | `W6` | `IFERROR(VLOOKUP(B6,'[1]Tồn kho T11'!$B$6:$O$5750,12,0)," ")` | `PS` |
| `X` | `IFERROR(VLOOKUP(B{R},'[1]Tồn kho T{R}'!$B${R}:$O${R},13,0)," ")` | 2 | 6-12322 | `X6` | `IFERROR(VLOOKUP(B6,'[1]Tồn kho T11'!$B$6:$O$5750,13,0)," ")` | `DP` |
| `Y` | `IFERROR(VLOOKUP(B{R},'[1]Tồn kho T{R}'!$B${R}:$O${R},14,0)," ")` | 2 | 6-12322 | `Y6` | `IFERROR(VLOOKUP(B6,'[1]Tồn kho T11'!$B$6:$O$5750,14,0)," ")` | `44268` |
| `Z` | `IFERROR(VLOOKUP(B{R},'[2]Tồn kho tháng 11.2026'!$B${R}:$R${R},12,0)," ")` | 2 | 5-12340 | `Z5` | `IFERROR(VLOOKUP(B5,'[2]Tồn kho tháng 11.2026'!$B$5:$R$4347,12,0)," ")` | `05-T1-047` |
| `AA` | `IFERROR(VLOOKUP(B{R},'[2]Tồn kho tháng 11.2026'!$B${R}:$R${R},13,0)," ")` | 2 | 5-12340 | `AA5` | `IFERROR(VLOOKUP(B5,'[2]Tồn kho tháng 11.2026'!$B$5:$R$4347,13,0)," ")` | `Dùng chung` |
| `AB` | `IFERROR(VLOOKUP(B{R},'[2]Tồn kho tháng 11.2026'!$B${R}:$R${R},14,0)," ")` | 2 | 5-12340 | `AB5` | `IFERROR(VLOOKUP(B5,'[2]Tồn kho tháng 11.2026'!$B$5:$R$4347,14,0)," ")` | `Sơn` |
| `AC` | `IFERROR(VLOOKUP(B{R},'[2]Tồn kho tháng 11.2026'!$B${R}:$R${R},15,0)," ")` | 2 | 5-12340 | `AC5` | `IFERROR(VLOOKUP(B5,'[2]Tồn kho tháng 11.2026'!$B$5:$R$4347,15,0)," ")` | `PS` |
| `AD` | `IFERROR(VLOOKUP(B{R},'[2]Tồn kho tháng 11.2026'!$B${R}:$R${R},16,0)," ")` | 2 | 5-12340 | `AD5` | `IFERROR(VLOOKUP(B5,'[2]Tồn kho tháng 11.2026'!$B$5:$R$4347,16,0)," ")` | `CTLM` |
| `AF` | `IFERROR(VLOOKUP(B{R},'[2]Tồn kho tháng 11.2026'!$B${R}:$R${R},17,0)," ")` | 2 | 5-12340 | `AF5` | `IFERROR(VLOOKUP(B5,'[2]Tồn kho tháng 11.2026'!$B$5:$R$4347,17,0)," ")` | `45721` |
| `AG` | `IFERROR(VLOOKUP($B{R},[3]Tổng!$B${R}:$AN${R},9,0),0)` | 1 | 10090-10090 | `AG10090` | `IFERROR(VLOOKUP($B10090,[3]Tổng!$B$9:$AN$66830,9,0),0)` | `0` |
| `AH` | `AG{R}=E{R}` | 1 | 10090-10090 | `AH10090` | `AG10090=E10090` | `TRUE` |
| `AI` | `E{R}-AG{R}` | 1 | 10090-10090 | `AI10090` | `E10090-AG10090` | `0` |

