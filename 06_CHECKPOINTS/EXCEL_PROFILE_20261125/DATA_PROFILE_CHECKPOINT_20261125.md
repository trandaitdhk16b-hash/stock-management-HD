# DATA PROFILE CHECKPOINT – `EXCEL_PROFILE_20261125` (THÀNH PHẦN #7 – `P0-T05`)

- **Task ID:** `P0-T05` (`Parse Once – Profile Forever`, đủ 7 thành phần)
- **Ngày đóng gói:** `2026-11-25` | **Session ID:** `b3b3d9ab-2c7e-4b0d-b09e-065d7c86e1c5`
- **Trạng thái kiểm định độc lập (Worker 3 – Mode A):** **`PASS` 3/3 Workbook** *(0 lỗi mở; `BUG-P0-001` & `BUG-P0-002` đã đóng ở Retest Vòng 1/2)*
- **Trạng thái nghiệm thu Owner:** `PENDING OWNER ACCEPTANCE` *(Chưa mở khóa `P0-T04`, chưa sửa tài liệu quản trị, chưa commit Git)*
- **Nguyên tắc nạp Context cho phiên/bước sau (`P0-T04`):** Worker chỉ đọc bản Checkpoint này cùng các tệp `.md` nhẹ dưới đây (**tổng ~65 KB**, giảm >1.400x so với `92,1 MB` XML giải nén); **TUYỆT ĐỐI KHÔNG đọc lại 3 file Excel gốc** khi `SHA-256` không đổi.

---

## 1. BẢNG ĐĂNG KÝ PHIÊN BẢN, `SHA-256` & KẾT QUẢ KIỂM ĐỊNH

| Nhãn | Tệp gốc (`03_EXCEL_DATA\1. File vật tư lưu trữ\`) | Mã phiên bản bất biến | Dung lượng (XML giải nén) | `SHA-256` (Trước = Sau) | Quy mô chính | QC Mode A |
|---|---|---|---|---|---|---|
| **HTMV1** | `Spare H1.xlsx` | `HTMV1_v20261125_1b767e42` | `4,17 MB` (`24,49 MB`) | `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922` | `1` sheet `Tổng` (visible), `7.817` dòng, `37` cột (`A–AK`), `27` merge, `21.997` CT (`5.416` lỗi CT), `4` ExtLinks, `VBA=False` | **`PASS`** |
| **HTMV2** | `Spare H2.xlsx` | `HTMV2_v20261125_f9798838` | `2,22 MB` (`13,89 MB`) | `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` | `1` sheet `Tổng` (visible), `6.597` dòng, `36` cột (`A–AJ`), `28` merge, `19.520` CT (`1` lỗi CT), `3` ExtLinks, `VBA=False` | **`PASS`** |
| **THEKHO** | `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` | `THEKHO_v20261125_5e25c936` | `6,88 MB` (`53,74 MB`) | `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` | `2` sheet visible: `Mã vật tư` (`24.786` dòng, `4` cột, `0` CT) & `Tồn kho tháng 11` (`12.340` dòng, `34` cột, `183.265` CT, `0` lỗi CT), `3` ExtLinks, `VBA=False` | **`PASS`** |

---

## 2. ĐẶC ĐIỂM KỸ THUẬT TRỌNG YẾU ĐÃ TRÍCH XUẤT (CHỈ GHI NHẬN THỰC TẾ – CHƯA SUY DIỄN)

1. **Bảo toàn Mã vật tư dạng Text & số `0` ở đầu:**
   - `HTMV1`: `5.964` ô Text `0...` (riêng cột `B`: `5.947`, trộn Text+Số=`True`, `43` ô dư khoảng trắng).
   - `HTMV2`: `3.937` ô Text `0...` (riêng cột `B`: `3.934`, trộn Text+Số=`True`, `6` ô dư khoảng trắng).
   - `THEKHO`: Sheet `Mã vật tư` có `23.818` ô Text `0...` (cột `B`: `23.815`, trộn Text+Số=`True`, `39` ô dư khoảng trắng gồm NBSP); Sheet `Tồn kho tháng 11` có `15.850` ô Text `0...` (cột `B`: `11.660`, trộn Text+Số=`False`, cột vị trí `T`/`Z`: `1.153`/`2.998`).
2. **Trùng lặp ứng viên Mã vật tư (`PENDING` quy tắc `DEC-15`):**
   - `HTMV1` cột `B`: `34` khóa trùng / `757` dòng trùng dư (chủ yếu mã chờ cấp: `Mã mới` x386, `MÃ mới T10L2` x72...).
   - `HTMV2` cột `B`: `54` khóa trùng / `2.664` dòng trùng dư (chủ yếu `Mã mới` x2.291).
   - `THEKHO`: Sheet `Mã vật tư` cột `B` có `23` khóa trùng / `23` dòng trùng dư (mã thật lặp x2); Sheet `Tồn kho tháng 11` cột `B` duy nhất 100% (`0` trùng).
3. **Ô trống vs Số `0` cứng vs Số `0` công thức vs Chuỗi `"0"` / `" "` (`PENDING` quy tắc `DEC-14`):**
   - `HTMV1`: `41.439` ô số `0` cứng, `5.586` ô số `0` CT.
   - `HTMV2`: `8.104` ô số `0` cứng, `10.725` ô số `0` CT.
   - `THEKHO` Sheet 2: `7.117` ô số `0` cứng (gồm `1.349` ô tại cột ngày `Y` và `133` ô tại cột ngày `AF`), `33.950` ô số `0` CT; các cột `G:J`, `L:R` trả chuỗi `"0"` qua `IFERROR(...,"0")`; các cột `T:AF` chứa nhiều ô khoảng trắng `" "` (`whitespace_only`).
4. **Cấu trúc khác biệt & Rủi ro công thức ghi nhận thực tế:**
   - Lệch vị trí header giữa 2 nhà máy: `HTMV1` header R4–R5 (dữ liệu từ R6, `37` cột `A–AK`); `HTMV2` header R5–R6 (dữ liệu từ R7, `36` cột `A–AJ`).
   - Tổng cộng **10 External Links** (cục bộ/SMB/SharePoint) trên cả 3 file (`HTMV1`: 4, `HTMV2`: 3, `THEKHO`: 3); `HTMV1` đang có `5.416` ô lỗi công thức (`#N/A`, `#REF!`) liên quan `VLOOKUP` liên file ngoài.
   - `THEKHO` Sheet 2: Dòng tổng `E4:R4` chỉ cộng `5:12322` trong khi dữ liệu chạy tới dòng `12340` (lệch 18 dòng); `AutoFilter` dừng ở dòng `12288` (thiếu 52 dòng cuối).
   - Không có sheet ẩn/siêu ẩn (`hidden=0`, `veryHidden=0`) và không có Macro/VBA (`hasVbaMacro=False`) trên cả 3 workbook.

---

## 3. MỤC LỤC ĐẦY ĐỦ 7 THÀNH PHẦN HỒ SƠ (`06_CHECKPOINTS/EXCEL_PROFILE_20261125/` & `05_QC_REPORTS/`)

- **Thành phần #1 & #2 (SHA-256 & Versioning):** `excel_manifest.json`
- **Thành phần #3 (Schema Profile):**
  - `EXCEL_SCHEMA_PROFILE_HTMV1_v20261125_1b767e42.md` (+ `.json`)
  - `EXCEL_SCHEMA_PROFILE_HTMV2_v20261125_f9798838.md` (+ `.json`)
  - `EXCEL_SCHEMA_PROFILE_THEKHO_v20261125_5e25c936.md` (+ `.json`)
- **Thành phần #4 (Formula Profile):**
  - `EXCEL_FORMULA_PROFILE_HTMV1_v20261125_1b767e42.md` (+ `.json`)
  - `EXCEL_FORMULA_PROFILE_HTMV2_v20261125_f9798838.md` (+ `.json`)
  - `EXCEL_FORMULA_PROFILE_THEKHO_v20261125_5e25c936.md` (+ `.json`)
- **Mẫu biên giới hạn (Edge Cases Sample):**
  - `EXCEL_EDGE_CASES_HTMV1_v20261125_1b767e42.md`
  - `EXCEL_EDGE_CASES_HTMV2_v20261125_f9798838.md`
  - `EXCEL_EDGE_CASES_THEKHO_v20261125_5e25c936.md`
- **Thành phần #5 (Extraction Integrity – Mode A):**
  - Bằng chứng đối chiếu độc lập: `reconciliation/RECONCILIATION_EVIDENCE_HTMV1_v20261125_1b767e42.md`, `reconciliation/RECONCILIATION_EVIDENCE_HTMV2_v20261125_f9798838.md`, `reconciliation/RECONCILIATION_EVIDENCE_THEKHO_v20261125_5e25c936.md`
  - Báo cáo QC chính thức (Boss ghi nguyên văn từ Worker 3 Mode A):
    - `05_QC_REPORTS/EXTRACTION_INTEGRITY_HTMV1_v20261125_1b767e42.md` (`PASS`)
    - `05_QC_REPORTS/EXTRACTION_INTEGRITY_HTMV2_v20261125_f9798838.md` (`PASS`)
    - `05_QC_REPORTS/EXTRACTION_INTEGRITY_THEKHO_v20261125_5e25c936.md` (`PASS` – Retest Vòng 1/2)
- **Thành phần #6 (Incremental Processing Baseline):** `INCREMENTAL_BASELINE_NOTE.md`
- **Thành phần #7 (Data Profile Checkpoint):** `DATA_PROFILE_CHECKPOINT_20261125.md` *(tệp này)*

---

## 4. CÁC MỤC GIỮ NGUYÊN TRẠNG THÁI `PENDING` (KHÔNG SUY DIỄN TRONG `P0-T05`)

- Phân vùng **cột trong phạm vi WMS vs cột ngoài phạm vi bắt buộc giữ nguyên** trên cả 3 workbook (`PENDING` → chuyển `P0-T04` & Owner chốt).
- Ý nghĩa và tính khả dụng của **10 External Links** trỏ tới đường dẫn cục bộ / SMB / SharePoint (`PENDING` → khảo sát IT/kho).
- Khóa chính chuẩn, quy tắc phân loại dòng trùng hợp lệ vs cần gộp (`DEC-15`), xử lý mã chờ cấp (`Mã mới...`) (`PENDING` → `P0-T04`).
- Quy tắc phân biệt ô trống vs số `0` cứng vs `"0"` vs `" "` (`DEC-14`), công thức mức ưu tiên 2 (`DEC-13`), và phạm vi dòng tổng/AutoFilter lệch trên `THEKHO` (`PENDING` → `P0-T04` & Owner).
