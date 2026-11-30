# Hướng dẫn Deploy Cloud Sandbox 24/7 (Chạy độc lập 5–7 ngày kể cả khi tắt máy tính)

Bộ đóng gói này cho phép bạn đưa **1 bản sao Sandbox hoàn toàn độc lập** lên Cloud chạy **24/7**, có 1 link HTTPS cố định duy nhất suốt 5–7 ngày để khách thoải mái test toàn quyền Admin — **tuyệt đối không chạm vào DB chính `wms_demo_db`** trên máy tính của bạn.

---

## Các file đóng gói đã chuẩn bị sẵn

| File | Vai trò |
| :--- | :--- |
| `Dockerfile` *(thư mục gốc)* | Build gộp Frontend (React 18 + Vite) + Backend (.NET 8 Release) + SQL migration vào **1 Docker image duy nhất**, tự động nhận `PORT` và `DATABASE_URL` của Cloud. |
| `.dockerignore` *(thư mục gốc)* | **Tự động loại bỏ** `03_EXCEL_DATA/`, `06_CHECKPOINTS/`, file `.sql` chụp dữ liệu thật, `.git/` — đảm bảo dữ liệu nhà máy không lọt vào Docker image hay GitHub. |
| `render.yaml` *(thư mục gốc)* | Cấu hình **1-Click Blueprint** cho **Render.com** (Region Singapore, PostgreSQL 16 + Web Service Docker). |
| `04_DEPLOY_CLOUD/docker-compose.cloud-sandbox.yml` | Chạy 24/7 bằng 1 lệnh trên mọi **VPS Linux/Windows** có Docker. |
| `04_DEPLOY_CLOUD/push_snapshot_to_cloud_db.ps1` | Script 1 lệnh nạp trực tiếp bản sao **14,434 vật tư** từ máy bạn lên Cloud Sandbox DB (không qua GitHub). |

---

## Cách 1: Deploy lên **Render.com** (Dễ nhất — Khuyên dùng)

> **Chi phí:**
> - Gói `Free` (**0 đồng**): chạy được ngay, nhưng web tự ngủ sau 15 phút không có người bấm (lần bấm lại chờ ~30 giây thức dậy).
> - Gói `Starter` (~7$/tháng, nếu chạy 7 ngày rồi xóa chỉ tốn **~1.6$ ≈ 40,000đ**): chạy **24/7 mượt liên tục, không bao giờ ngủ**.

### Bước 1: Đẩy mã nguồn lên 1 repo **GitHub Private**
1. Tạo 1 repository **Private** trên GitHub (ví dụ `wms-demo-sandbox`).
2. Đảm bảo trong `.gitignore` đã loại bỏ `03_EXCEL_DATA/` và `06_CHECKPOINTS/` *(không đẩy file Excel thật & file dump `.sql` lên GitHub)*.
3. Push mã nguồn dự án (có `Dockerfile`, `render.yaml`, `01_SOURCE_CODE/`, `02_DATABASE/`) lên repo Private đó.

### Bước 2: Bấm 1-Click Deploy trên Render
1. Đăng nhập **https://dashboard.render.com** (bằng tài khoản GitHub).
2. Bấm **New +** → chọn **Blueprint** → chọn repo GitHub Private vừa tạo.
3. Render tự đọc file `render.yaml` và tạo sẵn cả:
   - Database **`wms-sandbox-db`** (PostgreSQL 16, Singapore)
   - Web App **`wms-demo-sandbox`** (Docker, Singapore)
4. Bấm **Apply** → chờ khoảng **3–5 phút** build xong là bạn có ngay 1 link HTTPS cố định dạng:
   `https://wms-demo-sandbox-xxxx.onrender.com`
   *(Lần đầu khởi động, app tự động khởi tạo schema + 6 tài khoản Demo nên vào được ngay!)*

### Bước 3 (Tùy chọn): Nạp trọn bộ 14,434 vật tư thật lên Cloud Sandbox DB (10 giây)
1. Trong trang quản trị Render → mở **`wms-sandbox-db`** → bấm **Connect** → copy dòng **`External Database URL`** (`postgresql://...`).
2. Mở PowerShell tại thư mục dự án trên máy bạn và chạy đúng 1 lệnh:
   ```powershell
   .\04_DEPLOY_CLOUD\push_snapshot_to_cloud_db.ps1 -CloudDatabaseUrl "DÁN_EXTERNAL_DATABASE_URL_VÀO_ĐÂY"
   ```
3. Xong! Cloud Sandbox giờ có đủ **100% dữ liệu giống hệt máy bạn** để khách test 24/7 kể cả khi bạn tắt máy tính.

---

## Cách 2: Deploy lên **Railway.app** (Cực nhanh — ~5$ credit dùng thử)

1. Đăng nhập **https://railway.app** → **New Project** → **Deploy from GitHub Repo** (chọn repo Private của bạn). Railway tự nhận diện `Dockerfile`.
2. Trong cùng Project bấm **+ New** → **Database** → **Add PostgreSQL**.
3. Vào service Web App → tab **Variables** → thêm:
   - `DATABASE_URL` = `${{Postgres.DATABASE_URL}}`
   - `WMS_AUTO_INIT_DB` = `true`
   - `WMS_AUTO_SEED_DEMO` = `true`
   - `Jwt__SecretKey` = *(chuỗi bí mật bất kỳ dài >= 32 ký tự)*
4. Vào tab **Settings** → **Networking** → bấm **Generate Domain** để nhận link HTTPS cố định `https://xxx.up.railway.app`.
5. (Tùy chọn) Copy `DATABASE_PUBLIC_URL` của Postgres trên Railway và chạy `push_snapshot_to_cloud_db.ps1` như Bước 3 ở trên để đổ đủ 14,434 vật tư.

---

## Cách 3: Deploy lên **VPS riêng (Linux / Windows có Docker)**

```bash
# 1. Copy mã nguồn (không cần 03_EXCEL_DATA) lên VPS và chạy 1 lệnh:
docker compose -f 04_DEPLOY_CLOUD/docker-compose.cloud-sandbox.yml up -d --build

# 2. Mở cổng 8080 (hoặc gắn Nginx/Cloudflare HTTPS) -> truy cập http://IP_VPS:8080
```

---

## Sau khi khách test xong (5–7 ngày) — Dọn sạch hoàn toàn
1. **Trên Render / Railway:** Vào Settings của cả Web Service và Sandbox DB → bấm **Delete Service / Delete Database** (xóa sạch 100% dữ liệu Sandbox trên Cloud, ngừng tính phí ngay).
2. **Trên VPS:** Chạy `docker compose -f 04_DEPLOY_CLOUD/docker-compose.cloud-sandbox.yml down -v`.
3. **Quay lại máy của bạn (`http://localhost:5000`):** Dữ liệu chính **`wms_demo_db`** vẫn **nguyên vẹn 100% như trước khi khách test**, sẵn sàng sửa theo danh sách lỗi khách gửi về!
