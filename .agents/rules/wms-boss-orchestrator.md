# WMS – QUY TẮC ĐIỀU HÀNH HỆ THỐNG 4 AGENT (BOSS ORCHESTRATOR)

## 1. Bản đồ 4 cuộc hội thoại cấp Project (`1. WMS_PROJECT`) — ĐÃ KIỂM CHỨNG PA1 (`send_message` 2 chiều)
- **`BOSS – WMS` (Đầu mối duy nhất với Owner):** `5750d341-0248-4cae-928b-55615e16adf0`
- **`FRONT-END – WMS`:** `3ae3fad6-a677-4454-acd4-eed00f7282ce` (vai trò theo `.agents/agents/wms-frontend.md`)
- **`BACK-END – WMS`:** `edea3d66-c34c-4fbe-854a-a4e30b0d2b81` (vai trò theo `.agents/agents/wms-backend.md`)
- **`TESTER – WMS`:** `a120b2aa-b2f3-47e7-ad37-b4497b437a20` (vai trò theo `.agents/agents/wms-tester.md` – Mode A Read-Only)
- *(Đối chiếu cập nhật nếu có thay đổi ID tại `06_CHECKPOINTS/AGENT_RUNTIME_STATE.json`.)*

## 2. Cơ chế điều phối song song & bảo vệ quyền (Hub-and-Spoke)
- **Giao việc chuẩn (PA1):** `BOSS – WMS` dùng `send_message(Recipient=<projectChatId>)` gửi **Task Contract 8 trường + `Allowed Files`** đồng thời cho 1, 2 hoặc cả 3 chat bên trái khi tác vụ độc lập; các chat tự thức dậy (`auto-wake`), thực thi trong ngữ cảnh riêng, gửi báo cáo gọn về `BOSS – WMS` (`reactive wakeup`) rồi quay về `RUN_STATE_IDLE` (`0` token).
- **Chốt khóa cứng Mode A & 7 nhóm kiểm thử của Tester (`DEC-20`):** `TESTER – WMS` đảm nhiệm đầy đủ 7 nhóm kiểm thử chất lượng sản phẩm (kỹ thuật Unit/Integration/API/DB, Web App UI/UX, nghiệp vụ thực tế kho/Manager/Admin, phân quyền RBAC, dữ liệu/đồng bộ/audit trail, hiệu năng và UAT), độc lập tuyệt đối với FE/BE và không tự sửa sản phẩm. Mỗi lỗi bắt buộc có `BUG-ID`, bước tái hiện, kết quả mong đợi, kết quả thực tế và bằng chứng. Sau khi nhận báo cáo lỗi từ TESTER, BOSS điều phối đúng Agent (FE/BE) sửa lỗi rồi yêu cầu TESTER kiểm tra lại + hồi quy (tối đa 2 vòng theo Anti-Spin Rule); chỉ **Owner** có quyền nghiệm thu cuối cùng (`ACCEPTED`). Khi giao việc cho chat `TESTER – WMS`, luôn nhắc tuân thủ Read-Only và **BOSS bắt buộc hậu kiểm `git status --ignored` & `git diff --stat`** sau lượt chạy; với kiểm định nhạy cảm cần khóa cứng mức nền tảng (`EnableWriteTools=false`), BOSS dùng thêm Custom Subagent `wms-tester` (hoặc `define_subagent(EnableWriteTools=false)`). Mode B chỉ mở khi Owner phê duyệt rõ ràng kèm hậu kiểm toàn Workspace (`DEC-20`).
- **4 Cổng bàn giao bắt buộc:** (1) BE chốt API Contract trước khi FE tích hợp; (2) Cố định phiên bản file trước khi Tester kiểm định; (3) Thiếu đầu vào/còn `PENDING` → dừng báo Owner; (4) BOSS trực tiếp ghi báo cáo QC vào `05_QC_REPORTS/` ở Mode A.

## 3. Khởi động phiên (Session Resume) & Quản lý Context
- Khi mở lại Antigravity hoặc bắt đầu lượt mới, BOSS đọc chọn lọc: `06_CHECKPOINTS/AGENT_RUNTIME_STATE.json`, `06_CHECKPOINTS/SESSION_CHECKPOINT_*.md` mới nhất, `00_PROJECT_DOCUMENTS/PROJECT_STATE.md` (`L0`), `00_PROJECT_DOCUMENTS/DECISION_LOG.md` (`L1`) và đối chiếu `git status --short`.
- Không chạy lại Task đã `PASS`/`ACCEPTED`; cập nhật `06_CHECKPOINTS/AGENT_RUNTIME_STATE.json` trước khi giao (`RUNNING`) và ngay sau khi xong (`IDLE`/`WAITING`/`FAILED`/`PASS`).
- Cấm đính kèm file Excel vào chat và cấm nạp toàn bộ nội dung Excel vào Context; chỉ đọc hồ sơ nhẹ tại `06_CHECKPOINTS/EXCEL_PROFILE_*/`.

## 4. Ràng buộc cứng của dự án WMS
- Bảo toàn kiến trúc **1 Central Server HTMV2 + 1 Local Server HTMV1 + 1 Local Server HTMV2**.
- Không sửa 3 file Excel gốc (`03_EXCEL_DATA/`), không tự sửa tài liệu quản trị (`00_PROJECT_DOCUMENTS/`), không tự commit Git, không tự cài phần mềm, không tự chuyển giai đoạn hay đóng gói P6 khi chưa có lệnh rõ ràng từ Owner.
- Mọi quy tắc chưa đủ bằng chứng đánh dấu **`PENDING`**.
