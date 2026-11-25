# BÁO CÁO KIỂM ĐỊNH ĐỘC LẬP EXTRACTION INTEGRITY – `HTMV2_v20261125_f9798838`

- **Task ID:** `P0-T05-QC-INTEGRITY` | **Ngày kiểm định:** `2026-11-25`
- **Đơn vị kiểm định:** Worker 3 (Tester / QC độc lập – Mode A, Read-Only tuyệt đối)
- **Đối tượng kiểm định:** Workbook `HTMV2` (`Spare H2.xlsx` – Phiên bản `HTMV2_v20261125_f9798838`)
- **Tệp nguồn đối chiếu:** `excel_manifest.json`, `INCREMENTAL_BASELINE_NOTE.md`, `EXCEL_SCHEMA_PROFILE_HTMV2_v20261125_f9798838.md`, `EXCEL_FORMULA_PROFILE_HTMV2_v20261125_f9798838.md`, `EXCEL_EDGE_CASES_HTMV2_v20261125_f9798838.md`, `reconciliation/RECONCILIATION_EVIDENCE_HTMV2_v20261125_f9798838.md`
- **KẾT LUẬN TỔNG THỂ:** **`PASS`** *(Khớp 100% cả 6/6 tiêu chí định lượng, 0 lỗi phát hiện)*

---

## 1. BẢNG TỔNG HỢP KẾT QUẢ 6 TIÊU CHÍ NGHIỆM THU

| # | Tiêu chí kiểm định | Bằng chứng định lượng đối chiếu | Kết quả |
|---|---|---|---|
| 1 | **Bất biến file gốc 100%** | `SHA-256 trước = sau` = `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` khớp trên cả 6 tệp; `bytes = 2,224,607` (`XML = 13,888,671`); `Structure Fingerprint` = `7aebedf00dab6dba44d25700379cc5f400efd1aacd70dc8225bf7e259b1beefe`; `.gitignore:11` chặn file gốc (xác nhận bởi Boss). | **PASS** |
| 2 | **Khớp 100% danh mục sheet** | Tổng sheet: `1` (`visible=1`, `hidden=0`, `veryHidden=0`); Tên gốc: `Tổng` (`visible`); `SharedStrings = 17,604` (`declared=17,604`) khớp tuyệt đối giữa Manifest, Schema Profile và Reconciliation Evidence. | **PASS** |
| 3 | **Khớp 100% quy mô & đếm định lượng** | Đối chiếu chi tiết tại Mục 2 bên dưới: 100% chỉ số (dòng, dải dòng, cột, MergeCells, công thức, lỗi CT, số `0` cứng, Text `0...`, số `0` CT) chênh lệch `0`. | **PASS** |
| 4 | **Kiểm chứng chéo mẫu cố định tọa độ** | 16/16 mẫu (`Header`, `LeadingZero`, `Formula`, `ZeroHardcoded`, `Error`, `DataRow`) trên Reconciliation Evidence khớp tọa độ, kiểu XML, bảo toàn số `0` đầu (`B7`, `B8`, `F8`), công thức (`S7`, `AB7`, `AC7`) và số `0` cứng (`T7`, `X7`) với 3 file Profile. | **PASS** |
| 5 | **Trung thực `PENDING`** | 36/36 cột giữ `Phạm vi WMS: PENDING`; 3 External Links (SharePoint + SMB) & 3 tham chiếu liên workbook giữ `PENDING`; ứng viên khóa chính (P0-T04), trùng lặp (DEC-15) và số `0` cứng/CT (DEC-14) đều gắn `PENDING`. Không suy diễn nghiệp vụ, không thiết kế DB/code WMS. | **PASS** |
| 6 | **An toàn Context & phạm vi file** | Schema MD (59 dòng), Formula MD (30 dòng), Edge Cases MD (31 dòng), Reconciliation MD (34 dòng); không dump bảng dữ liệu thô; Manifest đủ 7 thành phần `Parse Once - Profile Forever`. | **PASS** |

---

## 2. CHI TIẾT ĐỐI CHIẾU ĐỊNH LƯỢNG SHEET `Tổng`

| Chỉ số kiểm tra | Profile (Schema + Formula) | Reconciliation Evidence | Chênh lệch | Trạng thái |
|---|---:|---:|---:|---|
| Số dòng có dữ liệu & Dải dòng | `6,597` (`1–6597`) | `6,597` (`1–6597`) | `0` | **PASS** |
| Số cột có DL & Cột lớn nhất | `36` (`AJ`) | `36` (`AJ`) | `0` | **PASS** |
| Số vùng gộp ô (`MergeCells`) | `28` | `28` | `0` | **PASS** |
| Tổng số công thức (`<f>`) | `19,520` *(Normal 13,195 + Shared 159/6,166)* | `19,520` | `0` | **PASS** |
| Số lỗi công thức (`cachedError`) | `1` *(ô `Y3794` = `#N/A`)* | `1` | `0` | **PASS** |
| Tổng số ô số `0` nhập cứng | `8,104` *(tổng 12 cột có >0)* | `8,104` | `0` | **PASS** |
| Tổng số ô Text `0...` | `3,937` *(`B:3934+D:2+F:1`)* | `3,937` | `0` | **PASS** |
| Kiểm tra nội bộ `Số 0 CT` (`Cached=0`) | `10,725` *(Schema = Formula)* | — | `0` | **PASS** |

- **Ghi chú đối chiếu mẫu lỗi tĩnh:** Mẫu `X12` (`#N/A`) và `X13` (`#N/A`) trên Reconciliation Evidence có `<f>` trống (lỗi tĩnh trên cột `X`, khớp Edge Cases dòng 21), nhất quán với tổng lỗi công thức = `1` tại `Y3794`.

---

## 3. DANH SÁCH LỖI PHÁT HIỆN
- Không phát hiện sai lệch (`0` lỗi). Hồ sơ `HTMV2_v20261125_f9798838` đủ điều kiện nghiệm thu **`PASS`**.
