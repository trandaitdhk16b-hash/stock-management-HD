# SESSION CHECKPOINT `20261126_05` – HOÀN THIỆN 3 NỘI DUNG CHUYÊN SÂU THIẾT KẾ PHASE 1 (`v1.3.1`, QC ĐỘC LẬP `PASS 100%` – CHỜ OWNER QUYẾT ĐỊNH)

## 1. Thông tin định danh phiên
- **Thời điểm lưu:** `2026-11-26T19:16:00+07:00`
- **Dự án:** `1. WMS_PROJECT` (`e:\0000. PHẦN MỀM KHO\1. WMS_PROJECT`, `projectId = 8754930d-9e0d-4e4b-8abf-45e0e94d5b66`)
- **Primary Orchestrator:** `BOSS – WMS` (`5750d341-0248-4cae-928b-55615e16adf0`)
- **Checkpoint liền trước:** `06_CHECKPOINTS/SESSION_CHECKPOINT_20261126_04.md`
- **Kiến trúc bất biến:** `1 Central Server HTMV2 + 1 Local Server HTMV1 + 1 Local Server HTMV2` (liên kết minh bạch với `VPS Ubuntu 24.04` & `Supabase`)
- **Cổng P6:** `Web Demo → Người dùng kiểm thử → Người dùng nghiệm thu → Người dùng ra lệnh rõ ràng → P6 đóng gói và cài đặt.`

## 2. Kết quả hoàn thiện 3 nội dung Owner yêu cầu (`v1.3.1` – QC `PASS 100%`)
1. **Khóa định danh mã vật tư & Bộ `TC-CODE-01` – `TC-CODE-08`:**
   - `raw_code` bất biến 100%; `normalized_code` chỉ dùng tìm kiếm (non-unique B-Tree Index) & phát hiện xung đột — **`0` ràng buộc `UNIQUE` trên `normalized_code`** trong cả `18` bảng DB.
   - Không tự động gộp, sửa hoặc cập nhật tồn kho giữa 2 mã khác nhau; `NORMALIZATION_COLLISION` bắt buộc `COLLISION_HOLD` chờ `ADMIN`.
   - Bộ **`TC-CODE-01` – `TC-CODE-08`** khớp 1–1 giữa BE & FE và đối khớp 100% với OpenXML gốc cho đủ 6 dạng (`.`, `-/_//` + hậu tố, space đầu/cuối & `>= 2` space nội bộ, `NBSP \u00A0`, `\n`, số `0` đầu & thuần số `"0020"` vs `"20"`).
2. **Kiến trúc 5 thành phần độc lập & So sánh `L1` vs `L2`:**
   - Sơ đồ Mermaid tách riêng 5 thành phần: `VPS Ubuntu 24.04`, `Supabase`, `CENTRAL_HTMV2`, `LOCAL_HTMV1`, `LOCAL_HTMV2` (giữ nguyên kiến trúc 3 máy chủ nội bộ).
   - Làm rõ 3 phần: (a) Dữ liệu nằm ở đâu? (b) Máy nào xử lý khi mất mạng (3 kịch bản: mất Internet ra VPS/Supabase, đứt `Mas-aio`, lỗi `CENTRAL_HTMV2`)? (c) Dữ liệu gửi & nhận thế nào (`sync_outbox/inbox/watermarks/conflicts` + `GET /api/v1/sync/status` trả đủ `nodes` & `cloud_components`).
   - So sánh `Mô hình L1` vs `Mô hình L2` trên 3 trục: luồng dữ liệu thực tế, chi phí (`2–4 triệu VNĐ/năm`), vận hành/bảo trì.
3. **Đánh giá định lượng Backend Runtime (`R1`, `R2`, `R3`) trên cùng 6 tiêu chí (`100%` trọng số):**
   - `Option R1 (.NET 8 Linux)` = **`9,52 / 10`** (Hạng 1) > `Option R3 (Python 3.12 FastAPI)` = **`8,22 / 10`** (Hạng 2) > `Option R2 (Node.js 20 TS)` = **`7,57 / 10`** (Hạng 3) — đã được `TESTER – WMS` tự tính lại độc lập khớp 100%.
   - Đề xuất kỹ thuật 1 phương án: **`Option R1 (.NET 8 Linux) + Mô hình L1`** kèm lý do thực nghiệm P0, **chờ Owner quyết định tại `DEC-09`**.

## 3. Tài liệu đã cập nhật
- `00_PROJECT_DOCUMENTS/P1_DESIGN_BACKEND_DB_API_SYNC.md` (`v1.3.1`, `77.390` bytes, `443` dòng – QC `PASS`)
- `00_PROJECT_DOCUMENTS/P1_DESIGN_FRONTEND_UI_UX.md` (`v1.3.1`, `66.390` bytes, `424` dòng – QC `PASS`)
- `05_QC_REPORTS/P1_DESIGN_QC_REPORT.md` (append-only đầy đủ Vòng 1 `v1.3` + Retest 1 `v1.3.1` **`PASS`**)
- `00_PROJECT_DOCUMENTS/PROJECT_STATE.md` (`P1-DESIGN = QC PASS v1.3.1 (CHƯA DUYỆT CODE)`)
- `06_CHECKPOINTS/AGENT_RUNTIME_STATE.json` (4 agent `IDLE`, `openBugs: []`, `openIncidents: []`)
- `06_CHECKPOINTS/SESSION_CHECKPOINT_20261126_05.md` (file này)

## 4. Xác minh bất biến 3 Workbook gốc (`SHA-256`)
- `Spare H1.xlsx`: `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922` (KHÔNG ĐỔI)
- `Spare H2.xlsx`: `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` (KHÔNG ĐỔI)
- `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx`: `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` (KHÔNG ĐỔI)

## 5. Giới hạn an toàn đã tuân thủ tuyệt đối
- `0` dòng mã nguồn ứng dụng, `0` DB thật, `0` triển khai Sync, `0` sửa dữ liệu sản xuất/Excel gốc, **`0` Git Commit**, `0` cài đặt phần mềm.

## 6. Trạng thái 4 Agent
- `BOSS – WMS`, `FRONT-END – WMS`, `BACK-END – WMS`, `TESTER – WMS`: toàn bộ `IDLE`.

## 7. Lỗi đã mở / đóng trong đợt này
- `BUG-P1-007` (`HIGH`), `BUG-P1-008` (`HIGH`), `BUG-P1-009` (`MEDIUM`): mở Vòng 1 `v1.3` → vá song song `v1.3.1` → **`CLOSED (VERIFIED PASS)`** ở Retest 1.
- `openBugs`: **`0`**.

## 8. Các quyết định trình Owner chốt rõ ràng (KHÔNG tự suy diễn)
1. **Phê duyệt Thiết kế `Phase 1 v1.3.1` & Mở khóa lập trình Web Demo:** Có phê duyệt bộ thiết kế `v1.3.1` và cho phép bắt đầu lập trình **Web Demo Phase 1** hay chưa?
2. **Chốt `DEC-09` – Mô hình liên kết hạ tầng:** Chọn **`Mô hình L1`** (đề xuất: `VPS Ubuntu 24.04 + Supabase` cho Web Demo/Mirror/Backup + `PostgreSQL 16` nhẹ trên 3 máy chủ LAN) hay **`Mô hình L2`** (`Supabase Self-Hosted Docker` trên cả 3 máy chủ LAN)?
3. **Chốt `DEC-09` – Backend Runtime:** Chọn **`Option R1` (`.NET 8 Linux` – đề xuất, `9,52/10`)**, **`Option R3` (`Python 3.12 FastAPI` – `8,22/10`)**, hay **`Option R2` (`Node.js 20 TS` – `7,57/10`)**?
4. **Phê duyệt riêng cho Git Commit đợt 3 *(tùy chọn, tách bạch lệnh lập trình)*:** Có cho phép tạo 1 commit lưu toàn bộ hồ sơ đóng Phase 0 (`DEC-23`) + Thiết kế Phase 1 (`v1.3.1`, `0` Excel/`.csv`/bí mật) không?

## 9. Bước tiếp theo
- Dừng hoàn toàn, chờ lệnh phê duyệt rõ ràng từ Owner cho từng quyết định tại Mục 8.
