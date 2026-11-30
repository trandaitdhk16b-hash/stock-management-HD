# SESSION CHECKPOINT – 20261125-05 (THU HỒI `PASS` CŨ `INC-P0-001`, KIỂM TRA ĐỘC LẬP `Spare H1` & `Spare H2`, CƠ CHẾ MỚI NGĂN TÁI DIỄN)

1. **Session ID & Thời điểm cập nhật:** `BOSS – WMS` (`5750d341-0248-4cae-928b-55615e16adf0`) | `2026-11-25 22:33+07:00`
2. **Giai đoạn & Trạng thái hiện tại:** `P0 – Khảo sát & chuẩn hóa kiến trúc` (`HALTED` tại `P0-T04` theo sự cố `INC-P0-001`)
   - **Đã thu hồi trạng thái `PASS` cũ đối với bảng ánh xạ cột `P0-T04` (bảo toàn 100% lịch sử, không xóa tài liệu gốc):**
     - Ghi bổ sung thông báo thu hồi `INC-P0-001` (`REVOKED / HALTED – HEADER_FORMULA_DATA_CONFLICT`) vào cuối `05_QC_REPORTS/P0_T04_EXCEL_QC_REPORT.md`.
     - Cập nhật `06_CHECKPOINTS/AGENT_RUNTIME_STATE.json`: `P0-T04` chuyển từ `PASS_V1.2_PENDING_OWNER_MAPPING_AND_TC_APPROVAL` sang **`HALTED_MAPPING_CONFLICT_PASS_REVOKED`**, mở `INC-P0-001`.
   - **Chưa sửa bảng ánh xạ** trong `WMS_CORE_REQ_EXCEL_SYNC_AND_RECONCILIATION.md`, `P0_T04_EXCEL_ANALYSIS_{BE,FE}.md`, `DECISION_LOG.md`, `PROJECT_STATE.md` (chờ Owner phê duyệt).
3. **Trạng thái 4 Agent (tất cả `IDLE`):**
   - `BOSS – WMS`, `BACK-END – WMS`, `FRONT-END – WMS`, `TESTER – WMS` (Mode A Read-Only, hậu kiểm `0` file sửa): tất cả `IDLE`.
4. **Kết quả kiểm tra dữ liệu thực tế độc lập (Chỉ đọc 100%, `.NET ZipFile.OpenRead + XmlReader`, `SHA-256` trước = sau trên cả 3 file):**
   - **`Spare H2.xlsx` (`AB`/`AC`) → `HALT – HEADER_FORMULA_DATA_CONFLICT`:**
     - `AB6="H1"` nhưng `6.591/6.591` công thức `normal` trỏ `[1] HTMV2` & khớp `THEKHO S2 F (H2)` = `3.435/3.553` (`96,68%`).
     - `AC6="H2"` nhưng `6.591/6.591` công thức `normal` trỏ `[2] HTMV1` & khớp `THEKHO S2 E (H1)` = `3.432/3.553` (`96,60%`).
     - Đã kiểm chứng độc lập `24` mã (`BE`) + `24` mã (`TESTER`).
   - **`Spare H1.xlsx` (`AC`, `AD`, `AF`) → `CLEAN` (trên `AC`, `AD`); `AF` là nguồn cũ tháng 10 lỗi (`2.700` lỗi):**
     - `AC` (`H1+ES`, số cứng chốt `16-11-2026`, `0` công thức) khớp `THEKHO S2 E (H1)` = `5.115/5.163` (`99,07%`); `48` dòng lệch là biến động ngày `16/11 → 25/11` (chứng minh qua chuỗi thời gian 3 chiều `05/11 → 16/11 → 25/11`).
     - `AD` (`H2`, số cứng chốt `16-11-2026`) khớp `THEKHO S2 F (H2)` = `5.147/5.163` (`99,69%`); `16` dòng lệch do biến động ngày.
     - `0` dòng ẩn; `7` cột ẩn (`G`, `H:L`, `M`) nằm ngoài cụm tồn kho.
     - Đã kiểm chứng độc lập `18` mã (`BE`) + `16` mã (`TESTER`).
5. **Sự cố đang mở:** `INC-P0-001` (`Critical` – `HALTED_PENDING_OWNER_APPROVAL`).
6. **Công cụ trích xuất trên máy hiện tại (kiểm tra chỉ đọc, không cài phần mềm):** `py` không tồn tại; `python` trong `PATH` chỉ là stub `WindowsApps`; đã dùng công cụ trích xuất OpenXML tất định tương đương OpenPyXL (`.NET ZipFile.OpenRead + XmlReader` đọc trực tiếp `workbook.xml`, `styles.xml`, `sharedStrings.xml`, `externalLinks/*`, `sheet*.xml`).
7. **Cơ chế mới ngăn lỗi tái diễn (6 chốt chặn bắt buộc – sẽ chuẩn hóa vào `.agents/` & Protocol khi Owner duyệt):**
   1. Cấm AI suy đoán cột từ tiêu đề; bắt buộc trích xuất bằng script tất định đọc OpenXML (hoặc Python/OpenPyXL khi môi trường được phép cài).
   2. Bắt buộc thu thập đủ 6 lớp thuộc tính (`cell address`, `<v>` + `styles.xml`, `normal/shared formula`, `hidden col/row`, `merged cells`, `externalLinks/definedNames`).
   3. Bắt buộc chạy **Cross-File Empirical Correlation Check** giữa `Spare H1`, `Spare H2` và `THEKHO` theo mã vật tư trên toàn bộ tập khớp + tối thiểu 20 mẫu thực tế trước khi lập bảng ánh xạ.
   4. Quy tắc **Hard-Halt (`HEADER_FORMULA_DATA_CONFLICT`)**: bất kỳ mâu thuẫn nào giữa tiêu đề ↔ công thức ↔ dữ liệu thực tế → phát cảnh báo và DỪNG ngay, cấm AI tự chọn cách hiểu.
   5. Kiểm tra độc lập 2 kênh (`TESTER` tự viết/chạy script đọc trực tiếp Workbook gốc, không sao chép kết luận `BE`).
   6. Thu hồi `PASS` bảo toàn lịch sử (append-only) & chỉ cập nhật bảng ánh xạ sau khi có bằng chứng độc lập + phê duyệt của Owner.
8. **Chờ quyết định Owner:**
   - Phê duyệt phương án xử lý cặp cột `AB`/`AC` trên `Spare H2.xlsx` (Phương án 1, Phương án 2, hay phương án riêng của Owner).
   - Phê duyệt chuẩn hóa cơ chế 6 chốt chặn mới vào `.agents/` / tài liệu vận hành và mở lại việc cập nhật đồng bộ bảng ánh xạ + chạy Dry-Run Read-Only.
9. **Hành động BỊ CẤM:** Không sửa file Excel gốc, không sửa bảng ánh xạ trước khi Owner duyệt, không ghi Database, không chạy Sync thật, không cài phần mềm, không tự commit Git, giữ khóa cứng P6 5 bước.
