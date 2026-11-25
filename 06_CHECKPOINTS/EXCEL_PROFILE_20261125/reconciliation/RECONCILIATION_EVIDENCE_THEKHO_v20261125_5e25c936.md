# INDEPENDENT RECONCILIATION EVIDENCE – `THEKHO_v20261125_5e25c936`

- **Phương pháp:** Script đối chiếu độc lập (Split Execution theo Mục 3.3 Protocol v0.2) đọc trực tiếp OpenXML gốc ở chế độ Read-Only để Worker 3 (Mode A) kiểm chứng chéo với Profile.
- **Tệp gốc:** `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` | **Bytes:** `6877702` | **SHA-256:** `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` | **SharedStrings:** `60164` (declared=`60164`)
- **Tổng số sheet:** **2**

## 1. BẢNG ĐẾM ĐỘC LẬP TỪNG SHEET

| # | Tên Sheet | State | Dòng có DL | Dải dòng | Active Cols (Max) | MergeCells | Tổng `<f>` | Lỗi CT | Số 0 cứng | Text `0...` |
|---|---|---|---:|---|---:|---:|---:|---:|---:|---:|
| 1 | `Mã vật tư` | `visible` | 24786 | 1–24788 | 4 (D) | 2 | 0 | 0 | 0 | 23818 |
| 2 | `Tồn kho tháng 11` | `visible` | 12340 | 1–12340 | 34 (AI) | 12 | 183265 | 0 | 7117 | 15850 |

## 2. MẪU ĐỐI CHIẾU CỐ ĐỊNH TỌA ĐỘ TRỰC TIẾP TỪ XML GỐC (25 MẪU)

| Loại mẫu | Sheet | Ô | XML `t` | Format | Công thức `<f>` | Giá trị giải mã |
|---|---|---|---|---|---|---|
| Header | `Mã vật tư` | `A1` | `s` | `General` | `` | `Công ty CP sản xuất ô tô Hyundai  Thành Công Việt Nam` |
| Header | `Mã vật tư` | `C1` | `s` | `General` | `` | `MÃ VẬT TƯ` |
| Header | `Mã vật tư` | `A4` | `s` | `General` | `` | `STT` |
| LeadingZero | `Mã vật tư` | `B7` | `s` | `General` | `` | `01-01-001` |
| LeadingZero | `Mã vật tư` | `B8` | `s` | `General` | `` | `01-01-005` |
| LeadingZero | `Mã vật tư` | `B9` | `s` | `General` | `` | `01-01-006` |
| Error | `Mã vật tư` | `D972` | `e` | `General` | `` | `#N/A` |
| Error | `Mã vật tư` | `D1039` | `e` | `General` | `` | `#N/A` |
| DataRow | `Mã vật tư` | `A50` | `num` | `General` | `` | `47` |
| DataRow | `Mã vật tư` | `B50` | `s` | `General` | `` | `01-01-071` |
| DataRow | `Mã vật tư` | `C50` | `s` | `General` | `` | `SP TX-91 Primer (KAI)-4Kg` |
| Header | `Tồn kho tháng 11` | `A1` | `s` | `BUILTIN_1` | `` | `CÔNG TY CỔ PHẦN SẢN XUẤT Ô TÔ HYUNDAI THÀNH CÔNG VIỆT NAM` |
| Header | `Tồn kho tháng 11` | `C1` | `s` | `General` | `` | `THẺ KHO TỔNG HTMV1+ HTMV2 THÁNG 11-2026` |
| Header | `Tồn kho tháng 11` | `A2` | `s` | `General` | `` | `STT` |
| LeadingZero | `Tồn kho tháng 11` | `B5` | `s` | `General` | `` | `01-18-2958` |
| LeadingZero | `Tồn kho tháng 11` | `Z5` | `str` | `General` | `IFERROR(VLOOKUP(B5,'[2]Tồn kho tháng 11.2026'!$B$5:$R$4347,12,0)," ")` | `05-T1-047` |
| LeadingZero | `Tồn kho tháng 11` | `B6` | `s` | `General` | `` | `05-17-130` |
| Formula | `Tồn kho tháng 11` | `E4` | `num` | `General` | `SUM(E5:E12322)` | `83190.394` |
| Formula | `Tồn kho tháng 11` | `F4` | `num` | `General` | `SUM(F5:F12322)` | `46548.27` |
| Formula | `Tồn kho tháng 11` | `G4` | `num` | `General` | `SUM(G5:G12322)` | `32222.383999999998` |
| ZeroHardcoded | `Tồn kho tháng 11` | `V10` | `num` | `General` | `` | `0` |
| ZeroHardcoded | `Tồn kho tháng 11` | `V14` | `num` | `General` | `` | `0` |
| DataRow | `Tồn kho tháng 11` | `A50` | `num` | `General` | `` | `46` |
| DataRow | `Tồn kho tháng 11` | `B50` | `s` | `General` | `` | `01-18-1398` |
| DataRow | `Tồn kho tháng 11` | `C50` | `str` | `General` | `VLOOKUP(B50,'Mã vật tư'!$B$5:$D$26707,2,0)` | `Adapter HNA-16-04-50-2` |

- **Hậu kiểm SHA-256 sau verify:** `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` (Khớp trước/sau: `True`)
