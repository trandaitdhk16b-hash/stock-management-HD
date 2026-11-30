-- =============================================================================
-- WMS Phase 1 V2.2 - Seed Demo Data for 07_DATABASE_UD (Updated 2026-11-27)
-- Run AFTER 001_init_07db_core.sql. 100% Idempotent.
-- =============================================================================

BEGIN;

-- 1. Plants
INSERT INTO plants (plant_code, plant_name)
VALUES
    ('HTMV1', 'Nhà máy Hyundai Thành Công 1 (Kho H1)'),
    ('HTMV2', 'Nhà máy Hyundai Thành Công 2 (Kho H2)')
ON CONFLICT (plant_code) DO UPDATE SET
    plant_name = EXCLUDED.plant_name,
    updated_at = NOW();

-- 2. Demo Users (6 users matching 07_DATABASE_UD RBAC matrix - Verified BCrypt $2a$11$ hashes)
-- Passwords:
--   admin_demo    -> Admin@Demo123
--   manager_h1    -> Manager@Demo123
--   manager_h2    -> Manager@Demo123
--   staff_h1      -> Staff@Demo123
--   staff_h2      -> Staff@Demo123
--   engineer_demo -> Engineer@Demo123
INSERT INTO users (user_id, username, password_hash, full_name, role, home_plant_code, permissions_json, is_active)
VALUES
    ('11111111-1111-1111-1111-111111111001', 'admin_demo', '$2a$11$.XB7wX7/UuUp7qe2kCs.k.BSETGDvMYi3ijy.QD38jUG0gVMqJ9bK', 'Quản trị Hệ thống Demo', 'ADMIN', 'ALL',
     '["VIEW_OVERVIEW","MANAGE_MATERIALS","EDIT_WAREHOUSE_H1","EDIT_WAREHOUSE_H2","MANAGE_ORDERS","RESOLVE_DUPLICATES","ASSIGN_PENDING_CODES","MANAGE_ADMIN"]'::jsonb, TRUE),
    ('11111111-1111-1111-1111-111111111002', 'manager_h1', '$2a$11$fIRtTmk.I3.rY5Fm9S6Kkuu7eoaYg80h4QbfgzhdVNNmj1SJLh7CS', 'Trưởng kho HTMV1 Demo', 'MANAGER', 'HTMV1',
     '["VIEW_OVERVIEW","MANAGE_MATERIALS","EDIT_WAREHOUSE_H1","MANAGE_ORDERS","RESOLVE_DUPLICATES","ASSIGN_PENDING_CODES"]'::jsonb, TRUE),
    ('11111111-1111-1111-1111-111111111003', 'manager_h2', '$2a$11$fIRtTmk.I3.rY5Fm9S6Kkuu7eoaYg80h4QbfgzhdVNNmj1SJLh7CS', 'Trưởng kho HTMV2 Demo', 'MANAGER', 'HTMV2',
     '["VIEW_OVERVIEW","MANAGE_MATERIALS","EDIT_WAREHOUSE_H2","MANAGE_ORDERS","RESOLVE_DUPLICATES","ASSIGN_PENDING_CODES"]'::jsonb, TRUE),
    ('11111111-1111-1111-1111-111111111004', 'staff_h2', '$2a$11$bQOUeXVgkpD//j5ayAl/k.G7XZPSk4Xd2b8l8cTRNMBAfAo/ilcJO', 'Nhân viên kho HTMV2 Demo', 'STAFF', 'HTMV2',
     '["VIEW_OVERVIEW","EDIT_WAREHOUSE_H2","CREATE_ORDER","ASSIGN_PENDING_CODES"]'::jsonb, TRUE),
    ('11111111-1111-1111-1111-111111111005', 'engineer_demo', '$2a$11$3jpqDQV6tRTzQthWxtnFk.V9Ep9vAUO0c7nFjSatBmE6TSmrzrC62', 'Kỹ sư Thiết bị Demo', 'ENGINEER', 'ALL',
     '["VIEW_OVERVIEW","CREATE_ENGINEER_ORDER","VIEW_ORDERS"]'::jsonb, TRUE),
    ('11111111-1111-1111-1111-111111111006', 'staff_h1', '$2a$11$bQOUeXVgkpD//j5ayAl/k.G7XZPSk4Xd2b8l8cTRNMBAfAo/ilcJO', 'Nhân viên Kho H1 Demo', 'STAFF', 'HTMV1',
     '["VIEW_OVERVIEW","EDIT_WAREHOUSE_H1","CREATE_ORDER","ASSIGN_PENDING_CODES"]'::jsonb, TRUE)
ON CONFLICT (username) DO UPDATE SET
    password_hash = EXCLUDED.password_hash,
    full_name = EXCLUDED.full_name,
    role = EXCLUDED.role,
    home_plant_code = EXCLUDED.home_plant_code,
    permissions_json = EXCLUDED.permissions_json,
    is_active = TRUE;

-- 3. Demo Devices (DEC-12 - includes DEMO-DEV-PENDING-01, PC-ENGINEER-DEMO & PC-STAFF-H1-DEMO)
INSERT INTO devices (device_id, device_fingerprint, device_name, plant_code, assigned_user_id, approval_status, approved_by, approved_at)
VALUES
    ('22222222-2222-2222-2222-222222222001', 'DEMO-DEV-ADMIN-01',    'PC-ADMIN-CENTRAL',     'HTMV2', '11111111-1111-1111-1111-111111111001', 'APPROVED', '11111111-1111-1111-1111-111111111001', NOW()),
    ('22222222-2222-2222-2222-222222222002', 'DEMO-DEV-H1-01',       'PC-KHO-H1-DEMO',       'HTMV1', '11111111-1111-1111-1111-111111111002', 'APPROVED', '11111111-1111-1111-1111-111111111001', NOW()),
    ('22222222-2222-2222-2222-222222222003', 'DEMO-DEV-H2-01',       'PC-KHO-H2-DEMO',       'HTMV2', '11111111-1111-1111-1111-111111111003', 'APPROVED', '11111111-1111-1111-1111-111111111001', NOW()),
    ('22222222-2222-2222-2222-222222222004', 'DEMO-DEV-STAFF-01',    'PC-STAFF-H2-DEMO',     'HTMV2', '11111111-1111-1111-1111-111111111004', 'APPROVED', '11111111-1111-1111-1111-111111111001', NOW()),
    ('22222222-2222-2222-2222-222222222005', 'DEMO-DEV-PENDING-01',  'LAPTOP-MOI-CHO-DUYET', 'HTMV2', NULL,                                   'PENDING',  NULL, NULL),
    ('22222222-2222-2222-2222-222222222006', 'DEMO-DEV-ENG-01',      'PC-ENGINEER-DEMO',     'HTMV2', '11111111-1111-1111-1111-111111111005', 'APPROVED', '11111111-1111-1111-1111-111111111001', NOW()),
    ('22222222-2222-2222-2222-222222222007', 'DEMO-DEV-H1-STAFF-01', 'PC-STAFF-H1-DEMO',     'HTMV1', '11111111-1111-1111-1111-111111111006', 'APPROVED', '11111111-1111-1111-1111-111111111001', NOW())
ON CONFLICT (device_fingerprint) DO NOTHING;

-- 4. Workshops (5 xưởng chuẩn: BS, PS, ASS, QC, ME — độc lập)
INSERT INTO workshops (workshop_code, workshop_name, sort_order, is_active)
VALUES
    ('BS',  'Body Shop',        1, TRUE),
    ('PS',  'Paint Shop',       2, TRUE),
    ('ASS', 'Assembly',         3, TRUE),
    ('QC',  'Quality Control',         4, TRUE),
    ('ME',  'Maintenance / ME',        5, TRUE),
    ('ES',  'Energy / Utilities (ES)', 6, TRUE)
ON CONFLICT (workshop_code) DO UPDATE SET
    workshop_name = EXCLUDED.workshop_name,
    sort_order = EXCLUDED.sort_order,
    is_active = EXCLUDED.is_active;

-- 5. Materials (20 vật tư sạch thực tế, gồm số thập phân NUMERIC(18,4) và 8 vật tư đang dưới Min)
INSERT INTO materials (ma_vat_tu, stt, ten_vat_tu, dac_diem_ky_thuat, nha_san_xuat, don_vi, tong_thiet_bi_su_dung)
VALUES
    ('01-01-2634',  1,  'Rơ le trung gian 24VDC 8 chân',        'MY2N-GS 24DC có đèn báo',           'Omron',         'Chiếc', 'Tủ điều khiển Robot hàn & Băng tải chính'),
    ('01-01-3252',  2,  'Contactor 3 pha 32A',                  'LC1D32M7 cuộn hút 220VAC',          'Schneider',     'Chiếc', 'Tủ động lực Lò sấy sơn & Hệ thống cấp khí'),
    ('01-18-1520',  3,  'Xilanh khí nén Ø40 hành trình 100',    'CDQ2B40-100DZ tác động kép',        'SMC',           'Chiếc', 'Jig kẹp thân vỏ & Bàn nâng lắp ráp'),
    ('03-11-0092',  4,  'Băng tải PVC xanh dày 3mm',            'Rộng 600mm chịu mài mòn',           'Habasit',       'Mét',   'Băng tải chuyển linh kiện Trim-Chassis'),
    ('05-03-127',   5,  'Cảm biến tiệm cận M12',                'E2E-X5ME1 PNP NO 24VDC',            'Omron',         'Chiếc', 'Cụm định vị Jig hàn Body & Trạm kiểm tra'),
    ('02-08-134',   6,  'Van tiết lưu khí nén 8mm',             'AS2201F-02-08SA ren 1/4" ống Ø8',   'SMC',           'Chiếc', 'Hệ thống kẹp khí nén toàn xưởng'),
    ('05-18-830-2Z',7,  'Vòng bi cầu 6008-2Z',                  '40x68x15 nắp sắt chắn bụi',         'SKF',           'Chiếc', 'Con lăn dẫn hướng băng tải sơn & lắp ráp'),
    ('01-01-2054',  8,  'Aptomat MCCB 3P 100A',                 'NF100-CV 3P 100A 25kA',             'Mitsubishi',    'Chiếc', 'Tủ phân phối điện nhánh xưởng'),
    ('05-17-273',   9,  'Dây curoa răng B-52',                  'B-52 cao su chịu dầu chịu nhiệt',   'Bando',         'Sợi',   'Quạt hút buồng sơn & Bơm tuần hoàn'),
    ('05-18-2654',  10, 'Đầu phun hàn MIG 1.2mm',               'M6x45 hợp kim đồng CrZr',           'Panasonic',     'Chiếc', 'Súng hàn Robot dây chuyền Body Shop'),
    ('03-11-0115',  11, 'Bulong lục giác chìm M8x30',           'Thép cường độ cao 12.9 đen',        'YFS',           'Hộp',   'Đồ gá Jig & Cơ cấu kẹp cơ khí'),
    ('04-18-609',   12, 'Phớt chặn dầu trục chính',             '35x52x8 vật liệu NBR chịu dầu',     'NOK',           'Chiếc', 'Hộp giảm tốc băng tải & Trục bơm'),
    ('01-08-126',   13, 'Ống ghen co nhiệt Ø50',                'PVC cách điện 600V màu đen',        'Woer',          'Mét',   'Tủ điện tổng & Bó cáp động lực'),
    ('05-18-4301',  14, 'Van điện từ thủy lực DSG-01',          'DSG-01-3C4-D24-N1-50 24VDC',        'Yuken',         'Chiếc', 'Trạm nguồn thủy lực máy ép & bàn nâng'),
    ('01-18-4255',  15, 'Khớp nối mềm trục bơm',                'Size L095 kèm đệm hoa mai NBR',     'Lovejoy',       'Chiếc', 'Bơm cấp nước làm mát & Trạm khí nén'),
    ('02-05-0881',  16, 'Lọc dầu hồi thủy lực',                 'Độ tinh lọc 10 micron áp suất cao', 'Hydac',         'Chiếc', 'Trạm nguồn thủy lực xưởng Body & ME'),
    ('02-05-0999',  17, 'Van an toàn áp suất 210 bar',          'Lắp ren 3/8" điều chỉnh tay',       'Bosch Rexroth', 'Chiếc', 'Trạm ép thủy lực & Kiểm định áp suất'),
    ('04-09-0412',  18, 'Động cơ giảm tốc 0.75kW',              '380V 3 pha tỉ số truyền 1:30',      'Sumitomo',      'Chiếc', 'Băng tải chuyền Final & Kiểm tra đèn'),
    ('04-09-0413',  19, 'Quạt làm mát tủ điện 220VAC',          '200x200x60mm khung nhôm vòng bi',   'Sunon',         'Chiếc', 'Tủ biến tần toàn nhà máy'),
    ('05-18-430.1', 20, 'Đầu bịt làm kín thủy lực',             'Ren M18x1.5 thép mạ kẽm kèm O-ring','Parker',        'Chiếc', 'Đường ống thủy lực áp cao ME & BS')
ON CONFLICT (ma_vat_tu) DO UPDATE SET
    stt = EXCLUDED.stt,
    ten_vat_tu = EXCLUDED.ten_vat_tu,
    dac_diem_ky_thuat = EXCLUDED.dac_diem_ky_thuat,
    nha_san_xuat = EXCLUDED.nha_san_xuat,
    don_vi = EXCLUDED.don_vi,
    tong_thiet_bi_su_dung = EXCLUDED.tong_thiet_bi_su_dung,
    updated_at = NOW();

-- 6. Material Workshop Usage (Đảm bảo sl_thuc_te_qty <= thiet_bi_su_dung_qty trên mọi xưởng)
INSERT INTO material_workshop_usage (ma_vat_tu, workshop_code, thiet_bi_su_dung_qty, sl_thuc_te_qty)
VALUES
    ('01-01-2634',  'BS',  12.0000, 10.0000),
    ('01-01-2634',  'PS',  8.0000,  6.0000),
    ('01-01-2634',  'ASS', 10.0000, 8.0000),
    ('01-01-2634',  'ME',  6.0000,  4.0000),

    ('01-01-3252',  'PS',  6.0000,  5.0000),
    ('01-01-3252',  'ME',  4.0000,  3.0000),

    ('01-18-1520',  'BS',  8.0000,  7.0000),
    ('01-18-1520',  'ASS', 6.0000,  4.0000),

    ('03-11-0092',  'ASS', 15.5000, 12.2500),
    ('03-11-0092',  'QC',  5.0000,  3.5000),

    ('05-03-127',   'BS',  16.0000, 14.0000),
    ('05-03-127',   'ASS', 8.0000,  8.0000),
    ('05-03-127',   'QC',  6.0000,  5.0000),

    ('02-08-134',   'BS',  10.0000, 8.0000),
    ('02-08-134',   'PS',  6.0000,  5.0000),
    ('02-08-134',   'ASS', 8.0000,  6.0000),

    ('05-18-830-2Z','PS',  12.0000, 10.0000),
    ('05-18-830-2Z','ASS', 14.0000, 12.0000),
    ('05-18-830-2Z','ME',  6.0000,  4.0000),

    ('01-01-2054',  'BS',  4.0000,  4.0000),
    ('01-01-2054',  'PS',  4.0000,  3.0000),
    ('01-01-2054',  'ME',  6.0000,  5.0000),

    ('05-17-273',   'PS',  10.0000, 8.0000),
    ('05-17-273',   'ME',  6.0000,  5.0000),

    ('05-18-2654',  'BS',  120.0000, 95.0000),

    ('03-11-0115',  'BS',  5.0000,  3.0000),
    ('03-11-0115',  'ASS', 4.0000,  3.0000),
    ('03-11-0115',  'ME',  2.0000,  2.0000),

    ('04-18-609',   'PS',  6.0000,  5.0000),
    ('04-18-609',   'ME',  8.0000,  6.0000),

    ('01-08-126',   'BS',  15.0000, 12.5000),
    ('01-08-126',   'ME',  25.0000, 20.0000),

    ('05-18-4301',  'BS',  4.0000,  3.0000),
    ('05-18-4301',  'ME',  3.0000,  2.0000),

    ('01-18-4255',  'ME',  8.0000,  6.0000),

    ('02-05-0881',  'BS',  4.0000,  3.0000),
    ('02-05-0881',  'ME',  6.0000,  5.0000),

    ('02-05-0999',  'QC',  2.0000,  2.0000),
    ('02-05-0999',  'ME',  4.0000,  3.0000),

    ('04-09-0412',  'ASS', 3.0000,  2.0000),
    ('04-09-0412',  'QC',  2.0000,  2.0000),

    ('04-09-0413',  'BS',  6.0000,  5.0000),
    ('04-09-0413',  'PS',  6.0000,  5.0000),
    ('04-09-0413',  'ASS', 8.0000,  6.0000),
    ('04-09-0413',  'ME',  4.0000,  4.0000),

    ('05-18-430.1', 'BS',  8.0000,  6.0000),
    ('05-18-430.1', 'ME',  10.0000, 8.0000)
ON CONFLICT (ma_vat_tu, workshop_code) DO UPDATE SET
    thiet_bi_su_dung_qty = EXCLUDED.thiet_bi_su_dung_qty,
    sl_thuc_te_qty = EXCLUDED.sl_thuc_te_qty,
    updated_at = NOW();

-- 7. Min / Max định mức (max_qty >= min_qty >= 0)
INSERT INTO material_min_max (ma_vat_tu, min_qty, max_qty, updated_by_user_id, updated_by)
VALUES
    ('01-01-2634',  15.0000,  30.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('01-01-3252',   8.0000,  16.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('01-18-1520',   6.0000,  12.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('03-11-0092',  12.5000,  25.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('05-03-127',   10.0000,  20.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('02-08-134',   10.0000,  25.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('05-18-830-2Z',12.0000,  24.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('01-01-2054',   6.0000,  15.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('05-17-273',   10.0000,  20.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('05-18-2654',  80.0000, 200.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('03-11-0115',   5.0000,  12.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('04-18-609',    8.0000,  18.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('01-08-126',   20.0000,  50.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('05-18-4301',   4.0000,   8.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('01-18-4255',   6.0000,  12.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('02-05-0881',   8.0000,  16.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('02-05-0999',   4.0000,   8.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('04-09-0412',   2.0000,   4.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('04-09-0413',  10.0000,  20.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo'),
    ('05-18-430.1', 10.0000,  25.0000, '11111111-1111-1111-1111-111111111001', 'admin_demo')
ON CONFLICT (ma_vat_tu) DO UPDATE SET
    min_qty = EXCLUDED.min_qty,
    max_qty = EXCLUDED.max_qty,
    updated_by_user_id = EXCLUDED.updated_by_user_id,
    updated_by = EXCLUDED.updated_by,
    updated_at = NOW();

-- 8. Warehouse H1 Stock & NỘI DUNG H1 (8 vật tư dưới Min khi cộng H1+H2)
INSERT INTO warehouse_h1_stock (
    ma_vat_tu, ton_kho_h1, vi_tri, muc_dich, nguoi_dat, nhom, phan_loai, updated_by_user_id, updated_by
)
VALUES
    ('01-01-2634',   4.0000, 'K1-A01-01', 'Dự phòng tủ điều khiển Robot hàn',     'Trưởng kho HTMV1 Demo', 'BS',  'DP', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('01-01-3252',   2.0000, 'K1-A01-02', 'Dự phòng tủ động lực lò sấy sơn',      'Trưởng kho HTMV1 Demo', 'PS',  'DP', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('01-18-1520',   1.0000, 'K1-B02-01', 'Thay thế Jig kẹp thân vỏ',             'Kỹ sư Thiết bị Demo',   'BS',  'DP', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('03-11-0092',   4.2500, 'K1-C01-04', 'Băng tải thay thế định kỳ chuyền ASS', 'Trưởng kho HTMV1 Demo', 'ASS', 'TH', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('05-03-127',    6.0000, 'K1-A03-02', 'Cảm biến định vị Jig hàn Body',        'Kỹ sư Thiết bị Demo',   'BS',  'DP', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('02-08-134',    8.0000, 'K1-B01-05', 'Bảo trì cụm kẹp khí nén xưởng',        'Trưởng kho HTMV1 Demo', 'PS',  'TH', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('05-18-830-2Z',10.0000, 'K1-D02-01', 'Dự phòng con lăn băng tải sơn',        'Trưởng kho HTMV1 Demo', 'PS',  'DP', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('01-01-2054',   5.0000, 'K1-A02-03', 'Dự phòng tủ điện phân phối nhánh',     'Quản trị Hệ thống Demo','ME',  'DP', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('05-17-273',    3.0000, 'K1-D01-02', 'Thay dây curoa quạt hút buồng sơn',    'Trưởng kho HTMV1 Demo', 'PS',  'TH', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('05-18-2654',  65.0000, 'K1-E01-01', 'Tiêu hao súng hàn MIG dây chuyền BS',  'Trưởng kho HTMV1 Demo', 'BS',  'TH', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('03-11-0115',   1.0000, 'K1-E02-03', 'Tiêu hao cơ khí lắp đồ gá Jig',        'Trưởng kho HTMV1 Demo', 'ASS', 'TH', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('04-18-609',    5.0000, 'K1-D03-01', 'Dự phòng phớt hộp giảm tốc',           'Trưởng kho HTMV1 Demo', 'ME',  'DP', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('01-08-126',   12.5000, 'K1-A04-02', 'Bảo trì bó cáp động lực tủ điện tổng', 'Trưởng kho HTMV1 Demo', 'ME',  'TH', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('05-18-4301',   1.0000, 'K1-C02-01', 'Dự phòng trạm nguồn thủy lực máy ép',  'Quản trị Hệ thống Demo','ME',  'DP', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('01-18-4255',   3.0000, 'K1-D04-02', 'Dự phòng khớp nối bơm làm mát',        'Trưởng kho HTMV1 Demo', 'ME',  'DP', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('02-05-0881',   3.0000, 'K1-C03-01', 'Thay lõi lọc dầu định kỳ 6 tháng',     'Trưởng kho HTMV1 Demo', 'BS',  'TH', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('02-05-0999',   3.0000, 'K1-C03-04', 'Dự phòng van an toàn trạm ép',         'Trưởng kho HTMV1 Demo', 'QC',  'DP', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('04-09-0412',   2.0000, 'K1-F01-01', 'Dự phòng động cơ băng tải Final',      'Trưởng kho HTMV1 Demo', 'ASS', 'DP', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('04-09-0413',   6.0000, 'K1-A05-01', 'Thay quạt làm mát tủ biến tần',        'Trưởng kho HTMV1 Demo', 'ME',  'TH', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('05-18-430.1',  8.0000, 'K1-C04-02', 'Dự phòng đầu bịt đường ống áp cao',    'Trưởng kho HTMV1 Demo', 'BS',  'DP', '11111111-1111-1111-1111-111111111002', 'manager_h1')
ON CONFLICT (ma_vat_tu) DO UPDATE SET
    vi_tri             = COALESCE(warehouse_h1_stock.vi_tri, EXCLUDED.vi_tri),
    muc_dich           = COALESCE(warehouse_h1_stock.muc_dich, EXCLUDED.muc_dich),
    nguoi_dat          = COALESCE(warehouse_h1_stock.nguoi_dat, EXCLUDED.nguoi_dat),
    nhom               = COALESCE(warehouse_h1_stock.nhom, EXCLUDED.nhom),
    phan_loai          = COALESCE(warehouse_h1_stock.phan_loai, EXCLUDED.phan_loai),
    updated_by_user_id = COALESCE(warehouse_h1_stock.updated_by_user_id, EXCLUDED.updated_by_user_id),
    updated_by         = COALESCE(warehouse_h1_stock.updated_by, EXCLUDED.updated_by),
    updated_at         = NOW();

-- 9. Warehouse H2 Stock & NỘI DUNG H2 (có thêm cột md riêng của H2)
-- Lưu ý: mã 05-03-127 khởi tạo 6.0000 tại H2; sau khi Order #5 (DA_NHAN_HANG, sl=2.0000) chạy trigger sẽ thành 8.0000
INSERT INTO warehouse_h2_stock (
    ma_vat_tu, ton_kho_h2, vi_tri, muc_dich, nguoi_dat, nhom, md, phan_loai, updated_by_user_id, updated_by
)
VALUES
    ('01-01-2634',   6.0000, 'K2-A01-01', 'Dự phòng rơ le tủ Robot H2',           'Trưởng kho HTMV2 Demo', 'BS',  'CTLM', 'DP', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('01-01-3252',   3.0000, 'K2-A01-03', 'Dự phòng contactor lò sấy H2',         'Trưởng kho HTMV2 Demo', 'PS',  'CTLM', 'DP', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('01-18-1520',   2.0000, 'K2-B02-02', 'Dự phòng xilanh bàn nâng lắp ráp',     'Trưởng kho HTMV2 Demo', 'ASS', 'CTLM', 'DP', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('03-11-0092',   5.7500, 'K2-C01-02', 'Dự phòng băng tải chuyền Trim-Chassis','Trưởng kho HTMV2 Demo', 'ASS', 'CTLM', 'TH', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('05-03-127',    6.0000, 'K2-A03-04', 'Dự phòng cảm biến tiệm cận H2',        'Trưởng kho HTMV2 Demo', 'QC',  'CTLM', 'DP', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('02-08-134',    5.0000, 'K2-B01-04', 'Tiêu hao van tiết lưu kẹp khí nén',    'Trưởng kho HTMV2 Demo', 'ASS', 'CTLM', 'TH', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('05-18-830-2Z', 6.0000, 'K2-D02-03', 'Dự phòng vòng bi con lăn lắp ráp',     'Trưởng kho HTMV2 Demo', 'ASS', 'CTLM', 'DP', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('01-01-2054',   4.0000, 'K2-A02-01', 'Dự phòng MCCB tủ điện nhánh H2',       'Trưởng kho HTMV2 Demo', 'ME',  'CTLM', 'DP', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('05-17-273',    4.0000, 'K2-D01-05', 'Thay dây curoa bơm tuần hoàn H2',      'Trưởng kho HTMV2 Demo', 'ME',  'CTLM', 'TH', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('05-18-2654',  55.0000, 'K2-E01-02', 'Tiêu hao đầu phun hàn MIG H2',         'Trưởng kho HTMV2 Demo', 'BS',  'CTLM', 'TH', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('03-11-0115',   2.0000, 'K2-E02-01', 'Tiêu hao bulong lắp Jig xưởng H2',     'Trưởng kho HTMV2 Demo', 'BS',  'CTLM', 'TH', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('04-18-609',    6.0000, 'K2-D03-02', 'Dự phòng phớt trục bơm tuần hoàn',     'Trưởng kho HTMV2 Demo', 'ME',  'CTLM', 'DP', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('01-08-126',   15.0000, 'K2-A04-01', 'Tiêu hao ống ghen bảo trì tủ H2',      'Trưởng kho HTMV2 Demo', 'ME',  'CTLM', 'TH', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('05-18-4301',   1.0000, 'K2-C02-02', 'Dự phòng van thủy lực bàn nâng H2',    'Trưởng kho HTMV2 Demo', 'ME',  'CTLM', 'DP', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('01-18-4255',   4.0000, 'K2-D04-01', 'Dự phòng khớp nối trạm khí nén H2',    'Trưởng kho HTMV2 Demo', 'ME',  'CTLM', 'DP', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('02-05-0881',   3.0000, 'K2-C03-02', 'Thay lọc dầu hồi trạm nguồn ME H2',    'Trưởng kho HTMV2 Demo', 'ME',  'CTLM', 'TH', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('02-05-0999',   2.0000, 'K2-C03-05', 'Dự phòng van an toàn kiểm định áp',    'Trưởng kho HTMV2 Demo', 'QC',  'CTLM', 'DP', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('04-09-0412',   1.0000, 'K2-F01-02', 'Dự phòng động cơ giảm tốc trạm đèn',   'Trưởng kho HTMV2 Demo', 'QC',  'CTLM', 'DP', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('04-09-0413',   6.0000, 'K2-A05-02', 'Thay quạt tủ biến tần định kỳ H2',     'Trưởng kho HTMV2 Demo', 'ASS', 'CTLM', 'TH', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('05-18-430.1',  5.0000, 'K2-C04-01', 'Dự phòng đầu bịt thủy lực áp cao H2',  'Trưởng kho HTMV2 Demo', 'ME',  'CTLM', 'DP', '11111111-1111-1111-1111-111111111003', 'manager_h2')
ON CONFLICT (ma_vat_tu) DO UPDATE SET
    vi_tri             = COALESCE(warehouse_h2_stock.vi_tri, EXCLUDED.vi_tri),
    muc_dich           = COALESCE(warehouse_h2_stock.muc_dich, EXCLUDED.muc_dich),
    nguoi_dat          = COALESCE(warehouse_h2_stock.nguoi_dat, EXCLUDED.nguoi_dat),
    nhom               = COALESCE(warehouse_h2_stock.nhom, EXCLUDED.nhom),
    md                 = COALESCE(warehouse_h2_stock.md, EXCLUDED.md),
    phan_loai          = COALESCE(warehouse_h2_stock.phan_loai, EXCLUDED.phan_loai),
    updated_by_user_id = COALESCE(warehouse_h2_stock.updated_by_user_id, EXCLUDED.updated_by_user_id),
    updated_by         = COALESCE(warehouse_h2_stock.updated_by, EXCLUDED.updated_by),
    updated_at         = NOW();

-- 10. Orders (5 đơn mẫu: 3 BELOW_MIN + 2 ENGINEER_REQUEST, đủ trạng thái & trigger sync)
-- Order #5 có tinh_trang_xu_ly = 'DA_NHAN_HANG' -> Trigger tự điền ngay_nhan & cộng tồn H2 + đồng bộ 4 cột
INSERT INTO orders (
    order_id, order_type, ma_vat_tu, kho_yeu_cau,
    current_stock_snapshot, min_qty_snapshot, sl_can_dat,
    muc_do_uu_tien, muc_dich_su_dung, thong_tin_can_sua, ngay_can,
    nguoi_dat_user_id, nguoi_dat, xuong_yeu_cau, tinh_trang_xu_ly
)
VALUES
    (1, 'BELOW_MIN', '01-01-2634', 'H1',
     10.0000, 15.0000, 5.0000,
     2, 'Bổ sung dự phòng tủ điều khiển Robot hàn BS', NULL, NULL,
     '11111111-1111-1111-1111-111111111002', 'Trưởng kho HTMV1 Demo', 'BS', 'DA_LEN_DON'),
    (2, 'BELOW_MIN', '03-11-0092', 'H2',
     10.0000, 12.5000, 2.5000,
     2, 'Thay thế định kỳ băng tải dây chuyền Trim-Chassis',
     'Điều chỉnh quy cách cắt sẵn khổ 600mm theo bản vẽ bảo trì mới', NULL,
     '11111111-1111-1111-1111-111111111003', 'Trưởng kho HTMV2 Demo', 'ASS', 'DA_TIEP_NHAN'),
    (3, 'BELOW_MIN', '05-18-4301', 'H1',
     2.0000, 4.0000, 2.0000,
     1, 'Dự phòng trạm nguồn thủy lực xưởng Body & ME', NULL, NULL,
     '11111111-1111-1111-1111-111111111001', 'Quản trị Hệ thống Demo', 'ME', 'DA_DAT_HANG'),
    (4, 'ENGINEER_REQUEST', '01-18-1520', 'H1',
     3.0000, 6.0000, 4.0000,
     1, 'Thay gấp xilanh kẹp Jig trạm hàn thân vỏ Line 2',
     'Yêu cầu giao kèm khớp nối nhanh Ø8 và cảm biến hành trình',
     (CURRENT_DATE + INTERVAL '5 days')::DATE,
     '11111111-1111-1111-1111-111111111005', 'Kỹ sư Thiết bị Demo', 'Body Shop - Line 2', 'CHO_GIAO_HANG'),
    (5, 'ENGINEER_REQUEST', '05-03-127', 'H2',
     12.0000, 10.0000, 2.0000,
     1, 'Lắp bổ sung cảm biến tiệm cận trạm kiểm tra QC mới',
     'Đã xác nhận đúng loại PNP NO 24VDC tương thích đầu nối hiện hữu',
     (CURRENT_DATE - INTERVAL '2 days')::DATE,
     '11111111-1111-1111-1111-111111111005', 'Kỹ sư Thiết bị Demo', 'QC - Trạm 4', 'DA_NHAN_HANG')
ON CONFLICT (order_id) DO NOTHING;

SELECT setval(
    pg_get_serial_sequence('orders', 'order_id'),
    COALESCE((SELECT MAX(order_id) FROM orders), 1),
    TRUE
);

-- 11. Import Batches (1 đợt import mẫu trạng thái PENDING_REVIEW cho Smart Header + Queue)
INSERT INTO import_batches (
    batch_id, source_type, file_name, sheet_name, detected_mapping_json,
    total_rows, clean_rows, auto_updated_rows, duplicate_rows, pending_code_rows,
    status, imported_by_user_id, imported_by
)
VALUES (
    1,
    'SPARE_PARTS',
    'DEMO_SPARE_H2_SAMPLE.xlsx',
    'Spare_H2',
    '{
        "ma_vat_tu": "Mã vật tư",
        "ten_vat_tu": "Tên vật tư",
        "dac_diem_ky_thuat": "Đặc điểm kỹ thuật",
        "nha_san_xuat": "Nhà SX",
        "don_vi": "Đơn vị",
        "ton_kho_h1": "Tồn kho H1",
        "ton_kho_h2": "Tồn kho H2",
        "min_qty": "Min",
        "max_qty": "Max"
    }'::jsonb,
    27,
    20,
    0,
    4,
    3,
    'PENDING_REVIEW',
    '11111111-1111-1111-1111-111111111001',
    'Quản trị Hệ thống Demo'
)
ON CONFLICT (batch_id) DO NOTHING;

SELECT setval(
    pg_get_serial_sequence('import_batches', 'batch_id'),
    COALESCE((SELECT MAX(batch_id) FROM import_batches), 1),
    TRUE
);

-- 12. Duplicate Material Queue (4 dòng mẫu PENDING: 2 DUPLICATE_IN_FILE 01-01-3252 + 2 CONFLICT_WITH_DB 02-08-134)
-- Lưu ý: 02-08-134 là mã có thật trong 20 vật tư seed để FK hợp lệ và so sánh song song với DB.
INSERT INTO duplicate_material_queue (
    queue_id, batch_id, source_row_number, raw_ma_vat_tu, normalized_ma_vat_tu,
    conflict_type, existing_ma_vat_tu, raw_payload,
    resolution_status, resolution_action, target_ma_vat_tu, resolution_note,
    resolved_by_user_id, resolved_by, resolved_at
)
VALUES
    (
        1, 1, 120, '01-01-3252', '01-01-3252',
        'DUPLICATE_IN_FILE', '01-01-3252',
        '{
            "ma_vat_tu": "01-01-3252",
            "ten_vat_tu": "Contactor 3 pha 32A (Vị trí Lò hàn 1)",
            "dac_diem_ky_thuat": "LC1D32M7 cuộn hút 220VAC",
            "don_vi": "Chiếc",
            "nha_san_xuat": "Schneider",
            "ton_kho_h1": 2.0,
            "ton_kho_h2": 2.0,
            "min_qty": 8.0,
            "max_qty": 16.0,
            "vi_tri_h2": "K2-A01-03",
            "note": "Trùng mã 01-01-3252 tại dòng 120 & 121 trong file DEMO_SPARE_H2_SAMPLE.xlsx"
        }'::jsonb,
        'PENDING', NULL, NULL, NULL, NULL, NULL, NULL
    ),
    (
        2, 1, 121, ' 01-01-3252 ', '01-01-3252',
        'DUPLICATE_IN_FILE', '01-01-3252',
        '{
            "ma_vat_tu": " 01-01-3252 ",
            "ten_vat_tu": "Contactor 3 pha 32A (Vị trí Lò hàn 2)",
            "dac_diem_ky_thuat": "LC1D32M7 cuộn hút 220VAC",
            "don_vi": "Chiếc",
            "nha_san_xuat": "Schneider",
            "ton_kho_h1": 0.0,
            "ton_kho_h2": 1.0,
            "min_qty": 8.0,
            "max_qty": 16.0,
            "vi_tri_h2": "K2-A01-04",
            "note": "Trùng mã 01-01-3252 (có khoảng trắng đầu/cuối) cần Quản lý quyết định gộp hoặc tách mã"
        }'::jsonb,
        'PENDING', NULL, NULL, NULL, NULL, NULL, NULL
    ),
    (
        3, 1, 185, '02-08-134', '02-08-134',
        'CONFLICT_WITH_DB', '02-08-134',
        '{
            "ma_vat_tu": "02-08-134",
            "ten_vat_tu": "Van tiết lưu khí nén 8mm ren ngoài (Khác Tên/Hãng DB)",
            "dac_diem_ky_thuat": "SC3W-8-8 ren 1/4 inch ống Ø8",
            "don_vi": "Bộ",
            "nha_san_xuat": "CKD",
            "ton_kho_h1": 4.0,
            "ton_kho_h2": 3.0,
            "min_qty": 10.0,
            "max_qty": 25.0,
            "vi_tri_h2": "K2-B01-04",
            "note": "Trùng mã 02-08-134 với DB nhưng khác Tên vật tư, ĐVT (Bộ vs Chiếc) và Nhà SX (CKD vs SMC)"
        }'::jsonb,
        'PENDING', NULL, NULL, NULL, NULL, NULL, NULL
    ),
    (
        4, 1, 186, ' 02-08-134', '02-08-134',
        'CONFLICT_WITH_DB', '02-08-134',
        '{
            "ma_vat_tu": " 02-08-134",
            "ten_vat_tu": "Van tiết lưu khí nén Ø8 kèm co nối nhanh",
            "dac_diem_ky_thuat": "AS2201F-02-08SA phiên bản mới",
            "don_vi": "Cái",
            "nha_san_xuat": "SMC Japan",
            "ton_kho_h1": 2.0,
            "ton_kho_h2": 2.0,
            "min_qty": 10.0,
            "max_qty": 25.0,
            "vi_tri_h2": "K2-B01-06",
            "note": "Trùng mã 02-08-134 (raw có space đầu) & lệch thông tin định danh so với DB"
        }'::jsonb,
        'PENDING', NULL, NULL, NULL, NULL, NULL, NULL
    )
ON CONFLICT (queue_id) DO NOTHING;

SELECT setval(
    pg_get_serial_sequence('duplicate_material_queue', 'queue_id'),
    COALESCE((SELECT MAX(queue_id) FROM duplicate_material_queue), 1),
    TRUE
);

-- 13. Pending Code Materials (3 dòng mẫu PENDING: PLACEHOLDER_CODE, EMPTY_CODE, AMBIGUOUS_CODE)
INSERT INTO pending_code_materials (
    pending_id, batch_id, source_row_number, raw_ma_vat_tu, issue_type,
    raw_payload, assigned_ma_vat_tu, status,
    assigned_by_user_id, assigned_by, note, assigned_at
)
VALUES
    (
        1, 1, 215, 'Mã mới T11', 'PLACEHOLDER_CODE',
        '{
            "ten_vat_tu": "Cảm biến quang khuếch tán 24VDC",
            "dac_diem_ky_thuat": "E3Z-D61 khoảng cách phát hiện 100mm",
            "don_vi": "Chiếc",
            "nha_san_xuat": "Omron",
            "ton_kho_h1": 2.0,
            "ton_kho_h2": 4.0,
            "min_qty": 5.0,
            "max_qty": 12.0
        }'::jsonb,
        NULL, 'PENDING', NULL, NULL,
        'Mã tạm "Mã mới T11" cần nhân viên kho gán mã chính thức trước khi đẩy vào bảng materials',
        NULL
    ),
    (
        2, 1, 216, '', 'EMPTY_CODE',
        '{
            "ten_vat_tu": "Gioăng chịu nhiệt cửa lò sấy sơn",
            "dac_diem_ky_thuat": "Silicone chịu nhiệt 250°C tiết diện 20x15mm",
            "don_vi": "Mét",
            "nha_san_xuat": "NOK",
            "ton_kho_h1": 0.0,
            "ton_kho_h2": 15.5,
            "min_qty": 10.0,
            "max_qty": 30.0
        }'::jsonb,
        NULL, 'PENDING', NULL, NULL,
        'Ô mã vật tư để trống trong file Excel nguồn',
        NULL
    ),
    (
        3, 1, 217, '01-08-126 hay 01-08-126 đỏ', 'AMBIGUOUS_CODE',
        '{
            "ten_vat_tu": "Ống ghen co nhiệt Ø50 màu đỏ",
            "dac_diem_ky_thuat": "PVC cách điện 600V chịu nhiệt 105°C",
            "don_vi": "Mét",
            "nha_san_xuat": "Woer",
            "ton_kho_h1": 5.0,
            "ton_kho_h2": 8.0,
            "min_qty": 10.0,
            "max_qty": 25.0
        }'::jsonb,
        NULL, 'PENDING', NULL, NULL,
        'Mã mơ hồ chứa nhiều lựa chọn, cần xác nhận mã chính xác từ thủ kho',
        NULL
    )
ON CONFLICT (pending_id) DO NOTHING;

SELECT setval(
    pg_get_serial_sequence('pending_code_materials', 'pending_id'),
    COALESCE((SELECT MAX(pending_id) FROM pending_code_materials), 1),
    TRUE
);

-- 13. Material Plant Profiles (Thông số Spare riêng từng nhà máy H1 & H2: Min/Max, SL thực tế, Sử dụng 2025/2026, Ưu tiên 1-2-3)
INSERT INTO material_plant_profiles (
    ma_vat_tu, plant_code, min_qty, max_qty, sl_thuc_te_chuyen,
    su_dung_2025, su_dung_2026, muc_do_uu_tien, xuong_su_dung,
    bo_phan_yeu_cau, nguoi_yeu_cau, muc_dich_su_dung, purpose_category, ghi_chu,
    updated_by_user_id, updated_by
)
VALUES
    -- HTMV1 (H1) profiles
    ('01-01-2634',  'H1',  8.0000, 16.0000, 14.0000,  6.0000,  4.0000, 1, 'BS, PS, ME',     'ME', 'Trưởng kho HTMV1', 'Dự phòng tủ điều khiển Robot hàn H1',         NULL, 'Bắt buộc dự phòng H1', '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('01-01-3252',  'H1',  5.0000, 10.0000,  6.0000,  3.0000,  2.0000, 1, 'PS, ME, ES',     'ME', 'Trưởng kho HTMV1', 'Dự phòng tủ động lực lò sấy sơn H1',          NULL, NULL,                   '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('01-18-1520',  'H1',  4.0000,  8.0000,  7.0000,  2.0000,  1.0000, 2, 'BS, ASS',        'BS', 'Trưởng kho HTMV1', 'Dự phòng xilanh jig kẹp thân vỏ H1',          NULL, NULL,                   '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('03-11-0092',  'H1',  8.0000, 16.0000, 10.0000,  5.0000,  3.0000, 2, 'ASS, QC',        'ASS','Trưởng kho HTMV1', 'Thay thế định kỳ băng tải chuyền H1',         NULL, NULL,                   '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('05-03-127',   'H1',  6.0000, 12.0000, 16.0000,  1.0000,  2.0000, 1, 'PS, ME, ES',     'ME', 'Trưởng kho HTMV1', 'Hệ thống báo cháy & cảm biến Jig H1',         NULL, 'Ưu tiên mức 1 H1',     '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('01-01-2054',  'H1',  4.0000, 10.0000,  8.0000,  1.0000,  1.0000, 1, 'BS, ME, ES',     'ES', 'Trưởng kho HTMV1', 'Tủ phân phối điện nhánh H1',                  NULL, NULL,                   '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('05-18-4301',  'H1',  3.0000,  6.0000,  4.0000,  1.0000,  0.0000, 3, 'BS, ME',         'ME', 'Trưởng kho HTMV1', 'Dự phòng trạm nguồn thủy lực H1',             NULL, 'Theo dõi mức 3',       '11111111-1111-1111-1111-111111111002', 'manager_h1'),
    ('04-09-0412',  'H1',  2.0000,  4.0000,  3.0000,  1.0000,  1.0000, 2, 'ASS, QC',        'ME', 'Trưởng kho HTMV1', 'Dự phòng động cơ băng tải Final H1',          NULL, NULL,                   '11111111-1111-1111-1111-111111111002', 'manager_h1'),

    -- HTMV2 (H2) profiles
    ('01-01-2634',  'H2', 10.0000, 20.0000, 18.0000,  9.0000,  5.0000, 1, 'BS, ASS, ME',    'ME', 'Trưởng kho HTMV2', 'Dự phòng rơ le tủ Robot hàn H2',              NULL, 'Bắt buộc dự phòng H2', '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('01-01-3252',  'H2',  6.0000, 12.0000,  8.0000,  4.0000,  3.0000, 1, 'PS, ME',         'ME', 'Trưởng kho HTMV2', 'Dự phòng contactor lò sấy H2',                NULL, NULL,                   '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('01-18-1520',  'H2',  5.0000, 10.0000,  9.0000,  3.0000,  2.0000, 2, 'BS, ASS',        'BS', 'Trưởng kho HTMV2', 'Dự phòng xilanh bàn nâng lắp ráp H2',         NULL, NULL,                   '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('03-11-0092',  'H2', 10.0000, 20.0000, 15.7500,  8.0000,  4.0000, 2, 'ASS, QC',        'ASS','Trưởng kho HTMV2', 'Dự phòng băng tải chuyền Trim-Chassis H2',    NULL, NULL,                   '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('05-03-127',   'H2',  8.0000, 16.0000, 27.0000, 12.0000,  6.0000, 2, 'ASS, PS, ME',    'ME', 'Trưởng kho HTMV2', 'Cảm biến định vị Jig & tủ UPS H2',            NULL, 'Ưu tiên mức 2 H2',     '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('02-05-0881',  'H2',  6.0000, 12.0000,  8.0000,  4.0000,  2.0000, 1, 'BS, ME',         'ME', 'Trưởng kho HTMV2', 'Lọc dầu hồi trạm nguồn thủy lực H2',          NULL, NULL,                   '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('02-05-0999',  'H2',  3.0000,  6.0000,  5.0000,  1.0000,  1.0000, 3, 'QC, ME',         'QC', 'Trưởng kho HTMV2', 'Dự phòng van an toàn áp suất 210 bar H2',     NULL, 'Ưu tiên mức 3 H2',     '11111111-1111-1111-1111-111111111003', 'manager_h2'),
    ('05-18-430.1', 'H2',  8.0000, 18.0000, 14.0000,  5.0000,  3.0000, 3, 'BS, ME',         'ME', 'Trưởng kho HTMV2', 'Đầu bịt làm kín đường ống thủy lực H2',       NULL, NULL,                   '11111111-1111-1111-1111-111111111003', 'manager_h2')
ON CONFLICT (ma_vat_tu, plant_code) DO UPDATE SET
    min_qty = EXCLUDED.min_qty,
    max_qty = EXCLUDED.max_qty,
    sl_thuc_te_chuyen = EXCLUDED.sl_thuc_te_chuyen,
    su_dung_2025 = EXCLUDED.su_dung_2025,
    su_dung_2026 = EXCLUDED.su_dung_2026,
    muc_do_uu_tien = EXCLUDED.muc_do_uu_tien,
    xuong_su_dung = EXCLUDED.xuong_su_dung,
    bo_phan_yeu_cau = EXCLUDED.bo_phan_yeu_cau,
    nguoi_yeu_cau = EXCLUDED.nguoi_yeu_cau,
    muc_dich_su_dung = EXCLUDED.muc_dich_su_dung,
    purpose_category = EXCLUDED.purpose_category,
    ghi_chu = EXCLUDED.ghi_chu,
    updated_at = NOW();

COMMIT;
