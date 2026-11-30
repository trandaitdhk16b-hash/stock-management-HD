# SESSION CHECKPOINT `20261126_04` – HOÀN THIỆN 4 YÊU CẦU THIẾT KẾ PHASE 1 (`v1.2`, QC ĐỘC LẬP `PASS 100%` – CHỜ OWNER PHÊ DUYỆT)

## 1. Thông tin định danh phiên
- **Thời điểm lưu:** `2026-11-26T18:47:00+07:00`
- **Dự án:** `1. WMS_PROJECT` (`e:\0000. PHẦN MỀM KHO\1. WMS_PROJECT`, `projectId = 8754930d-9e0d-4e4b-8abf-45e0e94d5b66`)
- **Primary Orchestrator:** `BOSS – WMS` (`5750d341-0248-4cae-928b-55615e16adf0`)
- **Checkpoint liền trước:** `06_CHECKPOINTS/SESSION_CHECKPOINT_20261126_03.md`
- **Kiến trúc bất biến:** `1 Central Server HTMV2 + 1 Local Server HTMV1 + 1 Local Server HTMV2` (đối chiếu với định hướng `VPS Ubuntu 24.04 + Supabase` / `PostgreSQL 16`)
- **Cổng P6:** `Web Demo → Người dùng kiểm thử → Người dùng nghiệm thu → Người dùng ra lệnh rõ ràng → P6 đóng gói và cài đặt.`

## 2. Xác nhận trạng thái từ Owner & 4 chỉnh sửa đã hoàn tất
- **Phase 0:** Đã được Owner **chấp nhận chính thức theo `DEC-23`**.
- **Phase 1 Design (`P1-DESIGN`):** **CHƯA phê duyệt lập trình**; đã hoàn thiện đủ **4 vấn đề** Owner yêu cầu và vượt qua QC độc lập 2 vòng (`P1-DESIGN-QC-V1.2` → vá `BUG-P1-004..006` → `P1-DESIGN-QC-V1.2-RETEST1` **`PASS 100%`**):
  1. **Mã vật tư (`normalized_code` & `NORMALIZATION_COLLISION`):** Bảo toàn 100% `raw_code`; cấm tự xóa ký tự phân biệt mã (`.`, `-`, `_`, `/`, space nội bộ, hoa/thường, dấu); bổ sung 2 lớp phát hiện `EXACT_NORM_COLLISION` & `SUSPECT_VARIANT_COLLISION` → `COLLISION_HOLD`, `409 ERR_NORMALIZATION_COLLISION`, mở rộng **9 tabs** (thêm `tab=COLLISION`) với trường chuẩn `normalization_collision_type` đưa `ADMIN` xác minh.
  2. **Tech Stack (`VPS Ubuntu 24.04` + `Supabase` + vai trò `PostgreSQL 16` + 3 Máy chủ):** Bảo toàn 100% 3 node `CENTRAL_HTMV2`, `LOCAL_HTMV1`, `LOCAL_HTMV2`; làm rõ `PostgreSQL 16` là lõi DB thống nhất của `Supabase` và 3 máy chủ LAN Offline-First; gỡ bỏ hoàn toàn giả định `Windows Service`; giữ `PENDING` lựa chọn Runtime (`R1/R2/R3`) & mô hình liên kết (`L1/L2`) chờ Owner chốt tại `DEC-09`.
  3. **`SL cần đặt` (`EXACT_DECIMAL` + `uom_rounding_rules`):** Mặc định giữ nguyên độ chính xác thập phân (`EXACT_DECIMAL`, không mặc định `CEILING`); thêm bảng #18 `uom_rounding_rules` (`rounding_mode: EXACT_DECIMAL|CEILING|ROUND_STEP`, `status: PENDING|APPROVED|DISABLED`), tách `raw_order_qty`, `final_order_qty`, `applied_rounding_rule_id`, `rounding_rule_applied`, bổ sung 3 API `/api/v1/admin/uom-rounding-rules*` (tổng **`30/30` endpoints** khớp 100% BE↔FE).
  4. **Export `Spare H2` (`h2_export_standard`):** Chốt cứng file xuất mới sửa `AB6 = "H2"`, `AC6 = "H1"` và bổ sung cột đỏ #5 `AK: Thông tin cần sửa`; khẳng định tuyệt đối không sửa file Excel gốc `Spare H2.xlsx`.

## 3. Tài liệu đã cập nhật
- `00_PROJECT_DOCUMENTS/P1_DESIGN_BACKEND_DB_API_SYNC.md` (`v1.2.1`, `60.697` bytes, `389` dòng – QC `PASS`)
- `00_PROJECT_DOCUMENTS/P1_DESIGN_FRONTEND_UI_UX.md` (`v1.2 Fixed`, `56.674` bytes, `387` dòng – QC `PASS`)
- `05_QC_REPORTS/P1_DESIGN_QC_REPORT.md` (append-only đầy đủ Vòng 1 `v1.2` + Retest 1 `v1.2` **`PASS`**)
- `00_PROJECT_DOCUMENTS/PROJECT_STATE.md` (`P1-DESIGN = QC PASS v1.2 (CHƯA DUYỆT CODE)`)
- `06_CHECKPOINTS/AGENT_RUNTIME_STATE.json` (4 agent `IDLE`, `openBugs: []`, `openIncidents: []`)
- `06_CHECKPOINTS/SESSION_CHECKPOINT_20261126_04.md` (file này)

## 4. Xác minh bất biến 3 Workbook gốc (`SHA-256`)
- `Spare H1.xlsx`: `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922` (KHÔNG ĐỔI)
- `Spare H2.xlsx`: `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` (KHÔNG ĐỔI)
- `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx`: `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` (KHÔNG ĐỔI)

## 5. Giới hạn an toàn đã tuân thủ tuyệt đối
- `0` dòng mã nguồn ứng dụng được viết, `0` DB thật được tạo, `0` Sync được triển khai, `0` thay đổi dữ liệu sản xuất/Excel gốc, **`0` Git Commit** (chờ phê duyệt riêng của Owner), `0` cài đặt phần mềm.

## 6. Trạng thái 4 Agent
- `BOSS – WMS`, `FRONT-END – WMS`, `BACK-END – WMS`, `TESTER – WMS`: toàn bộ `IDLE`.

## 7. Lỗi đã mở / đóng trong đợt này
- `BUG-P1-004` (`HIGH`), `BUG-P1-005` (`HIGH`), `BUG-P1-006` (`MEDIUM`): mở Vòng 1 `v1.2` → vá song song → **`CLOSED (VERIFIED PASS)`** ở Retest 1 `v1.2`.
- `openBugs`: **`0`**.

## 8. Điểm chờ Owner quyết định (KHÔNG tự suy diễn phê duyệt)
1. Phê duyệt chính thức bộ Thiết kế `Phase 1` (`v1.2.1` BE + `v1.2 Fixed` FE) và cho phép/chưa cho phép bắt đầu lập trình **Web Demo**.
2. Chốt **`DEC-09`** (chọn Runtime Backend trên Ubuntu 24.04: `R1 .NET 8 Linux` / `R2 Node.js 20 TS` / `R3 Python 3.12 FastAPI` & mô hình liên kết `VPS Ubuntu 24.04 + Supabase` với 3 Máy chủ nội bộ `L1` / `L2`).
3. Phê duyệt riêng (nếu muốn) cho **Git Commit đợt 3** lưu hồ sơ Phase 0 (`DEC-23`) + Thiết kế Phase 1 (`v1.2`), tách bạch khỏi quyết định bắt đầu lập trình.
4. Thông tin bổ sung tùy chọn (nếu có): nguồn `ES` cho `Spare H1!AC` (nếu chưa có tiếp tục giữ `HOLD_ES_PENDING`), danh sách quy tắc làm tròn ĐVT/quy cách đầu tiên (nếu chưa có mặc định `EXACT_DECIMAL`).

## 9. Bước tiếp theo
- Dừng hoàn toàn, chờ quyết định rõ ràng bằng văn bản từ Owner cho từng mục ở Mục 8.
