# BÁO CÁO KIỂM THỬ VẬN HÀNH HỆ THỐNG 4 AGENT (4 CUỘC HỘI THOẠI CẤP PROJECT – `ANTIGRAVITY 2.35.0`)

- **Ngày kiểm thử:** `2026-11-25` | **Phiên bản nền tảng:** `Antigravity 2.35.0` (Windows)
- **Project kiểm thử:** `1. WMS_PROJECT` (`projectId = 8754930d-9e0d-4e4b-8abf-45e0e94d5b66`)
- **Phương án chốt thực nghiệm:** **Phương án 1 (`PA1`) — 4 cuộc hội thoại cấp Project hiển thị trực tiếp ở thanh bên trái liên kết 2 chiều tự động qua `send_message`**, kết hợp sẵn 3 Custom Subagents bền vững (`.agents/agents/wms-*.md`).
- **KẾT LUẬN TỔNG THỂ:** **`PASS` (5/5 hạng mục kiểm chứng đạt)**

---

## 1. DANH SÁCH 4 CUỘC HỘI THOẠI ĐÃ KHỞI TẠO & GHIM (`pinned=True`)

| STT | Tên hiển thị bên trái | `conversationId` | `parentConversationId` | Tệp vai trò liên kết | Trạng thái sau test |
|---|---|---|---|---|---|
| 1 | **`BOSS – WMS`** | `5750d341-0248-4cae-928b-55615e16adf0` | `""` *(Top-level)* | `.agents/rules/wms-boss-orchestrator.md` | `RUN_STATE_IDLE` |
| 2 | **`FRONT-END – WMS`** | `3ae3fad6-a677-4454-acd4-eed00f7282ce` | `""` *(Top-level)* | `.agents/agents/wms-frontend.md` | `RUN_STATE_IDLE` |
| 3 | **`BACK-END – WMS`** | `edea3d66-c34c-4fbe-854a-a4e30b0d2b81` | `""` *(Top-level)* | `.agents/agents/wms-backend.md` | `RUN_STATE_IDLE` |
| 4 | **`TESTER – WMS`** | `a120b2aa-b2f3-47e7-ad37-b4497b437a20` | `""` *(Top-level)* | `.agents/agents/wms-tester.md` | `RUN_STATE_IDLE` |

- **Hội thoại cũ được giữ nguyên 100% (không xóa/archive):** `Khôi Phục Phiên WMS` (`b3b3d9ab-2c7e-4b0d-b09e-065d7c86e1c5`) và `OLD` (`cb5db0a0-7417-4a8d-992a-5cef566ab724`).

---

## 2. BẢNG KẾT QUẢ 5 KỊCH BẢN KIỂM CHỨNG THỰC NGHIỆM (DRY-RUN)

| # | Kịch bản kiểm chứng | Bằng chứng thực tế ghi nhận | Kết quả |
|---|---|---|---|
| **1** | **Tự động nạp Custom Subagents bền vững (`.agents/agents/`)** | Hội thoại mới `BOSS – WMS` xác nhận trực tiếp danh sách `Available subagents` gồm đủ: `wms-backend`, `wms-frontend`, `wms-tester` mà không cần chạy `define_subagent`. | **PASS** |
| **2** | **Giao tiếp ngang cấp 2 chiều (`send_message`) trên chat cấp Project** | Gửi `[DRY-RUN TEST PA1-V2]` sang `BACK-END – WMS` (`edea3d66...` đã khởi tạo lượt đầu) → tự động thức dậy (`auto-wake`) và gửi `[PA1-PONG-OK]` đánh thức lại sau `5 giây`. *(Ghi nhận kỹ thuật quan trọng: chat trống 0 tin nhắn không tự thức dậy; phải khởi tạo 1 lượt đầu trước — cả 4 chat đã khởi tạo xong).* | **PASS** |
| **3** | **Điều phối SONG SONG cả 3 chat từ `BOSS – WMS`** | `BOSS – WMS` gửi lệnh song song đồng thời tới `FRONT-END – WMS`, `BACK-END – WMS`, `TESTER – WMS` lúc `19:25:01` → tự động nhận đủ 3 phản hồi (`[FE-OK]`, `[BE-OK]`, `[TESTER-OK]`) và trả `[DRYRUN-BOSS-4CHAT-PASS]` lúc `19:25:32` (**tổng 31 giây**). | **PASS** |
| **4** | **Tái đánh thức lần 2 giữ nguyên ngữ cảnh (`idle → running → idle`)** | `BACK-END – WMS` xác nhận chính xác đây là lần đánh thức thứ 2 và vẫn nhớ trọn vẹn tin nhắn `[PA1-PONG-OK]` của lượt trước; sau khi trả lời tự về `RUN_STATE_IDLE` (`0` token). | **PASS** |
| **5** | **Bảo vệ Workspace, tài liệu quản trị & 3 file Excel gốc** | `git diff --stat` trống 100% trên `00_PROJECT_DOCUMENTS/`; `SHA-256` 3 file Excel gốc bất biến 100%; `01_SOURCE_CODE/`, `02_DATABASE/`, `04_BACKUP/` vẫn trống `0` mục. | **PASS** |

---

## 3. LƯU Ý KỸ THUẬT MINH BẠCH CHO OWNER KHI VẬN HÀNH

1. **Chọn Model trong từng cuộc hội thoại:** Các hội thoại tạo qua `CreateConversation` khởi tạo mặc định ở mức `flash` để tiết kiệm thời gian khởi tạo. Khi bắt đầu làm việc thật trong **`BOSS – WMS`** (hoặc `BACK-END – WMS` / `FRONT-END – WMS` / `TESTER – WMS`), Owner chọn model mong muốn (ví dụ **Gemini 4 Neon (High)** hoặc `Pro`) ngay tại ô chọn Model trên thanh chat.
2. **Cơ chế bảo vệ Mode A (Read-Only) cho `TESTER – WMS` (`DEC-20`):**
   - Trên cuộc hội thoại cấp Project `TESTER – WMS`, quyền chỉ đọc được thực thi bằng quy định vai trò `.agents/agents/wms-tester.md` + **hậu kiểm bắt buộc của BOSS (`git status --ignored` & `git diff --stat`)**.
   - Với các phiên kiểm định nhạy cảm cần **khóa cứng 100% không có tool ghi ở mức nền tảng (`EnableWriteTools=false`)**, `BOSS – WMS` có thể gọi trực tiếp Custom Subagent `wms-tester` (hoặc `define_subagent(EnableWriteTools=false)`).
3. **Bật chạy nền khi đóng cửa sổ (nếu Owner muốn):** Vào **Settings → Application** bật `Run in background` và `Keep computer awake` (thao tác trực tiếp trên UI của Owner).
