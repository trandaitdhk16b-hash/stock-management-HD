# INDEPENDENT RECONCILIATION EVIDENCE – `HTMV1_v20261125_1b767e42`

- **Phương pháp:** Script đối chiếu độc lập (Split Execution theo Mục 3.3 Protocol v0.2) đọc trực tiếp OpenXML gốc ở chế độ Read-Only để Worker 3 (Mode A) kiểm chứng chéo với Profile.
- **Tệp gốc:** `Spare H1.xlsx` | **Bytes:** `4170027` | **SHA-256:** `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922` | **SharedStrings:** `25305` (declared=`25305`)
- **Tổng số sheet:** **1**

## 1. BẢNG ĐẾM ĐỘC LẬP TỪNG SHEET

| # | Tên Sheet | State | Dòng có DL | Dải dòng | Active Cols (Max) | MergeCells | Tổng `<f>` | Lỗi CT | Số 0 cứng | Text `0...` |
|---|---|---|---:|---|---:|---:|---:|---:|---:|---:|
| 1 | `Tổng` | `visible` | 7817 | 1–7817 | 37 (AK) | 27 | 21997 | 5416 | 41439 | 5964 |

## 2. MẪU ĐỐI CHIẾU CỐ ĐỊNH TỌA ĐỘ TRỰC TIẾP TỪ XML GỐC (16 MẪU)

| Loại mẫu | Sheet | Ô | XML `t` | Format | Công thức `<f>` | Giá trị giải mã |
|---|---|---|---|---|---|---|
| Header | `Tổng` | `A1` | `s` | `General` | `` | `CÔNG TY CỔ PHẦN SẢN XUẤT Ô TÔ HYUNDAI THÀNH CÔNG VIỆT NAM` |
| Header | `Tổng` | `C1` | `s` | `General` | `` | `BẢNG VẬT TƯ DỰ PHÒNG SỬA CHỮA THIẾT BỊ HTMV1 CẬP NHẬT: 16-11- 2026` |
| Header | `Tổng` | `AH1` | `s` | `General` | `` | `Đối với vật tư thiết bị Múc 1 : Bắt buộc mua Spare Mức 2: Mua Theo tỷ ...` |
| LeadingZero | `Tổng` | `B6` | `s` | `General` | `` | `05-03-127` |
| LeadingZero | `Tổng` | `B7` | `s` | `General` | `` | `05-03-140` |
| LeadingZero | `Tổng` | `B8` | `s` | `General` | `` | `05-18-012` |
| Formula | `Tổng` | `I6` | `str` | `General` | `IFERROR(VLOOKUP(B6,'[3]Xây dựng tồn min T6'!C$8:N$4302,8,0),0)` | `Hệ thống báo Gas xưởng Sơn` |
| Formula | `Tổng` | `U6` | `num` | `General` | `SUM(P6:T6)` | `16` |
| Formula | `Tổng` | `U7` | `num` | `General` | `SUM(P7:T7)` | `39` |
| ZeroHardcoded | `Tổng` | `P6` | `num` | `General` | `` | `0` |
| ZeroHardcoded | `Tổng` | `R6` | `num` | `General` | `` | `0` |
| Error | `Tổng` | `Y6` | `e` | `General` | `` | `#N/A` |
| Error | `Tổng` | `Y8` | `e` | `General` | `` | `#N/A` |
| DataRow | `Tổng` | `A50` | `num` | `General` | `` | `126` |
| DataRow | `Tổng` | `B50` | `s` | `General` | `` | `05-17-855` |
| DataRow | `Tổng` | `C50` | `s` | `General` | `` | `Aptomat 3 pha khối` |

- **Hậu kiểm SHA-256 sau verify:** `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922` (Khớp trước/sau: `True`)
