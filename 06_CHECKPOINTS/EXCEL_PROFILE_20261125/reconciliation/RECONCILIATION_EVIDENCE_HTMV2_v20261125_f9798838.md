# INDEPENDENT RECONCILIATION EVIDENCE – `HTMV2_v20261125_f9798838`

- **Phương pháp:** Script đối chiếu độc lập (Split Execution theo Mục 3.3 Protocol v0.2) đọc trực tiếp OpenXML gốc ở chế độ Read-Only để Worker 3 (Mode A) kiểm chứng chéo với Profile.
- **Tệp gốc:** `Spare H2.xlsx` | **Bytes:** `2224607` | **SHA-256:** `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` | **SharedStrings:** `17604` (declared=`17604`)
- **Tổng số sheet:** **1**

## 1. BẢNG ĐẾM ĐỘC LẬP TỪNG SHEET

| # | Tên Sheet | State | Dòng có DL | Dải dòng | Active Cols (Max) | MergeCells | Tổng `<f>` | Lỗi CT | Số 0 cứng | Text `0...` |
|---|---|---|---:|---|---:|---:|---:|---:|---:|---:|
| 1 | `Tổng` | `visible` | 6597 | 1–6597 | 36 (AJ) | 28 | 19520 | 1 | 8104 | 3937 |

## 2. MẪU ĐỐI CHIẾU CỐ ĐỊNH TỌA ĐỘ TRỰC TIẾP TỪ XML GỐC (16 MẪU)

| Loại mẫu | Sheet | Ô | XML `t` | Format | Công thức `<f>` | Giá trị giải mã |
|---|---|---|---|---|---|---|
| Header | `Tổng` | `A1` | `s` | `General` | `` | `CÔNG TY CP SX Ô TÔ HYUNDAI THÀNH CÔNG VIỆT NAM` |
| Header | `Tổng` | `C1` | `s` | `General` | `` | `BẢNG VẬT TƯ DỰ PHÒNG SỬA CHỮA THIẾT BỊ HTMV2 CẬP NHẬT: 05-11-2026` |
| Header | `Tổng` | `X1` | `s` | `BUILTIN_9` | `` | `Mã số:` |
| LeadingZero | `Tổng` | `B7` | `s` | `General` | `` | `01-01-2634` |
| LeadingZero | `Tổng` | `B8` | `s` | `General` | `` | `05-03-162` |
| LeadingZero | `Tổng` | `F8` | `s` | `General` | `` | `02 máy lau sàn E65` |
| Formula | `Tổng` | `S7` | `num` | `General` | `SUM(N7:R7)` | `4` |
| Formula | `Tổng` | `AB7` | `num` | `General` | `IFERROR(VLOOKUP(B7,'[1]Tồn kho tháng 11.2026'!B$5:L$4184,11,0),0)` | `0` |
| Formula | `Tổng` | `AC7` | `num` | `General` | `IFERROR(VLOOKUP(B7,'[2]Tồn kho T11'!B$6:I$5522,8,0),0)` | `0` |
| ZeroHardcoded | `Tổng` | `T7` | `num` | `General` | `` | `0` |
| ZeroHardcoded | `Tổng` | `X7` | `num` | `General` | `` | `0` |
| Error | `Tổng` | `X12` | `e` | `General` | `` | `#N/A` |
| Error | `Tổng` | `X13` | `e` | `General` | `` | `#N/A` |
| DataRow | `Tổng` | `A50` | `num` | `General` | `` | `73` |
| DataRow | `Tổng` | `B50` | `s` | `General` | `` | `Mã mới` |
| DataRow | `Tổng` | `C50` | `s` | `_(* #,##0_);_(* \(#,##0\);_(* "-"_);_(@_)` | `` | `Aptomat` |

- **Hậu kiểm SHA-256 sau verify:** `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` (Khớp trước/sau: `True`)
