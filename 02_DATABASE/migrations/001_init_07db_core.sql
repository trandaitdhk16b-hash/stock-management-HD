-- =============================================================================
-- WMS Phase 1 V2.2 - Core Schema based on 07_DATABASE_UD (Updated 2026-11-27)
-- Pure PostgreSQL 16 / Supabase SQL - NUMERIC(18,4) throughout - 100% Idempotent
-- Safe to run on fresh database, legacy v1 wms_demo_db, or previous v2 schema.
-- =============================================================================

BEGIN;

-- Optional extension for trigram search acceleration (safe if non-superuser)
DO $$
BEGIN
    CREATE EXTENSION IF NOT EXISTS pg_trgm;
EXCEPTION WHEN OTHERS THEN
    NULL;
END $$;

-- -----------------------------------------------------------------------------
-- 0. Drop retired v1 THEKHO / Sync tables, old duplicate_code_staging & views
-- -----------------------------------------------------------------------------
DROP VIEW IF EXISTS v_the_kho_tong;
DROP VIEW IF EXISTS v_spare_parts_overview;

DROP TABLE IF EXISTS duplicate_code_staging CASCADE;

-- Drop legacy v1 import_batches ONLY if it does not match the 07_DATABASE_UD schema
DO $$
BEGIN
    IF to_regclass('public.import_batches') IS NOT NULL
       AND NOT EXISTS (
           SELECT 1
           FROM information_schema.columns
           WHERE table_schema = 'public'
             AND table_name = 'import_batches'
             AND column_name = 'source_type'
       ) THEN
        DROP TABLE public.import_batches CASCADE;
    END IF;
END $$;

DROP TABLE IF EXISTS
    below_min_orders,
    sync_conflicts,
    sync_inbox,
    sync_outbox,
    sync_nodes,
    order_report_lines,
    order_calculation_runs,
    uom_rounding_rules,
    snapshots,
    approval_requests,
    reconciliation_items,
    thekho_staged_rows,
    unassigned_rows,
    baseline_items,
    workbook_profiles
CASCADE;

-- -----------------------------------------------------------------------------
-- 1. Auth / Plant / Device / Audit tables (4 retained support tables)
-- -----------------------------------------------------------------------------

-- 1.1 plants
CREATE TABLE IF NOT EXISTS plants (
    plant_code VARCHAR(10) PRIMARY KEY CHECK (plant_code IN ('HTMV1', 'HTMV2')),
    plant_name TEXT NOT NULL,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Clean up legacy v1 columns if upgrading existing wms_demo_db
ALTER TABLE plants DROP COLUMN IF EXISTS es_rule_status;
ALTER TABLE plants DROP COLUMN IF EXISTS target_stock_column;
ALTER TABLE plants DROP COLUMN IF EXISTS cross_ref_column;
ALTER TABLE plants DROP COLUMN IF EXISTS active_baseline_batch_id;

-- 1.2 users (includes ENGINEER role for 07_DATABASE_UD orders workflow)
CREATE TABLE IF NOT EXISTS users (
    user_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    username VARCHAR(64) NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,
    full_name TEXT NOT NULL,
    role VARCHAR(20) NOT NULL CHECK (role IN ('ADMIN', 'MANAGER', 'STAFF', 'ENGINEER')),
    home_plant_code VARCHAR(10) NOT NULL CHECK (home_plant_code IN ('HTMV1', 'HTMV2', 'ALL')),
    permissions_json JSONB NOT NULL DEFAULT '[]'::jsonb,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_by UUID NULL REFERENCES users(user_id) ON DELETE SET NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Idempotent role & FK constraint upgrade if users table already existed from previous version
ALTER TABLE users DROP CONSTRAINT IF EXISTS users_role_check;
ALTER TABLE users ADD CONSTRAINT users_role_check CHECK (role IN ('ADMIN', 'MANAGER', 'STAFF', 'ENGINEER'));
ALTER TABLE users DROP CONSTRAINT IF EXISTS users_created_by_fkey;
ALTER TABLE users ADD CONSTRAINT users_created_by_fkey
    FOREIGN KEY (created_by) REFERENCES users(user_id) ON DELETE SET NULL;

-- 1.3 devices
CREATE TABLE IF NOT EXISTS devices (
    device_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    device_fingerprint TEXT NOT NULL UNIQUE,
    device_name TEXT NOT NULL,
    plant_code VARCHAR(10) NOT NULL REFERENCES plants(plant_code),
    assigned_user_id UUID NULL REFERENCES users(user_id) ON DELETE SET NULL,
    approval_status VARCHAR(20) NOT NULL CHECK (approval_status IN ('PENDING', 'APPROVED', 'REVOKED')) DEFAULT 'PENDING',
    requested_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    approved_by UUID NULL REFERENCES users(user_id) ON DELETE SET NULL,
    approved_at TIMESTAMPTZ NULL,
    revoked_by UUID NULL REFERENCES users(user_id) ON DELETE SET NULL,
    revoked_at TIMESTAMPTZ NULL,
    last_seen_ip VARCHAR(45) NULL
);

ALTER TABLE devices
    DROP CONSTRAINT IF EXISTS devices_assigned_user_id_fkey,
    ADD CONSTRAINT devices_assigned_user_id_fkey
        FOREIGN KEY (assigned_user_id) REFERENCES users(user_id) ON DELETE SET NULL,
    DROP CONSTRAINT IF EXISTS devices_approved_by_fkey,
    ADD CONSTRAINT devices_approved_by_fkey
        FOREIGN KEY (approved_by) REFERENCES users(user_id) ON DELETE SET NULL,
    DROP CONSTRAINT IF EXISTS devices_revoked_by_fkey,
    ADD CONSTRAINT devices_revoked_by_fkey
        FOREIGN KEY (revoked_by) REFERENCES users(user_id) ON DELETE SET NULL;

-- 1.4 audit_logs (append-only, entity_id is TEXT to support both UUID and ma_vat_tu/order_id)
CREATE TABLE IF NOT EXISTS audit_logs (
    audit_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    plant_code VARCHAR(10) NOT NULL DEFAULT 'ALL',
    entity_table VARCHAR(64) NOT NULL,
    entity_id TEXT NOT NULL,
    action_code VARCHAR(64) NOT NULL,
    before_data_json JSONB NULL,
    after_data_json JSONB NULL,
    actor_user_id UUID NOT NULL REFERENCES users(user_id),
    reason TEXT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Upgrade legacy v1 audit_logs columns if table existed from v1
DROP TRIGGER IF EXISTS trg_audit_logs_no_update ON audit_logs;
ALTER TABLE audit_logs ALTER COLUMN plant_code SET DEFAULT 'ALL';
ALTER TABLE audit_logs ALTER COLUMN entity_id TYPE TEXT USING entity_id::TEXT;
ALTER TABLE audit_logs ADD COLUMN IF NOT EXISTS reason TEXT NULL;
ALTER TABLE audit_logs DROP COLUMN IF EXISTS approver_user_id;
ALTER TABLE audit_logs DROP COLUMN IF EXISTS request_id;
ALTER TABLE audit_logs DROP COLUMN IF EXISTS device_id;
ALTER TABLE audit_logs DROP COLUMN IF EXISTS node_id;

CREATE INDEX IF NOT EXISTS idx_audit_plant_created ON audit_logs (plant_code, created_at DESC);
CREATE INDEX IF NOT EXISTS idx_audit_entity ON audit_logs (entity_table, entity_id);
CREATE INDEX IF NOT EXISTS idx_audit_action_created ON audit_logs (action_code, created_at DESC);

CREATE OR REPLACE FUNCTION fn_prevent_audit_log_mutation()
RETURNS TRIGGER AS $$
BEGIN
    RAISE EXCEPTION 'audit_logs is append-only: UPDATE and DELETE are forbidden';
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_audit_logs_no_update
BEFORE UPDATE OR DELETE ON audit_logs
FOR EACH ROW EXECUTE FUNCTION fn_prevent_audit_log_mutation();

-- -----------------------------------------------------------------------------
-- 2. 07_DATABASE_UD Core Tables (10 Tables: 1–7 Core + 8–10 Import & Queue)
-- -----------------------------------------------------------------------------

-- 2.1 workshops: Danh mục xưởng (6 xưởng chuẩn: BS, PS, ASS, QC, ME, ES — độc lập)
CREATE TABLE IF NOT EXISTS workshops (
    workshop_code VARCHAR(16) PRIMARY KEY,
    workshop_name TEXT NOT NULL,
    sort_order SMALLINT NOT NULL DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT TRUE
);

INSERT INTO workshops (workshop_code, workshop_name, sort_order, is_active)
VALUES
    ('BS',  'Body Shop',               1, TRUE),
    ('PS',  'Paint Shop',              2, TRUE),
    ('ASS', 'Assembly',                3, TRUE),
    ('QC',  'Quality Control',         4, TRUE),
    ('ME',  'Maintenance / ME',        5, TRUE),
    ('ES',  'Energy / Utilities (ES)', 6, TRUE)
ON CONFLICT (workshop_code) DO UPDATE SET
    workshop_name = EXCLUDED.workshop_name,
    sort_order = EXCLUDED.sort_order;

-- 2.2 materials: Danh mục Vật tư gốc (Master Data)
CREATE TABLE IF NOT EXISTS materials (
    ma_vat_tu VARCHAR(64) PRIMARY KEY,
    stt INTEGER NULL,
    ten_vat_tu TEXT NOT NULL,
    dac_diem_ky_thuat TEXT NULL,
    nha_san_xuat TEXT NULL,
    don_vi VARCHAR(32) NOT NULL,
    tong_thiet_bi_su_dung TEXT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- 2.3 material_workshop_usage: Phân bổ thiết bị & SL thực tế theo từng xưởng
-- Ràng buộc lõi: sl_thuc_te_qty <= thiet_bi_su_dung_qty trên từng xưởng
CREATE TABLE IF NOT EXISTS material_workshop_usage (
    id BIGSERIAL PRIMARY KEY,
    ma_vat_tu VARCHAR(64) NOT NULL REFERENCES materials(ma_vat_tu) ON DELETE CASCADE,
    workshop_code VARCHAR(16) NOT NULL REFERENCES workshops(workshop_code) ON DELETE RESTRICT,
    thiet_bi_su_dung_qty NUMERIC(18,4) NOT NULL DEFAULT 0 CHECK (thiet_bi_su_dung_qty >= 0),
    sl_thuc_te_qty NUMERIC(18,4) NOT NULL DEFAULT 0 CHECK (sl_thuc_te_qty >= 0),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_material_workshop UNIQUE (ma_vat_tu, workshop_code),
    CONSTRAINT chk_actual_lte_allocated CHECK (sl_thuc_te_qty <= thiet_bi_su_dung_qty)
);

CREATE INDEX IF NOT EXISTS idx_mwu_ma_vat_tu ON material_workshop_usage (ma_vat_tu);
CREATE INDEX IF NOT EXISTS idx_mwu_workshop ON material_workshop_usage (workshop_code);

-- 2.4 material_min_max: Định mức Min / Max ăn theo Mã vật tư
CREATE TABLE IF NOT EXISTS material_min_max (
    ma_vat_tu VARCHAR(64) PRIMARY KEY REFERENCES materials(ma_vat_tu) ON DELETE CASCADE,
    min_qty NUMERIC(18,4) NOT NULL DEFAULT 0 CHECK (min_qty >= 0),
    max_qty NUMERIC(18,4) NOT NULL DEFAULT 0 CHECK (max_qty >= min_qty),
    updated_by_user_id UUID NULL REFERENCES users(user_id) ON DELETE SET NULL,
    updated_by VARCHAR(100) NULL,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

ALTER TABLE material_min_max ADD COLUMN IF NOT EXISTS updated_by_user_id UUID NULL REFERENCES users(user_id) ON DELETE SET NULL;
ALTER TABLE material_min_max ALTER COLUMN updated_by TYPE VARCHAR(100);
ALTER TABLE material_min_max
    DROP CONSTRAINT IF EXISTS material_min_max_updated_by_user_id_fkey,
    ADD CONSTRAINT material_min_max_updated_by_user_id_fkey
        FOREIGN KEY (updated_by_user_id) REFERENCES users(user_id) ON DELETE SET NULL;

-- 2.5 warehouse_h1_stock: Tồn kho & NỘI DUNG H1 (cột T–Y)
-- - vi_tri, phan_loai: Nhân viên Kho 1 tự nhập
-- - muc_dich, nguoi_dat, nhom, thoi_gian_nhap: Đồng bộ từ bảng orders khi DA_NHAN_HANG (H1)
CREATE TABLE IF NOT EXISTS warehouse_h1_stock (
    ma_vat_tu VARCHAR(64) PRIMARY KEY REFERENCES materials(ma_vat_tu) ON DELETE CASCADE,
    ton_kho_h1 NUMERIC(18,4) NOT NULL DEFAULT 0 CHECK (ton_kho_h1 >= 0),
    vi_tri VARCHAR(100) NULL,
    muc_dich TEXT NULL,
    nguoi_dat VARCHAR(100) NULL,
    nhom VARCHAR(100) NULL,
    phan_loai VARCHAR(50) NULL,
    thoi_gian_nhap TIMESTAMPTZ NULL,
    last_order_id BIGINT NULL,
    updated_by_user_id UUID NULL REFERENCES users(user_id) ON DELETE SET NULL,
    updated_by VARCHAR(100) NULL,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

ALTER TABLE warehouse_h1_stock ADD COLUMN IF NOT EXISTS vi_tri VARCHAR(100) NULL;
ALTER TABLE warehouse_h1_stock ADD COLUMN IF NOT EXISTS muc_dich TEXT NULL;
ALTER TABLE warehouse_h1_stock ADD COLUMN IF NOT EXISTS nguoi_dat VARCHAR(100) NULL;
ALTER TABLE warehouse_h1_stock ADD COLUMN IF NOT EXISTS nhom VARCHAR(100) NULL;
ALTER TABLE warehouse_h1_stock ADD COLUMN IF NOT EXISTS phan_loai VARCHAR(50) NULL;
ALTER TABLE warehouse_h1_stock ADD COLUMN IF NOT EXISTS thoi_gian_nhap TIMESTAMPTZ NULL;
ALTER TABLE warehouse_h1_stock ADD COLUMN IF NOT EXISTS last_order_id BIGINT NULL;
ALTER TABLE warehouse_h1_stock ADD COLUMN IF NOT EXISTS updated_by_user_id UUID NULL REFERENCES users(user_id) ON DELETE SET NULL;
ALTER TABLE warehouse_h1_stock ALTER COLUMN updated_by TYPE VARCHAR(100);
ALTER TABLE warehouse_h1_stock
    DROP CONSTRAINT IF EXISTS warehouse_h1_stock_updated_by_user_id_fkey,
    ADD CONSTRAINT warehouse_h1_stock_updated_by_user_id_fkey
        FOREIGN KEY (updated_by_user_id) REFERENCES users(user_id) ON DELETE SET NULL;

-- 2.6 warehouse_h2_stock: Tồn kho & NỘI DUNG H2 (cột Z–AF)
-- - vi_tri, md, phan_loai: Nhân viên Kho 2 tự nhập
-- - muc_dich, nguoi_dat, nhom, thoi_gian_nhap: Đồng bộ từ bảng orders khi DA_NHAN_HANG (H2)
CREATE TABLE IF NOT EXISTS warehouse_h2_stock (
    ma_vat_tu VARCHAR(64) PRIMARY KEY REFERENCES materials(ma_vat_tu) ON DELETE CASCADE,
    ton_kho_h2 NUMERIC(18,4) NOT NULL DEFAULT 0 CHECK (ton_kho_h2 >= 0),
    vi_tri VARCHAR(100) NULL,
    muc_dich TEXT NULL,
    nguoi_dat VARCHAR(100) NULL,
    nhom VARCHAR(100) NULL,
    md VARCHAR(50) NULL,
    phan_loai VARCHAR(50) NULL,
    thoi_gian_nhap TIMESTAMPTZ NULL,
    last_order_id BIGINT NULL,
    updated_by_user_id UUID NULL REFERENCES users(user_id) ON DELETE SET NULL,
    updated_by VARCHAR(100) NULL,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

ALTER TABLE warehouse_h2_stock ADD COLUMN IF NOT EXISTS vi_tri VARCHAR(100) NULL;
ALTER TABLE warehouse_h2_stock ADD COLUMN IF NOT EXISTS muc_dich TEXT NULL;
ALTER TABLE warehouse_h2_stock ADD COLUMN IF NOT EXISTS nguoi_dat VARCHAR(100) NULL;
ALTER TABLE warehouse_h2_stock ADD COLUMN IF NOT EXISTS nhom VARCHAR(100) NULL;
ALTER TABLE warehouse_h2_stock ADD COLUMN IF NOT EXISTS md VARCHAR(50) NULL;
ALTER TABLE warehouse_h2_stock ADD COLUMN IF NOT EXISTS phan_loai VARCHAR(50) NULL;
ALTER TABLE warehouse_h2_stock ADD COLUMN IF NOT EXISTS thoi_gian_nhap TIMESTAMPTZ NULL;
ALTER TABLE warehouse_h2_stock ADD COLUMN IF NOT EXISTS last_order_id BIGINT NULL;
ALTER TABLE warehouse_h2_stock ADD COLUMN IF NOT EXISTS updated_by_user_id UUID NULL REFERENCES users(user_id) ON DELETE SET NULL;
ALTER TABLE warehouse_h2_stock ALTER COLUMN updated_by TYPE VARCHAR(100);
ALTER TABLE warehouse_h2_stock
    DROP CONSTRAINT IF EXISTS warehouse_h2_stock_updated_by_user_id_fkey,
    ADD CONSTRAINT warehouse_h2_stock_updated_by_user_id_fkey
        FOREIGN KEY (updated_by_user_id) REFERENCES users(user_id) ON DELETE SET NULL;

-- 2.7 orders: Bảng Order tổng hợp & lưu lịch sử đặt hàng (thay below_min_orders)
-- - order_type: 'BELOW_MIN' (Order dưới Min) | 'ENGINEER_REQUEST' (Order Kỹ sư gửi)
-- - tinh_trang_xu_ly: 6 trạng thái quy chuẩn 07_DATABASE_UD
CREATE TABLE IF NOT EXISTS orders (
    order_id BIGSERIAL PRIMARY KEY,
    order_type VARCHAR(24) NOT NULL
        CHECK (order_type IN ('BELOW_MIN', 'ENGINEER_REQUEST')),
    ma_vat_tu VARCHAR(64) NOT NULL REFERENCES materials(ma_vat_tu) ON DELETE RESTRICT,
    kho_yeu_cau VARCHAR(10) NOT NULL CHECK (kho_yeu_cau IN ('H1', 'H2')),
    current_stock_snapshot NUMERIC(18,4) NULL,
    min_qty_snapshot NUMERIC(18,4) NULL,
    sl_can_dat NUMERIC(18,4) NOT NULL CHECK (sl_can_dat > 0),
    muc_do_uu_tien SMALLINT NOT NULL DEFAULT 2 CHECK (muc_do_uu_tien IN (1, 2, 3)),
    muc_dich_su_dung TEXT NULL,
    purpose_category VARCHAR(10) NULL
        CHECK (purpose_category IS NULL OR purpose_category IN ('BD', 'SC', 'DP', 'CT', 'TH')),
    thong_tin_can_sua TEXT NULL,
    ngay_can DATE NULL,
    nguoi_dat_user_id UUID NULL REFERENCES users(user_id) ON DELETE SET NULL,
    nguoi_dat VARCHAR(100) NULL,
    xuong_yeu_cau VARCHAR(100) NULL,
    tinh_trang_xu_ly VARCHAR(24) NOT NULL DEFAULT 'DA_LEN_DON'
        CHECK (tinh_trang_xu_ly IN (
            'DA_LEN_DON',
            'DA_TIEP_NHAN',
            'DA_DAT_HANG',
            'CHO_GIAO_HANG',
            'DA_NHAN_HANG',
            'HUY'
        )),
    ngay_nhan TIMESTAMPTZ NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT chk_ngay_can_only_engineer CHECK (
        (order_type = 'BELOW_MIN' AND ngay_can IS NULL)
        OR (order_type = 'ENGINEER_REQUEST')
    ),
    CONSTRAINT chk_ngay_nhan_sync_status CHECK (
        (tinh_trang_xu_ly = 'DA_NHAN_HANG' AND ngay_nhan IS NOT NULL)
        OR (tinh_trang_xu_ly <> 'DA_NHAN_HANG' AND ngay_nhan IS NULL)
    )
);

ALTER TABLE orders
    ADD COLUMN IF NOT EXISTS purpose_category VARCHAR(10) NULL;
ALTER TABLE orders
    DROP CONSTRAINT IF EXISTS orders_purpose_category_check,
    ADD CONSTRAINT orders_purpose_category_check
        CHECK (purpose_category IS NULL OR purpose_category IN ('BD', 'SC', 'DP', 'CT', 'TH'));

ALTER TABLE orders
    DROP CONSTRAINT IF EXISTS orders_nguoi_dat_user_id_fkey,
    ADD CONSTRAINT orders_nguoi_dat_user_id_fkey
        FOREIGN KEY (nguoi_dat_user_id) REFERENCES users(user_id) ON DELETE SET NULL;

CREATE INDEX IF NOT EXISTS idx_orders_ma_vat_tu ON orders (ma_vat_tu);
CREATE INDEX IF NOT EXISTS idx_orders_type ON orders (order_type);
CREATE INDEX IF NOT EXISTS idx_orders_kho ON orders (kho_yeu_cau);
CREATE INDEX IF NOT EXISTS idx_orders_priority ON orders (muc_do_uu_tien);
CREATE INDEX IF NOT EXISTS idx_orders_tinh_trang ON orders (tinh_trang_xu_ly);
CREATE INDEX IF NOT EXISTS idx_orders_ngay_nhan ON orders (ngay_nhan);
CREATE INDEX IF NOT EXISTS idx_orders_nguoi_dat_user ON orders (nguoi_dat_user_id);
CREATE INDEX IF NOT EXISTS idx_orders_open_material_kho
    ON orders (ma_vat_tu, kho_yeu_cau)
    WHERE tinh_trang_xu_ly NOT IN ('DA_NHAN_HANG', 'HUY');

-- Gắn khóa ngoại truy vết last_order_id cho 2 bảng kho H1 & H2
ALTER TABLE warehouse_h1_stock
    DROP CONSTRAINT IF EXISTS fk_wh1_last_order,
    ADD CONSTRAINT fk_wh1_last_order
        FOREIGN KEY (last_order_id) REFERENCES orders(order_id) ON DELETE SET NULL;

ALTER TABLE warehouse_h2_stock
    DROP CONSTRAINT IF EXISTS fk_wh2_last_order,
    ADD CONSTRAINT fk_wh2_last_order
        FOREIGN KEY (last_order_id) REFERENCES orders(order_id) ON DELETE SET NULL;

-- Trigger 1: Tự động đồng bộ ngay_nhan theo tinh_trang_xu_ly & cập nhật updated_at
CREATE OR REPLACE FUNCTION fn_orders_sync_ngay_nhan()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.tinh_trang_xu_ly = 'DA_NHAN_HANG' THEN
        IF TG_OP = 'INSERT' OR OLD.tinh_trang_xu_ly <> 'DA_NHAN_HANG' OR NEW.ngay_nhan IS NULL THEN
            NEW.ngay_nhan := NOW();
        END IF;
    ELSE
        NEW.ngay_nhan := NULL;
    END IF;
    NEW.updated_at := NOW();
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_orders_sync_ngay_nhan ON orders;
CREATE TRIGGER trg_orders_sync_ngay_nhan
BEFORE INSERT OR UPDATE ON orders
FOR EACH ROW
EXECUTE FUNCTION fn_orders_sync_ngay_nhan();

-- Trigger 2: Tự động cộng tồn kho & đồng bộ 4 cột sang H1 / H2 khi DA_NHAN_HANG
-- Giữ nguyên các cột nhân viên kho tự nhập (vi_tri, phan_loai, md)
CREATE OR REPLACE FUNCTION fn_orders_sync_to_warehouse()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.tinh_trang_xu_ly = 'DA_NHAN_HANG'
       AND (TG_OP = 'INSERT' OR OLD.tinh_trang_xu_ly <> 'DA_NHAN_HANG') THEN

        IF NEW.kho_yeu_cau = 'H1' THEN
            INSERT INTO warehouse_h1_stock (
                ma_vat_tu, ton_kho_h1, muc_dich, nguoi_dat, nhom,
                thoi_gian_nhap, last_order_id, updated_at
            )
            VALUES (
                NEW.ma_vat_tu, NEW.sl_can_dat, NEW.muc_dich_su_dung,
                NEW.nguoi_dat, NEW.xuong_yeu_cau, NEW.ngay_nhan, NEW.order_id, NOW()
            )
            ON CONFLICT (ma_vat_tu) DO UPDATE SET
                ton_kho_h1     = warehouse_h1_stock.ton_kho_h1 + EXCLUDED.ton_kho_h1,
                muc_dich       = COALESCE(EXCLUDED.muc_dich, warehouse_h1_stock.muc_dich),
                nguoi_dat      = COALESCE(EXCLUDED.nguoi_dat, warehouse_h1_stock.nguoi_dat),
                nhom           = COALESCE(EXCLUDED.nhom, warehouse_h1_stock.nhom),
                thoi_gian_nhap = EXCLUDED.thoi_gian_nhap,
                last_order_id  = EXCLUDED.last_order_id,
                updated_at     = NOW();

        ELSIF NEW.kho_yeu_cau = 'H2' THEN
            INSERT INTO warehouse_h2_stock (
                ma_vat_tu, ton_kho_h2, muc_dich, nguoi_dat, nhom,
                thoi_gian_nhap, last_order_id, updated_at
            )
            VALUES (
                NEW.ma_vat_tu, NEW.sl_can_dat, NEW.muc_dich_su_dung,
                NEW.nguoi_dat, NEW.xuong_yeu_cau, NEW.ngay_nhan, NEW.order_id, NOW()
            )
            ON CONFLICT (ma_vat_tu) DO UPDATE SET
                ton_kho_h2     = warehouse_h2_stock.ton_kho_h2 + EXCLUDED.ton_kho_h2,
                muc_dich       = COALESCE(EXCLUDED.muc_dich, warehouse_h2_stock.muc_dich),
                nguoi_dat      = COALESCE(EXCLUDED.nguoi_dat, warehouse_h2_stock.nguoi_dat),
                nhom           = COALESCE(EXCLUDED.nhom, warehouse_h2_stock.nhom),
                thoi_gian_nhap = EXCLUDED.thoi_gian_nhap,
                last_order_id  = EXCLUDED.last_order_id,
                updated_at     = NOW();
        END IF;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_orders_sync_to_warehouse ON orders;
CREATE TRIGGER trg_orders_sync_to_warehouse
AFTER INSERT OR UPDATE ON orders
FOR EACH ROW
EXECUTE FUNCTION fn_orders_sync_to_warehouse();

-- 2.8 import_batches: Quản lý từng đợt Import Excel & thống kê phân luồng + Smart Header Tracking
CREATE TABLE IF NOT EXISTS import_batches (
    batch_id BIGSERIAL PRIMARY KEY,
    source_type VARCHAR(32) NOT NULL
        CHECK (source_type IN ('SPARE_PARTS', 'SPARE_H1', 'SPARE_H2', 'THE_KHO_TONG', 'THE_KHO_H1', 'THE_KHO_H2')),
    file_name TEXT NOT NULL,
    sheet_name TEXT NULL,
    detected_mapping_json JSONB NOT NULL DEFAULT '{}'::jsonb,
    total_rows INTEGER NOT NULL DEFAULT 0 CHECK (total_rows >= 0),
    clean_rows INTEGER NOT NULL DEFAULT 0 CHECK (clean_rows >= 0),
    auto_updated_rows INTEGER NOT NULL DEFAULT 0 CHECK (auto_updated_rows >= 0),
    duplicate_rows INTEGER NOT NULL DEFAULT 0 CHECK (duplicate_rows >= 0),
    pending_code_rows INTEGER NOT NULL DEFAULT 0 CHECK (pending_code_rows >= 0),
    status VARCHAR(24) NOT NULL DEFAULT 'PROCESSING'
        CHECK (status IN ('PROCESSING', 'PENDING_REVIEW', 'COMPLETED')),
    imported_by_user_id UUID NULL REFERENCES users(user_id) ON DELETE SET NULL,
    imported_by VARCHAR(100) NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Idempotent column & FK upgrades if import_batches already existed without Smart Header Tracking / ON DELETE SET NULL
ALTER TABLE import_batches ADD COLUMN IF NOT EXISTS sheet_name TEXT NULL;
ALTER TABLE import_batches ADD COLUMN IF NOT EXISTS detected_mapping_json JSONB NOT NULL DEFAULT '{}'::jsonb;
ALTER TABLE import_batches
    DROP CONSTRAINT IF EXISTS import_batches_source_type_check,
    ADD CONSTRAINT import_batches_source_type_check
        CHECK (source_type IN ('SPARE_PARTS', 'SPARE_H1', 'SPARE_H2', 'THE_KHO_TONG', 'THE_KHO_H1', 'THE_KHO_H2'));
ALTER TABLE import_batches
    DROP CONSTRAINT IF EXISTS import_batches_imported_by_user_id_fkey,
    ADD CONSTRAINT import_batches_imported_by_user_id_fkey
        FOREIGN KEY (imported_by_user_id) REFERENCES users(user_id) ON DELETE SET NULL;

-- 2.9 duplicate_material_queue: Hàng đợi xử lý Mã vật tư trùng (Quản lý duyệt & gộp)
-- INVARIANT: KHÔNG đặt UNIQUE trên normalized_ma_vat_tu (chỉ dùng non-unique B-Tree index)!
-- - DUPLICATE_IN_FILE: Trùng trong cùng file -> đẩy cả nhóm dòng trùng vào đây
-- - CONFLICT_WITH_DB: Trùng mã DB nhưng khác Tên VT / ĐVT / Nhà SX
CREATE TABLE IF NOT EXISTS duplicate_material_queue (
    queue_id BIGSERIAL PRIMARY KEY,
    batch_id BIGINT NOT NULL REFERENCES import_batches(batch_id) ON DELETE CASCADE,
    source_row_number INTEGER NOT NULL CHECK (source_row_number > 0),
    raw_ma_vat_tu TEXT NOT NULL,
    normalized_ma_vat_tu VARCHAR(64) NOT NULL,
    conflict_type VARCHAR(32) NOT NULL
        CHECK (conflict_type IN ('DUPLICATE_IN_FILE', 'CONFLICT_WITH_DB')),
    existing_ma_vat_tu VARCHAR(64) NULL REFERENCES materials(ma_vat_tu) ON DELETE SET NULL,
    raw_payload JSONB NOT NULL,
    resolution_status VARCHAR(24) NOT NULL DEFAULT 'PENDING'
        CHECK (resolution_status IN ('PENDING', 'RESOLVED', 'IGNORED')),
    resolution_action VARCHAR(32) NULL
        CHECK (resolution_action IN ('MERGE_SUM', 'MERGE_OVERWRITE', 'ASSIGN_NEW_CODE', 'IGNORE')),
    target_ma_vat_tu VARCHAR(64) NULL,
    resolution_note TEXT NULL,
    resolved_by_user_id UUID NULL REFERENCES users(user_id) ON DELETE SET NULL,
    resolved_by VARCHAR(100) NULL,
    resolved_at TIMESTAMPTZ NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT chk_dmq_resolved_fields CHECK (
        (resolution_status = 'PENDING' AND resolution_action IS NULL AND resolved_at IS NULL)
        OR (resolution_status <> 'PENDING' AND resolution_action IS NOT NULL)
    )
);

ALTER TABLE duplicate_material_queue
    DROP CONSTRAINT IF EXISTS duplicate_material_queue_resolved_by_user_id_fkey,
    ADD CONSTRAINT duplicate_material_queue_resolved_by_user_id_fkey
        FOREIGN KEY (resolved_by_user_id) REFERENCES users(user_id) ON DELETE SET NULL;

CREATE INDEX IF NOT EXISTS idx_dmq_batch ON duplicate_material_queue (batch_id);
CREATE INDEX IF NOT EXISTS idx_dmq_norm_code ON duplicate_material_queue (normalized_ma_vat_tu);
CREATE INDEX IF NOT EXISTS idx_dmq_status ON duplicate_material_queue (resolution_status);

-- 2.10 pending_code_materials: Vật tư chờ gán mã (Nhân viên Kho gán mã -> đẩy vào DB)
-- - PLACEHOLDER_CODE: "Mã mới", "Mã mới T10L2", ...
-- - EMPTY_CODE: Ô mã vật tư bị trống
-- - AMBIGUOUS_CODE: Mã mơ hồ ("Mã A hay Mã B")
CREATE TABLE IF NOT EXISTS pending_code_materials (
    pending_id BIGSERIAL PRIMARY KEY,
    batch_id BIGINT NOT NULL REFERENCES import_batches(batch_id) ON DELETE CASCADE,
    source_row_number INTEGER NOT NULL CHECK (source_row_number > 0),
    raw_ma_vat_tu TEXT NULL,
    issue_type VARCHAR(32) NOT NULL
        CHECK (issue_type IN ('PLACEHOLDER_CODE', 'EMPTY_CODE', 'AMBIGUOUS_CODE')),
    raw_payload JSONB NOT NULL,
    assigned_ma_vat_tu VARCHAR(64) NULL REFERENCES materials(ma_vat_tu) ON DELETE SET NULL,
    status VARCHAR(24) NOT NULL DEFAULT 'PENDING'
        CHECK (status IN ('PENDING', 'ASSIGNED_TO_DB', 'MOVED_TO_DUPLICATE', 'CANCELLED')),
    assigned_by_user_id UUID NULL REFERENCES users(user_id) ON DELETE SET NULL,
    assigned_by VARCHAR(100) NULL,
    note TEXT NULL,
    assigned_at TIMESTAMPTZ NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT chk_pcm_assigned_sync CHECK (
        (status = 'ASSIGNED_TO_DB' AND assigned_ma_vat_tu IS NOT NULL AND assigned_at IS NOT NULL)
        OR (status <> 'ASSIGNED_TO_DB')
    )
);

ALTER TABLE pending_code_materials
    DROP CONSTRAINT IF EXISTS pending_code_materials_assigned_by_user_id_fkey,
    ADD CONSTRAINT pending_code_materials_assigned_by_user_id_fkey
        FOREIGN KEY (assigned_by_user_id) REFERENCES users(user_id) ON DELETE SET NULL;

CREATE INDEX IF NOT EXISTS idx_pcm_batch ON pending_code_materials (batch_id);
CREATE INDEX IF NOT EXISTS idx_pcm_status ON pending_code_materials (status);
CREATE INDEX IF NOT EXISTS idx_pcm_issue_type ON pending_code_materials (issue_type);

-- 2.11 material_plant_profiles: Thông số vật tư dự phòng riêng từng nhà máy H1 / H2
-- Lưu độc lập Min/Max, SL thực tế trên chuyền, Sử dụng 2025/2026, Mức độ ưu tiên (1-2-3),
-- Xưởng sử dụng, Bộ phận yêu cầu, Người yêu cầu, Mục đích (BD/SC/DP/CT/TH) để xuất Mẫu đơn hàng H1 / H2
CREATE TABLE IF NOT EXISTS material_plant_profiles (
    ma_vat_tu VARCHAR(64) NOT NULL REFERENCES materials(ma_vat_tu) ON DELETE CASCADE,
    plant_code VARCHAR(10) NOT NULL CHECK (plant_code IN ('H1', 'H2')),
    min_qty NUMERIC(18,4) NOT NULL DEFAULT 0 CHECK (min_qty >= 0),
    max_qty NUMERIC(18,4) NOT NULL DEFAULT 0 CHECK (max_qty >= min_qty),
    sl_thuc_te_chuyen NUMERIC(18,4) NOT NULL DEFAULT 0 CHECK (sl_thuc_te_chuyen >= 0),
    su_dung_2025 NUMERIC(18,4) NOT NULL DEFAULT 0 CHECK (su_dung_2025 >= 0),
    su_dung_2026 NUMERIC(18,4) NOT NULL DEFAULT 0 CHECK (su_dung_2026 >= 0),
    muc_do_uu_tien SMALLINT NOT NULL DEFAULT 2 CHECK (muc_do_uu_tien IN (1, 2, 3)),
    xuong_su_dung VARCHAR(120) NULL,
    bo_phan_yeu_cau VARCHAR(100) NULL,
    nguoi_yeu_cau VARCHAR(100) NULL,
    muc_dich_su_dung TEXT NULL,
    purpose_category VARCHAR(10) NULL
        CHECK (purpose_category IS NULL OR purpose_category IN ('BD', 'SC', 'DP', 'CT', 'TH')),
    ghi_chu TEXT NULL,
    updated_by_user_id UUID NULL REFERENCES users(user_id) ON DELETE SET NULL,
    updated_by VARCHAR(100) NULL,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (ma_vat_tu, plant_code)
);

CREATE INDEX IF NOT EXISTS idx_mpp_plant_min ON material_plant_profiles (plant_code, min_qty);
CREATE INDEX IF NOT EXISTS idx_mpp_plant_priority ON material_plant_profiles (plant_code, muc_do_uu_tien);

-- -----------------------------------------------------------------------------
-- 2.11 Performance Indexes for 10,000–20,000+ Materials & Queue Pagination
-- -----------------------------------------------------------------------------
CREATE INDEX IF NOT EXISTS idx_materials_stt ON materials (stt NULLS LAST, ma_vat_tu);
CREATE INDEX IF NOT EXISTS idx_materials_lower_code ON materials (LOWER(ma_vat_tu));
CREATE INDEX IF NOT EXISTS idx_materials_lower_name ON materials (LOWER(ten_vat_tu));
CREATE INDEX IF NOT EXISTS idx_mwu_ma_vat_tu_covering
    ON material_workshop_usage (ma_vat_tu, workshop_code)
    INCLUDE (thiet_bi_su_dung_qty, sl_thuc_te_qty);
CREATE INDEX IF NOT EXISTS idx_wh1_ton_kho ON warehouse_h1_stock (ton_kho_h1);
CREATE INDEX IF NOT EXISTS idx_wh2_ton_kho ON warehouse_h2_stock (ton_kho_h2);
CREATE INDEX IF NOT EXISTS idx_mm_min_qty ON material_min_max (min_qty);
CREATE INDEX IF NOT EXISTS idx_orders_open_created ON orders (tinh_trang_xu_ly, created_at DESC);
CREATE INDEX IF NOT EXISTS idx_import_batches_created ON import_batches (created_at DESC);
CREATE INDEX IF NOT EXISTS idx_dmq_batch_status_norm
    ON duplicate_material_queue (resolution_status, normalized_ma_vat_tu, batch_id);
CREATE INDEX IF NOT EXISTS idx_pcm_batch_status_issue
    ON pending_code_materials (status, issue_type, batch_id);

-- Optional trigram GIN indexes when pg_trgm extension is available
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_extension WHERE extname = 'pg_trgm') THEN
        CREATE INDEX IF NOT EXISTS idx_materials_code_trgm
            ON materials USING gin (ma_vat_tu gin_trgm_ops);
        CREATE INDEX IF NOT EXISTS idx_materials_name_trgm
            ON materials USING gin (ten_vat_tu gin_trgm_ops);
        CREATE INDEX IF NOT EXISTS idx_materials_spec_trgm
            ON materials USING gin (dac_diem_ky_thuat gin_trgm_ops);
        CREATE INDEX IF NOT EXISTS idx_wh1_vi_tri_trgm
            ON warehouse_h1_stock USING gin (vi_tri gin_trgm_ops);
        CREATE INDEX IF NOT EXISTS idx_wh1_muc_dich_trgm
            ON warehouse_h1_stock USING gin (muc_dich gin_trgm_ops);
        CREATE INDEX IF NOT EXISTS idx_wh2_vi_tri_trgm
            ON warehouse_h2_stock USING gin (vi_tri gin_trgm_ops);
        CREATE INDEX IF NOT EXISTS idx_wh2_muc_dich_trgm
            ON warehouse_h2_stock USING gin (muc_dich gin_trgm_ops);
    END IF;
EXCEPTION WHEN OTHERS THEN
    NULL;
END $$;

-- Idempotent restore: tách độc lập ASS & QC (chuyển mọi bản ghi tạm ASS_QC về ASS rồi dọn mã gộp ASS_QC)
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM material_workshop_usage WHERE workshop_code = 'ASS_QC') THEN
        INSERT INTO material_workshop_usage (ma_vat_tu, workshop_code, thiet_bi_su_dung_qty, sl_thuc_te_qty, updated_at)
        SELECT
            ma_vat_tu,
            'ASS',
            thiet_bi_su_dung_qty,
            sl_thuc_te_qty,
            NOW()
        FROM material_workshop_usage
        WHERE workshop_code = 'ASS_QC'
        ON CONFLICT (ma_vat_tu, workshop_code) DO UPDATE SET
            thiet_bi_su_dung_qty = GREATEST(material_workshop_usage.thiet_bi_su_dung_qty, EXCLUDED.thiet_bi_su_dung_qty),
            sl_thuc_te_qty = LEAST(
                GREATEST(material_workshop_usage.thiet_bi_su_dung_qty, EXCLUDED.thiet_bi_su_dung_qty),
                GREATEST(material_workshop_usage.sl_thuc_te_qty, EXCLUDED.sl_thuc_te_qty)
            ),
            updated_at = NOW();

        DELETE FROM material_workshop_usage WHERE workshop_code = 'ASS_QC';
    END IF;

    DELETE FROM workshops WHERE workshop_code = 'ASS_QC';
END $$;

-- -----------------------------------------------------------------------------
-- 3. View 1: v_spare_parts_overview (Pivot 5 xưởng [BS, PS, ASS, QC, ME] + Tổng tồn + Min/Max + Gợi ý đặt)
-- -----------------------------------------------------------------------------
DROP VIEW IF EXISTS v_spare_parts_overview;
CREATE OR REPLACE VIEW v_spare_parts_overview AS
WITH usage_agg AS (
    SELECT
        mwu.ma_vat_tu,
        COALESCE(SUM(mwu.thiet_bi_su_dung_qty) FILTER (WHERE mwu.workshop_code = 'BS'),  0::numeric(18,4))::numeric(18,4) AS thiet_bi_bs,
        COALESCE(SUM(mwu.thiet_bi_su_dung_qty) FILTER (WHERE mwu.workshop_code = 'PS'),  0::numeric(18,4))::numeric(18,4) AS thiet_bi_ps,
        COALESCE(SUM(mwu.thiet_bi_su_dung_qty) FILTER (WHERE mwu.workshop_code = 'ASS'), 0::numeric(18,4))::numeric(18,4) AS thiet_bi_ass,
        COALESCE(SUM(mwu.thiet_bi_su_dung_qty) FILTER (WHERE mwu.workshop_code = 'QC'),  0::numeric(18,4))::numeric(18,4) AS thiet_bi_qc,
        COALESCE(SUM(mwu.thiet_bi_su_dung_qty) FILTER (WHERE mwu.workshop_code = 'ME'),  0::numeric(18,4))::numeric(18,4) AS thiet_bi_me,
        COUNT(*) FILTER (WHERE mwu.thiet_bi_su_dung_qty > 0)::integer                                                     AS so_xuong_su_dung,
        STRING_AGG(mwu.workshop_code, ', ' ORDER BY w.sort_order, mwu.workshop_code)
            FILTER (WHERE mwu.thiet_bi_su_dung_qty > 0)                                                                   AS danh_sach_xuong,
        COALESCE(SUM(mwu.sl_thuc_te_qty) FILTER (WHERE mwu.workshop_code = 'BS'),  0::numeric(18,4))::numeric(18,4)       AS thuc_te_bs,
        COALESCE(SUM(mwu.sl_thuc_te_qty) FILTER (WHERE mwu.workshop_code = 'PS'),  0::numeric(18,4))::numeric(18,4)       AS thuc_te_ps,
        COALESCE(SUM(mwu.sl_thuc_te_qty) FILTER (WHERE mwu.workshop_code = 'ASS'), 0::numeric(18,4))::numeric(18,4)       AS thuc_te_ass,
        COALESCE(SUM(mwu.sl_thuc_te_qty) FILTER (WHERE mwu.workshop_code = 'QC'),  0::numeric(18,4))::numeric(18,4)       AS thuc_te_qc,
        COALESCE(SUM(mwu.sl_thuc_te_qty) FILTER (WHERE mwu.workshop_code = 'ME'),  0::numeric(18,4))::numeric(18,4)       AS thuc_te_me,
        COALESCE(SUM(mwu.sl_thuc_te_qty), 0::numeric(18,4))::numeric(18,4)                                                AS tong_sl_thuc_te
    FROM material_workshop_usage mwu
    LEFT JOIN workshops w ON w.workshop_code = mwu.workshop_code
    GROUP BY mwu.ma_vat_tu
)
SELECT
    m.stt,
    m.ma_vat_tu,
    m.ten_vat_tu,
    m.dac_diem_ky_thuat,
    m.nha_san_xuat,
    m.tong_thiet_bi_su_dung,
    m.don_vi,
    COALESCE(u.thiet_bi_bs,     0::numeric(18,4)) AS thiet_bi_bs,
    COALESCE(u.thiet_bi_ps,     0::numeric(18,4)) AS thiet_bi_ps,
    COALESCE(u.thiet_bi_ass,    0::numeric(18,4)) AS thiet_bi_ass,
    COALESCE(u.thiet_bi_qc,     0::numeric(18,4)) AS thiet_bi_qc,
    COALESCE(u.thiet_bi_me,     0::numeric(18,4)) AS thiet_bi_me,
    COALESCE(u.so_xuong_su_dung, 0)               AS so_xuong_su_dung,
    u.danh_sach_xuong,
    COALESCE(u.thuc_te_bs,      0::numeric(18,4)) AS thuc_te_bs,
    COALESCE(u.thuc_te_ps,      0::numeric(18,4)) AS thuc_te_ps,
    COALESCE(u.thuc_te_ass,     0::numeric(18,4)) AS thuc_te_ass,
    COALESCE(u.thuc_te_qc,      0::numeric(18,4)) AS thuc_te_qc,
    COALESCE(u.thuc_te_me,      0::numeric(18,4)) AS thuc_te_me,
    COALESCE(u.tong_sl_thuc_te, 0::numeric(18,4)) AS tong_sl_thuc_te,
    COALESCE(mm.min_qty, 0::numeric(18,4))        AS min_qty,
    COALESCE(mm.max_qty, 0::numeric(18,4))        AS max_qty,
    COALESCE(h1.ton_kho_h1, 0::numeric(18,4))     AS ton_kho_h1,
    COALESCE(h2.ton_kho_h2, 0::numeric(18,4))     AS ton_kho_h2,
    (COALESCE(h1.ton_kho_h1, 0::numeric(18,4)) + COALESCE(h2.ton_kho_h2, 0::numeric(18,4)))::numeric(18,4) AS tong_ton_kho,
    ((COALESCE(h1.ton_kho_h1, 0::numeric(18,4)) + COALESCE(h2.ton_kho_h2, 0::numeric(18,4))) - COALESCE(mm.min_qty, 0::numeric(18,4)))::numeric(18,4) AS chenh_lech_min,
    ((COALESCE(h1.ton_kho_h1, 0::numeric(18,4)) + COALESCE(h2.ton_kho_h2, 0::numeric(18,4))) < COALESCE(mm.min_qty, 0::numeric(18,4))) AS is_below_min,
    GREATEST(
        0::numeric(18,4),
        COALESCE(mm.min_qty, 0::numeric(18,4)) - (COALESCE(h1.ton_kho_h1, 0::numeric(18,4)) + COALESCE(h2.ton_kho_h2, 0::numeric(18,4)))
    )::numeric(18,4) AS suggested_order_qty
FROM materials m
LEFT JOIN usage_agg u           ON u.ma_vat_tu = m.ma_vat_tu
LEFT JOIN material_min_max mm   ON mm.ma_vat_tu = m.ma_vat_tu
LEFT JOIN warehouse_h1_stock h1 ON h1.ma_vat_tu = m.ma_vat_tu
LEFT JOIN warehouse_h2_stock h2 ON h2.ma_vat_tu = m.ma_vat_tu;

-- -----------------------------------------------------------------------------
-- 4. View 2: v_the_kho_tong (Tái tạo sheet "Tồn kho tháng 11" gồm NỘI DUNG H1 & H2)
-- -----------------------------------------------------------------------------
CREATE OR REPLACE VIEW v_the_kho_tong AS
SELECT
    m.stt,
    m.ma_vat_tu,
    m.ten_vat_tu,
    m.don_vi,
    COALESCE(h1.ton_kho_h1, 0::numeric(18,4))::numeric(18,4) AS ton_kho_h1,
    COALESCE(h2.ton_kho_h2, 0::numeric(18,4))::numeric(18,4) AS ton_kho_h2,
    -- NỘI DUNG H1 (Cột T - Y)
    h1.vi_tri         AS h1_vi_tri,
    h1.muc_dich       AS h1_muc_dich,
    h1.nguoi_dat      AS h1_nguoi_dat,
    h1.nhom           AS h1_nhom,
    h1.phan_loai      AS h1_phan_loai,
    h1.thoi_gian_nhap AS h1_thoi_gian_nhap,
    -- NỘI DUNG H2 (Cột Z - AF)
    h2.vi_tri         AS h2_vi_tri,
    h2.muc_dich       AS h2_muc_dich,
    h2.nguoi_dat      AS h2_nguoi_dat,
    h2.nhom           AS h2_nhom,
    h2.md             AS h2_md,
    h2.phan_loai      AS h2_phan_loai,
    h2.thoi_gian_nhap AS h2_thoi_gian_nhap,
    -- Thông số kỹ thuật (quy chuẩn từ Đặc điểm kỹ thuật)
    m.dac_diem_ky_thuat
FROM materials m
LEFT JOIN warehouse_h1_stock h1 ON h1.ma_vat_tu = m.ma_vat_tu
LEFT JOIN warehouse_h2_stock h2 ON h2.ma_vat_tu = m.ma_vat_tu;

-- -----------------------------------------------------------------------------
-- 5. View 3: v_purchase_order_below_min (Xét thiếu riêng H1 & H2 theo công thức:
--    (Tồn kho plant + Đang mua plant) < Min plant; xếp theo Mức độ ưu tiên 1-2-3)
-- -----------------------------------------------------------------------------
CREATE OR REPLACE VIEW v_purchase_order_below_min AS
WITH open_orders_by_plant AS (
    SELECT
        o.ma_vat_tu,
        o.kho_yeu_cau AS plant_code,
        COALESCE(SUM(o.sl_can_dat), 0::numeric(18,4))::numeric(18,4) AS dang_mua_qty
    FROM orders o
    WHERE o.tinh_trang_xu_ly NOT IN ('DA_NHAN_HANG', 'HUY')
    GROUP BY o.ma_vat_tu, o.kho_yeu_cau
),
usage_fallback AS (
    SELECT
        mwu.ma_vat_tu,
        COALESCE(SUM(mwu.sl_thuc_te_qty), 0::numeric(18,4))::numeric(18,4) AS total_actual_qty,
        STRING_AGG(mwu.workshop_code, ', ' ORDER BY w.sort_order, mwu.workshop_code)
            FILTER (WHERE mwu.thiet_bi_su_dung_qty > 0 OR mwu.sl_thuc_te_qty > 0) AS workshops_label
    FROM material_workshop_usage mwu
    LEFT JOIN workshops w ON w.workshop_code = mwu.workshop_code
    GROUP BY mwu.ma_vat_tu
)
SELECT
    p.plant_code,
    m.stt,
    m.ma_vat_tu,
    m.ten_vat_tu,
    m.dac_diem_ky_thuat,
    m.don_vi,
    CASE
        WHEN p.sl_thuc_te_chuyen > 0 THEN p.sl_thuc_te_chuyen
        ELSE COALESCE(uf.total_actual_qty, 0::numeric(18,4))
    END::numeric(18,4) AS sl_thuc_te_chuyen,
    p.su_dung_2025,
    p.su_dung_2026,
    COALESCE(oo.dang_mua_qty, 0::numeric(18,4))::numeric(18,4) AS dang_mua_qty,
    COALESCE(h1.ton_kho_h1, 0::numeric(18,4))::numeric(18,4) AS ton_kho_h1,
    COALESCE(h2.ton_kho_h2, 0::numeric(18,4))::numeric(18,4) AS ton_kho_h2,
    p.min_qty,
    p.max_qty,
    GREATEST(
        0::numeric(18,4),
        p.min_qty - (
            CASE WHEN p.plant_code = 'H1'
                 THEN COALESCE(h1.ton_kho_h1, 0::numeric(18,4))
                 ELSE COALESCE(h2.ton_kho_h2, 0::numeric(18,4))
            END + COALESCE(oo.dang_mua_qty, 0::numeric(18,4))
        )
    )::numeric(18,4) AS sl_can_dat,
    p.muc_do_uu_tien,
    COALESCE(NULLIF(p.nguoi_yeu_cau, ''), CASE WHEN p.plant_code = 'H1' THEN h1.nguoi_dat ELSE h2.nguoi_dat END) AS nguoi_yeu_cau,
    COALESCE(NULLIF(p.bo_phan_yeu_cau, ''), CASE WHEN p.plant_code = 'H1' THEN h1.nhom ELSE h2.nhom END) AS bo_phan_yeu_cau,
    COALESCE(NULLIF(p.xuong_su_dung, ''), uf.workshops_label) AS xuong_su_dung,
    COALESCE(NULLIF(p.muc_dich_su_dung, ''), CASE WHEN p.plant_code = 'H1' THEN h1.muc_dich ELSE h2.muc_dich END) AS muc_dich_su_dung,
    p.purpose_category,
    p.ghi_chu
FROM material_plant_profiles p
JOIN materials m ON m.ma_vat_tu = p.ma_vat_tu
LEFT JOIN warehouse_h1_stock h1 ON h1.ma_vat_tu = m.ma_vat_tu
LEFT JOIN warehouse_h2_stock h2 ON h2.ma_vat_tu = m.ma_vat_tu
LEFT JOIN open_orders_by_plant oo ON oo.ma_vat_tu = m.ma_vat_tu AND oo.plant_code = p.plant_code
LEFT JOIN usage_fallback uf ON uf.ma_vat_tu = m.ma_vat_tu
WHERE p.min_qty > 0
  AND (
      (CASE WHEN p.plant_code = 'H1'
            THEN COALESCE(h1.ton_kho_h1, 0::numeric(18,4))
            ELSE COALESCE(h2.ton_kho_h2, 0::numeric(18,4))
       END + COALESCE(oo.dang_mua_qty, 0::numeric(18,4))) < p.min_qty
  );

-- -----------------------------------------------------------------------------
-- 6. Bảng staff_daily_tasks: Theo dõi & kiểm soát công việc hàng ngày của nhân sự kho
--    (Nhân sự lưu là tự động khóa chốt; chỉ Quản trị viên mới được phép mở khóa/chỉnh sửa)
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS staff_daily_tasks (
    task_id            BIGSERIAL PRIMARY KEY,
    work_date          DATE NOT NULL DEFAULT CURRENT_DATE,
    assigned_user_id   UUID NOT NULL REFERENCES users(user_id) ON DELETE CASCADE,
    title              TEXT NOT NULL,
    description        TEXT,
    warehouse_scope    VARCHAR(10) NOT NULL DEFAULT 'ALL',
    workshop_code      VARCHAR(20),
    deadline           TIMESTAMPTZ,
    status             VARCHAR(24) NOT NULL DEFAULT 'IN_PROGRESS',
    result_note        TEXT,
    completed_at       TIMESTAMPTZ,
    is_locked          BOOLEAN NOT NULL DEFAULT TRUE,
    created_by_user_id UUID NOT NULL REFERENCES users(user_id) ON DELETE CASCADE,
    updated_by_user_id UUID REFERENCES users(user_id) ON DELETE SET NULL,
    created_at         TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at         TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (warehouse_scope IN ('ALL', 'H1', 'H2')),
    CHECK (status IN ('IN_PROGRESS', 'COMPLETED'))
);

CREATE INDEX IF NOT EXISTS idx_sdt_user_date ON staff_daily_tasks (assigned_user_id, work_date DESC);
CREATE INDEX IF NOT EXISTS idx_sdt_date_status ON staff_daily_tasks (work_date DESC, status);

-- -----------------------------------------------------------------------------
-- 7. Bổ sung thông số riêng từng nhà máy H1/H2 (Mục 8), Xưởng ES, và Hàng đợi Bổ sung Min/Max (Mục 10)
-- -----------------------------------------------------------------------------
ALTER TABLE material_plant_profiles ADD COLUMN IF NOT EXISTS ten_vat_tu_rieng TEXT NULL;
ALTER TABLE material_plant_profiles ADD COLUMN IF NOT EXISTS dac_diem_ky_thuat_rieng TEXT NULL;

INSERT INTO workshops (workshop_code, workshop_name, sort_order, is_active)
VALUES ('ES', 'Xưởng ES / Cơ điện', 6, TRUE)
ON CONFLICT (workshop_code) DO NOTHING;

CREATE TABLE IF NOT EXISTS pending_minmax_materials (
    minmax_id            BIGSERIAL PRIMARY KEY,
    batch_id             BIGINT NULL REFERENCES import_batches(batch_id) ON DELETE SET NULL,
    source_row_number    INTEGER NULL,
    plant_code           VARCHAR(10) NOT NULL DEFAULT 'H1' CHECK (plant_code IN ('H1', 'H2', 'BOTH')),
    ma_vat_tu            VARCHAR(64) NOT NULL,
    ten_vat_tu           TEXT NOT NULL,
    dac_diem_ky_thuat    TEXT NULL,
    don_vi               VARCHAR(32) NOT NULL DEFAULT 'Chiếc',
    nha_san_xuat         TEXT NULL,
    ton_kho_h1           NUMERIC(18,4) NOT NULL DEFAULT 0,
    ton_kho_h2           NUMERIC(18,4) NOT NULL DEFAULT 0,
    existing_min_qty     NUMERIC(18,4) NULL,
    existing_max_qty     NUMERIC(18,4) NULL,
    xuong_su_dung        VARCHAR(120) NULL,
    raw_payload          JSONB NOT NULL DEFAULT '{}'::jsonb,
    status               VARCHAR(24) NOT NULL DEFAULT 'PENDING' CHECK (status IN ('PENDING', 'RESOLVED', 'CANCELLED')),
    resolved_min_qty     NUMERIC(18,4) NULL,
    resolved_max_qty     NUMERIC(18,4) NULL,
    resolved_by_user_id  UUID NULL REFERENCES users(user_id) ON DELETE SET NULL,
    resolved_by          VARCHAR(100) NULL,
    note                 TEXT NULL,
    resolved_at          TIMESTAMPTZ NULL,
    created_at           TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_pmm_code_plant_pending
    ON pending_minmax_materials (UPPER(ma_vat_tu), plant_code)
    WHERE status = 'PENDING';
CREATE INDEX IF NOT EXISTS idx_pmm_status_plant
    ON pending_minmax_materials (status, plant_code, created_at DESC);
CREATE INDEX IF NOT EXISTS idx_pmm_code
    ON pending_minmax_materials (UPPER(ma_vat_tu));

COMMIT;
