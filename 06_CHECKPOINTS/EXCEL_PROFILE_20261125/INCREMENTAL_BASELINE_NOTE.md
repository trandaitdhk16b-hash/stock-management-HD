# GHI CHÚ MỐC XỬ LÝ TĂNG DẦN (`INCREMENTAL PROCESSING` – THÀNH PHẦN #6)

- **Task ID:** `P0-T05` | **Ngày chốt mốc Baseline:** `2026-11-25`
- **Thư mục mốc chuẩn:** `06_CHECKPOINTS/EXCEL_PROFILE_20261125/`
- **Trạng thái đợt hiện tại:** **Baseline v1** (lần tiếp nhận đầu tiên — chưa có phiên bản Excel trước đó để so sánh delta).

## 1. Mốc `SHA-256` & `Structure Fingerprint` Baseline v1

| Nhãn | Tệp nguồn (`03_EXCEL_DATA\1. File vật tư lưu trữ\`) | Mã phiên bản | `SHA-256` file gốc | `Structure Fingerprint` (cấu trúc + công thức) |
|---|---|---|---|---|
| `HTMV1` | `Spare H1.xlsx` | `HTMV1_v20261125_1b767e42` | `1B767E42A925F657CC52B4BEF453E9CB71A49EC895AAF937E8BCC5A5B83BC922` | `30e56dcefed9c6a5b2cd2eebd161fb69241a2bb3b24aa3707fdaca78a0f8bb32` |
| `HTMV2` | `Spare H2.xlsx` | `HTMV2_v20261125_f9798838` | `F979883844C43BC3F0DF91AE97D6BAB0353C425D2F7DD3C14E6D077405443089` | `7aebedf00dab6dba44d25700379cc5f400efd1aacd70dc8225bf7e259b1beefe` |
| `THEKHO` | `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` | `THEKHO_v20261125_5e25c936` | `5E25C936383413D509A151238CFCA3C946401805E4C3B3312462B95F253E24AC` | `84e3adb08f14a26c9465c69099ee3fae74538d13d3caca0e1f41a478302975d9` |

## 2. Quy tắc xử lý tăng dần khi Owner cung cấp phiên bản Excel mới

1. **Bước 1 – Đối chiếu `SHA-256` file gốc với `excel_manifest.json`:**
   - Nếu `SHA-256` **trùng khớp 100%** với phiên bản đã có → **BỎ QUA hoàn toàn việc đọc lại file gốc** (`Parse Once`).
2. **Bước 2 – Nếu `SHA-256` thay đổi, cấp mã phiên bản mới và đối chiếu `Structure Fingerprint`:**
   - Không ghi đè thư mục mốc cũ `EXCEL_PROFILE_20261125/`; tạo phiên bản mới theo chuẩn `<NHÃN>_vYYYYMMDD_<8_SHA256>`.
   - Nếu `Structure Fingerprint` **không đổi** (chỉ thay đổi dữ liệu dòng, giữ nguyên sheet/header/công thức) → chỉ ghi nhận thay đổi quy mô dòng và mẫu biên mới vào `EXCEL_DELTA_<OLD_VER>_TO_<NEW_VER>.md`.
   - Nếu `Structure Fingerprint` **thay đổi** → xuất chi tiết chênh lệch `schema diff` (thêm/xóa/đổi tên sheet/cột) và `formula diff` (công thức mới/bị sửa) vào `EXCEL_DELTA_<OLD_VER>_TO_<NEW_VER>.md`, sau đó chạy lại đối chiếu `Extraction Integrity` trước khi cập nhật hồ sơ cho các Worker.
