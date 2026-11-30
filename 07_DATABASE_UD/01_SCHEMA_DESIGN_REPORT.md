# BÁO CÁO THIẾT KẾ CƠ SỞ DỮ LIỆU MỚI — `07_DATABASE_UD`

- **Dự án**: WMS — Quản lý Vật tư Dự phòng Sửa chữa Thiết bị (HTMV1 & HTMV2)
- **Nguồn dữ liệu tham chiếu**:
  1. `Spare_H2.xlsx` (`BẢNG VẬT TƯ DỰ PHÒNG SỬA CHỮA THIẾT BỊ HTMV2`, 36 cột)
  2. `6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx` — sheet `Tồn kho tháng 11` (nhóm `NỘI DUNG H1` & `NỘI DUNG H2`)
- **Hệ quản trị đề xuất**: PostgreSQL 16 / Supabase (đồng bộ chuẩn với `02_DATABASE`)
- **Mục tiêu**: Xây dựng hướng thiết kế DB mới, chuẩn hóa theo các mắt xích nghiệp vụ thực tế để đối chiếu và kiểm thử độ chính xác dữ liệu.
- **Trạng thái**: Bản đề xuất v0.1 (Draft — chờ xác nhận các cột chưa có mắt xích & quy tắc biên)

---

## 1. Kiến trúc tổng thể & Sơ đồ quan hệ (ERD)

Dựa trên các mắt xích hiện tại, cơ sở dữ liệu `07_DATABASE_UD` gồm **14 bảng vật lý** (**4 bảng Auth & hỗ trợ** kế thừa chuẩn từ `02_DATABASE` + **7 bảng nghiệp vụ lõi** + **3 bảng quản lý Import, xử lý trùng mã & gắn mã mới**) và **2 SQL View tổng hợp** (`v_spare_parts_overview` cho bảng vật tư dự phòng & `v_the_kho_tong` cho Thẻ kho tổng H1+H2):

```mermaid
erDiagram
    plants ||--o{ devices : "quản lý thiết bị"
    users ||--o{ devices : "gán / duyệt thiết bị"
    users ||--o{ audit_logs : "ghi nhật ký thao tác"
    users |o--o{ material_min_max : "cập nhật Min/Max"
    users |o--o{ warehouse_h1_stock : "cập nhật Kho H1"
    users |o--o{ warehouse_h2_stock : "cập nhật Kho H2"
    users |o--o{ orders : "người đặt đơn"
    users |o--o{ import_batches : "người import"
    users |o--o{ duplicate_material_queue : "Quản lý duyệt gộp"
    users |o--o{ pending_code_materials : "Kho gắn mã"
    materials ||--o{ material_workshop_usage : "phân bổ & dùng thực tế"
    workshops ||--o{ material_workshop_usage : "sử dụng"
    materials ||--|| material_min_max : "định mức Min/Max"
    materials ||--|| warehouse_h1_stock : "tồn kho & Nội dung H1"
    materials ||--|| warehouse_h2_stock : "tồn kho & Nội dung H2"
    materials ||--o{ orders : "đơn đặt hàng (dưới Min / Kỹ sư gửi)"
    orders |o--o{ warehouse_h1_stock : "đồng bộ khi Đã Nhận Hàng (H1)"
    orders |o--o{ warehouse_h2_stock : "đồng bộ khi Đã Nhận Hàng (H2)"
    import_batches ||--o{ duplicate_material_queue : "phát sinh trùng mã (QL duyệt)"
    import_batches ||--o{ pending_code_materials : "chờ gắn mã (Kho xử lý)"
    materials |o--o{ duplicate_material_queue : "đối chiếu mã hiện có"
    materials |o--o{ pending_code_materials : "đẩy vào DB sau khi gắn mã"

    plants {
        varchar plant_code PK
        text plant_name
        timestamptz updated_at
    }

    users {
        uuid user_id PK
        varchar username UK
        text full_name
        varchar role
        varchar home_plant_code
        jsonb permissions_json
        boolean is_active
    }

    devices {
        uuid device_id PK
        text device_fingerprint UK
        varchar plant_code FK
        uuid assigned_user_id FK
        varchar approval_status
    }

    audit_logs {
        uuid audit_id PK
        varchar plant_code
        varchar entity_table
        text entity_id
        varchar action_code
        uuid actor_user_id FK
        timestamptz created_at
    }

    materials {
        varchar ma_vat_tu PK
        int stt
        text ten_vat_tu
        text dac_diem_ky_thuat
        text nha_san_xuat
        varchar don_vi
        text tong_thiet_bi_su_dung
        timestamptz updated_at
    }

    workshops {
        varchar workshop_code PK
        text workshop_name
        boolean is_active
    }

    material_workshop_usage {
        bigint id PK
        varchar ma_vat_tu FK
        varchar workshop_code FK
        numeric thiet_bi_su_dung_qty
        numeric sl_thuc_te_qty
        timestamptz updated_at
    }

    material_min_max {
        varchar ma_vat_tu PK_FK
        numeric min_qty
        numeric max_qty
        timestamptz updated_at
    }

    warehouse_h1_stock {
        varchar ma_vat_tu PK_FK
        numeric ton_kho_h1
        varchar vi_tri
        text muc_dich
        varchar nguoi_dat
        varchar nhom
        varchar phan_loai
        timestamptz thoi_gian_nhap
        bigint last_order_id FK
        varchar updated_by
        timestamptz updated_at
    }

    warehouse_h2_stock {
        varchar ma_vat_tu PK_FK
        numeric ton_kho_h2
        varchar vi_tri
        text muc_dich
        varchar nguoi_dat
        varchar nhom
        varchar md
        varchar phan_loai
        timestamptz thoi_gian_nhap
        bigint last_order_id FK
        varchar updated_by
        timestamptz updated_at
    }

    orders {
        bigint order_id PK
        varchar order_type
        varchar ma_vat_tu FK
        varchar kho_yeu_cau
        numeric sl_can_dat
        smallint muc_do_uu_tien
        text muc_dich_su_dung
        text thong_tin_can_sua
        date ngay_can
        uuid nguoi_dat_user_id
        varchar nguoi_dat
        varchar xuong_yeu_cau
        varchar tinh_trang_xu_ly
        timestamptz ngay_nhan
        timestamptz created_at
    }

    import_batches {
        bigint batch_id PK
        varchar source_type
        text file_name
        int total_rows
        int clean_rows
        int auto_updated_rows
        int duplicate_rows
        int pending_code_rows
        varchar status
        timestamptz created_at
    }

    duplicate_material_queue {
        bigint queue_id PK
        bigint batch_id FK
        int source_row_number
        text raw_ma_vat_tu
        varchar normalized_ma_vat_tu
        varchar conflict_type
        varchar existing_ma_vat_tu FK
        jsonb raw_payload
        varchar resolution_status
        varchar resolution_action
        varchar target_ma_vat_tu
        timestamptz resolved_at
    }

    pending_code_materials {
        bigint pending_id PK
        bigint batch_id FK
        int source_row_number
        text raw_ma_vat_tu
        varchar issue_type
        jsonb raw_payload
        varchar assigned_ma_vat_tu FK
        varchar status
        timestamptz assigned_at
    }
```

---

## 2. Chi tiết các bảng đề xuất (14 bảng + 2 View)

### Nhóm 0 (4 bảng Auth & Hỗ trợ — kế thừa chuẩn từ `02_DATABASE`)
Đồng bộ trực tiếp với cấu trúc Auth đang dùng trong `02_DATABASE/migrations/001_init_07db_core.sql` để toàn bộ bảng nghiệp vụ phía dưới gắn khóa ngoại chuẩn tới `users(user_id)`:

| Bảng | Khóa chính | Các cột cốt lõi & Vai trò |
| :--- | :--- | :--- |
| **`plants`** | `plant_code` (`HTMV1`, `HTMV2`) | `plant_name`, `updated_at` — danh mục 2 nhà máy |
| **`users`** | `user_id` (`UUID`) | `username` (UNIQUE), `password_hash`, `full_name`, `role` (`ADMIN`, `MANAGER`, `STAFF`, `ENGINEER`), `home_plant_code` (`HTMV1`, `HTMV2`, `ALL`), `permissions_json` (`JSONB`), `is_active`, `created_by` (`FK -> users`), `created_at` |
| **`devices`** | `device_id` (`UUID`) | `device_fingerprint` (UNIQUE), `device_name`, `plant_code` (`FK -> plants`), `assigned_user_id` / `approved_by` / `revoked_by` (`FK -> users`), `approval_status` (`PENDING`, `APPROVED`, `REVOKED`), `last_seen_ip` |
| **`audit_logs`** | `audit_id` (`UUID`) | `plant_code`, `entity_table`, `entity_id`, `action_code`, `before_data_json`, `after_data_json`, `actor_user_id` (`FK -> users`), `reason`, `created_at` — chỉ ghi thêm (`append-only`, có Trigger cấm `UPDATE`/`DELETE`) |

---

### Bảng 1: `materials` — Danh mục Vật tư gốc (Master Data)
Lưu toàn bộ thuộc tính cố định gắn trực tiếp theo **Khóa chính `ma_vat_tu`**.

| Tên cột | Kiểu dữ liệu | Khóa / Ràng buộc | Ánh xạ cột Excel | Ghi chú nghiệp vụ |
| :--- | :--- | :--- | :--- | :--- |
| `ma_vat_tu` | `VARCHAR(64)` | **PRIMARY KEY** | Cột 2 (`Mã vật tư`) | Key gốc của toàn hệ thống *(xem Câu hỏi #6 về các dòng "Mã mới" và mã trùng)* |
| `stt` | `INTEGER` | `NULL` / `UNIQUE` | Cột 1 (`STT`) | Số thứ tự hiển thị ăn theo `Mã vật tư` |
| `ten_vat_tu` | `TEXT` | `NOT NULL` | Cột 3 (`Tên vật tư`) | Tên vật tư ăn theo `Mã vật tư` |
| `dac_diem_ky_thuat` | `TEXT` | `NULL` | Cột 4 (`Đặc điểm kỹ thuật`) | Thông số / đặc điểm kỹ thuật ăn theo `Mã vật tư` (cho phép chỉnh sửa) |
| `nha_san_xuat` | `TEXT` | `NULL` | Cột 5 (`Nhà SX`) | Nhà sản xuất ăn theo `Mã vật tư` |
| `don_vi` | `VARCHAR(32)` | `NOT NULL` | Cột 13 (`Unit / Đơn vị`) | Đơn vị tính của vật tư (Cái, Bộ, Mét...) |
| `tong_thiet_bi_su_dung` | `TEXT` | `NULL` | Cột 6 (`Tổng thiết bị sử dụng`) | Tên thiết bị sử dụng (cho phép chỉnh sửa tự do sau này) |
| `created_at` | `TIMESTAMPTZ` | `DEFAULT NOW()` | *(Hệ thống)* | Thời điểm tạo bản ghi |
| `updated_at` | `TIMESTAMPTZ` | `DEFAULT NOW()` | *(Hệ thống)* | Thời điểm cập nhật gần nhất |

---

### Bảng 2: `workshops` — Danh mục Xưởng
Chuẩn hóa 5 xưởng cốt lõi (`BS`, `PS`, `ASS`, `QC`, `ME`) thành bảng danh mục để tránh sai chính tả và dễ mở rộng về sau nếu có thêm xưởng.

| Tên cột | Kiểu dữ liệu | Khóa / Ràng buộc | Ghi chú |
| :--- | :--- | :--- | :--- |
| `workshop_code` | `VARCHAR(16)` | **PRIMARY KEY** | Giá trị khởi tạo: `BS`, `PS`, `ASS`, `QC`, `ME` |
| `workshop_name` | `TEXT` | `NOT NULL` | Tên đầy đủ của xưởng |
| `sort_order` | `SMALLINT` | `NOT NULL DEFAULT 0` | Thứ tự hiển thị cố định trên giao diện |
| `is_active` | `BOOLEAN` | `NOT NULL DEFAULT TRUE` | Bật/tắt xưởng mà không làm mất lịch sử |

---

### Bảng 3: `material_workshop_usage` — Phân bổ Thiết bị & SL thực tế theo Xưởng
Thay vì để 10 cột ngang (`5 cột Thiết bị + 5 cột SL thực tế`) khó kiểm soát ràng buộc, bảng này lưu **mỗi cặp `(ma_vat_tu, workshop_code)` là 1 dòng** và khóa chặt logic `SL thực tế <= Thiết bị sử dụng` ngay tại tầng Database.

| Tên cột | Kiểu dữ liệu | Khóa / Ràng buộc | Ánh xạ cột Excel | Ghi chú nghiệp vụ |
| :--- | :--- | :--- | :--- | :--- |
| `id` | `BIGSERIAL` | **PRIMARY KEY** | *(Hệ thống)* | Khóa định danh dòng |
| `ma_vat_tu` | `VARCHAR(64)` | `FK -> materials(ma_vat_tu)` | Cột 2 | Liên kết vật tư gốc |
| `workshop_code` | `VARCHAR(16)` | `FK -> workshops(workshop_code)` | Cột 7–11 & 14–18 | `BS`, `PS`, `ASS`, `QC`, `ME` |
| `thiet_bi_su_dung_qty` | `NUMERIC(12,2)` | `NOT NULL DEFAULT 0 CHECK (>= 0)` | Cột 7–11 (`Thiết bị sử dụng các xưởng`) | Số lượng vật tư phân bổ/lắp đặt tại xưởng (chuyển từ chữ sang số) |
| `sl_thuc_te_qty` | `NUMERIC(12,2)` | `NOT NULL DEFAULT 0 CHECK (>= 0)` | Cột 14–18 (`Actual quantity used`) | Số lượng thực tế sử dụng tại xưởng |
| `updated_at` | `TIMESTAMPTZ` | `DEFAULT NOW()` | *(Hệ thống)* | Thời điểm cập nhật gần nhất |

> **Ràng buộc bắt buộc ở tầng DB (`UNIQUE` & `CHECK`):**
> - `UNIQUE (ma_vat_tu, workshop_code)`: mỗi vật tư chỉ có 1 dòng số liệu cho mỗi xưởng.
> - `CHECK (sl_thuc_te_qty <= thiet_bi_su_dung_qty)`: **chặn tuyệt đối** mọi thao tác nhập `SL thực tế > Thiết bị sử dụng` ở từng xưởng.
>
> **Các cột tự động suy diễn (KHÔNG lưu cứng để tránh lệch số):**
> - **Cột 12 (`Xưởng`)**: tự đếm `COUNT(workshop_code)` nơi `thiet_bi_su_dung_qty > 0` (và có thể ghép chuỗi danh sách xưởng `BS, PS, ME` khi cần).
> - **Cột 19 (`Tổng` SL thực tế)**: tự tính `SUM(sl_thuc_te_qty)` theo `ma_vat_tu`.

---

### Bảng 4: `material_min_max` — Định mức Tồn kho (Min / Max)
Tách riêng khỏi bảng `materials` để backend dễ kiểm soát quyền duyệt Min/Max và tách biệt dữ liệu danh mục tĩnh với tham số cảnh báo tồn kho.

| Tên cột | Kiểu dữ liệu | Khóa / Ràng buộc | Ánh xạ cột Excel | Ghi chú nghiệp vụ |
| :--- | :--- | :--- | :--- | :--- |
| `ma_vat_tu` | `VARCHAR(64)` | **PRIMARY KEY**, `FK -> materials` | Cột 2 | Mỗi vật tư có 1 cặp định mức *(sẽ mở rộng thêm `warehouse_code` nếu Min/Max tách riêng H1 & H2)* |
| `min_qty` | `NUMERIC(12,2)` | `NOT NULL DEFAULT 0 CHECK (>= 0)` | Cột 26 (`Min`) | Ngưỡng tối thiểu — tồn dưới ngưỡng này sẽ bật cảnh báo & đề xuất đặt hàng |
| `max_qty` | `NUMERIC(12,2)` | `NOT NULL DEFAULT 0 CHECK (max_qty >= min_qty)` | Cột 27 (`Max`) | Ngưỡng tối đa cho phép trong kho |
| `updated_by_user_id` | `UUID` | `NULL`, **FK** → `users(user_id)` | *(Auth)* | ID tài khoản chỉnh sửa định mức |
| `updated_by` | `VARCHAR(100)` | `NULL` | *(Hệ thống)* | Tên hiển thị người chỉnh sửa định mức |
| `updated_at` | `TIMESTAMPTZ` | `DEFAULT NOW()` | *(Hệ thống)* | Thời điểm cập nhật |

---

### Bảng 5: `warehouse_h1_stock` — Tồn kho & Nội dung Kho H1
Tách riêng theo yêu cầu phân quyền Kho 1, tích hợp toàn bộ nhóm **`NỘI DUNG H1`** từ Thẻ kho tổng (`Tồn kho tháng 11`). *(Tồn chi tiết theo 4 kho con H1 chưa cần, sẽ cập nhật bổ sung sau.)*

| Tên cột | Kiểu dữ liệu | Khóa / Ràng buộc | Nguồn cập nhật | Ánh xạ Excel |
| :--- | :--- | :--- | :--- | :--- |
| `ma_vat_tu` | `VARCHAR(64)` | **PRIMARY KEY**, `FK -> materials` | Danh mục gốc | Cột `B` (`Mã VT`) / Cột 2 |
| `ton_kho_h1` | `NUMERIC(12,2)` | `NOT NULL DEFAULT 0 CHECK (>= 0)` | NV Kho 1 / Tự cộng khi `orders` H1 `DA_NHAN_HANG` | Cột `E` (`H1`) / Cột 28 |
| `vi_tri` | `VARCHAR(100)` | `NULL` | **Nhân viên Kho 1 tự nhập** | Cột `T` (`NỘI DUNG H1 — Vị trí`) |
| `muc_dich` | `TEXT` | `NULL` | **Đồng bộ từ `orders.muc_dich_su_dung`** (khi nhận hàng H1) | Cột `U` (`NỘI DUNG H1 — Mục đích`) |
| `nguoi_dat` | `VARCHAR(100)` | `NULL` | **Đồng bộ từ `orders.nguoi_dat`** (khi nhận hàng H1) | Cột `V` (`NỘI DUNG H1 — Người đặt`) |
| `nhom` | `VARCHAR(100)` | `NULL` | **Đồng bộ từ `orders.xuong_yeu_cau`** (khi nhận hàng H1) | Cột `W` (`NỘI DUNG H1 — Nhóm`) |
| `phan_loai` | `VARCHAR(50)` | `NULL` | **Nhân viên Kho 1 tự nhập** (vd: `DP`, `TH`) | Cột `X` (`NỘI DUNG H1 — PHÂN LOẠI`) |
| `thoi_gian_nhap` | `TIMESTAMPTZ` | `NULL` | **Đồng bộ từ `orders.ngay_nhan`** (khi nhận hàng H1) | Cột `Y` (`NỘI DUNG H1 — Thời gian nhập`) |
| `last_order_id` | `BIGINT` | `NULL`, `FK -> orders(order_id)` | Hệ thống tự ghi để truy vết đơn nhập gần nhất | *(Hệ thống)* |
| `updated_by_user_id` | `UUID` | `NULL`, **FK** → `users(user_id)` | ID tài khoản nhân viên Kho 1 cập nhật cuối | *(Auth)* |
| `updated_by` | `VARCHAR(100)` | `NULL` | Tên nhân viên Kho 1 cập nhật cuối | *(Hệ thống)* |
| `updated_at` | `TIMESTAMPTZ` | `DEFAULT NOW()` | Thời điểm cập nhật gần nhất | *(Hệ thống)* |

---

### Bảng 6: `warehouse_h2_stock` — Tồn kho & Nội dung Kho H2
Tách riêng theo yêu cầu phân quyền Kho 2, tích hợp toàn bộ nhóm **`NỘI DUNG H2`** từ Thẻ kho tổng (`Tồn kho tháng 11`). *(Tồn chi tiết theo 7 kho con H2 chưa cần, sẽ cập nhật bổ sung sau.)*

| Tên cột | Kiểu dữ liệu | Khóa / Ràng buộc | Nguồn cập nhật | Ánh xạ Excel |
| :--- | :--- | :--- | :--- | :--- |
| `ma_vat_tu` | `VARCHAR(64)` | **PRIMARY KEY**, `FK -> materials` | Danh mục gốc | Cột `B` (`Mã VT`) / Cột 2 |
| `ton_kho_h2` | `NUMERIC(12,2)` | `NOT NULL DEFAULT 0 CHECK (>= 0)` | NV Kho 2 / Tự cộng khi `orders` H2 `DA_NHAN_HANG` | Cột `F` (`H2`) / Cột 29 |
| `vi_tri` | `VARCHAR(100)` | `NULL` | **Nhân viên Kho 2 tự nhập** | Cột `Z` (`NỘI DUNG H2 — Vị trí`) |
| `muc_dich` | `TEXT` | `NULL` | **Đồng bộ từ `orders.muc_dich_su_dung`** (khi nhận hàng H2) | Cột `AA` (`NỘI DUNG H2 — Mục đích`) |
| `nguoi_dat` | `VARCHAR(100)` | `NULL` | **Đồng bộ từ `orders.nguoi_dat`** (khi nhận hàng H2) | Cột `AB` (`NỘI DUNG H2 — Người đặt`) |
| `nhom` | `VARCHAR(100)` | `NULL` | **Đồng bộ từ `orders.xuong_yeu_cau`** (khi nhận hàng H2) | Cột `AC` (`NỘI DUNG H2 — Nhóm`) |
| `md` | `VARCHAR(50)` | `NULL` | NV Kho 2 nhập (cột riêng của H2, vd: `CTLM`) | Cột `AD` (`NỘI DUNG H2 — MĐ`) |
| `phan_loai` | `VARCHAR(50)` | `NULL` | **Nhân viên Kho 2 tự nhập** (vd: `DP`, `TH`) | Cột `AE` (`NỘI DUNG H2 — PHÂN LOẠI`) |
| `thoi_gian_nhap` | `TIMESTAMPTZ` | `NULL` | **Đồng bộ từ `orders.ngay_nhan`** (khi nhận hàng H2) | Cột `AF` (`NỘI DUNG H2 — Thời gian nhập`) |
| `last_order_id` | `BIGINT` | `NULL`, `FK -> orders(order_id)` | Hệ thống tự ghi để truy vết đơn nhập gần nhất | *(Hệ thống)* |
| `updated_by_user_id` | `UUID` | `NULL`, **FK** → `users(user_id)` | ID tài khoản nhân viên Kho 2 cập nhật cuối | *(Auth)* |
| `updated_by` | `VARCHAR(100)` | `NULL` | Tên nhân viên Kho 2 cập nhật cuối | *(Hệ thống)* |
| `updated_at` | `TIMESTAMPTZ` | `DEFAULT NOW()` | Thời điểm cập nhật gần nhất | *(Hệ thống)* |

#### Ma trận phân quyền chuẩn (RBAC & `users.permissions_json`)

| Vai trò (`role`) | Phạm vi (`home_plant_code`) | Kho H1 / H2 | Bảng 7 (`orders`) | Bảng 9 (`duplicate_material_queue`) | Bảng 10 (`pending_code_materials`) | Bộ quyền chuẩn `permissions_json` |
| :--- | :---: | :--- | :--- | :---: | :---: | :--- |
| **`ADMIN`** | `ALL` | Sửa cả H1 & H2 | Toàn quyền | Duyệt gộp | Gắn mã | `VIEW_OVERVIEW`, `MANAGE_MATERIALS`, `EDIT_WAREHOUSE_H1`, `EDIT_WAREHOUSE_H2`, `MANAGE_ORDERS`, `RESOLVE_DUPLICATES`, `ASSIGN_PENDING_CODES`, `MANAGE_ADMIN` |
| **`MANAGER`** (Kho 1) | `HTMV1` | H1: Sửa \| H2: Xem | Quản lý đơn H1 | **Duyệt gộp** | **Gắn mã** | `VIEW_OVERVIEW`, `MANAGE_MATERIALS`, `EDIT_WAREHOUSE_H1`, `MANAGE_ORDERS`, `RESOLVE_DUPLICATES`, `ASSIGN_PENDING_CODES` |
| **`MANAGER`** (Kho 2) | `HTMV2` | H2: Sửa \| H1: Xem | Quản lý đơn H2 | **Duyệt gộp** | **Gắn mã** | `VIEW_OVERVIEW`, `MANAGE_MATERIALS`, `EDIT_WAREHOUSE_H2`, `MANAGE_ORDERS`, `RESOLVE_DUPLICATES`, `ASSIGN_PENDING_CODES` |
| **`STAFF`** (`staff_h1`) | `HTMV1` | H1: Sửa \| H2: Xem | Xem / Tạo đơn H1 | Không | **Gắn mã** | `VIEW_OVERVIEW`, `EDIT_WAREHOUSE_H1`, `CREATE_ORDER`, `ASSIGN_PENDING_CODES` |
| **`STAFF`** (`staff_h2`) | `HTMV2` | H2: Sửa \| H1: Xem | Xem / Tạo đơn H2 | Không | **Gắn mã** | `VIEW_OVERVIEW`, `EDIT_WAREHOUSE_H2`, `CREATE_ORDER`, `ASSIGN_PENDING_CODES` |
| **`ENGINEER`** | `ALL` | Chỉ Xem H1 & H2 | Tạo `ENGINEER_REQUEST` (có `ngay_can`) | Không | Không | `VIEW_OVERVIEW`, `CREATE_ENGINEER_ORDER`, `VIEW_ORDERS` |

---

### Bảng 7: `orders` — Bảng Order (Đặt hàng dưới Min & Đặt hàng do Kỹ sư gửi)
Quản lý và **lưu toàn bộ lịch sử các đơn hàng đã đặt** (cả 2 luồng `BELOW_MIN` và `ENGINEER_REQUEST`) để phục vụ truy vết lịch sử và kích hoạt cập nhật sang các bảng liên quan (như cộng tồn kho `warehouse_h1_stock` / `warehouse_h2_stock` khi hoàn tất nhận hàng).

| Tên cột | Kiểu dữ liệu | Khóa / Ràng buộc | Ánh xạ cột Excel | Ghi chú nghiệp vụ |
| :--- | :--- | :--- | :--- | :--- |
| `order_id` | `BIGSERIAL` | **PRIMARY KEY** | *(Hệ thống)* | Mã định danh đơn đặt hàng |
| `order_type` | `VARCHAR(24)` | `NOT NULL`, `CHECK (IN ('BELOW_MIN', 'ENGINEER_REQUEST'))` | *(Mới)* | **Loại Order**: `BELOW_MIN` (Order dưới Min) hoặc `ENGINEER_REQUEST` (Order do Kỹ sư gửi) |
| `ma_vat_tu` | `VARCHAR(64)` | `NOT NULL`, `FK -> materials` | Cột 2 | Vật tư cần đặt |
| `kho_yeu_cau` | `VARCHAR(10)` | `NOT NULL`, `CHECK (IN ('H1', 'H2'))` | *(Mới — cố định)* | **Kho yêu cầu**: cố định chọn Kho 1 (`H1`) hoặc Kho 2 (`H2`) |
| `current_stock_snapshot` | `NUMERIC(12,2)` | `NULL` | *(Backend tự ghi)* | Lưu vết tồn kho tại thời điểm tạo đơn (dùng cho truy vết & `BELOW_MIN`) |
| `min_qty_snapshot` | `NUMERIC(12,2)` | `NULL` | *(Backend tự ghi)* | Lưu vết ngưỡng Min tại thời điểm tạo đơn (dùng cho `BELOW_MIN`) |
| `sl_can_dat` | `NUMERIC(12,2)` | `NOT NULL CHECK (> 0)` | Cột 33 (`SL cần đặt`) | Số lượng vật tư cần đặt |
| `muc_do_uu_tien` | `SMALLINT` | `NOT NULL DEFAULT 2`, `CHECK (IN (1, 2, 3))` | Cột 25 (`Mức độ ưu tiên của VT`) | **Mức độ ưu tiên của vật tư** theo thang số **`1 - 2 - 3`** |
| `muc_dich_su_dung` | `TEXT` | `NULL` | Cột 34 (`Mục đích sử dụng`) | Lý do/mục đích đặt hàng — cho phép người đặt (Quản lý, Admin hoặc Kỹ sư) tự điền |
| `thong_tin_can_sua` | `TEXT` | `NULL` | *(Mới)* | **Thông tin cần sửa** (ghi chú nội dung cần chỉnh sửa/bổ sung cho đơn hoặc hạng mục cần sửa chữa) |
| `ngay_can` | `DATE` | `NULL`, **CHECK theo `order_type`** | *(Mới)* | **Ngày cần** — **CHỈ cho phép có dữ liệu khi `order_type = 'ENGINEER_REQUEST'`** (bắt buộc `NULL` nếu `order_type = 'BELOW_MIN'`) |
| `nguoi_dat_user_id` | `UUID` | `NULL`, **FK** → `users(user_id)` | *(Auth)* | ID tài khoản phân cấp tạo đơn hàng đặt |
| `nguoi_dat` | `VARCHAR(100)` | `NULL` | Cột 35 (`Người đặt`) | Tên người tạo đơn hàng (tự động lấy theo tài khoản Auth đang đăng nhập) |
| `xuong_yeu_cau` | `VARCHAR(100)` | `NULL` *(KHÔNG ép FK cứng)* | Cột 36 (`Xưởng`) | Xưởng yêu cầu do Kỹ sư / người đặt tự điền hoặc chọn linh hoạt (không cố định theo 5 xưởng) |
| `tinh_trang_xu_ly` | `VARCHAR(24)` | `NOT NULL DEFAULT 'DA_LEN_DON'`, **CHECK 6 trạng thái** | *(Mới)* | **Tình trạng xử lý đơn hàng (6 loại)**: `DA_LEN_DON` (Đã Lên đơn), `DA_TIEP_NHAN` (Đã Tiếp Nhận), `DA_DAT_HANG` (Đã Đặt Hàng), `CHO_GIAO_HANG` (Chờ Giao Hàng), `DA_NHAN_HANG` (Đã Nhận Hàng), `HUY` (Hủy) |
| `ngay_nhan` | `TIMESTAMPTZ` | `NULL`, **Auto-set khi tích `DA_NHAN_HANG`** | *(Mới)* | **Ngày Nhận** — tự động cập nhật đúng thời điểm tích trạng thái `DA_NHAN_HANG` (Trigger DB + Backend) |
| `created_at` | `TIMESTAMPTZ` | `DEFAULT NOW()` | *(Hệ thống)* | Thời điểm lên đơn / tạo cảnh báo |
| `updated_at` | `TIMESTAMPTZ` | `DEFAULT NOW()` | *(Hệ thống)* | Thời điểm cập nhật trạng thái đơn gần nhất |

> **Ràng buộc & Tự động hóa tại tầng DB cho Bảng 7 (`orders`):**
> - `CHECK ((order_type = 'BELOW_MIN' AND ngay_can IS NULL) OR (order_type = 'ENGINEER_REQUEST'))`: Khóa chặt cột `ngay_can` chỉ được dùng ở chế độ **Order Kỹ sư gửi**.
> - **Trigger `trg_orders_sync_ngay_nhan`**: Khi `tinh_trang_xu_ly` chuyển sang `'DA_NHAN_HANG'`, DB tự động điền `ngay_nhan = NOW()` tại đúng thời điểm tích nhận hàng; các trạng thái khác giữ `ngay_nhan = NULL`.
> - **Trigger `trg_orders_sync_to_warehouse` (Đồng bộ sang Kho H1 / Kho H2)**: Khi đơn chuyển sang `'DA_NHAN_HANG'`, hệ thống tự động `UPSERT` vào `warehouse_h1_stock` (nếu `kho_yeu_cau = 'H1'`) hoặc `warehouse_h2_stock` (nếu `kho_yeu_cau = 'H2'`):
>   - Cộng tồn kho: `ton_kho += sl_can_dat`
>   - Đồng bộ 4 cột nội dung từ đơn hàng: `muc_dich` ← `muc_dich_su_dung`, `nguoi_dat` ← `nguoi_dat`, `nhom` ← `xuong_yeu_cau`, `thoi_gian_nhap` ← `ngay_nhan` (kèm `last_order_id`).
>   - **Giữ nguyên không ghi đè** các cột nhân viên kho tự nhập: `vi_tri`, `phan_loai` (và `md` ở H2).
> - Toàn bộ bản ghi được giữ lại làm lịch sử truy vết (không xóa cứng).

---

### Bảng 8: `import_batches` — Quản lý các đợt Import Excel
Ghi nhận lịch sử từng file import và thống kê phân luồng tự động (vào thẳng, tự cập nhật tồn, đẩy qua hàng đợi trùng mã, đẩy qua hàng đợi chờ gắn mã).

| Tên cột | Kiểu dữ liệu | Khóa / Ràng buộc | Ghi chú nghiệp vụ |
| :--- | :--- | :--- | :--- |
| `batch_id` | `BIGSERIAL` | **PRIMARY KEY** | Mã đợt import |
| `source_type` | `VARCHAR(32)` | `NOT NULL`, `CHECK` | `SPARE_PARTS` \| `THE_KHO_TONG` \| `THE_KHO_H1` \| `THE_KHO_H2` |
| `file_name` | `TEXT` | `NOT NULL` | Tên file Excel gốc |
| `total_rows` | `INTEGER` | `NOT NULL DEFAULT 0` | Tổng số dòng đọc được |
| `clean_rows` | `INTEGER` | `NOT NULL DEFAULT 0` | Số dòng mã mới sạch đẩy thẳng vào `materials` |
| `auto_updated_rows` | `INTEGER` | `NOT NULL DEFAULT 0` | Số dòng trùng mã khớp thông tin (tự động cập nhật tồn kho / số liệu mới) |
| `duplicate_rows` | `INTEGER` | `NOT NULL DEFAULT 0` | Số dòng đẩy sang `duplicate_material_queue` (Quản lý xử lý) |
| `pending_code_rows` | `INTEGER` | `NOT NULL DEFAULT 0` | Số dòng đẩy sang `pending_code_materials` (Kho gắn mã) |
| `status` | `VARCHAR(24)` | `NOT NULL DEFAULT 'PROCESSING'` | `PROCESSING` → `PENDING_REVIEW` → `COMPLETED` |
| `imported_by_user_id` | `UUID` | `NULL`, **FK** → `users(user_id)` | ID tài khoản import |
| `imported_by` | `VARCHAR(100)` | `NULL` | Tên người import |
| `created_at` | `TIMESTAMPTZ` | `DEFAULT NOW()` | Thời điểm import |

---

### Bảng 9: `duplicate_material_queue` — Hàng đợi xử lý Mã vật tư trùng (Quản lý duyệt & gộp)
Giữ cho bảng `materials` sạch 100% (không chèn bừa dòng trùng). Tiếp nhận 2 tình huống:
1. **`DUPLICATE_IN_FILE`**: Trùng mã ngay trong cùng file Excel (chưa có trong DB) → đẩy **cả nhóm các dòng trùng** vào đây để Quản lý xem song song và chọn gộp.
2. **`CONFLICT_WITH_DB`**: Trùng mã đã có sẵn trong `materials` **nhưng khác `Tên vật tư`, `Đơn vị` hoặc `Nhà SX`** → đẩy vào đây đối chiếu trái/phải. *(Nếu khớp hoàn toàn thông tin định danh thì hệ thống tự động cập nhật tồn kho mới, không cần đẩy vào hàng đợi.)*

| Tên cột | Kiểu dữ liệu | Khóa / Ràng buộc | Ghi chú nghiệp vụ |
| :--- | :--- | :--- | :--- |
| `queue_id` | `BIGSERIAL` | **PRIMARY KEY** | Mã dòng cần xử lý |
| `batch_id` | `BIGINT` | `NOT NULL`, **FK** → `import_batches` | Thuộc đợt import nào |
| `source_row_number` | `INTEGER` | `NOT NULL` | Số dòng thực tế trong file Excel gốc |
| `raw_ma_vat_tu` | `TEXT` | `NOT NULL` | Mã gốc trong file Excel |
| `normalized_ma_vat_tu` | `VARCHAR(64)` | `NOT NULL` | Mã sau chuẩn hóa (trim + in hoa) dùng để gom nhóm dòng trùng |
| `conflict_type` | `VARCHAR(32)` | `NOT NULL`, `CHECK` | `DUPLICATE_IN_FILE` \| `CONFLICT_WITH_DB` |
| `existing_ma_vat_tu` | `VARCHAR(64)` | `NULL`, **FK** → `materials` | Trỏ tới bản ghi đang có trong DB (khi `CONFLICT_WITH_DB`) |
| `raw_payload` | `JSONB` | `NOT NULL` | Lưu nguyên vẹn toàn bộ các cột của dòng Excel để không thất thoát dữ liệu |
| `resolution_status` | `VARCHAR(24)` | `NOT NULL DEFAULT 'PENDING'` | `PENDING` (Chờ QL duyệt) \| `RESOLVED` (Đã xử lý) \| `IGNORED` (Bỏ qua) |
| `resolution_action` | `VARCHAR(32)` | `NULL`, `CHECK` | `MERGE_SUM` (Gộp & cộng dồn SL) \| `MERGE_OVERWRITE` (Gộp & ghi đè) \| `ASSIGN_NEW_CODE` (Tách cấp mã mới) \| `IGNORE` (Bỏ qua) |
| `target_ma_vat_tu` | `VARCHAR(64)` | `NULL` | Mã vật tư đích cuối cùng sau khi Quản lý gộp hoặc tách mã |
| `resolution_note` | `TEXT` | `NULL` | Ghi chú lý do xử lý của Quản lý |
| `resolved_by_user_id` | `UUID` | `NULL`, **FK** → `users(user_id)` | ID Quản lý duyệt |
| `resolved_by` | `VARCHAR(100)` | `NULL` | Tên Quản lý duyệt |
| `resolved_at` / `created_at` | `TIMESTAMPTZ` | — | Thời điểm phát hiện & thời điểm xử lý xong |

---

### Bảng 10: `pending_code_materials` — Bảng Vật tư chờ gắn mã (Nhân viên Kho xử lý)
Tách riêng các dòng chưa có mã vật tư chuẩn (`Mã mới`, `Mã mới T10L2`, ô trống, hoặc mã mơ hồ kiểu `05-18-3268 hay 05-18-3267`) để **Nhân viên Kho** rà soát và gắn mã chính thức.
- Ngay sau khi Nhân viên Kho nhập `assigned_ma_vat_tu` hợp lệ (chưa trùng trong DB), Backend tự động đẩy dòng này vào `materials` + các bảng liên quan và chuyển trạng thái thành `ASSIGNED_TO_DB`.
- Nếu mã vừa gắn lại trùng với mã đã có sẵn trong `materials` (và khác thông tin), hệ thống tự động chuyển sang `duplicate_material_queue` (`status = 'MOVED_TO_DUPLICATE'`) để Quản lý duyệt gộp.

| Tên cột | Kiểu dữ liệu | Khóa / Ràng buộc | Ghi chú nghiệp vụ |
| :--- | :--- | :--- | :--- |
| `pending_id` | `BIGSERIAL` | **PRIMARY KEY** | Mã dòng chờ gắn mã |
| `batch_id` | `BIGINT` | `NOT NULL`, **FK** → `import_batches` | Thuộc đợt import nào |
| `source_row_number` | `INTEGER` | `NOT NULL` | Số dòng thực tế trong file Excel gốc |
| `raw_ma_vat_tu` | `TEXT` | `NULL` | Giá trị gốc trên Excel (`Mã mới`, `Mã mới T10L2`, `""`, `05-18-3268 hay 05-18-3267`) |
| `issue_type` | `VARCHAR(32)` | `NOT NULL`, `CHECK` | `PLACEHOLDER_CODE` (`Mã mới...`) \| `EMPTY_CODE` (Ô trống) \| `AMBIGUOUS_CODE` (`Mã A hay Mã B`) |
| `raw_payload` | `JSONB` | `NOT NULL` | Lưu nguyên vẹn toàn bộ các cột của dòng Excel để đổ thẳng vào DB ngay khi gắn xong mã |
| `assigned_ma_vat_tu` | `VARCHAR(64)` | `NULL`, **FK** → `materials` | Mã vật tư chính thức do Nhân viên Kho gắn |
| `status` | `VARCHAR(24)` | `NOT NULL DEFAULT 'PENDING'` | `PENDING` (Chờ Kho gắn mã) \| `ASSIGNED_TO_DB` (Đã gắn & đẩy vào DB) \| `MOVED_TO_DUPLICATE` (Chuyển QL xử lý trùng) \| `CANCELLED` (Hủy dòng rác) |
| `assigned_by_user_id` | `UUID` | `NULL`, **FK** → `users(user_id)` | ID Nhân viên Kho gắn mã |
| `assigned_by` | `VARCHAR(100)` | `NULL` | Tên Nhân viên Kho gắn mã |
| `note` | `TEXT` | `NULL` | Ghi chú của Nhân viên Kho |
| `assigned_at` / `created_at` | `TIMESTAMPTZ` | — | Thời điểm import & thời điểm gắn mã đẩy vào DB |

---

### View tổng hợp 1: `v_spare_parts_overview` (Bảng vật tư dự phòng — `Spare_H2.xlsx`)
Một SQL View đọc kết hợp các bảng trên để trả ra đúng dạng bảng báo cáo ngang như file `Spare_H2.xlsx`, bao gồm các cột **tính toán tự động**:
- `thiet_bi_bs`, `thiet_bi_ps`, `thiet_bi_ass`, `thiet_bi_qc`, `thiet_bi_me` (pivot từ `material_workshop_usage`)
- `so_xuong_su_dung` (Cột 12 — đếm số xưởng có `thiet_bi_su_dung_qty > 0`) & `danh_sach_xuong`
- `thuc_te_bs`, `thuc_te_ps`, `thuc_te_ass`, `thuc_te_qc`, `thuc_te_me`
- `tong_sl_thuc_te` (Cột 19 — `SUM(sl_thuc_te_qty)`)
- `min_qty`, `max_qty`, `ton_kho_h1`, `ton_kho_h2`, `tong_ton_kho` (`H1 + H2`)
- `chenh_lech_min` (`tong_ton_kho - min_qty`) và cờ cảnh báo `is_below_min` (`TRUE/FALSE`)

### View tổng hợp 2: `v_the_kho_tong` (Thẻ kho tổng H1 + H2 — `Tồn kho tháng 11`)
Tái tạo trực tiếp bố cục sheet `Tồn kho tháng 11`: `STT`, `Mã VT`, `Tên vật tư`, `ĐVT`, tổng tồn `H1`, `H2`, toàn bộ nhóm **`NỘI DUNG H1`** (`vi_tri`, `muc_dich`, `nguoi_dat`, `nhom`, `phan_loai`, `thoi_gian_nhap`) và nhóm **`NỘI DUNG H2`** (`vi_tri`, `muc_dich`, `nguoi_dat`, `nhom`, `md`, `phan_loai`, `thoi_gian_nhap`).

---

## 3. Bảng đối chiếu đủ 36 cột từ `Spare_H2.xlsx`

| Cột Excel | Mã dòng 4 | Tên cột trong Excel | Trạng thái trong `07_DATABASE_UD` | Bảng / Vị trí ánh xạ |
| :-: | :-: | :--- | :---: | :--- |
| 1 | — | `STT` | Đã nối | `materials.stt` |
| 2 | `1` | `Mã vật tư` | **Khóa gốc** | `materials.ma_vat_tu` |
| 3 | `6` | `Tên vật tư` | Đã nối | `materials.ten_vat_tu` |
| 4 | `7` | `Đặc điểm kỹ thuật` | Đã nối | `materials.dac_diem_ky_thuat` (cho phép sửa) |
| 5 | `8` | `Nhà SX` | Đã nối | `materials.nha_san_xuat` |
| 6 | `9` | `Tổng thiết bị sử dụng` | Đã nối | `materials.tong_thiet_bi_su_dung` |
| 7–11 | `10–14` | `Thiết bị sử dụng các xưởng (BS, PS, ASS, QC, ME)` | Đã nối (đổi sang số) | `material_workshop_usage.thiet_bi_su_dung_qty` |
| 12 | `15` | `Xưởng` | Đã nối (tự tính) | `v_spare_parts_overview.so_xuong_su_dung` |
| 13 | `36` | `Unit / Đơn vị` | Đã nối | `materials.don_vi` |
| 14–18 | `16–20` | `Actual quantity used (BS, PS, ASS, QC, ME)` | Đã nối (`<= TB`) | `material_workshop_usage.sl_thuc_te_qty` |
| 19 | `21` | `Actual quantity used — Tổng` | Đã nối (tự tính) | `v_spare_parts_overview.tong_sl_thuc_te` |
| **20–21** | **`25`, —** | **`Sử dụng SC (2025, 2026)`** | **CHƯA CÓ MẮT XÍCH** | *Cần xác nhận (Câu hỏi #2)* |
| 22–24 | `26–28` | `Đơn giá`, `Thành tiền`, `Thời gian đáp ứng` | Tạm bỏ qua | *Chưa đưa vào đợt này* |
| 25 | `29` | `Mức độ ưu tiên của VT` | Đã nối | `orders.muc_do_uu_tien` |
| 26–27 | `32–33` | `Min`, `Max` | Đã nối | `material_min_max` |
| 28 | `34` | `Tồn kho H1` | Đã nối | `warehouse_h1_stock.ton_kho_h1` |
| 29 | `35` | `Tồn kho H2` | Đã nối | `warehouse_h2_stock.ton_kho_h2` |
| **30** | **`44`** | **`Note / Ghi chú`** | **CHƯA CÓ MẮT XÍCH** | *Cần xác nhận (Câu hỏi #3)* |
| **31** | **`47`** | **`Auto min max duyệt chạy`** | **CHƯA CÓ MẮT XÍCH** | *Cần xác nhận (Câu hỏi #4)* |
| **32** | **`49`** | **`Tồn < min`** | **CHƯA CHỐT CÔNG THỨC** | *Cần xác nhận (Câu hỏi #5)* |
| 33–36 | `51–54` | `SL cần đặt`, `Mục đích sử dụng`, `Người đặt`, `Xưởng` | Đã nối | `orders` (cùng `order_type`, `kho_yeu_cau`, `thong_tin_can_sua`, `ngay_can`) |

---

## 4. Danh sách cột chưa có mắt xích & Câu hỏi cần xác nhận

### A. 5 nhóm cột chưa được liệt kê mắt xích
1. ~~**Cột 4 — `Đặc điểm kỹ thuật` (mã `7`)**~~: **Đã chốt** — gắn trực tiếp vào `materials.dac_diem_ky_thuat` (cho phép chỉnh sửa).
2. **Cột 20–21 — `Sử dụng SC` (`2025`, `2026`)**: Có cần tách thành bảng lịch sử tiêu thụ sửa chữa theo năm (`material_repair_history(ma_vat_tu, year, qty)`) để sau này thêm `2027, 2028...` không, hay tạm thời bỏ qua như cột 22–25?
3. **Cột 30 — `Note / Ghi chú` (mã `44`)**: Ghi chú này gắn cho **Vật tư gốc (`materials`)**, gắn riêng theo **từng Kho (`H1`/`H2`)**, hay gắn cho **Đơn đặt hàng (`orders`)**?
4. **Cột 31 — `Auto min max duyệt chạy` (mã `47`)**: Cột này mang ý nghĩa gì trong quy trình mới? (Là cờ bật/tắt tự động tính Min/Max `TRUE/FALSE`, giá trị Min/Max tự động hệ thống tính, hay tạm chưa dùng?)
5. **Cột 32 — `Tồn < min` (mã `49`)**: Xác nhận cột này **không lưu cứng** mà để Backend/View tự tính (`Tồn - Min`: âm là thiếu, dương là đủ). Tuy nhiên cần chốt công thức ở câu hỏi #6 bên dưới.

### B. 4 điểm logic & dữ liệu quan trọng cần chốt trước khi đổ dữ liệu thật
6. **Phạm vi tính `Min / Max` và công thức `SL cần đặt`**:
   - Ngưỡng `Min/Max` được so sánh với **tổng tồn `H1 + H2`**, hay **so sánh riêng cho từng kho** (Kho H1 có Min/Max riêng, Kho H2 có Min/Max riêng)?
   - Khi tồn `< Min`, backend tạo đơn với `SL cần đặt = Min - Tồn` (vừa chạm Min như mô tả) hay `Max - Tồn` (lên chạm Max)?
7. ~~**Xử lý `"Mã mới"` và `Mã vật tư` bị trùng trong file `Spare_H2.xlsx`**~~: **Đã chốt** — Giữ `materials.ma_vat_tu` là `PRIMARY KEY` sạch 100%; tách 2 hàng đợi:
   - **`duplicate_material_queue` (Bảng 9 — Quản lý duyệt & gộp)**: nhận các nhóm trùng mã trong cùng file (`DUPLICATE_IN_FILE`) và trùng mã DB nhưng khác Tên VT / ĐVT / Nhà SX (`CONFLICT_WITH_DB`). *(Trùng mã DB nhưng khớp hoàn toàn thông tin → tự động cập nhật tồn/số liệu mới.)*
   - **`pending_code_materials` (Bảng 10 — Nhân viên Kho gắn mã)**: nhận `Mã mới...`, ô trống, mã mơ hồ (`Mã A hay Mã B`); gắn mã xong đẩy thẳng vào DB chính.
8. **Cột 12 (`Xưởng`) và danh sách xưởng mở rộng**:
   - Cột 12 bạn muốn hiển thị **con số** (ví dụ `3` xưởng), **tên các xưởng** (ví dụ `BS, PS, ME`), hay **cả hai**?
   - Trong file Excel gốc, ngoài 5 xưởng `BS, PS, ASS, QC, ME` còn xuất hiện thêm `QA, DL/ĐL, HR, XLNT, CTN, MPC, TBPT, ES, PUR, NB`. Trong DB mới có chỉ giới hạn đúng 5 xưởng hay muốn bảng `workshops` mở rộng được thêm các xưởng/bộ phận khác?
9. **Dữ liệu chữ cũ của Cột 7–11 (`Thiết bị sử dụng các xưởng`)**:
   - Khi chuyển 5 cột này sang dạng **số lượng**, các tên thiết bị đang ghi bằng chữ ở từng xưởng trong Excel cũ sẽ được gộp vào Cột 6 (`Tổng thiết bị sử dụng`), hay cần thêm 1 cột ghi chú tên thiết bị riêng theo từng xưởng (`equipment_note`) trong bảng `material_workshop_usage`?

---

## 5. Giải thích lý do thiết kế các liên kết chuẩn (Rationale)

1. **Vì sao gắn song song `*_user_id (FK -> users)` + tên hiển thị (`nguoi_dat` / `updated_by`) + `ON DELETE SET NULL`**:
   - **Không bị sai/trùng tên**: Nếu chỉ lưu chữ `"Sơn"`, `"Thắng"` thì 2 nhân viên trùng tên hoặc gõ lệch dấu/viết hoa sẽ không phân biệt được ai thao tác, cũng không lọc được đơn theo tài khoản đang đăng nhập. Khóa ngoại `user_id` (`UUID`) định danh duy nhất 1 người ở tầng DB.
   - **Không mất lịch sử & không vỡ dữ liệu**: `ON DELETE SET NULL` kết hợp cột tên hiển thị (`nguoi_dat`, `updated_by`) đảm bảo dù sau này tài khoản bị vô hiệu hóa hoặc đổi tên, toàn bộ lịch sử đơn hàng/nhập kho vẫn giữ nguyên tên người thực hiện lúc phát sinh.
2. **Vì sao tách quyền theo 3 lớp `role` + `home_plant_code` + `permissions_json`**:
   - **`home_plant_code` (`HTMV1` / `HTMV2` / `ALL`)**: khóa chặt phạm vi kho (NV Kho 1 chỉ ghi `warehouse_h1_stock`, chỉ xem `warehouse_h2_stock` và ngược lại).
   - **`role` (`ADMIN`, `MANAGER`, `STAFF`, `ENGINEER`)**: phân tách luồng nghiệp vụ theo cấp bậc — ví dụ Kỹ sư chỉ gửi `ENGINEER_REQUEST` (có `ngay_can`), Quản lý duyệt gộp mã trùng, Nhân viên Kho gắn mã mới & cập nhật vị trí/phân loại.
   - **`permissions_json`**: cho phép bật/tắt linh hoạt từng quyền lẻ (như `RESOLVE_DUPLICATES`, `ASSIGN_PENDING_CODES`) mà không cần sửa cấu trúc bảng khi quy trình thay đổi.
3. **Vì sao gắn `devices` và `audit_logs` (`append-only`) vào cùng `users`**:
   - **`devices`**: kiểm soát đúng máy tính được phép truy cập vào từng nhà máy (`HTMV1`/`HTMV2`), tránh đăng nhập trái phép từ máy ngoài.
   - **`audit_logs` (chặn `UPDATE`/`DELETE` bằng Trigger)**: mọi thao tác nhạy cảm (sửa tồn kho, sửa Min/Max, duyệt gộp mã trùng, đổi trạng thái đơn sang `DA_NHAN_HANG`) đều lưu vết trước/sau (`before_data_json` / `after_data_json`) và không thể tự ý xóa lịch sử.
4. **Vì sao liên kết `orders` → `warehouse_h1_stock` / `warehouse_h2_stock` qua `last_order_id` + Trigger**:
   - Đảm bảo **nguồn sự thật duy nhất (Single Source of Truth)**: chỉ tích `DA_NHAN_HANG` ở 1 chỗ (`orders`), hệ thống tự ghi `ngay_nhan`, tự cộng tồn đúng kho `H1`/`H2`, tự đẩy 4 cột nội dung (`Mục đích`, `Người đặt`, `Nhóm`, `Thời gian nhập`) mà **không ghi đè** 2 cột nhân viên kho tự nhập (`Vị trí`, `Phân loại`), đồng thời truy ngược được chính xác đơn hàng vừa nhập qua `last_order_id`.
5. **Vì sao tách 2 nhánh liên kết `import_batches` → `duplicate_material_queue` & `pending_code_materials`**:
   - Giữ `materials.ma_vat_tu` là `PRIMARY KEY` **sạch 100%** (không rác, không trùng) để toàn bộ tồn kho, định mức Min/Max và đơn hàng nối vào không bao giờ bị nhân đôi số liệu.
   - Tách đúng trách nhiệm công việc: Quản lý chỉ tập trung duyệt gộp **trùng mã thật** (`duplicate_material_queue`), Nhân viên Kho tập trung rà soát gắn mã cho **vật tư chưa có mã** (`pending_code_materials`), và cả 2 đều liên kết lại `materials` + `users` để truy vết rõ ai duyệt, ai gắn mã, từ dòng Excel số mấy.


---

## 6. Mở rộng Xuất Mẫu Đơn hàng H1 & H2 (`ME/QT.02-BM.18`)

- **Bảng 11 (`material_plant_profiles`)**: Lưu độc lập theo `(ma_vat_tu, plant_code)` (`H1` / `H2`) các thông số riêng của `Spare H1.xlsx` & `Spare H2.xlsx`: `min_qty`, `max_qty`, `sl_thuc_te_chuyen`, `su_dung_2025`, `su_dung_2026`, `muc_do_uu_tien` (`1`/`2`/`3`), `xuong_su_dung` (hỗ trợ thêm xưởng `ES` của H1), `bo_phan_yeu_cau`, `nguoi_yeu_cau`, `muc_dich_su_dung`, `purpose_category` (`BD`/`SC`/`DP`/`CT`/`TH`), `ghi_chu`.
- **View 3 (`v_purchase_order_below_min`)**: Lọc tự động theo từng nhà máy với điều kiện **`(Tồn kho + Đang mua) < Min`** và tính `sl_can_dat = MAX(0, Min - (Tồn kho + Đang mua))`.
- **Quy tắc Export Excel (`GET /api/v1/reports/purchase-order/export-xlsx`)**:
  - **Số YCMH & Tên file theo ngày xuất (UTC+7)**: `MEYCMH{ddMMyy} - HTMV1.xlsx` / `MEYCMH{ddMMyy} - HTMV2.xlsx` (vd ngày 27/11/2026: `MEYCMH271126 - HTMV1.xlsx`).
  - **Phân mục theo Mức độ ưu tiên (`1`, `2`, `3`)**: Mục `I` (Ưu tiên 1), Mục `II` (Ưu tiên 2), Mục `III` (Ưu tiên 3).
  - **Cột `D` (`mục n`) & Cột `E` (`Yêu cầu`)**: Tạm để trống làm sau.
  - **Cột `O`–`S` (`BD`, `SC`, `DP`, `CT`, `TH`)**: Mặc định để trống (`NONE`), hỗ trợ người dùng lựa chọn mục đích khi xuất file.
