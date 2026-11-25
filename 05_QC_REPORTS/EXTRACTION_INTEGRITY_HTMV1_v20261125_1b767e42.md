# BÁO CÁO KIỂM ĐỊNH ĐỘC LẬP EXTRACTION INTEGRITY – `HTMV1_v20261125_1b767e42`

- **Task ID:** `P0-T05-QC-INTEGRITY` | **Ngày kiểm định:** `2026-11-25`
- **Đơn vị kiểm định:** Worker 3 (Tester / QC độc lập – Mode A, Read-Only tuyệt đối)
- **Đối tượng kiểm định:** Workbook `HTMV1` (`Spare H1.xlsx` – Phiên bản `HTMV1_v20261125_1b767e42`)
- **Tệp nguồn đối chiếu:** `excel_manifest.json`, `INCREMENTAL_BASELINE_NOTE.md`, `EXCEL_SCHEMA_PROFILE_HTMV1_v20261125_1b767e42.md`, `EXCEL_FORMULA_PROFILE_HTMV1_v20261125_1b767e42.md`, `EXCEL_EDGE_CASES_HTMV1_v20261125_1b767e42.md`, `reconciliation/RECONCILIATION_EVIDENCE_HTMV1_v20261125_1b767e42.md`
- **KẾT LUẬN TỔNG THỂ:** **`PASS`** *(Khớp 100% cả 6/6 tiêu chí định lượng, 0 lỗi phát hiện)*

---

## 1. BẢNG TỔNG HỢP KẾT QUẢ 6 TIÊU CHÍ NGHIỆM THU

| # | Tiêu chí kiểm định | Bằng chứng định lượng đối chiếu | Kết quả |
|---|---|---|---|
| 1 | **Bất biến file gốc 100%** | `SHA-256 trước = sau` = `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922` khớp trên cả 6 tệp; `bytes = 4,170,027` (`XML = 24,488,867`); `Structure Fingerprint` = `30e56dcefed9c6a5b2cd2eebd161fb69241a2bb3b24aa3707fdaca78a0f8bb32`; `.gitignore:11` chặn file gốc (xác nhận bởi Boss). | **PASS** |
| 2 | **Khớp 100% danh mục sheet** | Tổng sheet: `1` (`visible=1`, `hidden=0`, `veryHidden=0`); Tên gốc: `Tổng` (`visible`); `SharedStrings = 25,305` (`declared=25,305`) khớp tuyệt đối giữa Manifest, Schema Profile và Reconciliation Evidence. | **PASS** |
| 3 | **Khớp 100% quy mô & đếm định lượng** | Đối chiếu chi tiết tại Mục 2 bên dưới: 100% chỉ số (dòng, dải dòng, cột, MergeCells, công thức, lỗi CT, số `0` cứng, Text `0...`, số `0` CT) chênh lệch `0`. | **PASS** |
| 4 | **Kiểm chứng chéo mẫu cố định tọa độ** | 16/16 mẫu (`Header`, `LeadingZero`, `Formula`, `ZeroHardcoded`, `Error`, `DataRow`) trên Reconciliation Evidence khớp tọa độ, kiểu XML, giá trị giải mã, bảo toàn số `0` đầu (`B6`, `B7`, `B8`) và công thức (`I6`, `U6`, `U7`) với 3 file Profile. | **PASS** |
| 5 | **Trung thực `PENDING`** | 37/37 cột giữ `Phạm vi WMS: PENDING`; 4 External Links & 3 tham chiếu liên workbook giữ `PENDING`; ứng viên khóa chính (P0-T04), trùng lặp (DEC-15) và số `0` cứng/CT (DEC-14) đều gắn `PENDING`. Không suy diễn nghiệp vụ, không có thiết kế DB/code WMS. | **PASS** |
| 6 | **An toàn Context & phạm vi file** | Schema MD (60 dòng), Formula MD (40 dòng), Edge Cases MD (31 dòng), Reconciliation MD (34 dòng); không dump bảng dữ liệu thô; Manifest đủ 7 thành phần `Parse Once - Profile Forever`. | **PASS** |

---

## 2. CHI TIẾT ĐỐI CHIẾU ĐỊNH LƯỢNG SHEET `Tổng`

| Chỉ số kiểm tra | Profile (Schema + Formula) | Reconciliation Evidence | Chênh lệch | Trạng thái |
|---|---:|---:|---:|---|
| Số dòng có dữ liệu & Dải dòng | `7,817` (`1–7817`) | `7,817` (`1–7817`) | `0` | **PASS** |
| Số cột có DL & Cột lớn nhất | `37` (`AK`) | `37` (`AK`) | `0` | **PASS** |
| Số vùng gộp ô (`MergeCells`) | `27` | `27` | `0` | **PASS** |
| Tổng số công thức (`<f>`) | `21,997` *(Schema = Formula = Pattern)* | `21,997` | `0` | **PASS** |
| Số lỗi công thức (`cachedError`) | `5,416` | `5,416` | `0` | **PASS** |
| Tổng số ô số `0` nhập cứng | `41,439` *(tổng 15 cột có >0)* | `41,439` | `0` | **PASS** |
| Tổng số ô Text `0...` | `5,964` *(`B:5947+D:9+F:4+I:2+K:2`)* | `5,964` | `0` | **PASS** |
| Kiểm tra nội bộ `Số 0 CT` (`Cached=0`) | `5,586` *(Schema = Formula)* | — | `0` | **PASS** |

- **Ghi chú đối chiếu mẫu lỗi tĩnh:** Mẫu `Y6` (`#N/A`) và `Y8` (`#N/A`) trên Reconciliation Evidence có `<f>` trống (lỗi tĩnh, khớp Schema cột `Y`), không nằm trong `5,416` lỗi công thức — hoàn toàn nhất quán.

---

## 3. DANH SÁCH LỖI PHÁT HIỆN
- Không phát hiện sai lệch (`0` lỗi). Hồ sơ `HTMV1_v20261125_1b767e42` đủ điều kiện nghiệm thu **`PASS`**.
