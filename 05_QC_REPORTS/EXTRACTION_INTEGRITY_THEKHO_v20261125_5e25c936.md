# BÁO CÁO KIỂM ĐỊNH ĐỘC LẬP EXTRACTION INTEGRITY – `THEKHO_v20261125_5e25c936`

- **Task ID:** `P0-T05-QC-INTEGRITY` | **Ngày kiểm định:** `2026-11-25` | **Vòng kiểm định:** `Retest Vòng 1/2`
- **Đơn vị kiểm định:** Worker 3 (Tester / QC độc lập – Mode A, Read-Only tuyệt đối)
- **Đối tượng kiểm định:** Workbook `THEKHO` (`6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` – Phiên bản `THEKHO_v20261125_5e25c936`)
- **Tệp nguồn đối chiếu:** `excel_manifest.json`, `INCREMENTAL_BASELINE_NOTE.md`, `EXCEL_SCHEMA_PROFILE_THEKHO_v20261125_5e25c936.md`, `EXCEL_FORMULA_PROFILE_THEKHO_v20261125_5e25c936.md`, `EXCEL_EDGE_CASES_THEKHO_v20261125_5e25c936.md`, `reconciliation/RECONCILIATION_EVIDENCE_THEKHO_v20261125_5e25c936.md`
- **KẾT LUẬN TỔNG THỂ:** **`PASS`** *(Retest Vòng 1/2: Khớp 100% cả 6/6 tiêu chí định lượng; đóng thành công 2/2 lỗi `BUG-P0-001`, `BUG-P0-002`; 0 lỗi hồi quy)*

---

## 1. BẢNG TỔNG HỢP KẾT QUẢ 6 TIÊU CHÍ NGHIỆM THU

| # | Tiêu chí kiểm định | Bằng chứng định lượng đối chiếu (Retest Vòng 1/2) | Kết quả |
|---|---|---|---|
| 1 | **Bất biến file gốc 100%** | `SHA-256 trước = sau` = `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` khớp trên cả 6 tệp; `bytes = 6,877,702` (`XML = 53,735,681`); `Structure Fingerprint` bất biến = `84e3adb08f14a26c9465c69099ee3fae74538d13d3caca0e1f41a478302975d9` (khớp giữa Schema Profile, Manifest và Baseline Note); `.gitignore:11` chặn file gốc (xác nhận bởi Boss). | **PASS** |
| 2 | **Khớp 100% danh mục sheet** | Tổng sheet: `2` (`visible=2`, `hidden=0`, `veryHidden=0`); Tên gốc: `Mã vật tư` (`visible`) và `Tồn kho tháng 11` (`visible`); `SharedStrings = 60,164` (`declared=60,164`) khớp tuyệt đối giữa Manifest, Schema Profile và Reconciliation Evidence. | **PASS** |
| 3 | **Khớp 100% quy mô & đếm định lượng** | Cả Sheet 1 (`Mã vật tư`) và Sheet 2 (`Tồn kho tháng 11`) khớp 100% (chênh lệch `0` trên mọi chỉ số). Tổng `Số 0 cứng` Sheet 2 trên Schema Profile đã khớp tuyệt đối **`7,117 == 7,117`** (`Y=1,349`, `AF=133` → đóng `BUG-P0-001`); hồi quy `Số 0 CT = 33,950`, `Text 0... = 15,850`, tổng `<f> = 183,265` không đổi. | **PASS** |
| 4 | **Kiểm chứng chéo mẫu cố định tọa độ** | 25/25 mẫu (`Header`, `LeadingZero`, `Formula`, `ZeroHardcoded`, `Error`, `DataRow`) trên Reconciliation Evidence khớp 100% với 3 file Profile. Tại `EXCEL_EDGE_CASES_THEKHO` dòng 33 đã bổ sung mẫu `Y15=0`, `Y18=0`; dòng 34 đã gắn nhãn tường minh `[shared-slave of F5: SUM(L5:R5)]` cho `F6`, `F7` (đóng `BUG-P0-002`). | **PASS** |
| 5 | **Trung thực `PENDING`** | 38/38 cột (4 cột Sheet 1 + 34 cột Sheet 2) giữ `Phạm vi WMS: PENDING`; 3 External Links & 3 tham chiếu liên workbook giữ `PENDING`; ứng viên khóa chính (P0-T04), trùng lặp (DEC-15) và số `0` cứng/CT (DEC-14) đều gắn `PENDING`. Không suy diễn nghiệp vụ, không thiết kế DB/code WMS. | **PASS** |
| 6 | **An toàn Context & phạm vi file** | Schema MD (68 dòng), Formula MD (75 dòng), Edge Cases MD (35 dòng), Reconciliation MD (44 dòng); không dump bảng dữ liệu thô; Manifest đủ 7 thành phần `Parse Once - Profile Forever`. | **PASS** |

---

## 2. CHI TIẾT ĐỐI CHIẾU ĐỊNH LƯỢNG TỪNG SHEET (SAU KHẮC PHỤC & HỒI QUY)

### 2.1. Sheet 1: `Mã vật tư` (`visible`)
| Chỉ số kiểm tra | Profile (Schema + Formula) | Reconciliation Evidence | Chênh lệch | Trạng thái |
|---|---:|---:|---:|---|
| Số dòng có dữ liệu & Dải dòng | `24,786` (`1–24788`) | `24,786` (`1–24788`) | `0` | **PASS** |
| Số cột có DL & Cột lớn nhất | `4` (`D`) | `4` (`D`) | `0` | **PASS** |
| Số vùng gộp ô (`MergeCells`) | `2` | `2` | `0` | **PASS** |
| Tổng số công thức (`<f>`) / Lỗi CT | `0` / `0` | `0` / `0` | `0` / `0` | **PASS** |
| Tổng số ô số `0` nhập cứng | `0` | `0` | `0` | **PASS** |
| Tổng số ô Text `0...` | `23,818` *(`B:23815+C:3`)* | `23,818` | `0` | **PASS** |

### 2.2. Sheet 2: `Tồn kho tháng 11` (`visible`)
| Chỉ số kiểm tra | Profile (Schema + Formula) | Reconciliation Evidence | Chênh lệch | Trạng thái |
|---|---:|---:|---:|---|
| Số dòng có dữ liệu & Dải dòng | `12,340` (`1–12340`) | `12,340` (`1–12340`) | `0` | **PASS** |
| Số cột có DL & Cột lớn nhất | `34` (`AI`) *(vắng cột `S`)* | `34` (`AI`) | `0` | **PASS** |
| Số vùng gộp ô (`MergeCells`) | `12` | `12` | `0` | **PASS** |
| Tổng số công thức (`<f>`) | `183,265` *(Normal 157,767 + Shared 428/25,070)* | `183,265` | `0` | **PASS** |
| Số lỗi công thức (`cachedError`) | `0` | `0` | `0` | **PASS** |
| Tổng số ô số `0` nhập cứng | `7,117` *(`T:635+U:10+V:2607+W:10+X:10+Y:1349+Z:907+AA:111+AB:1081+AC:143+AD:121+AF:133`)* | `7,117` | `0` | **PASS** |
| Tổng số ô Text `0...` | `15,850` *(`B:11660+T:1153+Y:33+Z:2998+AF:6`)* | `15,850` | `0` | **PASS** |
| Kiểm tra hồi quy `Số 0 CT` (`Cached=0`) | `33,950` *(Schema = Formula)* | — | `0` | **PASS** |

---

## 3. THEO DÕI ĐÓNG LỖI (RETEST VÒNG 1/2)

| Mã lỗi | Mức độ | Tóm tắt lỗi phát hiện ở Vòng 0 | Bằng chứng khắc phục xác minh ở Retest Vòng 1/2 | Trạng thái |
|---|---|---|---|---|
| `BUG-P0-001` | `Critical` | Sai lệch `-1,482` ô `Số 0 cứng` trên Sheet `Tồn kho tháng 11` (Schema `5,635` vs Reconciliation `7,117`; thiếu `Y=1,349` và `AF=133`). | `EXCEL_SCHEMA_PROFILE_THEKHO` dòng 57 (`Y=1349`) và dòng 64 (`AF=133`); tổng `Số 0 cứng` = `7,117 == 7,117` (chênh lệch `0`). Hồi quy `Số 0 CT` (`33,950`), `Text 0...` (`15,850`), tổng `<f>` (`183,265`) và `Structure Fingerprint` bất biến 100%. | **CLOSED (VERIFIED)** |
| `BUG-P0-002` | `Medium` | Mẫu công thức shared-slave `F6`, `F7` trên `EXCEL_EDGE_CASES_THEKHO` dòng 34 hiển thị trực tiếp `SUM(L5:R5)` của ô master `F5`. | `EXCEL_EDGE_CASES_THEKHO` dòng 34 đã gắn nhãn tường minh `` `F6`=`0` (`[shared-slave of F5: SUM(L5:R5)]`) `` và `` `F7`=`0` (`[shared-slave of F5: SUM(L5:R5)]`) ``; các mẫu công thức khác khớp tọa độ dòng chính xác. | **CLOSED (VERIFIED)** |

- **Kết luận cuối cùng:** Không còn lỗi mở (`0` lỗi). Hồ sơ `THEKHO_v20261125_5e25c936` đủ điều kiện nghiệm thu **`PASS`** (hoàn tất kiểm định độc lập `PASS` 3/3 workbook cho `P0-T05`).
