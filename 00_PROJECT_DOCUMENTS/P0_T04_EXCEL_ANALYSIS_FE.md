# BÁO CÁO PHÂN TÍCH NGHIỆP VỤ EXCEL & KIẾN TRÚC UX/UI (`P0-T04-EXL-FE-01`)

> **CẬP NHẬT HIỆU LỰC CHÍNH THỨC (`DEC-23` – `2026-11-26` – ĐÓNG `INC-P0-001`):** Nội dung `v1.2` bên dưới được bảo lưu lịch sử; mọi thiết kế UI/UX từ `Phase 1` trở đi bắt buộc áp dụng ánh xạ cột chính thức tại **`WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.2 – APPROVED`)**: `Spare H1!AC = TỒN KHO H1 + ES (HOLD_ES_PENDING)`, `Spare H1!AD = TỒN KHO H2 (4b Read-Only)`, **`Spare H2!AB = TỒN KHO H2`** (nhãn gốc `R6="H1"` bị đảo), **`Spare H2!AC = TỒN KHO H1 (4b Read-Only)`** (nhãn gốc `R6="H2"` bị đảo), cùng bộ **16 quy tắc ngoại lệ `EX-01` – `EX-16`**.

- **Mã tài liệu:** `WMS-P0-T04-FE-001` | **Task ID:** `P0-T04-EXL-FE-01` (`EXL-FE-01`) & `P0-T04-SYNC-V1.2-FE`
- **Phiên bản:** `v1.2 (Đồng bộ Đính chính chính thức Owner 2026-11-25 20:46+07:00 – Bảo toàn BUG-P0-003 đã đóng)` | **Ngày lập:** `2026-11-25`
- **Vai trò lập:** `FRONT-END – WMS` (`3ae3fad6-a677-4454-acd4-eed00f7282ce`)
- **Người nhận / Điều phối:** `BOSS – WMS` (`5750d341-0248-4cae-928b-55615e16adf0`) → `TESTER – WMS` (`EXL-QC-01`, Mode A)
- **Căn cứ đầu vào đã khóa:**
  - `00_PROJECT_DOCUMENTS/WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md` (`v1.1` – Đính chính chính thức Owner `2026-11-25 20:46+07:00` & `DEC-21`)
  - `00_PROJECT_DOCUMENTS/DECISION_LOG.md` (`v1.1` – `DEC-21`, `DEC-22`)
  - `00_PROJECT_DOCUMENTS/PROJECT_STATE.md` (`v1.1`)
  - `00_PROJECT_DOCUMENTS/P0_SURVEY_QUESTIONNAIRE.md` (`v1.1`)
  - Hồ sơ nhẹ `P0-T05` (`ACCEPTED` – không đọc lại Excel gốc): `DATA_PROFILE_CHECKPOINT_20261125.md`, `EXCEL_SCHEMA_PROFILE_*.md`, `EXCEL_FORMULA_PROFILE_*.md`, `EXCEL_EDGE_CASES_*.md`
- **Giới hạn tuân thủ:** Chỉ sửa duy nhất tệp này; không đọc/sửa 3 file Excel gốc trong `03_EXCEL_DATA/`; không viết mã nguồn UI, không tự thiết kế Database chính thức và không tự suy diễn quy tắc chưa được chốt (`PENDING`).

---

## 1. PHÂN TÍCH QUY TRÌNH SỬ DỤNG 3 FILE EXCEL HIỆN TẠI & ĐIỂM NGHẼN THAO TÁC

### 1.1. Tổng hợp điểm nghẽn định lượng từ bằng chứng `P0-T05` vs phần `PENDING` thực địa

| Nhóm vấn đề | Bằng chứng định lượng đã xác minh từ `P0-T05` | Rủi ro thao tác / UX trên Excel hiện tại | Phần `PENDING` cần kho `HTMV1`/`HTMV2` xác nhận |
|---|---|---|---|
| **1. Lệch cấu trúc & vị trí cột giữa 2 file Spare** | • `Spare H1.xlsx` (`HTMV1_v20261125_1b767e42`): `1` sheet `Tổng`, `7.817` dòng (`1–7817`, dữ liệu `R6–R7817`), `37` cột (`A–AK`), header `R4–R5`, FreezePane `A6`, AutoFilter `A5:AK7817`, `27` merge.<br>• `Spare H2.xlsx` (`HTMV2_v20261125_f9798838`): `1` sheet `Tổng`, `6.597` dòng (`1–6597`, dữ liệu `R7–R6597`), `36` cột (`A–AJ`), header `R5–R6`, FreezePane `F7`, AutoFilter `A6:AJ6597`, `28` merge.<br>• Vị trí cột tương đồng bị lệch chỉ số (`Min/Max` ở `AA:AB` của H1 nhưng ở `Z:AA` của H2; `Mức độ ưu tiên` ở `Z` của H1 nhưng ở `Y` của H2). | Người thao tác hoặc copy/paste giữa 2 file rất dễ lệch cột, dán nhầm giá trị sang cột bên cạnh, hoặc làm hỏng `MIN`/`MAX` cố định và vùng merge/AutoFilter khi chèn/sắp xếp dòng. | Tần suất cập nhật thực tế từng file và danh sách cột ngoài phạm vi WMS bắt buộc giữ nguyên (`H1-01`, `H2-01`). |
| **2. Rủi ro mất số `0` đầu & bẩn khoảng trắng/NBSP** | • Tổng ô Text có số `0` ở đầu: `HTMV1` (`5.964`, cột `B`: `5.947`), `HTMV2` (`3.937`, cột `B`: `3.934`), `THEKHO` Sheet 1 `Mã vật tư` (`23.818`, cột `B`: `23.815`), `THEKHO` Sheet 2 `Tồn kho tháng 11` (`15.850`, cột `B`: `11.660`, cột vị trí `T`/`Z`: `1.153`/`2.998`).<br>• Tất cả đều có `NumFmt 0... = 0` (lưu kiểu `string_shared`), trong đó `HTMV1`, `HTMV2` và `THEKHO` Sheet 1 bị **trộn Text+Số (`True`)**.<br>• Dư khoảng trắng/NBSP ở cột `B`: `HTMV1` `43` ô, `HTMV2` `6` ô, `THEKHO` Sheet 1 `39` ô (ví dụ `[ 04-18-609]` chứa NBSP), Sheet 2 `4` ô. | Mở trực tiếp hoặc chuyển định dạng CSV/Excel rất dễ làm mất số `0` đầu (ví dụ `05-03-127`, `01-01-2634`), hoặc `VLOOKUP` trả `#N/A` do lệch khoảng trắng đầu/cuối và `NBSP`. | Quy tắc chuẩn hóa khoảng trắng/NBSP khi so khớp và danh sách trường ngoài tồn kho cần sinh cảnh báo (`REQ-EXL-PEND-03`). |
| **3. Nguy cơ nhầm kho `H1 ↔ H2`, cột tồn chéo & lỗi đảo link `Spare H2`** | • `THEKHO` Sheet 2 (`12.340` dòng, dữ liệu `R5–R12340` = `12.336` dòng, `34` cột `A–AI` trong `A1:AS12340`) đặt song song khối H1 (`E`, `G:J`, `T:Y`) và khối H2 (`F`, `L:R`, `Z:AF`) trên cùng một dòng mã vật tư (có cột `K` chen giữa).<br>• `Spare H1` đặt `AC = H1+ES` trước `AD = H2`; ngược lại `Spare H2` đặt `AB = H1` trước `AC = H2`.<br>• **Phát hiện nghiêm trọng từ `EXCEL_FORMULA_PROFILE_HTMV2`:** Công thức `VLOOKUP` cũ trong `Spare H2` bị **trỏ ngược link ngoài**: `AB7` (header `H1`) trỏ vào `[1] HTMV2`, còn `AC7` (header `H2`) trỏ vào `[2] HTMV1`. | Thao tác thủ công hoặc bám theo công thức cũ trên `Spare H2` có nguy cơ **đảo ngược hoàn toàn tồn kho `H1 ↔ H2`**; trên WMS mới bắt buộc khóa cứng ánh xạ theo tiêu đề chuẩn `THEKHO S2 E → H1 AC`, `THEKHO S2 F → H2 AC` và giữ `AD`/`AB` chỉ đọc tham khảo (`4b`). | Tiêu chí định lượng phân biệt dòng `THEKHO` thuộc H1, H2 hay cả hai khi `E`/`F = 0` nhưng có `T:Y`/`Z:AF` (`REQ-EXL-PEND-01`). |
| **4. Hàng nghìn dòng `"Mã mới"` & dòng trùng mã** | • `HTMV1` cột `B`: `34` khóa trùng / `757` dòng trùng dư, chủ yếu mã chờ cấp (`Mã mới` x386, `MÃ mới T10L2` x72, `MÃ mới T10L1` x59, `MÃ mới - T8L1` x38...).<br>• `HTMV2` cột `B`: `54` khóa trùng / `2.664` dòng trùng dư (`Mã mới` x2.291, `Mã mới T10L2` x75, `Mã mới - T7L1` x51...).<br>• `THEKHO` Sheet 1: `23` khóa trùng / `23` dòng trùng dư (mã thật lặp x2 như `01-01-1042`, `01-08-048`); Sheet 2 cột `B`: `12.337` mã duy nhất (`0` trùng). | Không thể dùng `"Mã mới"` làm khóa đối chiếu; tự gộp hoặc sắp xếp thủ công trong Excel dễ làm mất dòng đang dùng cho nhiều thiết bị/xưởng khác nhau. | Xử lý nhóm `"Mã mới..."` (`REQ-EXL-PEND-04`), phân loại trùng hợp lệ vs cần gộp (`DEC-15`), thứ tự sắp xếp phụ (`REQ-EXL-PEND-06`) & bộ trường khi thêm mã mới (`REQ-EXL-PEND-07`). |
| **5. Lỗi công thức `#N/A`, `#REF!`, External Links & vùng `SUM`/`AutoFilter` lệch** | • `10 External Links` cục bộ/SMB/SharePoint/OneDrive cá nhân (`HTMV1`: `4`, `HTMV2`: `3`, `THEKHO`: `3`).<br>• `HTMV1` có tổng `5.416` lỗi công thức, phân bổ: cột `AF: Tồn DP` có **`2.700` ô lỗi** (`2.698 #N/A` + `2 #REF!`) trên tổng `4.643` ô công thức `VLOOKUP` sang `[1]Tồn cuối` (`1.944` ô kết quả số, gồm `420` ô `0`); kéo theo cột `AG: SL cần đặt` có **`2.700` ô lỗi** (`2.697 #N/A` + `2 #REF!` + `1 #VALUE!`) trên tổng `4.643` ô công thức `AB{R}-AF{R}` (`1.961` ô kết quả số, gồm `922` ô `0`); và cột `X` có **`16` ô `#REF!`** (`2.700 + 2.700 + 16 = 5.416`). `HTMV2` có `1` lỗi `#N/A` tại `Y3794`.<br>• `THEKHO` Sheet 2: `E4:R4` chỉ `SUM(5:12322)` thiếu `18` dòng cuối (`12323–12340`); `AutoFilter` `A3:AS12288` thiếu `52` dòng cuối; `G:J` & `L:R` trả chuỗi `"0"`; `T:AF` chứa nhiều `" "` (`whitespace_only`) và `1.482` số `0` ở cột ngày (`Y`: `1.349`, `AF`: `133`). | Mở file trên máy không có đường dẫn gốc làm hỏng tồn kho & đặt hàng; lọc bằng `AutoFilter` hoặc đọc theo vùng `SUM R4` trên `THEKHO` bỏ sót tới `52` dòng cuối; khó phân biệt ô chưa có dữ liệu với số `0` thật. | Vai trò Sheet 1 vs Sheet 2 `THEKHO` (`REQ-EXL-PEND-05`), ma trận cảnh báo ô trống/`0`/`"0"`/`" "`/`#N/A` (`REQ-EXL-PEND-09`), xử lý `10 External Links` (`REQ-EXL-PEND-10`). |
| **6. Lọc & copy thủ công sang báo cáo đặt hàng** | • Trên `HTMV1`: `AH1` ghi chú mức 1 / mức 2; `AG` có `4.643` ô công thức `AB{R}-AF{R}` ở dòng `2.975–7.629` (trong đó `2.700` ô lỗi: `2.697 #N/A`, `2 #REF!`, `1 #VALUE!`; và `1.961` ô kết quả số gồm `922` ô `0`), phần trên dùng số cứng; đủ 5 cột đỏ `AG:AK` (`SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng`, `Thông tin cần sửa`).<br>• Trên `HTMV2`: cột `Z` (`Min`) mới có `186`/`6.591` dòng dữ liệu (~97% trống `Min`); `AA` (`Max`) có `184` dòng; `AE` (`Auto min max`) có `201` dòng; mới có 4 cột `AG:AJ`, **thiếu cột `Thông tin cần sửa`**. | Nhân viên kho phải tự lọc `Tồn < Min`, sửa công thức lỗi rồi copy sang báo cáo; dễ làm nhầm phép tính (`Max - Tồn` thay vì `MAX(0, MIN - Tồn)` đã chốt) hoặc bỏ sót cột `Thông tin cần sửa` trên `HTMV2`. | **Phần lõi đã chốt (`WMS-REQ-EXL-001 v1.1`):** `SL cần đặt = MAX(0, MIN cố định - Tồn kho mới)`, lọc `Tồn mới < MIN` & 8 nhóm cột xuất. Còn `PENDING` 2 điểm phụ `REQ-EXL-PEND-11` (làm tròn số thập phân, quan hệ `DEC-13`, xử lý ~97% dòng trống `MIN` trên H2) & `H1-06`/`H2-03`. |

### 1.2. Đánh giá quy trình thao tác Excel hiện tại (Tóm tắt luồng cũ vs Nhu cầu WMS mới)
- **Luồng thủ công hiện hữu (từ cấu trúc file & cần xác nhận thực địa qua `H1-01`/`H2-01`):** Người dùng quản lý danh mục và mức `MIN`/`MAX` cố định tại `Spare H1.xlsx` / `Spare H2.xlsx`, định kỳ lấy tồn kho thực tế từ `THẺ KHO TỔNG H1+H2` qua `VLOOKUP` liên file ngoài (dễ gãy và đang bị đảo link `AB`/`AC` ở `Spare H2`), sau đó lọc và điền vùng đặt hàng (`AG:AK` ở H1, `AG:AJ` ở H2).
- **Mục tiêu chuyển đổi UX trên Web App (`v1.2`):** Thay thế hoàn toàn các bước `VLOOKUP` thủ công bằng luồng kiểm soát khép kín: **Ghi nhớ nền `Spare H1`/`H2` (khóa bất biến `MIN`/`MAX`/trường nền) → Nạp `THEKHO` & ánh xạ cứng đúng cột tồn kho đích (`E → H1 AC`, `F → H2 AC`, chặn đảo link `H2`) → Preview giữ nguyên & nhóm gần dòng trùng, đề xuất mã mới xuống cuối (để trống `MIN`/`MAX`) → Cảnh báo sai khác 6 yếu tố & Hàng đợi Admin duyệt (`4a`) + Audit Trail 4 yếu tố → Tự tính `SL cần đặt = MAX(0, MIN cố định - Tồn kho mới)`, lọc `Tồn kho mới < MIN` & Xuất Excel đủ 8 nhóm cột (nổi bật 5 cột đỏ AutoFilter) riêng từng nhà máy**, kèm bảng kiểm soát **8 tiêu chí độ chính xác**.

---

## 2. KIẾN TRÚC LUỒNG MÀN HÌNH WEB APP CHO BÀI TOÁN EXCEL (`USER FLOW` ĐẦU–CUỐI)

```
[Chặng 1: Nền Spare H1 / Spare H2]
   │  (Tách 2 kho độc lập + Khóa LOCKED MIN/MAX/Mã/Tên + Tồn chéo AD/AB "Chỉ tham khảo")
   ▼
[Chặng 2: Nạp & Ánh xạ cứng THẺ KHO TỔNG H1+H2]
   │  (Đọc R5–R12340 + Cảnh báo đảo link H2 AB/AC → Tách 2 tab độc lập E→H1 AC, F→H2 AC)
   ▼
[Chặng 3: Preview Đối chiếu, Dòng trùng & Đề xuất Mã mới]
   │  (Giữ nguyên & nhóm gần dòng trùng; tách "Mã mới"; thêm mã mới xuống cuối để trống MIN/MAX)
   ▼
[Chặng 4: Cảnh báo Sai khác 6 yếu tố → Hàng đợi Duyệt Admin (4a) → Audit Trail 4 yếu tố]
   │  (Chỉ cập nhật cột tồn kho đích AC sau duyệt; trường khác chỉ cảnh báo ở Thông tin cần sửa)
   ▼
[Chặng 5: Xem trước & Xuất Báo cáo Excel đặt vật tư (SL cần đặt = MAX(0, MIN - Tồn mới))]
   │  (Lọc Tồn mới < MIN; tách riêng H1 & H2; đủ 8 nhóm cột + 5 cột đỏ AutoFilter; tách dòng thiếu MIN)
   ▼
[Kiểm soát 8 tiêu chí độ chính xác trên UI Preview (Owner Mục 7)]
```

### Chặng 1: Quản lý dữ liệu nền `Spare H1` & `Spare H2` (`Baseline Memory`)
1. **Phân tách không gian kho tuyệt đối:** Bộ chọn/tab cố định **Kho HTMV1 (`Spare H1`)** và **Kho HTMV2 (`Spare H2`)** có mã màu/nhãn kho riêng ngay đầu trang; không gộp chung làm một bảng.
2. **Thẻ thông tin nền (Baseline Banner):** Hiển thị phiên bản dữ liệu nền (`HTMV1_v20261125_1b767e42` / `HTMV2_v20261125_f9798838`), mã `SHA-256` rút gọn, tổng số dòng dữ liệu (`7.812` / `6.591`) và số cột ngoài phạm vi đang bảo toàn.
3. **Hiển thị rõ trạng thái Khóa bất biến (`LOCKED`) cho trường cố định:**
   - Gắn biểu tượng ổ khóa **`LOCKED – Không ghi đè khi đồng bộ`** tại tiêu đề các cột: `Mã vật tư` (`B`), `Tên vật tư` (`C`), `MIN cố định` (`AA` của H1 / `Z` của H2), `MAX cố định` (`AB` của H1 / `AA` của H2) và mọi trường nền khác ngoài cột tồn kho đích `AC`.
   - Hiển thị rõ nguồn gốc: **`MIN` và `MAX` cố định lấy duy nhất từ `Spare H1` / `Spare H2`, không lấy từ `THẺ KHO TỔNG`**.
4. **Hiển thị cột tồn kho đích & cột tồn kho chéo (`DEC-21 / 4b`):**
   - Cột **`AC`** được đánh dấu là **Cột tồn kho đích quản lý** (`Tồn kho H1+ES` trên `Spare H1`; `Tồn kho H2` trên `Spare H2`).
   - Trên màn hình **HTMV1**: cột `AD (H2)` hiển thị Read-Only màu trung tính; trên **HTMV2**: cột `AB (H1)` hiển thị Read-Only màu trung tính.
   - Cả 2 cột tồn chéo bắt buộc gắn tooltip & nhãn cố định ngay tiêu đề: **`"Chỉ tham khảo – không tính vào tồn kho quản lý"`**, khóa sửa inline, không đưa vào công thức `SL cần đặt` và không tự đồng bộ.
5. **Bảo toàn hiển thị & cảnh báo nguồn:** Giữ nguyên dạng Text có số `0` đầu (`05-03-127`, `01-01-2634`), lọc riêng nhóm chờ cấp mã (`Mã mới...`) và gắn cảnh báo các ô công thức lỗi cũ (`#N/A`, `#REF!`, `#VALUE!`).

### Chặng 2: Nạp, Kiểm tra Cấu hình Ánh xạ & Đối chiếu `THẺ KHO TỔNG H1+H2`
1. **Khu vực Upload & Kiểm tra tiền xử lý (Pre-flight Check):**
   - Tải lên `THẺ KHO TỔNG H1+H2`, kiểm tra `SHA-256` (chống nạp lặp) và xác minh vùng đọc Sheet 2 `Tồn kho tháng 11` đủ từ **`R5` đến dòng cuối thực tế `R12340`** (`12.336` dòng dữ liệu; bỏ qua dòng tổng `R4` và cột `K` chen giữa).
   - Hiển thị ngay banner cảnh báo nếu phát hiện lệch vùng Excel gốc: `18` dòng cuối nằm ngoài `SUM E4:R4` (`12323–12340`), `52` dòng cuối nằm ngoài `AutoFilter A3:AS12288`, lỗi công thức, và ô bất thường (`" "`, `"0"`, `1.482` số `0` cột ngày).
2. **Màn hình Cấu hình & Khóa cứng Ánh xạ Nguồn → Đích (Kèm cảnh báo đảo link `Spare H2`):**
   - Hiển thị bảng ánh xạ chỉ đọc (Read-Only) đã khóa cứng theo Đính chính Owner (`WMS-REQ-EXL-001 v1.1`):
     - **`THEKHO` S2 cột `E (H1)` → `Spare H1` cột `AC (Tồn kho H1+ES)`** *(khẳng định `AC` là cột tồn kho đích duy nhất; không dùng `AF: Tồn DP` lỗi `2.700` ô làm nguồn tính mới)*.
     - **`THEKHO` S2 cột `F (H2)` → `Spare H2` cột `AC (Tồn kho H2)`**.
   - **Cảnh báo kỹ thuật đặc biệt trên cấu hình ánh xạ `Spare H2.xlsx`:** Hiển thị hộp cảnh báo nổi bật màu cam/đỏ nêu rõ bằng chứng `P0-T05` rằng công thức `VLOOKUP` cũ trong file gốc `Spare H2.xlsx` đang **trỏ ngược link ngoài** (`AB7` tiêu đề `H1` trỏ sang `HTMV2`, `AC7` tiêu đề `H2` trỏ sang `HTMV1`). WMS mới **khóa cứng bỏ qua link ngoài cũ, đi đúng tiêu đề chuẩn `THEKHO S2 F → Spare H2 AC`**, và giữ `AB (H1)` chỉ đọc tham khảo (`4b`).
3. **Tách 2 tab / luồng đối chiếu độc lập `Luồng HTMV1` & `Luồng HTMV2`:**
   - Mọi dữ liệu `H1` chỉ vào tab **`Đối chiếu HTMV1 → Spare H1`**; dữ liệu `H2` chỉ vào tab **`Đối chiếu HTMV2 → Spare H2`**.
   - Với **mã vật tư có dữ liệu ở cả `H1` và `H2`**: hiển thị ở cả 2 tab tương ứng kèm badge **`"Có dữ liệu ở cả 2 kho – đang xử lý riêng từng kho"`**; cấm thao tác kéo/chuyển chéo giữa 2 tab.

### Chặng 3: Màn hình Preview Đối chiếu, Dòng trùng & Đề xuất Mã mới
1. **Bố cục 3 vùng lọc chính trong mỗi luồng kho (`H1` hoặc `H2`):**
   - **Nhóm A – Mã đã khớp & trùng lặp nhiều dòng (`Keep & Group`):** Hiển thị **nguyên vẹn từng dòng**, sắp xếp các dòng cùng `Mã vật tư` nằm liền kề nhau theo nhóm (kèm bộ đếm số dòng), hiển thị rõ `Tồn kho cũ` vs `Tồn kho mới` tại cột đích `AC` và trạng thái **`LOCKED`** trên `MIN`/`MAX`/`Mã VT`/`Tên VT`. **Không tự động gộp**; thao tác gộp chỉ thực hiện trong hàng đợi phê duyệt của Admin.
   - **Nhóm B – Dòng chưa có mã chuẩn (`"Mã mới"`, `"MÃ mới T10L2"`...):** Tách thành tab/bộ lọc riêng (do có `386+` dòng ở H1 và `2.291` dòng ở H2) kèm cảnh báo *"Chờ cấp mã chính thức – không đối chiếu khóa Mã VT & không tự gộp"*.
   - **Nhóm C – Đề xuất bổ sung mã mới xuống cuối file tương ứng:** Liệt kê mã hợp lệ có trên `THẺ KHO TỔNG` nhưng chưa có trong `Spare H1`/`H2`, hiển thị rõ:
     - Vị trí dự kiến: **`"Bổ sung xuống cuối danh sách Spare H1 / Spare H2"`**.
     - **Bắt buộc để trống `MIN` và `MAX`** (gắn badge `"Để trống – không tự điền/suy đoán"`), chờ **Manager gửi đề xuất → Admin phê duyệt (`4a`)**.
2. **Bảo toàn ký tự & đánh dấu chuẩn hóa:** Giữ nguyên số `0` đầu dạng `TEXT` khi render và sao chép; đánh dấu các mã có khoảng trắng/NBSP (ví dụ `[ 04-18-609]`) để người dùng thấy rõ nguyên nhân lệch nếu chưa khớp.

### Chặng 4: Màn hình Cảnh báo Sai khác 6 yếu tố, Hàng đợi Phê duyệt Admin & Audit Trail 4 yếu tố
1. **Nguyên tắc hiển thị bảo toàn trường ngoài tồn kho (`v1.1`):**
   - Khi đồng bộ tồn kho, UI chỉ đề xuất cập nhật duy nhất cột tồn kho đích **`AC`**.
   - Nếu `Tên vật tư`, `ĐVT`, `MIN`/`MAX` hoặc bất kỳ trường nào khác có sai khác với `THẺ KHO TỔNG`, UI **tuyệt đối không tạo thao tác tự ghi đè**, mà đưa vào bảng cảnh báo sai khác và điền nội dung cảnh báo vào trường **`Thông tin cần sửa / cảnh báo`** để Admin xem xét.
2. **Bảng Cảnh báo Sai khác (Bắt buộc đủ 6 yếu tố theo `DEC-21`):**
   - **(1) `Mã vật tư`** *(TEXT, giữ số `0` đầu)*
   - **(2) `Tên vật tư`** *(tên tại file nền & tên tại Thẻ kho)*
   - **(3) `Kho H1 / H2`** *(badge cứng `HTMV1` / `HTMV2` + file nguồn)*
   - **(4) `Dữ liệu hiện tại vs Dữ liệu mới`** *(so sánh song song trước–sau, phân biệt nhãn `[Trống]`, `[0 cứng]`, `["0" chuỗi]`, `[Khoảng trắng]`, `[#N/A]`)*
   - **(5) `Trường bị khác`** *(tên trường + cột gốc; đánh dấu `TARGET_STOCK` với `AC` hoặc `LOCKED_FIELD_WARNING` với trường cố định)*
   - **(6) `Cảnh báo & Đề xuất phương án xử lý`** *(hiển thị cảnh báo chuyển sang `Thông tin cần sửa / cảnh báo`; tuyệt đối không tự ghi đè)*
3. **Hàng đợi Phê duyệt Admin (`Admin Approval Queue` – Thực thi `DEC-21 / 4a`):**
   - Gồm 3 nhóm phiếu chờ duyệt: **(i) Đề xuất bổ sung mã mới xuống cuối kho (để trống `MIN`/`MAX`)**, **(ii) Phê duyệt cập nhật cột tồn kho đích `AC` & xử lý sai khác**, **(iii) Đề xuất gộp/sửa dòng vật tư**.
   - **Luồng `4a`:** Manager gửi đề xuất → `PENDING_ADMIN_APPROVAL`; **chỉ tài khoản `Admin`** mới mở khóa 5 nút hành động (`Sửa dữ liệu`, `Gộp dòng`, `Phê duyệt bổ sung`, `Cập nhật dữ liệu`, `Quyết định sai khác`). Với non-Admin (`Manager`, `Nhân viên kho`), các nút này bị ẩn/vô hiệu hóa trên UI và Backend khóa cứng bằng RBAC.
4. **Màn hình Lịch sử Quyết định & Audit Trail (Bắt buộc đủ 4 yếu tố theo `DEC-21`):**
   - Hiển thị đầy đủ: **(1) `Dữ liệu trước và sau khi sửa`**, **(2) `Người thực hiện`**, **(3) `Người phê duyệt`**, **(4) `Thời điểm thay đổi`**, kèm quyết định/lý do của Admin, mã phiên bản (`Version`) và điểm **Rollback**.

### Chặng 5: Màn hình Xem trước & Xuất Báo cáo Excel đặt vật tư sau cập nhật
1. **Điều kiện kích hoạt & Công thức chính thức (`WMS-REQ-EXL-001 v1.1`):**
   - Chạy sau khi hoàn tất cập nhật cột tồn kho đích (`AC`) có phê duyệt cho từng luồng `H1` / `H2` (nếu còn phiếu chờ Admin duyệt, UI cảnh báo rõ *"Còn X mục chờ Admin duyệt"*).
   - **Hiển thị rõ công thức chính thức trên header/tooltip:**
     - `SL cần đặt = MAX(0, MIN cố định - Tồn kho mới)`
     - **Cô lập phép tính theo kho:** `HTMV1` chỉ tính theo `AC (H1)` và `AA (MIN cố định H1)`; `HTMV2` chỉ tính theo `AC (H2)` và `Z (MIN cố định H2)`; tuyệt đối không lấy cột tồn chéo `AD`/`AB`.
2. **Bộ lọc mặc định & Xử lý dòng thiếu `MIN`:**
   - **Bộ lọc mặc định danh sách cần đặt:** Chỉ đưa vật tư có **`Tồn kho mới < MIN cố định` (`SL cần đặt > 0`)** vào bảng/sheet danh sách cần đặt (có bộ lọc phụ theo `Mức độ ưu tiên`, `Xưởng`, `Người đặt`).
   - **Tab/Cảnh báo riêng cho vật tư trống `MIN`:** Đặc biệt trên `HTMV2` (cột `Z: Min` mới có `186`/`6.591` dòng dữ liệu, ~97% dòng đang trống `Min`), các dòng trống `MIN` **không tự coi `MIN = 0`**, mà được tách vào tab **`"Vật tư thiếu MIN cố định – cần bổ sung"`** với badge cảnh báo đỏ/vàng để Admin/Manager rà soát.
3. **Bố cục bảng Preview & File Excel tải về tách riêng `HTMV1` / `HTMV2` (Đủ 8 nhóm cột bắt buộc + 5 cột đỏ AutoFilter):**
   - Màn hình Web Preview và file `.xlsx` xuất riêng từng nhà máy (`HTMV1`, `HTMV2`) phải thể hiện đầy đủ **8 nhóm cột bắt buộc của Owner**:
     1. **`Mã vật tư`** *(định dạng `TEXT`, bảo toàn số `0` đầu)*
     2. **`Tồn kho mới H1/H2`** *(giá trị cột `AC` sau cập nhật)*
     3. **`MIN cố định tương ứng`** *(cột `AA` của H1 / cột `Z` của H2 – bất biến)*
     4. **`Số lượng cần đặt`** *(cột đỏ #1 – `= MAX(0, MIN cố định - Tồn kho mới)`)*
     5. **`Mục đích sử dụng H1 và H2`** *(cột đỏ #2)*
     6. **`Người đặt H1 và H2`** *(cột đỏ #3)*
     7. **`Xưởng H1 và H2`** *(cột đỏ #4)*
     8. **`Thông tin cần sửa / cảnh báo`** *(cột đỏ #5 – ghi nhận sai khác tên/đặc điểm KT/cảnh báo mã không khớp hoặc lỗi nguồn)*
   - **Giữ nguyên cấu trúc 5 cột tiêu đề đỏ có AutoFilter** (`SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng`, `Thông tin cần sửa`) theo ảnh mẫu Owner; riêng **`HTMV2` bắt buộc bổ sung cột `Thông tin cần sửa`** (do file gốc mới có 4 cột `AG:AJ`).
   - **Đối chiếu bằng chứng lỗi cũ `HTMV1` (`BUG-P0-003` đã đóng):** Trên file gốc `Spare H1.xlsx`, cột `AG` (`4.643` ô công thức `AB{R}-AF{R}`) đang có **`2.700` ô lỗi** (`2.697 #N/A`, `2 #REF!`, `1 #VALUE!`) và `1.961` ô kết quả số (`922` ô `0`) do phụ thuộc `AF` (`2.700` ô lỗi `2.698 #N/A` + `2 #REF!` trên `4.643` ô công thức link ngoài). Trên WMS mới, cột `SL cần đặt` tính trực tiếp từ `MAX(0, AA - AC)` nên loại bỏ hoàn toàn chuỗi lỗi link ngoài này.

### Bảng Kiểm soát 8 Tiêu chí Độ chính xác trên UI Preview (Owner Mục 7)

Trước khi cho phép người dùng bấm **`Xác nhận gửi duyệt Admin`** hoặc **`Xuất Báo cáo Excel`**, màn hình Preview hiển thị thanh/panel kiểm chứng **8 tiêu chí độ chính xác** theo thời gian thực:

| # | Tiêu chí kiểm soát (Owner Mục 7) | Chỉ báo / Bằng chứng hiển thị trên UI Preview | Trạng thái PASS / Chặn |
|---|---|---|---|
| **1** | **Đúng mã vật tư (`TEXT` số `0` đầu)** | Hiển thị kiểu `TEXT` nguyên văn (ví dụ `05-03-127`), đếm `0` mã bị mất số `0` đầu và liệt kê mã có khoảng trắng/NBSP. | `PASS` khi bảo toàn 100% chuỗi mã gốc |
| **2** | **Đúng dòng nguồn (`THEKHO` S2 `R5–R12340`)** | Hiển thị `12.336` dòng đã đọc (`R5–R12340`), xác nhận đã bao gồm `18` dòng ngoài `SUM R4` và `52` dòng ngoài `AutoFilter`. | `PASS` khi đọc đủ tới dòng cuối `R12340` |
| **3** | **Đúng cột `H1`/`H2` nguồn** | Khóa hiển thị nguồn: `E (H1)` cho luồng `HTMV1`, `F (H2)` cho luồng `HTMV2` (bỏ qua cột `K`). | `PASS` khi khớp tiêu đề `E`/`F` |
| **4** | **Đúng cột tồn kho đích** | Khóa hiển thị đích: `AC` của `Spare H1` và `AC` của `Spare H2` (chặn lỗi đảo link cũ `AB`/`AC` trên H2). | `PASS` khi đích đều là `AC` đúng kho |
| **5** | **Giá trị số lượng không thay đổi** | So sánh song song `Giá trị nguồn (E/F)` vs `Giá trị nạp Preview` cho từng dòng (phát hiện mọi sai lệch làm tròn/kiểu dữ liệu). | `PASS` khi chênh lệch `= 0` |
| **6** | **`MIN`/`MAX` không bị thay đổi** | Hiển thị bộ đếm `0` ô `MIN`/`MAX` bị ghi đè (`AA`/`AB` trên H1; `Z`/`AA` trên H2 bất biến 100%; mã mới để trống `MIN`/`MAX`). | `PASS` khi số ô `MIN`/`MAX` thay đổi `= 0` |
| **7** | **Không có dữ liệu `H1`/`H2` bị đảo** | Kiểm tra cô lập chéo: `0` bản ghi `E` ghi sang `H2`, `0` bản ghi `F` ghi sang `H1`, cột chéo `AD`/`AB` không cộng vào tồn quản lý. | `PASS` khi `crossLeakCount = 0` |
| **8** | **Mọi mã không khớp đều có cảnh báo** | Bộ đếm danh sách mã không khớp / `"Mã mới"` / sai khác trường nền đều được gắn cảnh báo tại `Thông tin cần sửa / cảnh báo`. | `PASS` khi `100%` ca lệch có cảnh báo |

---

## 3. MA TRẬN TRẢI NGHIỆM THEO 3 VAI TRÒ NGƯỜI DÙNG (`DEC-21 / 4a`)

> *Ghi chú:* Phản ánh nguyên tắc đã chốt tại `DEC-21 (4a)`; danh sách tài khoản cụ thể và phân quyền chi tiết các màn hình vận hành P2–P4 tiếp tục theo dõi tại `DEC-12` (`PENDING`).

| Nhóm màn hình / Thao tác UI | **Admin** | **Manager (`HTMV1` / `HTMV2`)** | **Nhân viên kho** *(theo quyền được cấp)* |
|---|---|---|---|
| **Xem dữ liệu nền `Spare H1` / `Spare H2`, cột `LOCKED` (`MIN`/`MAX`) & tồn chéo `AD`/`AB` (Read-Only)** | Xem cả `H1` & `H2` | Xem kho được phân công (`H1` hoặc `H2`) + xem tham khảo cột chéo `AD`/`AB` | Chỉ xem kho được cấp quyền; ẩn/chặn kho không thuộc phạm vi |
| **Nạp `THẺ KHO TỔNG`, xem Ánh xạ `E→AC`/`F→AC` & Kiểm soát 8 tiêu chí** | Toàn quyền chạy đối chiếu cả 2 luồng `H1` & `H2` | Nạp/xem Preview trong phạm vi kho mình phụ trách (`PENDING` chốt ai được upload file tổng) | Chỉ xem trạng thái/bảng dữ liệu nếu được cấp quyền xem; không tác động luồng tổng |
| **Đề xuất bổ sung mã mới xuống cuối kho (để trống `MIN`/`MAX`) / đề xuất cập nhật** | Tạo trực tiếp & duyệt | **Tạo và gửi đề xuất** trong phạm vi nhà máy (`4a`); không tự điền `MIN`/`MAX` cho mã mới | Không có quyền đề xuất bổ sung mã mới (hoặc `PENDING` nếu được cấp quyền đề xuất riêng) |
| **5 hành động chốt dữ liệu (`Sửa`, `Gộp dòng`, `Duyệt bổ sung`, `Cập nhật`, `Quyết định sai khác`)** | **DUY NHẤT CÓ QUYỀN** thực thi & phê duyệt/từ chối | **KHÔNG CÓ QUYỀN** (nút bị khóa/ẩn; chỉ theo dõi trạng thái phiếu mình đã gửi) | **KHÔNG CÓ QUYỀN** (nút bị khóa/ẩn) |
| **Xem Audit Trail 4 yếu tố & Rollback phiên bản** | Xem toàn bộ `H1` & `H2`; thực hiện Rollback | Xem lịch sử đề xuất/biến động thuộc kho mình phụ trách; không được Rollback | Chỉ xem lịch sử tra cứu cơ bản nếu được cấp quyền (`DEC-12` `PENDING`) |
| **Xem trước & Xuất Báo cáo Excel 8 nhóm cột / 5 cột đỏ (`SL cần đặt = MAX(0, MIN - Tồn)`)** | Xem & xuất cả `HTMV1`, `HTMV2` | Xem trước, điền/đề xuất cột phụ trợ (`Mục đích`, `Người đặt`, `Xưởng`, `Thông tin cần sửa` – `PENDING`) & xuất báo cáo kho mình | Xem/xuất theo đúng phạm vi quyền được Admin cấp (`DEC-12` `PENDING`) |

---

## 4. YÊU CẦU HIỂN THỊ TRẠNG THÁI PHÂN TÁN (`3 SERVERS`) & `OFFLINE / SYNC`

Kiến trúc bắt buộc gồm **1 Central Server (HTMV2) + 1 Local Server (HTMV1) + 1 Local Server (HTMV2)** (`PROJECT_STATE.md`). Để chống thao tác nhầm khi đường truyền `Mas-aio` hoặc kết nối tới Central bị gián đoạn:

1. **Thanh trạng thái Server & Kết nối cố định (Persistent Status Bar):**
   - Hiển thị rõ **Node đang kết nối**: `LOCAL HTMV1` / `LOCAL HTMV2` / `CENTRAL (HTMV2)`.
   - Hiển thị **3 đèn trạng thái thời gian thực**: (a) Kết nối tới Local Server của kho, (b) Kết nối tới Central Server qua `Mas-aio`, (c) Trạng thái đồng bộ gần nhất (`Đã đồng bộ lúc HH:mm:ss` / `Đang chờ đồng bộ: N bản ghi` / `Có xung đột chờ Admin`).
2. **Nhãn cảnh báo độ mới dữ liệu khi `Offline` / Mất kết nối Central:**
   - Khi `Local HTMV1` mất kết nối tới `Central HTMV2`: gắn banner cảnh báo vàng/đỏ tại các màn hình `Đối chiếu`, `Hàng đợi Admin`, `Báo cáo đặt hàng`: *"Đang mất kết nối Central Server – dữ liệu tham khảo hoặc trạng thái duyệt từ Central có thể chưa phải mới nhất"*.
   - **Khóa bảo vệ trên UI (chờ chốt `DEC-10` ở `P0-T06`):** Không hiển thị trạng thái *"Đã duyệt chính thức toàn hệ thống"* nếu phiếu Admin cần đồng bộ từ Central chưa xác nhận hoàn tất; đề xuất do Manager gửi lúc mất mạng gắn nhãn **`"Lưu tạm tại Local – chờ đồng bộ lên Hàng đợi Admin"`**.
3. **Hiển thị xung đột đồng bộ (`Sync Conflict`):**
   - Khi phát sinh xung đột sau khi nối mạng lại, UI không tự ẩn hay tự chọn bản mới hơn; bắt buộc đẩy vào hàng đợi cảnh báo để **Admin** xem trước–sau và quyết định (`ADM-01`, `DEC-10` `PENDING`).

---

## 5. DANH SÁCH YÊU CẦU DỮ LIỆU / `API CONTRACT` ĐẦU VÀO FE CẦN BE CHỐT

*(FE chỉ liệt kê nhu cầu dữ liệu đầu vào/đầu ra ở mức hợp đồng chức năng; không tự bịa URL endpoint hay thiết kế DB, chờ BE chốt trong bước thiết kế sau khi đủ dữ liệu khảo sát `P0-T06`.)*

| Nhóm hợp đồng dữ liệu | Dữ liệu FE cần BE cung cấp / tiếp nhận | Ràng buộc bắt buộc |
|---|---|---|
| **1. Hồ sơ nền & Schema Kho (`H1` / `H2`)** | Metadata phiên bản nền (`versionId`, `sha256`, `updatedAt`, tổng dòng/cột), dữ liệu bảng nền tách theo `warehouse = H1 | H2`, danh sách `lockedFields` (`materialCode`, `materialName`, `min`, `max`...), trường tồn kho đích (`AC`), và giá trị cột tồn chéo (`AD`/`AB`) kèm `readOnly = true`. | Bảo toàn `string` cho mã vật tư (không mất số `0` đầu); `MIN`/`MAX` chỉ lấy từ `Spare H1`/`H2`, không lấy từ `THEKHO`. |
| **2. Kiểm tra, Ánh xạ & Đối chiếu `THEKHO`** | Kết quả tiền kiểm tra `THEKHO` S2 đủ từ `R5–R12340` (`sha256`, cảnh báo `18` dòng ngoài `SUM`/`52` dòng ngoài `AutoFilter`, thống kê `" "`/`"0"`/`0` ngày); cấu hình ánh xạ khóa cứng `E → H1 AC`, `F → H2 AC` (kèm cờ cảnh báo link cũ `AB`/`AC` bị đảo trên `Spare H2`); dữ liệu đối chiếu tách 2 luồng `H1`/`H2` + cờ `existsInBothWarehouses`. | Không trộn `H1`/`H2`; không cắt dòng tại `R12288` hay `R12322`; không tự sửa các trường ngoài `AC`. |
| **3. Preview Nhóm trùng & Đề xuất mã mới** | Danh sách nhóm theo `groupKey = materialCode` giữ nguyên từng dòng gốc (`rowIndex`, `duplicateType`: `VALID_MULTI_ROW` vs `PENDING_CODE` cho `"Mã mới..."`); danh sách mã mới đề xuất bổ sung xuống cuối file tương ứng với `min = null`, `max = null`, `proposedAppendPosition`. | Trả nguyên bản từng dòng, không tự gộp; cấm tự điền `MIN`/`MAX` cho mã mới. |
| **4. Cảnh báo Sai khác 6 yếu tố & Hàng đợi Admin (`4a`)** | Danh sách sai khác trả đủ 6 yếu tố (`materialCode`, `materialName`, `warehouse`, `currentValue`, `newValue`, `diffField`, `alertLevel`, `suggestedAction`, `isLockedField`, `valueType`); API gửi đề xuất (Manager) và API thực thi 5 hành động của Admin. | Sai khác ở trường ngoài tồn kho (`Tên VT`, `MIN`, `MAX`...) chỉ sinh cảnh báo cho `Thông tin cần sửa / cảnh báo`; RBAC Backend chặn 100% non-Admin. |
| **5. Audit Trail 4 yếu tố & Rollback** | Nhật ký trả đủ `beforeSnapshot`, `afterSnapshot`, `actorUser`, `approverAdmin`, `decisionStatus`, `decisionReason`, `timestamp`, `versionId`; danh sách phiên bản phục hồi. | Mọi thay đổi được duyệt đều phải sinh bản ghi Audit bất biến trước khi trả `SUCCESS`. |
| **6. Tính `SL cần đặt = MAX(0, MIN - Tồn mới)`, Kiểm soát 8 tiêu chí & Xuất Excel** | Dữ liệu Preview báo cáo riêng từng kho (`H1` / `H2`) đã lọc mặc định `newStock < fixedMin` (`orderQty > 0`) gồm đủ **8 nhóm cột bắt buộc** (nổi bật 5 cột đỏ AutoFilter), tab/danh sách riêng cho các dòng `missingMin` (~97% trên `H2`), payload kết quả **8 tiêu chí kiểm soát độ chính xác**, và luồng tải file `.xlsx` riêng từng kho. | Cô lập phép tính theo từng kho; bổ sung đủ cột `Thông tin cần sửa` cho `HTMV2`; file `.xlsx` xuất ra giữ `TEXT` cho `Mã vật tư` và AutoFilter 5 cột đỏ. |
| **7. Trạng thái Node Server & Sync** | Trạng thái node hiện tại (`LOCAL_H1`, `LOCAL_H2`, `CENTRAL_H2`), kết nối Central/Local, số bản ghi chờ đồng bộ (`pendingSyncCount`) và số xung đột (`syncConflictCount`). | Phản ánh trung thực trạng thái mất mạng để UI khóa/cảnh báo kịp thời. |

---

## 6. DANH SÁCH CÂU HỎI UX & MẪU BÁO CÁO CÒN `PENDING` (CHỜ OWNER & KHO `HTMV1`/`HTMV2`)

Toàn bộ các điểm sau đây **không tự suy diễn** và cần chốt trong `P0-T06`/`P0-T07` cùng khảo sát 5 đầu mối:

1. **`REQ-EXL-PEND-11` (2 điểm phụ sau Đính chính Owner `v1.1`) & `H1-06` / `H2-03`:**
   - **Làm tròn tồn kho thập phân & Quan hệ `DEC-13`:** Khi `Tồn kho mới` từ `THEKHO` là số thập phân (như tổng tồn `83190.394` ở `E4`), công thức `SL cần đặt = MAX(0, MIN cố định - Tồn kho mới)` hiển thị/làm tròn thế nào (làm tròn lên số nguyên, giữ thập phân hay quy tắc riêng) và mối liên hệ với quy tắc Mức ưu tiên 2 bước 1% (`DEC-13` / `VM-05`)?
   - **Xử lý ~97% dòng trống `MIN` trên `Spare H2` (`Z` mới có `186`/`6.591` dòng):** Trên UI Preview báo cáo `HTMV2`, ngoài tab cảnh báo riêng các dòng thiếu `MIN`, Owner/kho dự kiến quy trình bổ sung `MIN` cố định ra sao (nhập từng dòng có phê duyệt Admin hay nạp bảng định mức riêng)?
   - **Thao tác điền 4 cột phụ trợ & cột bổ sung thêm trên Preview/Excel:** Trên Web Preview báo cáo đặt hàng, người dùng có được sửa trực tiếp hoặc chọn mặc định từ `THEKHO` (`U/V/W` của H1, `AA/AB/AC` của H2) cho các cột `Mục đích sử dụng`, `Người đặt`, `Xưởng`, `Thông tin cần sửa` trước khi xuất `.xlsx` không? Ngoài **8 nhóm cột bắt buộc** đã chốt, kho `HTMV1`/`HTMV2` có cần hiển thị thêm cột phụ trợ nào (như `Tên vật tư`, `ĐVT`, `Đặc điểm KT`, `MAX cố định`, `Mức độ ưu tiên`) khi xem/xuất không?
2. **`ADM-02` & `REQ-EXL-PEND-06` (Thao tác Preview, Nhóm dòng trùng & Hàng đợi Admin):**
   - Trong **Hàng đợi phê duyệt Admin**: Admin cần thao tác duyệt/từ chối **từng dòng riêng lẻ**, **theo nhóm mã vật tư**, hay **duyệt hàng loạt (bulk approve)**?
   - Khi giữ nguyên & nhóm gần các dòng trùng mã trên UI và file Excel xuất: thứ tự sắp xếp phụ trong cùng một mã vật tư dựa theo tiêu chí nào (`STT` gốc, `Xưởng`, `Thiết bị sử dụng`, hay `Thời gian nhập`)?
3. **`REQ-EXL-PEND-01`, `03`, `04`, `05`, `07`, `09`, `10` (Hiển thị ngoại lệ dữ liệu & Cơ chế xuất phiên bản trên UI):**
   - **`REQ-EXL-PEND-01`:** Tiêu chí định lượng xác định một dòng `THEKHO` S2 thuộc `H1`, `H2` hay cả hai khi cột tổng `E`/`F = 0` nhưng khối nội dung `T:Y`/`Z:AF` có dữ liệu hoặc mã đã có trong `Spare`.
   - **`REQ-EXL-PEND-03` & `04`:** Quy tắc hiển thị/chuẩn hóa mã bị dư khoảng trắng/NBSP (`92` ô cột `B`), danh sách trường ngoài tồn kho cần sinh cảnh báo tại `Thông tin cần sửa / cảnh báo` (tuyệt đối không tự sửa), và luồng xử lý nhóm `386+` dòng `"Mã mới"` (`HTMV1`) / `2.291` dòng `"Mã mới"` (`HTMV2`).
   - **`REQ-EXL-PEND-05`, `07`, `09`:** Hiển thị kèm thông tin Sheet 1 `Mã vật tư` (`24.786` dòng, `23` mã trùng) hay chỉ Sheet 2; bộ trường điền sẵn khi đề xuất thêm mã mới xuống cuối file (giữ nguyên bắt buộc để trống `MIN`/`MAX`); mức cảnh báo màu (`BLOCK`/`WARN`/`INFO`) giữa ô trống, `0` cứng (`1.482` ô cột ngày `Y`/`AF`), chuỗi `"0"`, `" "` và `#N/A`/`#REF!`.
   - **`REQ-EXL-PEND-10`:** Cơ chế hiển thị lịch sử phiên bản xuất Excel & Rollback khi tách bỏ `10 External Links` cá nhân.
4. **`IT-06`, `H1-08`, `H2-05` (Môi trường thiết bị người dùng kho):**
   - Độ phân giải màn hình chuẩn, trình duyệt (`Chrome`/`Edge` phiên bản nào) và số người dùng đồng thời trên PC/Laptop tại `HTMV1` & `HTMV2` để thiết kế mật độ bảng nhiều cột (`36–37` cột trên Excel gốc).

---

*Hết báo cáo `P0-T04-EXL-FE-01` (`v1.2`).*
