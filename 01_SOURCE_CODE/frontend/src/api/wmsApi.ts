import { apiDownload, apiRequest } from './client';
import type {
  AdminDeviceDto,
  AdminUserDto,
  AssignPendingCodePayload,
  AuditLogDto,
  AuthMeResponse,
  BulkResolvePendingMinMaxPayload,
  BulkResolvePendingMinMaxResponse,
  CreateDuplicateRequest,
  CreateMaterialRequest,
  CreateOrderPayload,
  CreateDailyTaskPayload,
  DailyTasksListResponse,
  DashboardSummaryDto,
  DuplicateMaterialQueueDto,
  DuplicateQueueListResponse,
  DuplicateStagingDto,
  ImportBatchDto,
  ImportExecuteResponse,
  ImportPreviewResponse,
  ImportSimulationResponse,
  LoginRequest,
  LoginResponse,
  MaterialDetailDto,
  OrderDto,
  OverviewPagedResponse,
  OverviewQuery,
  PagedResponse,
  PendingCodeListResponse,
  PendingCodeMaterialDto,
  PendingMinMaxListResponse,
  PendingMinMaxMaterialDto,
  PlantScope,
  PurchaseOrderPreviewResponse,
  PurchaseOrderPurpose,
  ResetCoreDataResponse,
  ResolveDuplicateBulkPayload,
  ResolveDuplicateBulkResponse,
  ResolveDuplicateGroupPayload,
  ResolvePendingMinMaxPayload,
  ScanBelowMinPayload,
  ScanBelowMinResponse,
  SparePartOverviewDto,
  StaffDailyTaskDto,
  TheKhoTongListResponse,
  TheKhoTongRowDto,
  UpdateDailyTaskPayload,
  UpdateMaterialRequest,
  UpdateMinMaxRequest,
  UpdateOrderPayload,
  UpdateWarehouseH1Payload,
  UpdateWarehouseH2Payload,
  UpdateWorkshopUsageItem,
  UserRole,
  WarehouseFilter,
  WarehouseStockUpdateResponse,
  WorkshopDto,
  WorkshopUsageRowDto,
} from '../types/wms';

function normalizePaged<T>(raw: unknown, page: number, pageSize: number): PagedResponse<T> {
  if (Array.isArray(raw)) {
    return { items: raw as T[], total: raw.length, page, page_size: pageSize };
  }
  const obj = (raw && typeof raw === 'object' ? raw : {}) as Record<string, unknown>;
  const list =
    (Array.isArray(obj.items) && obj.items) ||
    (Array.isArray(obj.data) && obj.data) ||
    (Array.isArray(obj.rows) && obj.rows) ||
    [];
  const total =
    typeof obj.total === 'number'
      ? obj.total
      : typeof obj.total_count === 'number'
        ? obj.total_count
        : list.length;
  return {
    items: list as T[],
    total,
    page: typeof obj.page === 'number' ? obj.page : page,
    page_size: typeof obj.page_size === 'number' ? obj.page_size : pageSize,
  };
}

function buildQuery(params: Record<string, string | number | boolean | undefined>): string {
  const sp = new URLSearchParams();
  Object.entries(params).forEach(([k, v]) => {
    if (v !== undefined && v !== '' && v !== false) {
      sp.set(k, String(v));
    }
  });
  const str = sp.toString();
  return str ? `?${str}` : '';
}

async function apiRequestWithSignal<T>(
  path: string,
  signal?: AbortSignal,
  init: RequestInit = {},
): Promise<T> {
  try {
    return await apiRequest<T>(path, signal ? { ...init, signal } : init);
  } catch (err) {
    if (signal?.aborted) {
      const abortErr = new Error('Request aborted');
      abortErr.name = 'AbortError';
      throw abortErr;
    }
    throw err;
  }
}

function normalizeMaterialDetail(raw: unknown): MaterialDetailDto {
  const obj = (raw && typeof raw === 'object' ? raw : {}) as Record<string, unknown>;
  const mat =
    obj.material && typeof obj.material === 'object'
      ? (obj.material as Record<string, unknown>)
      : obj;
  const minMax =
    obj.min_max && typeof obj.min_max === 'object'
      ? (obj.min_max as Record<string, unknown>)
      : obj;
  const stock =
    obj.stock && typeof obj.stock === 'object'
      ? (obj.stock as Record<string, unknown>)
      : obj;

  const workshopsRaw =
    (Array.isArray(obj.workshops) && obj.workshops) ||
    (Array.isArray(obj.workshop_usages) && obj.workshop_usages) ||
    (Array.isArray(obj.usages) && obj.usages) ||
    [];

  const h1 = Number(stock.ton_kho_h1 ?? obj.ton_kho_h1 ?? 0);
  const h2 = Number(stock.ton_kho_h2 ?? obj.ton_kho_h2 ?? 0);
  const minQty = Number(minMax.min_qty ?? obj.min_qty ?? 0);
  const tongTon = Number(stock.tong_ton_kho ?? obj.tong_ton_kho ?? h1 + h2);
  const chenhLech = Number(obj.chenh_lech_min ?? tongTon - minQty);
  const isBelowMin =
    typeof obj.is_below_min === 'boolean' ? obj.is_below_min : tongTon < minQty;
  const suggested = Number(obj.suggested_order_qty ?? Math.max(0, minQty - tongTon));

  return {
    ma_vat_tu: String(mat.ma_vat_tu ?? obj.ma_vat_tu ?? ''),
    stt: (mat.stt ?? obj.stt ?? null) as number | null,
    ten_vat_tu: String(mat.ten_vat_tu ?? obj.ten_vat_tu ?? ''),
    dac_diem_ky_thuat: (mat.dac_diem_ky_thuat ?? obj.dac_diem_ky_thuat ?? null) as string | null,
    nha_san_xuat: (mat.nha_san_xuat ?? obj.nha_san_xuat ?? null) as string | null,
    don_vi: String(mat.don_vi ?? obj.don_vi ?? ''),
    tong_thiet_bi_su_dung: (mat.tong_thiet_bi_su_dung ??
      obj.tong_thiet_bi_su_dung ??
      null) as string | null,
    min_qty: (minMax.min_qty ?? obj.min_qty ?? 0) as number | string,
    max_qty: (minMax.max_qty ?? obj.max_qty ?? 0) as number | string,
    ton_kho_h1: (stock.ton_kho_h1 ?? obj.ton_kho_h1 ?? 0) as number | string,
    ton_kho_h2: (stock.ton_kho_h2 ?? obj.ton_kho_h2 ?? 0) as number | string,
    tong_ton_kho: (stock.tong_ton_kho ?? obj.tong_ton_kho ?? tongTon) as number | string,
    chenh_lech_min: (obj.chenh_lech_min ?? chenhLech) as number | string,
    is_below_min: isBelowMin,
    suggested_order_qty: (obj.suggested_order_qty ?? suggested) as number | string,
    can_edit_h1: typeof obj.can_edit_h1 === 'boolean' ? obj.can_edit_h1 : undefined,
    can_edit_h2: typeof obj.can_edit_h2 === 'boolean' ? obj.can_edit_h2 : undefined,
    workshops: workshopsRaw as WorkshopUsageRowDto[],
    created_at: (mat.created_at ?? obj.created_at ?? null) as string | null,
    updated_at: (mat.updated_at ?? obj.updated_at ?? null) as string | null,
  };
}

export const wmsApi = {
  /* === AUTH === */
  login(body: LoginRequest): Promise<LoginResponse> {
    return apiRequest<LoginResponse>('/api/v1/auth/login', {
      method: 'POST',
      body: JSON.stringify(body),
    });
  },

  me(): Promise<AuthMeResponse> {
    return apiRequest<AuthMeResponse>('/api/v1/auth/me');
  },

  /* === DASHBOARD SUMMARY (07_DATABASE_UD) === */
  getDashboardSummary(warehouse?: WarehouseFilter): Promise<DashboardSummaryDto> {
    const qs = buildQuery({
      warehouse: warehouse && warehouse !== 'ALL' ? warehouse : undefined,
    });
    return apiRequest<DashboardSummaryDto>(`/api/v1/dashboard/summary${qs}`);
  },

  /* === OVERVIEW (v_spare_parts_overview) === */
  async getOverview(query: OverviewQuery = {}, signal?: AbortSignal): Promise<OverviewPagedResponse> {
    const page = query.page ?? 1;
    const pageSize = query.page_size ?? 50;
    const qs = buildQuery({
      q: query.q,
      workshop: query.workshop,
      below_min_only: query.below_min_only,
      warehouse: query.warehouse && query.warehouse !== 'ALL' ? query.warehouse : undefined,
      page,
      page_size: pageSize,
    });
    const raw = await apiRequestWithSignal<unknown>(`/api/v1/overview${qs}`, signal);
    const paged = normalizePaged<SparePartOverviewDto>(raw, page, pageSize);
    const obj = (raw && typeof raw === 'object' ? raw : {}) as Record<string, unknown>;
    return {
      ...paged,
      can_edit_h1: typeof obj.can_edit_h1 === 'boolean' ? obj.can_edit_h1 : undefined,
      can_edit_h2: typeof obj.can_edit_h2 === 'boolean' ? obj.can_edit_h2 : undefined,
    };
  },

  /* === THE KHO TONG (v_the_kho_tong) === */
  async getTheKhoTong(
    params?: {
      q?: string;
      codes?: string[];
      warehouse?: WarehouseFilter;
      page?: number;
      page_size?: number;
    },
    signal?: AbortSignal,
  ): Promise<TheKhoTongListResponse> {
    const page = params?.page ?? 1;
    const pageSize = params?.page_size ?? 50;
    const qs = buildQuery({
      q: params?.q,
      codes: params?.codes && params.codes.length > 0 ? params.codes.join(',') : undefined,
      warehouse: params?.warehouse && params.warehouse !== 'ALL' ? params.warehouse : undefined,
      page,
      page_size: pageSize,
    });
    const raw = await apiRequestWithSignal<unknown>(`/api/v1/the-kho-tong${qs}`, signal);
    const paged = normalizePaged<TheKhoTongRowDto>(raw, page, pageSize);
    const obj = (raw && typeof raw === 'object' ? raw : {}) as Record<string, unknown>;
    return {
      ...paged,
      can_edit_h1: Boolean(obj.can_edit_h1),
      can_edit_h2: Boolean(obj.can_edit_h2),
    };
  },

  /* === MATERIALS MASTER, WORKSHOPS ALLOCATION & MIN/MAX === */
  createMaterial(body: CreateMaterialRequest): Promise<MaterialDetailDto> {
    return apiRequest<unknown>('/api/v1/materials', {
      method: 'POST',
      body: JSON.stringify(body),
    }).then(normalizeMaterialDetail);
  },

  async getMaterialDetail(maVatTu: string): Promise<MaterialDetailDto> {
    const raw = await apiRequest<unknown>(`/api/v1/materials/${encodeURIComponent(maVatTu)}`);
    return normalizeMaterialDetail(raw);
  },

  updateMaterial(maVatTu: string, body: UpdateMaterialRequest): Promise<MaterialDetailDto> {
    return apiRequest<unknown>(`/api/v1/materials/${encodeURIComponent(maVatTu)}`, {
      method: 'PATCH',
      body: JSON.stringify(body),
    }).then(normalizeMaterialDetail);
  },

  updateMaterialWorkshops(
    maVatTu: string,
    usages: UpdateWorkshopUsageItem[],
  ): Promise<MaterialDetailDto> {
    return apiRequest<unknown>(`/api/v1/materials/${encodeURIComponent(maVatTu)}/workshops`, {
      method: 'PUT',
      body: JSON.stringify({ usages }),
    }).then(normalizeMaterialDetail);
  },

  updateMaterialMinMax(maVatTu: string, body: UpdateMinMaxRequest): Promise<unknown> {
    return apiRequest(`/api/v1/materials/${encodeURIComponent(maVatTu)}/min-max`, {
      method: 'PUT',
      body: JSON.stringify(body),
    });
  },

  /* === WAREHOUSE STOCK & METADATA (H1 / H2 RBAC) === */
  updateWarehouseH1(
    ma_vat_tu: string,
    payload: UpdateWarehouseH1Payload,
  ): Promise<WarehouseStockUpdateResponse> {
    return apiRequest<WarehouseStockUpdateResponse>(
      `/api/v1/warehouses/h1/${encodeURIComponent(ma_vat_tu)}`,
      {
        method: 'PATCH',
        body: JSON.stringify(payload),
      },
    );
  },

  updateWarehouseH2(
    ma_vat_tu: string,
    payload: UpdateWarehouseH2Payload,
  ): Promise<WarehouseStockUpdateResponse> {
    return apiRequest<WarehouseStockUpdateResponse>(
      `/api/v1/warehouses/h2/${encodeURIComponent(ma_vat_tu)}`,
      {
        method: 'PATCH',
        body: JSON.stringify(payload),
      },
    );
  },

  updateWarehouseStockH1(
    maVatTu: string,
    tonKhoH1: number,
    reason?: string,
  ): Promise<WarehouseStockUpdateResponse> {
    return wmsApi.updateWarehouseH1(maVatTu, {
      ton_kho_h1: tonKhoH1,
      reason: reason || undefined,
    });
  },

  updateWarehouseStockH2(
    maVatTu: string,
    tonKhoH2: number,
    reason?: string,
  ): Promise<WarehouseStockUpdateResponse> {
    return wmsApi.updateWarehouseH2(maVatTu, {
      ton_kho_h2: tonKhoH2,
      reason: reason || undefined,
    });
  },

  /* === ORDERS (BELOW_MIN & ENGINEER_REQUEST) === */
  async getOrders(
    params?: {
      order_type?: string;
      tinh_trang_xu_ly?: string;
      kho_yeu_cau?: string;
      warehouse?: WarehouseFilter;
      muc_do_uu_tien?: number;
      q?: string;
      mine?: boolean;
      page?: number;
      page_size?: number;
    },
    signal?: AbortSignal,
  ): Promise<PagedResponse<OrderDto>> {
    const page = params?.page ?? 1;
    const pageSize = params?.page_size ?? 50;
    const qs = buildQuery({
      order_type: params?.order_type,
      tinh_trang_xu_ly: params?.tinh_trang_xu_ly,
      kho_yeu_cau: params?.kho_yeu_cau,
      warehouse: params?.warehouse && params.warehouse !== 'ALL' ? params.warehouse : undefined,
      muc_do_uu_tien: params?.muc_do_uu_tien,
      q: params?.q,
      mine: params?.mine,
      page,
      page_size: pageSize,
    });
    const raw = await apiRequestWithSignal<unknown>(`/api/v1/orders${qs}`, signal);
    return normalizePaged<OrderDto>(raw, page, pageSize);
  },

  createOrder(payload: CreateOrderPayload): Promise<OrderDto> {
    return apiRequest<OrderDto>('/api/v1/orders', {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },

  scanBelowMinOrders(payload: ScanBelowMinPayload): Promise<ScanBelowMinResponse> {
    return apiRequest<ScanBelowMinResponse>('/api/v1/orders/scan-below-min', {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },

  updateOrder(orderId: number, payload: UpdateOrderPayload): Promise<OrderDto> {
    return apiRequest<OrderDto>(`/api/v1/orders/${encodeURIComponent(String(orderId))}`, {
      method: 'PATCH',
      body: JSON.stringify(payload),
    });
  },

  /* === SMART EXCEL IMPORT & ADMIN CORE RESET === */
  resetCoreData(confirm_code: string, reason: string): Promise<ResetCoreDataResponse> {
    return apiRequest<ResetCoreDataResponse>('/api/v1/admin/reset-core-data', {
      method: 'POST',
      body: JSON.stringify({ confirm_code, reason }),
    });
  },

  previewExcelImport(
    file: File,
    sourceType?: string,
    columnMapping?: Record<string, string>,
  ): Promise<ImportPreviewResponse> {
    const form = new FormData();
    form.append('file', file);
    if (sourceType && sourceType !== 'AUTO') {
      form.append('source_type', sourceType);
    }
    if (columnMapping && Object.keys(columnMapping).length > 0) {
      const serialized = JSON.stringify(columnMapping);
      form.append('column_mapping_json', serialized);
      form.append('column_mapping', serialized);
    }
    return apiRequest<ImportPreviewResponse>('/api/v1/imports/preview', {
      method: 'POST',
      body: form,
    });
  },

  simulateExcelImport(
    file: File,
    opts?: {
      sourceType?: string;
      columnMapping?: Record<string, string>;
      resetBeforeImport?: boolean;
    },
  ): Promise<ImportSimulationResponse> {
    const form = new FormData();
    form.append('file', file);
    if (opts?.sourceType && opts.sourceType !== 'AUTO') {
      form.append('source_type', opts.sourceType);
    }
    if (opts?.columnMapping && Object.keys(opts.columnMapping).length > 0) {
      const serialized = JSON.stringify(opts.columnMapping);
      form.append('column_mapping_json', serialized);
    }
    if (opts?.resetBeforeImport !== undefined) {
      form.append('reset_before_import', opts.resetBeforeImport ? 'true' : 'false');
    }
    return apiRequest<ImportSimulationResponse>('/api/v1/imports/simulate', {
      method: 'POST',
      body: form,
    });
  },

  executeExcelImport(
    file: File,
    opts: {
      sourceType?: string;
      columnMapping?: Record<string, string>;
      resetBeforeImport?: boolean;
      previewToken: string;
      userApproved: boolean;
    },
  ): Promise<ImportExecuteResponse> {
    const form = new FormData();
    form.append('file', file);
    if (opts.sourceType && opts.sourceType !== 'AUTO') {
      form.append('source_type', opts.sourceType);
    }
    if (opts.columnMapping && Object.keys(opts.columnMapping).length > 0) {
      const serialized = JSON.stringify(opts.columnMapping);
      form.append('column_mapping_json', serialized);
    }
    if (opts.resetBeforeImport !== undefined) {
      form.append('reset_before_import', opts.resetBeforeImport ? 'true' : 'false');
    }
    form.append('preview_token', opts.previewToken);
    form.append('user_approved', opts.userApproved ? 'true' : 'false');
    return apiRequest<ImportExecuteResponse>('/api/v1/imports/execute', {
      method: 'POST',
      body: form,
    });
  },

  async getImportBatches(page = 1, pageSize = 20): Promise<PagedResponse<ImportBatchDto>> {
    const qs = buildQuery({ page, page_size: pageSize });
    const raw = await apiRequest<unknown>(`/api/v1/imports/batches${qs}`);
    return normalizePaged<ImportBatchDto>(raw, page, pageSize);
  },

  /* === DUPLICATE MATERIAL QUEUE & PENDING CODE MATERIALS === */
  async getDuplicates(
    params?: {
      status?: string;
      conflict_type?: string;
      batch_id?: number;
      q?: string;
      warehouse?: WarehouseFilter;
    },
    signal?: AbortSignal,
  ): Promise<DuplicateQueueListResponse> {
    const qs = buildQuery({
      status: params?.status,
      conflict_type: params?.conflict_type,
      batch_id: params?.batch_id,
      q: params?.q,
      warehouse: params?.warehouse && params.warehouse !== 'ALL' ? params.warehouse : undefined,
    });
    const raw = await apiRequestWithSignal<unknown>(`/api/v1/duplicates${qs}`, signal);
    const obj = (raw && typeof raw === 'object' ? raw : {}) as Record<string, unknown>;
    const items = (Array.isArray(obj.items) ? obj.items : []) as DuplicateMaterialQueueDto[];
    return {
      total: typeof obj.total === 'number' ? obj.total : items.length,
      pending_count:
        typeof obj.pending_count === 'number'
          ? obj.pending_count
          : items.filter((item) => item.resolution_status === 'PENDING').length,
      items,
    };
  },

  resolveDuplicateGroup(
    payload: ResolveDuplicateGroupPayload,
  ): Promise<{ resolved_count: number; resolution_action: string; target_ma_vat_tu: string | null }> {
    return apiRequest('/api/v1/duplicates/resolve-group', {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },

  resolveDuplicateBulk(payload: ResolveDuplicateBulkPayload): Promise<ResolveDuplicateBulkResponse> {
    return apiRequest<ResolveDuplicateBulkResponse>('/api/v1/duplicates/resolve-bulk', {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },

  createDuplicate(body: CreateDuplicateRequest): Promise<DuplicateStagingDto> {
    return apiRequest<DuplicateStagingDto>('/api/v1/duplicates', {
      method: 'POST',
      body: JSON.stringify(body),
    });
  },

  resolveDuplicate(
    stagingId: number | string,
    body: { status: 'RESOLVED' | 'REJECTED'; admin_note: string },
  ): Promise<DuplicateStagingDto> {
    return apiRequest<DuplicateStagingDto>(
      `/api/v1/duplicates/${encodeURIComponent(String(stagingId))}/resolve`,
      {
        method: 'PATCH',
        body: JSON.stringify(body),
      },
    );
  },

  async getPendingCodes(
    params?: {
      status?: string;
      issue_type?: string;
      batch_id?: number;
      q?: string;
      warehouse?: WarehouseFilter;
    },
    signal?: AbortSignal,
  ): Promise<PendingCodeListResponse> {
    const qs = buildQuery({
      status: params?.status,
      issue_type: params?.issue_type,
      batch_id: params?.batch_id,
      q: params?.q,
      warehouse: params?.warehouse && params.warehouse !== 'ALL' ? params.warehouse : undefined,
    });
    const raw = await apiRequestWithSignal<unknown>(`/api/v1/pending-codes${qs}`, signal);
    const obj = (raw && typeof raw === 'object' ? raw : {}) as Record<string, unknown>;
    const items = (Array.isArray(obj.items) ? obj.items : []) as PendingCodeMaterialDto[];
    return {
      total: typeof obj.total === 'number' ? obj.total : items.length,
      pending_count:
        typeof obj.pending_count === 'number'
          ? obj.pending_count
          : items.filter((item) => item.status === 'PENDING').length,
      items,
    };
  },

  assignPendingCode(
    pendingId: number,
    payload: AssignPendingCodePayload,
  ): Promise<PendingCodeMaterialDto> {
    return apiRequest<PendingCodeMaterialDto>(
      `/api/v1/pending-codes/${encodeURIComponent(String(pendingId))}/assign`,
      {
        method: 'POST',
        body: JSON.stringify(payload),
      },
    );
  },

  cancelPendingCode(pendingId: number, note?: string): Promise<PendingCodeMaterialDto> {
    return apiRequest<PendingCodeMaterialDto>(
      `/api/v1/pending-codes/${encodeURIComponent(String(pendingId))}/cancel`,
      {
        method: 'PATCH',
        body: JSON.stringify({ note: note ?? null }),
      },
    );
  },

  /* === PENDING MIN/MAX QUEUE (BỔ SUNG MIN/MAX) === */
  async getPendingMinMax(
    params?: {
      status?: string;
      warehouse?: WarehouseFilter;
      q?: string;
      page?: number;
      page_size?: number;
    },
    signal?: AbortSignal,
  ): Promise<PendingMinMaxListResponse> {
    const qs = buildQuery({
      status: params?.status,
      warehouse: params?.warehouse && params.warehouse !== 'ALL' ? params.warehouse : undefined,
      q: params?.q,
      page: params?.page ?? 1,
      page_size: params?.page_size ?? 50,
    });
    return apiRequestWithSignal<PendingMinMaxListResponse>(`/api/v1/pending-minmax${qs}`, signal);
  },

  resolvePendingMinMax(
    minmaxId: number,
    payload: ResolvePendingMinMaxPayload,
  ): Promise<PendingMinMaxMaterialDto> {
    return apiRequest<PendingMinMaxMaterialDto>(
      `/api/v1/pending-minmax/${encodeURIComponent(String(minmaxId))}/resolve`,
      {
        method: 'POST',
        body: JSON.stringify(payload),
      },
    );
  },

  bulkResolvePendingMinMax(
    payload: BulkResolvePendingMinMaxPayload,
  ): Promise<BulkResolvePendingMinMaxResponse> {
    return apiRequest<BulkResolvePendingMinMaxResponse>('/api/v1/pending-minmax/resolve-bulk', {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },

  cancelPendingMinMax(minmaxId: number, note?: string): Promise<PendingMinMaxMaterialDto> {
    return apiRequest<PendingMinMaxMaterialDto>(
      `/api/v1/pending-minmax/${encodeURIComponent(String(minmaxId))}/cancel`,
      {
        method: 'PATCH',
        body: JSON.stringify({ note: note ?? null }),
      },
    );
  },

  /* === AUDIT LOGS === */
  async getAuditLogs(params: {
    action?: string;
    q?: string;
    warehouse?: WarehouseFilter;
    from_date?: string;
    to_date?: string;
    page?: number;
    page_size?: number;
  } = {}): Promise<PagedResponse<AuditLogDto>> {
    const page = params.page ?? 1;
    const pageSize = params.page_size ?? 50;
    const qs = buildQuery({
      action: params.action,
      q: params.q,
      warehouse: params.warehouse && params.warehouse !== 'ALL' ? params.warehouse : undefined,
      from_date: params.from_date || undefined,
      to_date: params.to_date || undefined,
      page,
      page_size: pageSize,
    });
    const raw = await apiRequest<unknown>(`/api/v1/audit-logs${qs}`);
    return normalizePaged<AuditLogDto>(raw, page, pageSize);
  },

  /* === DAILY STAFF TASKS (QUẢN LÝ CÔNG VIỆC HÀNG NGÀY) === */
  getDailyTasks(
    params?: {
      user_id?: string;
      work_date?: string;
      from_date?: string;
      to_date?: string;
      warehouse?: WarehouseFilter;
      schedule_status?: string;
      q?: string;
    },
    signal?: AbortSignal,
  ): Promise<DailyTasksListResponse> {
    const qs = buildQuery({
      user_id: params?.user_id,
      work_date: params?.work_date,
      from_date: params?.from_date || undefined,
      to_date: params?.to_date || undefined,
      warehouse: params?.warehouse && params.warehouse !== 'ALL' ? params.warehouse : undefined,
      schedule_status: params?.schedule_status && params.schedule_status !== 'ALL' ? params.schedule_status : undefined,
      q: params?.q,
    });
    return apiRequestWithSignal<DailyTasksListResponse>(`/api/v1/daily-tasks${qs}`, signal);
  },

  createDailyTask(payload: CreateDailyTaskPayload): Promise<StaffDailyTaskDto> {
    return apiRequest<StaffDailyTaskDto>('/api/v1/daily-tasks', {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },

  updateDailyTask(taskId: number, payload: UpdateDailyTaskPayload): Promise<StaffDailyTaskDto> {
    return apiRequest<StaffDailyTaskDto>(`/api/v1/daily-tasks/${encodeURIComponent(String(taskId))}`, {
      method: 'PATCH',
      body: JSON.stringify(payload),
    });
  },

  deleteDailyTask(taskId: number, reason?: string): Promise<{ deleted: boolean; task_id: number }> {
    const qs = buildQuery({ reason: reason?.trim() || undefined });
    return apiRequest<{ deleted: boolean; task_id: number }>(
      `/api/v1/daily-tasks/${encodeURIComponent(String(taskId))}${qs}`,
      { method: 'DELETE' },
    );
  },

  /* === WORKSHOPS (BS, PS, ASS, QC, ME...) === */
  async getWorkshops(): Promise<WorkshopDto[]> {
    const raw = await apiRequest<unknown>('/api/v1/workshops');
    return normalizePaged<WorkshopDto>(raw, 1, 100).items;
  },

  createWorkshop(body: {
    workshop_code: string;
    workshop_name: string;
    sort_order?: number;
    is_active?: boolean;
  }): Promise<WorkshopDto> {
    return apiRequest<WorkshopDto>('/api/v1/workshops', {
      method: 'POST',
      body: JSON.stringify(body),
    });
  },

  patchWorkshop(
    workshopCode: string,
    body: Partial<{ workshop_name: string; sort_order: number; is_active: boolean }>,
  ): Promise<WorkshopDto> {
    return apiRequest<WorkshopDto>(`/api/v1/workshops/${encodeURIComponent(workshopCode)}`, {
      method: 'PATCH',
      body: JSON.stringify(body),
    });
  },

  /* === ADMIN: USERS & DEVICES === */
  async getAdminUsers(): Promise<AdminUserDto[]> {
    const raw = await apiRequest<unknown>('/api/v1/admin/users');
    return normalizePaged<AdminUserDto>(raw, 1, 200).items;
  },

  createAdminUser(body: {
    username: string;
    password: string;
    full_name: string;
    role: UserRole;
    home_plant_code: PlantScope;
  }): Promise<AdminUserDto> {
    return apiRequest<AdminUserDto>('/api/v1/admin/users', {
      method: 'POST',
      body: JSON.stringify(body),
    });
  },

  patchAdminUser(
    userId: string,
    body: Partial<{
      full_name: string;
      role: UserRole;
      home_plant_code: PlantScope;
      is_active: boolean;
    }>,
  ): Promise<AdminUserDto> {
    return apiRequest<AdminUserDto>(`/api/v1/admin/users/${userId}`, {
      method: 'PATCH',
      body: JSON.stringify(body),
    });
  },

  async getAdminDevices(): Promise<AdminDeviceDto[]> {
    const raw = await apiRequest<unknown>('/api/v1/admin/devices');
    return normalizePaged<AdminDeviceDto>(raw, 1, 200).items;
  },

  createAdminDevice(body: {
    device_fingerprint: string;
    device_name: string;
    plant_code?: PlantScope | null;
    approval_status?: 'APPROVED' | 'PENDING' | 'REVOKED';
  }): Promise<AdminDeviceDto> {
    return apiRequest<AdminDeviceDto>('/api/v1/admin/devices', {
      method: 'POST',
      body: JSON.stringify(body),
    });
  },

  patchAdminDevice(
    deviceId: string,
    body: Partial<{
      approval_status: 'APPROVED' | 'REVOKED' | 'PENDING';
      plant_code: PlantScope | null;
    }>,
  ): Promise<AdminDeviceDto> {
    return apiRequest<AdminDeviceDto>(`/api/v1/admin/devices/${deviceId}`, {
      method: 'PATCH',
      body: JSON.stringify(body),
    });
  },

  /* === EXECUTIVE EXCEL (.XLSX) REPORT EXPORTS === */
  exportTheKhoTongXlsx(params?: {
    q?: string;
    warehouse?: 'ALL' | 'H1' | 'H2';
  }): Promise<{ blob: Blob; filename: string }> {
    const scope = params?.warehouse ?? 'ALL';
    const qs = buildQuery({ q: params?.q, warehouse: scope });
    const prefix =
      scope === 'H1'
        ? 'THE_KHO_H1_HTMV1'
        : scope === 'H2'
          ? 'THE_KHO_H2_HTMV2'
          : 'THE_KHO_TONG_H1_H2';
    const fallback = `${prefix}_${new Date().toISOString().slice(0, 10)}.xlsx`;
    return apiDownload(`/api/v1/reports/the-kho-tong/export-xlsx${qs}`, fallback);
  },

  exportBelowMinXlsx(params?: {
    q?: string;
    workshop?: string;
    warehouse?: WarehouseFilter;
  }): Promise<{ blob: Blob; filename: string }> {
    const scope = params?.warehouse ?? 'ALL';
    const qs = buildQuery({
      q: params?.q,
      workshop: params?.workshop,
      warehouse: scope,
    });
    const suffix = scope === 'H1' ? '_H1' : scope === 'H2' ? '_H2' : '_H1_H2';
    const fallback = `BAO_CAO_VAT_TU_DUOI_MIN${suffix}_${new Date().toISOString().slice(0, 10)}.xlsx`;
    return apiDownload(`/api/v1/reports/below-min/export-xlsx${qs}`, fallback);
  },

  exportPendingMinMaxXlsx(params?: {
    q?: string;
    warehouse?: WarehouseFilter;
  }): Promise<{ blob: Blob; filename: string }> {
    const scope = params?.warehouse ?? 'ALL';
    const qs = buildQuery({
      q: params?.q,
      warehouse: scope,
    });
    const suffix = scope === 'H1' ? '_H1' : scope === 'H2' ? '_H2' : '_H1_H2';
    const fallback = `DANH_SACH_BO_SUNG_MIN_MAX${suffix}_${new Date().toISOString().slice(0, 10)}.xlsx`;
    return apiDownload(`/api/v1/reports/pending-minmax/export-xlsx${qs}`, fallback);
  },

  exportDailyTasksXlsx(params?: {
    user_id?: string;
    from_date?: string;
    to_date?: string;
    warehouse?: WarehouseFilter;
    schedule_status?: string;
    q?: string;
  }): Promise<{ blob: Blob; filename: string }> {
    const scope = params?.warehouse ?? 'ALL';
    const qs = buildQuery({
      user_id: params?.user_id || undefined,
      from_date: params?.from_date || undefined,
      to_date: params?.to_date || undefined,
      warehouse: scope,
      schedule_status:
        params?.schedule_status && params.schedule_status !== 'ALL'
          ? params.schedule_status
          : undefined,
      q: params?.q || undefined,
    });
    const fallback = `BAO_CAO_CONG_VIEC_NHAN_SU_${new Date().toISOString().slice(0, 10)}.xlsx`;
    return apiDownload(`/api/v1/reports/daily-tasks/export-xlsx${qs}`, fallback);
  },

  exportAuditLogsXlsx(params?: {
    action?: string;
    q?: string;
    warehouse?: WarehouseFilter;
    from_date?: string;
    to_date?: string;
  }): Promise<{ blob: Blob; filename: string }> {
    const scope = params?.warehouse ?? 'ALL';
    const qs = buildQuery({
      action: params?.action || undefined,
      q: params?.q || undefined,
      warehouse: scope,
      from_date: params?.from_date || undefined,
      to_date: params?.to_date || undefined,
    });
    const fallback = `NHAT_KY_THAO_TAC_KHO_${new Date().toISOString().slice(0, 10)}.xlsx`;
    return apiDownload(`/api/v1/reports/audit-logs/export-xlsx${qs}`, fallback);
  },

  getPurchaseOrderPreview(
    params: {
      plant: 'H1' | 'H2';
      q?: string;
      priority?: 1 | 2 | 3;
    },
    signal?: AbortSignal,
  ): Promise<PurchaseOrderPreviewResponse> {
    const qs = buildQuery({
      plant: params.plant,
      q: params.q,
      priority: params.priority,
    });
    return apiRequestWithSignal<PurchaseOrderPreviewResponse>(
      `/api/v1/reports/purchase-order/preview${qs}`,
      signal,
    );
  },

  exportPurchaseOrderXlsx(params: {
    plant: 'H1' | 'H2';
    purpose?: PurchaseOrderPurpose;
    priority?: 1 | 2 | 3;
    q?: string;
  }): Promise<{ blob: Blob; filename: string }> {
    const qs = buildQuery({
      plant: params.plant,
      purpose: params.purpose && params.purpose !== 'NONE' ? params.purpose : undefined,
      priority: params.priority,
      q: params.q,
    });
    const now = new Date();
    const dd = String(now.getDate()).padStart(2, '0');
    const mm = String(now.getMonth() + 1).padStart(2, '0');
    const yy = String(now.getFullYear()).slice(-2);
    const plantTag = params.plant === 'H1' ? 'HTMV1' : 'HTMV2';
    const fallback = `MEYCMH${dd}${mm}${yy} - ${plantTag}.xlsx`;
    return apiDownload(`/api/v1/reports/purchase-order/export-xlsx${qs}`, fallback);
  },
};
