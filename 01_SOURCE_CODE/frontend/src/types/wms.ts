export type PlantCode = 'HTMV1' | 'HTMV2';
export type PlantScope = PlantCode | 'ALL';
export type WarehouseCode = 'H1' | 'H2';
export type WarehouseFilter = 'ALL' | WarehouseCode;
export type UserRole = 'ADMIN' | 'MANAGER' | 'STAFF' | 'ENGINEER';
export type TableDensity = 'compact' | 'comfortable';

export type OrderType = 'BELOW_MIN' | 'ENGINEER_REQUEST';
export type OrderStatus =
  | 'DA_LEN_DON'
  | 'DA_TIEP_NHAN'
  | 'DA_DAT_HANG'
  | 'CHO_GIAO_HANG'
  | 'DA_NHAN_HANG'
  | 'HUY';
export type PriorityLevel = 1 | 2 | 3;
export type DuplicateStatus = 'PENDING' | 'RESOLVED' | 'REJECTED';

export interface AuthUser {
  user_id: string;
  username: string;
  full_name?: string;
  role: UserRole;
  home_plant_code: PlantScope;
  permissions: string[];
  is_active?: boolean;
  can_edit_h1?: boolean;
  can_edit_h2?: boolean;
}

export interface LoginRequest {
  username: string;
  password: string;
  device_fingerprint: string;
  device_name: string;
  node_id: string;
}

export interface LoginResponse {
  access_token: string;
  expires_in: number;
  user: AuthUser;
  device_status: string;
  node_id?: string;
}

export interface AuthMeResponse {
  user?: AuthUser;
  user_id?: string;
  username?: string;
  full_name?: string;
  role?: UserRole;
  home_plant_code?: PlantScope;
  permissions?: string[];
  device_status?: string;
  node_id?: string;
  can_edit_h1?: boolean;
  can_edit_h2?: boolean;
}

export interface PagedResponse<T> {
  items: T[];
  total: number;
  page: number;
  page_size: number;
}

/* ==================== 07_DATABASE_UD CORE MODELS ==================== */

export interface WorkshopDto {
  workshop_code: string;
  workshop_name: string;
  sort_order: number;
  is_active: boolean;
}

export interface WorkshopStatDto {
  workshop_code: string;
  workshop_name?: string;
  material_count: number;
  total_allocated_qty: number | string;
  total_actual_qty: number | string;
  utilization_pct?: number;
}

export interface DashboardSummaryDto {
  total_materials: number;
  total_stock_h1: number | string;
  total_stock_h2: number | string;
  below_min_count: number;
  open_orders_count: number;
  below_min_orders_count?: number;
  engineer_orders_count?: number;
  received_orders_count?: number;
  pending_duplicates_count: number;
  pending_codes_count?: number;
  pending_minmax_count?: number;
  workshop_stats: WorkshopStatDto[];
}

export interface SparePartOverviewDto {
  stt?: number | null;
  ma_vat_tu: string;
  ten_vat_tu: string;
  dac_diem_ky_thuat?: string | null;
  nha_san_xuat?: string | null;
  don_vi: string;
  tong_thiet_bi_su_dung?: string | null;
  thiet_bi_bs: number | string;
  thiet_bi_ps: number | string;
  thiet_bi_ass: number | string;
  thiet_bi_qc: number | string;
  thiet_bi_me: number | string;
  so_xuong_su_dung: number;
  danh_sach_xuong?: string | null;
  thuc_te_bs: number | string;
  thuc_te_ps: number | string;
  thuc_te_ass: number | string;
  thuc_te_qc: number | string;
  thuc_te_me: number | string;
  tong_sl_thuc_te: number | string;
  min_qty: number | string;
  max_qty: number | string;
  ton_kho_h1: number | string;
  ton_kho_h2: number | string;
  tong_ton_kho: number | string;
  chenh_lech_min: number | string;
  is_below_min: boolean;
  suggested_order_qty: number | string;
  updated_at?: string | null;
  has_h1_scope?: boolean;
  has_h2_scope?: boolean;
  thiet_bi_es?: number | string;
  thuc_te_es?: number | string;
  can_edit_h1?: boolean;
  can_edit_h2?: boolean;
}

export interface OverviewQuery {
  q?: string;
  workshop?: string;
  below_min_only?: boolean;
  warehouse?: WarehouseFilter;
  page?: number;
  page_size?: number;
}

export interface OverviewPagedResponse extends PagedResponse<SparePartOverviewDto> {
  can_edit_h1?: boolean;
  can_edit_h2?: boolean;
}

export interface TheKhoTongRowDto {
  stt: number | null;
  ma_vat_tu: string;
  ten_vat_tu: string;
  dac_diem_ky_thuat?: string | null;
  don_vi: string;
  ton_kho_h1: number;
  ton_kho_h2: number;
  h1_vi_tri: string | null;
  h1_muc_dich: string | null;
  h1_nguoi_dat: string | null;
  h1_nhom: string | null;
  h1_phan_loai: string | null;
  h1_thoi_gian_nhap: string | null;
  h2_vi_tri: string | null;
  h2_muc_dich: string | null;
  h2_nguoi_dat: string | null;
  h2_nhom: string | null;
  h2_md: string | null;
  h2_phan_loai: string | null;
  h2_thoi_gian_nhap: string | null;
}

export interface TheKhoTongListResponse {
  total: number;
  page: number;
  page_size: number;
  can_edit_h1: boolean;
  can_edit_h2: boolean;
  items: TheKhoTongRowDto[];
}

export interface UpdateWarehouseH1Payload {
  ton_kho_h1?: number;
  vi_tri?: string | null;
  phan_loai?: string | null;
  reason?: string;
}

export interface UpdateWarehouseH2Payload {
  ton_kho_h2?: number;
  vi_tri?: string | null;
  md?: string | null;
  phan_loai?: string | null;
  reason?: string;
}

export interface WorkshopUsageRowDto {
  workshop_code: string;
  workshop_name?: string;
  thiet_bi_su_dung_qty: number | string;
  sl_thuc_te_qty: number | string;
}

export interface MaterialDetailDto {
  ma_vat_tu: string;
  stt?: number | null;
  ten_vat_tu: string;
  dac_diem_ky_thuat?: string | null;
  nha_san_xuat?: string | null;
  don_vi: string;
  tong_thiet_bi_su_dung?: string | null;
  min_qty: number | string;
  max_qty: number | string;
  ton_kho_h1: number | string;
  ton_kho_h2: number | string;
  tong_ton_kho: number | string;
  chenh_lech_min: number | string;
  is_below_min: boolean;
  suggested_order_qty: number | string;
  can_edit_h1?: boolean;
  can_edit_h2?: boolean;
  workshops: WorkshopUsageRowDto[];
  created_at?: string | null;
  updated_at?: string | null;
}

export interface CreateMaterialRequest {
  ma_vat_tu: string;
  stt?: number | null;
  ten_vat_tu: string;
  dac_diem_ky_thuat?: string | null;
  nha_san_xuat?: string | null;
  don_vi: string;
  tong_thiet_bi_su_dung?: string | null;
  min_qty?: number;
  max_qty?: number;
  ton_kho_h1?: number;
  ton_kho_h2?: number;
}

export interface UpdateMaterialRequest {
  stt?: number | null;
  ten_vat_tu: string;
  dac_diem_ky_thuat?: string | null;
  nha_san_xuat?: string | null;
  don_vi: string;
  tong_thiet_bi_su_dung?: string | null;
  reason?: string;
}

export interface UpdateWorkshopUsageItem {
  workshop_code: string;
  thiet_bi_su_dung_qty: number;
  sl_thuc_te_qty: number;
}

export interface UpdateMinMaxRequest {
  min_qty: number;
  max_qty: number;
  reason?: string;
}

export interface WarehouseStockUpdateResponse {
  ma_vat_tu: string;
  warehouse_code?: WarehouseCode;
  ton_kho_h1: number | string;
  ton_kho_h2: number | string;
  tong_ton_kho: number | string;
  min_qty: number | string;
  max_qty?: number | string;
  chenh_lech_min: number | string;
  is_below_min: boolean;
  suggested_order_qty: number | string;
  vi_tri?: string | null;
  phan_loai?: string | null;
  md?: string | null;
  muc_dich?: string | null;
  nguoi_dat?: string | null;
  nhom?: string | null;
  thoi_gian_nhap?: string | null;
}

export interface OrderDto {
  order_id: number;
  order_type: OrderType;
  ma_vat_tu: string;
  ten_vat_tu: string;
  don_vi: string;
  kho_yeu_cau: WarehouseCode;
  current_stock_snapshot: number | null;
  min_qty_snapshot: number | null;
  sl_can_dat: number;
  muc_do_uu_tien: PriorityLevel;
  muc_dich_su_dung: string | null;
  thong_tin_can_sua: string | null;
  ngay_can: string | null;
  nguoi_dat_user_id: string | null;
  nguoi_dat: string | null;
  xuong_yeu_cau: string | null;
  tinh_trang_xu_ly: OrderStatus;
  ngay_nhan: string | null;
  created_at: string;
  updated_at: string;
}

export type BelowMinOrderDto = OrderDto;

export interface CreateOrderPayload {
  order_type: OrderType;
  ma_vat_tu: string;
  kho_yeu_cau: WarehouseCode;
  sl_can_dat?: number;
  muc_do_uu_tien?: PriorityLevel;
  muc_dich_su_dung?: string | null;
  thong_tin_can_sua?: string | null;
  ngay_can?: string | null;
  xuong_yeu_cau?: string | null;
}

export type CreateOrderRequest = CreateOrderPayload;

export interface UpdateOrderPayload {
  kho_yeu_cau?: WarehouseCode;
  sl_can_dat?: number;
  muc_do_uu_tien?: PriorityLevel;
  muc_dich_su_dung?: string | null;
  thong_tin_can_sua?: string | null;
  ngay_can?: string | null;
  xuong_yeu_cau?: string | null;
  tinh_trang_xu_ly?: OrderStatus;
}

export type UpdateOrderRequest = UpdateOrderPayload;

export interface ScanBelowMinPayload {
  kho_yeu_cau: WarehouseCode;
  muc_do_uu_tien?: PriorityLevel;
}

export interface ScanBelowMinResponse {
  created_count: number;
  skipped_existing_count: number;
  kho_yeu_cau: WarehouseCode;
}

export interface DuplicateStagingDto {
  staging_id: number | string;
  ma_vat_tu: string;
  source_file_name?: string | null;
  source_row_index?: number | null;
  warehouse_code?: 'H1' | 'H2' | 'BOTH' | string | null;
  ten_vat_tu?: string | null;
  dac_diem_ky_thuat?: string | null;
  don_vi?: string | null;
  raw_ton_kho?: number | string | null;
  duplicate_reason?: string | null;
  status: DuplicateStatus | string;
  admin_note?: string | null;
  resolved_by_username?: string | null;
  resolved_at?: string | null;
  created_at?: string | null;
}

export interface CreateDuplicateRequest {
  ma_vat_tu: string;
  source_file_name?: string | null;
  source_row_index?: number | null;
  warehouse_code?: 'H1' | 'H2' | 'BOTH' | null;
  ten_vat_tu?: string | null;
  dac_diem_ky_thuat?: string | null;
  don_vi?: string | null;
  raw_ton_kho?: number | null;
  duplicate_reason?: string | null;
}

export interface AuditLogDto {
  id?: string | number;
  audit_id?: string | number;
  actor_username: string;
  actor_role?: string | null;
  created_at: string;
  entity_table: string;
  entity_id?: string | null;
  action_code: string;
  before_data_json?: unknown;
  after_data_json?: unknown;
  reason?: string | null;
}

export interface AdminUserDto {
  user_id: string;
  username: string;
  full_name?: string;
  role: UserRole;
  home_plant_code: PlantScope;
  is_active: boolean;
  permissions?: string[];
  created_at?: string;
}

export interface AdminDeviceDto {
  device_id: string;
  device_fingerprint: string;
  device_name: string;
  plant_code?: PlantScope | null;
  approval_status: 'PENDING' | 'APPROVED' | 'REVOKED' | string;
  last_seen_at?: string | null;
  last_seen_ip?: string | null;
}


/* ==================== SMART EXCEL IMPORT, DUPLICATE QUEUE & PENDING CODES ==================== */

export interface DetectedColumnMapping {
  field_key: string;
  field_label: string;
  excel_col: string;
  col_index: number;
  header_text: string;
  matched_by: string;
  confidence: number;
}

export interface ExcelColumnInfo {
  excel_col: string;
  col_index: number;
  header_text: string;
  sample_values: string[];
}

export interface MissingFieldInfo {
  field_key: string;
  field_label: string;
  reason: string;
}

export interface ImportPreviewResponse {
  file_name: string;
  detected_source_type: string;
  sheet_name: string;
  header_rows: number[];
  data_start_row: number;
  total_rows_estimated: number;
  detected_columns: DetectedColumnMapping[];
  unmapped_headers: string[];
  warnings: string[];
  sample_rows: Record<string, string | null>[];
  tracking_status?: 'READY_FOR_PREVIEW' | 'NEEDS_COLUMN_MAPPING';
  can_proceed_to_review?: boolean;
  preview_token?: string;
  all_excel_columns?: ExcelColumnInfo[];
  missing_required_fields?: MissingFieldInfo[];
  low_confidence_fields?: DetectedColumnMapping[];
}

export interface ImportSimulationRowDto {
  source_row_number: number;
  raw_ma_vat_tu: string | null;
  normalized_ma_vat_tu: string | null;
  ten_vat_tu: string | null;
  don_vi: string | null;
  nha_san_xuat: string | null;
  ton_kho_h1: number | null;
  ton_kho_h2: number | null;
  min_qty: number | null;
  max_qty: number | null;
  category: string;
  detail_note: string | null;
  existing_material: ExistingMaterialSnapshot | null;
  dac_diem_ky_thuat?: string | null;
  tong_thiet_bi_su_dung?: string | null;
  workshop_summary?: string | null;
  h1_vi_tri?: string | null;
  h2_vi_tri?: string | null;
}

export interface ImportSimulationResponse {
  preview_token: string;
  file_name: string;
  detected_source_type: string;
  sheet_name: string;
  tracking_status: 'READY_FOR_PREVIEW' | 'NEEDS_COLUMN_MAPPING';
  can_approve: boolean;
  missing_required_fields: MissingFieldInfo[];
  low_confidence_fields: DetectedColumnMapping[];
  detected_columns: DetectedColumnMapping[];
  all_excel_columns: ExcelColumnInfo[];
  unmapped_headers: string[];
  warnings: string[];
  total_rows: number;
  clean_new_count: number;
  auto_update_count: number;
  duplicate_in_file_count: number;
  conflict_with_db_count: number;
  pending_code_count: number;
  sample_clean_new: ImportSimulationRowDto[];
  sample_auto_update: ImportSimulationRowDto[];
  sample_duplicates: ImportSimulationRowDto[];
  sample_pending_codes: ImportSimulationRowDto[];
}

export interface ImportExecuteResponse {
  batch_id: number;
  file_name: string;
  source_type: string;
  sheet_name: string;
  status: string;
  total_rows: number;
  clean_rows: number;
  auto_updated_rows: number;
  duplicate_rows: number;
  pending_code_rows: number;
  duration_ms: number;
  warnings: string[];
}

export interface ImportBatchDto {
  batch_id: number;
  source_type: string;
  file_name: string;
  sheet_name: string | null;
  total_rows: number;
  clean_rows: number;
  auto_updated_rows: number;
  duplicate_rows: number;
  pending_code_rows: number;
  status: string;
  imported_by: string | null;
  created_at: string;
}

export interface ExistingMaterialSnapshot {
  ma_vat_tu: string;
  ten_vat_tu: string;
  don_vi: string;
  nha_san_xuat: string | null;
  dac_diem_ky_thuat?: string | null;
  ton_kho_h1?: number | null;
  ton_kho_h2?: number | null;
  min_qty?: number | null;
  max_qty?: number | null;
  h1_vi_tri?: string | null;
  h2_vi_tri?: string | null;
  h1_nguoi_dat?: string | null;
  h2_nguoi_dat?: string | null;
  h1_muc_dich?: string | null;
  h2_muc_dich?: string | null;
  danh_sach_xuong?: string | null;
  has_h1_profile?: boolean;
  has_h2_profile?: boolean;
}

export interface MaterialUpsertOverridePayload {
  ten_vat_tu?: string | null;
  dac_diem_ky_thuat?: string | null;
  nha_san_xuat?: string | null;
  don_vi?: string | null;
  tong_thiet_bi_su_dung?: string | null;
  min_qty?: number | null;
  max_qty?: number | null;
  ton_kho_h1?: number | null;
  ton_kho_h2?: number | null;
  target_plant?: 'H1' | 'H2' | 'BOTH' | null;
  nguoi_dat?: string | null;
  muc_dich?: string | null;
  vi_tri?: string | null;
  xuong_su_dung?: string | null;
  muc_do_uu_tien?: 1 | 2 | 3 | null;
  ghi_chu?: string | null;
}

export interface DuplicateMaterialQueueDto {
  queue_id: number;
  batch_id: number;
  source_row_number: number;
  raw_ma_vat_tu: string;
  normalized_ma_vat_tu: string;
  conflict_type: 'DUPLICATE_IN_FILE' | 'CONFLICT_WITH_DB';
  existing_ma_vat_tu: string | null;
  existing_material: ExistingMaterialSnapshot | null;
  raw_payload_json: string;
  resolution_status: 'PENDING' | 'RESOLVED' | 'IGNORED';
  resolution_action: 'MERGE_SUM' | 'MERGE_OVERWRITE' | 'ASSIGN_NEW_CODE' | 'IGNORE' | null;
  target_ma_vat_tu: string | null;
  resolution_note: string | null;
  resolved_by: string | null;
  resolved_at: string | null;
  created_at: string;
  batch_file_name?: string | null;
  batch_source_type?: string | null;
  group_total_count?: number;
  group_pending_count?: number;
}

export interface DuplicateQueueListResponse {
  total: number;
  pending_count: number;
  items: DuplicateMaterialQueueDto[];
}

export interface ResolveDuplicateGroupPayload {
  queue_ids: number[];
  resolution_action: 'MERGE_SUM' | 'MERGE_OVERWRITE' | 'ASSIGN_NEW_CODE' | 'IGNORE';
  target_ma_vat_tu?: string | null;
  resolution_note?: string | null;
  preferred_queue_id?: number | null;
  override_data?: MaterialUpsertOverridePayload | null;
}

export interface ResolveDuplicateBulkPayload {
  queue_ids?: number[];
  resolution_action: 'MERGE_SUM' | 'MERGE_OVERWRITE' | 'IGNORE';
  resolution_note?: string | null;
  apply_all_pending?: boolean;
}

export interface ResolveDuplicateBulkResponse {
  resolved_groups: number;
  resolved_rows: number;
  updated_codes: string[];
}

export interface PendingCodeMaterialDto {
  pending_id: number;
  batch_id: number;
  source_row_number: number;
  raw_ma_vat_tu: string | null;
  issue_type: 'PLACEHOLDER_CODE' | 'EMPTY_CODE' | 'AMBIGUOUS_CODE';
  raw_payload_json: string;
  assigned_ma_vat_tu: string | null;
  status: 'PENDING' | 'ASSIGNED_TO_DB' | 'MOVED_TO_DUPLICATE' | 'CANCELLED';
  assigned_by: string | null;
  note: string | null;
  assigned_at: string | null;
  created_at: string;
  batch_file_name?: string | null;
  batch_source_type?: string | null;
}

export interface PendingCodeListResponse {
  total: number;
  pending_count: number;
  items: PendingCodeMaterialDto[];
}

export interface AssignPendingCodePayload {
  assigned_ma_vat_tu: string;
  note?: string | null;
  override_data?: MaterialUpsertOverridePayload | null;
}

export interface ResetCoreDataResponse {
  status?: string;
  message?: string;
  deleted_counts?: Record<string, number>;
}

export type PurchaseOrderPurpose = 'NONE' | 'BD' | 'SC' | 'DP' | 'CT' | 'TH';

export interface PurchaseOrderExportRowDto {
  plant_code: 'H1' | 'H2';
  stt: number | null;
  ma_vat_tu: string;
  ten_vat_tu: string;
  dac_diem_ky_thuat: string | null;
  don_vi: string;
  sl_thuc_te_chuyen: number;
  su_dung_2025: number;
  su_dung_2026: number;
  dang_mua_qty: number;
  ton_kho_h1: number;
  ton_kho_h2: number;
  min_qty: number;
  max_qty: number;
  sl_can_dat: number;
  muc_do_uu_tien: 1 | 2 | 3;
  nguoi_yeu_cau: string | null;
  bo_phan_yeu_cau: string | null;
  xuong_su_dung: string | null;
  muc_dich_su_dung: string | null;
  purpose_category: PurchaseOrderPurpose | null;
  ghi_chu: string | null;
}

export interface PurchaseOrderPreviewResponse {
  plant_code: 'H1' | 'H2';
  order_request_no: string;
  file_name: string;
  h1_below_min_count: number;
  h2_below_min_count: number;
  total: number;
  priority_1_count: number;
  priority_2_count: number;
  priority_3_count: number;
  items: PurchaseOrderExportRowDto[];
}

/* ==================== DAILY STAFF TASKS (QUẢN LÝ CÔNG VIỆC HÀNG NGÀY) ==================== */

export type DailyTaskScheduleStatus = 'ON_TIME' | 'COMPLETED_LATE' | 'OVERDUE' | 'IN_PROGRESS';

export interface StaffDailyTaskDto {
  task_id: number;
  work_date: string;
  assigned_user_id: string;
  assigned_username: string;
  assigned_full_name: string;
  assigned_role: UserRole | string;
  title: string;
  description: string | null;
  warehouse_scope: WarehouseFilter | string;
  workshop_code: string | null;
  deadline: string | null;
  status: 'IN_PROGRESS' | 'COMPLETED';
  schedule_status: DailyTaskScheduleStatus;
  result_note: string | null;
  completed_at: string | null;
  is_locked: boolean;
  created_by_user_id: string;
  created_by_name: string;
  created_at: string;
  updated_at: string;
}

export interface StaffDailyTaskSummaryDto {
  total: number;
  on_time_count: number;
  completed_late_count: number;
  in_progress_count: number;
  overdue_count: number;
}

export interface StaffMemberOptionDto {
  user_id: string;
  username: string;
  full_name: string;
  role: UserRole | string;
  home_plant_code: PlantScope | string;
}

export interface StaffTaskPerfStatDto {
  user_id: string;
  username: string;
  full_name: string;
  role: UserRole | string;
  total: number;
  on_time_count: number;
  completed_late_count: number;
  overdue_count: number;
  in_progress_count: number;
}

export interface DailyTasksListResponse {
  is_admin: boolean;
  summary: StaffDailyTaskSummaryDto;
  items: StaffDailyTaskDto[];
  staff_options: StaffMemberOptionDto[];
  staff_stats?: StaffTaskPerfStatDto[];
}

export interface CreateDailyTaskPayload {
  work_date?: string | null;
  assigned_user_id?: string | null;
  title: string;
  description?: string | null;
  warehouse_scope?: WarehouseFilter | null;
  workshop_code?: string | null;
  deadline?: string | null;
  status?: 'IN_PROGRESS' | 'COMPLETED' | null;
  result_note?: string | null;
}

export interface UpdateDailyTaskPayload {
  work_date?: string | null;
  assigned_user_id?: string | null;
  title?: string | null;
  description?: string | null;
  warehouse_scope?: WarehouseFilter | null;
  workshop_code?: string | null;
  deadline?: string | null;
  status?: 'IN_PROGRESS' | 'COMPLETED' | null;
  result_note?: string | null;
  is_locked?: boolean | null;
}

/* ==================== PENDING MIN/MAX QUEUE (BỔ SUNG MIN/MAX) ==================== */

export interface PendingMinMaxMaterialDto {
  minmax_id: number;
  batch_id: number | null;
  source_row_number: number | null;
  plant_code: 'H1' | 'H2' | 'BOTH' | string;
  ma_vat_tu: string;
  ten_vat_tu: string;
  dac_diem_ky_thuat: string | null;
  don_vi: string;
  nha_san_xuat: string | null;
  ton_kho_h1: number;
  ton_kho_h2: number;
  existing_min_qty: number | null;
  existing_max_qty: number | null;
  xuong_su_dung: string | null;
  raw_payload_json: string;
  status: 'PENDING' | 'RESOLVED' | 'CANCELLED' | string;
  resolved_min_qty: number | null;
  resolved_max_qty: number | null;
  resolved_by: string | null;
  note: string | null;
  resolved_at: string | null;
  created_at: string;
}

export interface PendingMinMaxListResponse {
  total: number;
  page: number;
  page_size: number;
  pending_count: number;
  h1_pending_count: number;
  h2_pending_count: number;
  items: PendingMinMaxMaterialDto[];
}

export interface ResolvePendingMinMaxPayload {
  min_qty: number;
  max_qty: number;
  note?: string | null;
  override_data?: MaterialUpsertOverridePayload | null;
}

export interface BulkResolvePendingMinMaxPayload {
  items: Array<{
    minmax_id: number;
    min_qty: number;
    max_qty: number;
    note?: string | null;
  }>;
  note?: string | null;
}

export interface BulkResolvePendingMinMaxResponse {
  resolved_count: number;
  updated_codes: string[];
}
