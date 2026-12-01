using Npgsql;
using NpgsqlTypes;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Data;
using WmsDemo.Infrastructure.Services;

namespace WmsDemo.Infrastructure.Repositories;

public sealed class DuplicateStagingRepository(IDbConnectionFactory dbFactory)
{
    public async Task<(int Total, int PendingCount, IReadOnlyList<DuplicateMaterialQueueDto> Items)> GetDuplicatesAsync(
        string? status,
        string? conflictType,
        long? batchId,
        string? q,
        CancellationToken ct = default,
        int page = 1,
        int pageSize = 200,
        string? warehouse = null)
    {
        int safePage = Math.Max(1, page);
        int safeSize = Math.Clamp(pageSize, 1, 500);
        int offset = (safePage - 1) * safeSize;

        var where = new List<string>();
        var parameters = new List<(string Name, object Value)>();

        string? dupScopeSql = WarehouseScopeFilter.BuildStagingQueueScopeSql(warehouse, "d", "b");
        if (dupScopeSql is not null)
        {
            where.Add(dupScopeSql);
        }

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            where.Add("UPPER(d.resolution_status) = UPPER(@status)");
            parameters.Add(("status", status.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(conflictType) && !string.Equals(conflictType.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            where.Add("UPPER(d.conflict_type) = UPPER(@conflict_type)");
            parameters.Add(("conflict_type", conflictType.Trim()));
        }

        if (batchId.HasValue && batchId.Value > 0)
        {
            where.Add("d.batch_id = @batch_id");
            parameters.Add(("batch_id", batchId.Value));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            where.Add("""
                (
                    d.normalized_ma_vat_tu ILIKE @q
                    OR d.raw_ma_vat_tu ILIKE @q
                    OR d.raw_payload::text ILIKE @q
                    OR COALESCE(m.ten_vat_tu, '') ILIKE @q
                )
                """);
            parameters.Add(("q", $"%{q.Trim()}%"));
        }

        string whereClause = where.Count > 0 ? $"WHERE {string.Join(" AND ", where)}" : string.Empty;

        string pendingSql = dupScopeSql is not null
            ? $"""
               SELECT COUNT(*)::int
               FROM duplicate_material_queue d
               LEFT JOIN import_batches b ON b.batch_id = d.batch_id
               WHERE d.resolution_status = 'PENDING' AND {dupScopeSql};
               """
            : "SELECT COUNT(*)::int FROM duplicate_material_queue WHERE resolution_status = 'PENDING';";

        string countSql = $"""
            SELECT COUNT(*)::int
            FROM duplicate_material_queue d
            LEFT JOIN import_batches b ON b.batch_id = d.batch_id
            LEFT JOIN materials m ON m.ma_vat_tu = COALESCE(d.existing_ma_vat_tu, d.normalized_ma_vat_tu)
            {whereClause};
            """;

        string dataSql = $"""
            SELECT
                d.queue_id,
                d.batch_id,
                d.source_row_number,
                d.raw_ma_vat_tu,
                d.normalized_ma_vat_tu,
                d.conflict_type,
                d.existing_ma_vat_tu,
                m.ma_vat_tu AS ex_ma,
                m.ten_vat_tu AS ex_ten,
                m.don_vi AS ex_dv,
                m.nha_san_xuat AS ex_nsx,
                d.raw_payload::text,
                d.resolution_status,
                d.resolution_action,
                d.target_ma_vat_tu,
                d.resolution_note,
                d.resolved_by,
                d.resolved_at,
                d.created_at,
                b.file_name,
                b.source_type,
                COALESCE(gc.total_cnt, 1) AS group_total_cnt,
                COALESCE(gc.pending_cnt, 0) AS group_pending_cnt,
                m.dac_diem_ky_thuat AS ex_ddkt,
                h1.ton_kho_h1 AS ex_h1,
                h2.ton_kho_h2 AS ex_h2,
                mm.min_qty AS ex_min,
                mm.max_qty AS ex_max,
                h1.vi_tri AS ex_h1_vt,
                h2.vi_tri AS ex_h2_vt,
                h1.nguoi_dat AS ex_h1_nd,
                h2.nguoi_dat AS ex_h2_nd,
                h1.muc_dich AS ex_h1_md,
                h2.muc_dich AS ex_h2_md,
                (
                    SELECT string_agg(w.workshop_code, ', ' ORDER BY w.workshop_code)
                    FROM material_workshop_usage w
                    WHERE w.ma_vat_tu = m.ma_vat_tu
                      AND (w.thiet_bi_su_dung_qty > 0 OR w.sl_thuc_te_qty > 0)
                ) AS ex_ws,
                EXISTS (SELECT 1 FROM material_plant_profiles p1 WHERE p1.ma_vat_tu = m.ma_vat_tu AND p1.plant_code = 'H1') AS ex_has_h1,
                EXISTS (SELECT 1 FROM material_plant_profiles p2 WHERE p2.ma_vat_tu = m.ma_vat_tu AND p2.plant_code = 'H2') AS ex_has_h2
            FROM duplicate_material_queue d
            LEFT JOIN import_batches b ON b.batch_id = d.batch_id
            LEFT JOIN (
                SELECT
                    normalized_ma_vat_tu,
                    COUNT(*)::int AS total_cnt,
                    COUNT(*) FILTER (WHERE resolution_status = 'PENDING')::int AS pending_cnt
                FROM duplicate_material_queue
                GROUP BY normalized_ma_vat_tu
            ) gc ON gc.normalized_ma_vat_tu = d.normalized_ma_vat_tu
            LEFT JOIN materials m ON m.ma_vat_tu = COALESCE(d.existing_ma_vat_tu, d.normalized_ma_vat_tu)
            LEFT JOIN warehouse_h1_stock h1 ON h1.ma_vat_tu = m.ma_vat_tu
            LEFT JOIN warehouse_h2_stock h2 ON h2.ma_vat_tu = m.ma_vat_tu
            LEFT JOIN material_min_max mm ON mm.ma_vat_tu = m.ma_vat_tu
            {whereClause}
            ORDER BY CASE WHEN d.resolution_status = 'PENDING' THEN 0 ELSE 1 END,
                     COALESCE(gc.pending_cnt, 0) DESC,
                     d.normalized_ma_vat_tu ASC,
                     d.batch_id DESC,
                     d.queue_id ASC
            LIMIT @limit OFFSET @offset;
            """;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);

        int pendingCount;
        await using (var pCmd = new NpgsqlCommand(pendingSql, conn))
        {
            pendingCount = Convert.ToInt32(await pCmd.ExecuteScalarAsync(ct));
        }

        int total;
        await using (var cntCmd = new NpgsqlCommand(countSql, conn))
        {
            foreach (var (name, val) in parameters) cntCmd.Parameters.AddWithValue(name, val);
            total = Convert.ToInt32(await cntCmd.ExecuteScalarAsync(ct));
        }

        var items = new List<DuplicateMaterialQueueDto>();
        await using (var cmd = new NpgsqlCommand(dataSql, conn))
        {
            foreach (var (name, val) in parameters) cmd.Parameters.AddWithValue(name, val);
            cmd.Parameters.AddWithValue("limit", safeSize);
            cmd.Parameters.AddWithValue("offset", offset);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                items.Add(MapQueueRow(r));
            }
        }

        return (total, pendingCount, items);
    }

    public async Task<(int ResolvedCount, string ResolutionAction, string? TargetMaVatTu)> ResolveDuplicateGroupAsync(
        ResolveDuplicateGroupRequest req,
        Guid actorUserId,
        string actorUsername,
        string actorFullName,
        CancellationToken ct = default)
    {
        ValidateOverride(req.OverrideData);

        long[] ids = req.QueueIds.Distinct().ToArray();
        string action = req.ResolutionAction.Trim().ToUpperInvariant();
        string actorDisplay = ImportPipelineRepository.Truncate(
            string.IsNullOrWhiteSpace(actorFullName) ? actorUsername : actorFullName, 100) ?? actorUsername;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        List<QueueRowInternal> rows = await LoadQueueRowsForUpdateAsync(conn, tx, ids, ct);
        if (rows.Count == 0)
        {
            throw new BusinessRuleException(
                404,
                ErrorCodes.ErrNotFound,
                "Không tìm thấy bản ghi mã trùng tương ứng trong hàng đợi.");
        }

        if (rows.Any(r => !string.Equals(r.ResolutionStatus, "PENDING", StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessRuleException(
                400,
                ErrorCodes.ErrValidation,
                "Một hoặc nhiều dòng chọn đã được xử lý trước đó (không còn trạng thái PENDING).");
        }

        QueueRowInternal preferredRow = req.PreferredQueueId.HasValue
            ? rows.FirstOrDefault(r => r.QueueId == req.PreferredQueueId.Value) ?? rows[0]
            : rows[0];

        string? targetCode = await ResolveRowsCoreAsync(
            conn, tx, rows, preferredRow, action, req.TargetMaVatTu, req.ResolutionNote,
            req.OverrideData, actorUserId, actorUsername, actorDisplay, ct);

        await tx.CommitAsync(ct);
        return (rows.Count, action, targetCode);
    }

    public async Task<(int ResolvedGroups, int ResolvedRows, IReadOnlyList<string> UpdatedCodes)> ResolveDuplicateBulkAsync(
        ResolveDuplicateBulkRequest req,
        Guid actorUserId,
        string actorUsername,
        string actorFullName,
        CancellationToken ct = default)
    {
        string action = req.ResolutionAction.Trim().ToUpperInvariant();
        if (action == DuplicateResolutionActions.ASSIGN_NEW_CODE)
        {
            throw new BusinessRuleException(
                400,
                ErrorCodes.ErrValidation,
                "Đồng bộ hàng loạt chỉ hỗ trợ MERGE_SUM, MERGE_OVERWRITE hoặc IGNORE.");
        }

        string actorDisplay = ImportPipelineRepository.Truncate(
            string.IsNullOrWhiteSpace(actorFullName) ? actorUsername : actorFullName, 100) ?? actorUsername;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        List<QueueRowInternal> allRows;
        if (req.ApplyAllPending)
        {
            const string loadAllSql = """
                SELECT
                    d.queue_id, d.batch_id, d.source_row_number, d.raw_ma_vat_tu, d.normalized_ma_vat_tu,
                    d.conflict_type, d.existing_ma_vat_tu, d.raw_payload::text, d.resolution_status,
                    b.file_name, b.source_type
                FROM duplicate_material_queue d
                LEFT JOIN import_batches b ON b.batch_id = d.batch_id
                WHERE d.resolution_status = 'PENDING'
                ORDER BY d.normalized_ma_vat_tu ASC, d.queue_id ASC
                FOR UPDATE OF d;
                """;
            allRows = await ReadQueueRowsAsync(conn, tx, loadAllSql, null, ct);
        }
        else
        {
            long[] ids = (req.QueueIds ?? Array.Empty<long>()).Distinct().ToArray();
            if (ids.Length == 0)
            {
                throw new BusinessRuleException(400, ErrorCodes.ErrValidation, "Bắt buộc chọn ít nhất 1 dòng hoặc bật ApplyAllPending.");
            }
            allRows = await LoadQueueRowsForUpdateAsync(conn, tx, ids, ct);
            allRows = allRows.Where(r => string.Equals(r.ResolutionStatus, "PENDING", StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (allRows.Count == 0)
        {
            await tx.CommitAsync(ct);
            return (0, 0, Array.Empty<string>());
        }

        var grouped = allRows
            .GroupBy(r => r.NormalizedMaVatTu, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var updatedCodes = new List<string>(grouped.Count);
        foreach (var grp in grouped)
        {
            var groupRows = grp.ToList();
            string? code = await ResolveRowsCoreAsync(
                conn, tx, groupRows, groupRows[0], action, null, req.ResolutionNote,
                null, actorUserId, actorUsername, actorDisplay, ct);
            if (!string.IsNullOrWhiteSpace(code))
            {
                updatedCodes.Add(code);
            }
        }

        await tx.CommitAsync(ct);
        return (grouped.Count, allRows.Count, updatedCodes);
    }

    private static async Task<string?> ResolveRowsCoreAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        List<QueueRowInternal> rows,
        QueueRowInternal preferredRow,
        string action,
        string? requestedTargetCode,
        string? resolutionNote,
        MaterialUpsertOverrideDto? overrideData,
        Guid actorUserId,
        string actorUsername,
        string actorDisplay,
        CancellationToken ct)
    {
        string? targetCode = null;
        string newStatus = action == DuplicateResolutionActions.IGNORE ? "IGNORED" : "RESOLVED";
        string? resolvedPlant = ResolveTargetPlantForRows(rows, overrideData);

        Dictionary<string, object?>? beforeSnapshot = null;

        if (action == DuplicateResolutionActions.MERGE_SUM)
        {
            // Keep targetCode locked to the normalized duplicate group code unless explicitly valid
            targetCode = !string.IsNullOrWhiteSpace(requestedTargetCode)
                ? ExcelImportPipelineEngine.NormalizeCode(requestedTargetCode)
                : preferredRow.NormalizedMaVatTu;

            if (ExcelImportPipelineEngine.DetectPendingCodeIssue(targetCode) is not null)
            {
                throw new BusinessRuleException(
                    400,
                    ErrorCodes.ErrValidation,
                    "target_ma_vat_tu không hợp lệ (rỗng, mã tạm hoặc mơ hồ).");
            }

            beforeSnapshot = await AuditLogService.LoadMaterialAuditSnapshotAsync(conn, tx, targetCode, ct);

            PayloadMaterialData merged = MergePayloadsSum(rows, preferredRow);

            // If user did not explicitly supply override stock and material already exists in DB,
            // add existing DB stock into MERGE_SUM so existing inventory is preserved when summing.
            if (beforeSnapshot is not null && overrideData?.TonKhoH1 is null && merged.TonKhoH1.HasValue)
            {
                decimal curH1 = Convert.ToDecimal(beforeSnapshot["ton_kho_h1"] ?? 0m);
                merged = merged with { TonKhoH1 = curH1 + merged.TonKhoH1.Value };
            }
            if (beforeSnapshot is not null && overrideData?.TonKhoH2 is null && merged.TonKhoH2.HasValue)
            {
                decimal curH2 = Convert.ToDecimal(beforeSnapshot["ton_kho_h2"] ?? 0m);
                merged = merged with { TonKhoH2 = curH2 + merged.TonKhoH2.Value };
            }

            PayloadMaterialData finalPayload = ImportPipelineRepository.ApplyMaterialOverride(merged, overrideData, resolvedPlant);
            await ImportPipelineRepository.UpsertSingleMaterialFromPayloadAsync(
                conn, tx, targetCode, finalPayload, insertOnly: false, actorUserId, actorUsername, ct, resolvedPlant);
        }
        else if (action == DuplicateResolutionActions.MERGE_OVERWRITE)
        {
            targetCode = !string.IsNullOrWhiteSpace(requestedTargetCode)
                ? ExcelImportPipelineEngine.NormalizeCode(requestedTargetCode)
                : preferredRow.NormalizedMaVatTu;

            if (ExcelImportPipelineEngine.DetectPendingCodeIssue(targetCode) is not null)
            {
                throw new BusinessRuleException(
                    400,
                    ErrorCodes.ErrValidation,
                    "target_ma_vat_tu không hợp lệ (rỗng, mã tạm hoặc mơ hồ).");
            }

            beforeSnapshot = await AuditLogService.LoadMaterialAuditSnapshotAsync(conn, tx, targetCode, ct);

            PayloadMaterialData chosen = ImportPipelineRepository.ParsePayload(preferredRow.RawPayloadJson);
            PayloadMaterialData finalPayload = ImportPipelineRepository.ApplyMaterialOverride(chosen, overrideData, resolvedPlant);
            await ImportPipelineRepository.UpsertSingleMaterialFromPayloadAsync(
                conn, tx, targetCode, finalPayload, insertOnly: false, actorUserId, actorUsername, ct, resolvedPlant);
        }
        else if (action == DuplicateResolutionActions.ASSIGN_NEW_CODE)
        {
            if (string.IsNullOrWhiteSpace(requestedTargetCode))
            {
                throw new BusinessRuleException(
                    400,
                    ErrorCodes.ErrValidation,
                    "Hành động ASSIGN_NEW_CODE bắt buộc nhập target_ma_vat_tu.");
            }

            targetCode = ExcelImportPipelineEngine.NormalizeCode(requestedTargetCode);
            if (ExcelImportPipelineEngine.DetectPendingCodeIssue(targetCode) is not null)
            {
                throw new BusinessRuleException(
                    400,
                    ErrorCodes.ErrValidation,
                    "target_ma_vat_tu không hợp lệ (rỗng, mã tạm hoặc mơ hồ).");
            }

            const string checkExistsSql = "SELECT 1 FROM materials WHERE UPPER(ma_vat_tu) = UPPER(@code) LIMIT 1;";
            await using (var chk = new NpgsqlCommand(checkExistsSql, conn, tx))
            {
                chk.Parameters.AddWithValue("code", targetCode);
                object? exists = await chk.ExecuteScalarAsync(ct);
                if (exists is not null)
                {
                    throw new BusinessRuleException(
                        409,
                        ErrorCodes.ErrDuplicateMaterialCode,
                        $"Mã vật tư mới '{targetCode}' đã tồn tại trong danh mục chính.");
                }
            }

            PayloadMaterialData chosen = rows.Count == 1
                ? ImportPipelineRepository.ParsePayload(preferredRow.RawPayloadJson)
                : MergePayloadsSum(rows, preferredRow);
            PayloadMaterialData finalPayload = ImportPipelineRepository.ApplyMaterialOverride(chosen, overrideData, resolvedPlant);

            await ImportPipelineRepository.UpsertSingleMaterialFromPayloadAsync(
                conn, tx, targetCode, finalPayload, insertOnly: true, actorUserId, actorUsername, ct, resolvedPlant);
        }

        const string updateQueueSql = """
            UPDATE duplicate_material_queue
            SET resolution_status = @res_status,
                resolution_action = @res_action,
                target_ma_vat_tu = @target_code,
                resolution_note = @note,
                resolved_by_user_id = @actor_id,
                resolved_by = @actor_name,
                resolved_at = NOW()
            WHERE queue_id = ANY(@ids);
            """;

        await using (var upd = new NpgsqlCommand(updateQueueSql, conn, tx))
        {
            upd.Parameters.AddWithValue("res_status", newStatus);
            upd.Parameters.AddWithValue("res_action", action);
            upd.Parameters.Add("target_code", NpgsqlDbType.Varchar).Value = (object?)ImportPipelineRepository.Truncate(targetCode, 64) ?? DBNull.Value;
            upd.Parameters.Add("note", NpgsqlDbType.Text).Value = (object?)ImportPipelineRepository.NullIfBlank(resolutionNote) ?? DBNull.Value;
            upd.Parameters.AddWithValue("actor_id", actorUserId);
            upd.Parameters.AddWithValue("actor_name", actorDisplay);
            upd.Parameters.Add("ids", NpgsqlDbType.Array | NpgsqlDbType.Bigint).Value = rows.Select(r => r.QueueId).ToArray();
            await upd.ExecuteNonQueryAsync(ct);
        }

        foreach (long batchId in rows.Select(r => r.BatchId).Distinct())
        {
            await ImportPipelineRepository.RefreshBatchStatusAsync(conn, tx, batchId, ct);
        }

        Dictionary<string, object?>? afterSnapshot = targetCode is not null
            ? await AuditLogService.LoadMaterialAuditSnapshotAsync(conn, tx, targetCode, ct)
            : null;

        object beforeAudit = beforeSnapshot is not null
            ? beforeSnapshot
            : new Dictionary<string, object?>
            {
                ["ma_vat_tu"] = preferredRow.NormalizedMaVatTu,
                ["so_dong_trung_chon"] = rows.Count,
                ["trang_thai"] = "PENDING"
            };

        object afterAudit = afterSnapshot is not null
            ? new Dictionary<string, object?>(afterSnapshot)
            {
                ["phuong_an_gop"] = action,
                ["so_dong_da_xu_ly"] = rows.Count,
                ["queue_ids"] = string.Join(", ", rows.Select(r => $"#{r.QueueId}"))
            }
            : new Dictionary<string, object?>
            {
                ["ma_vat_tu"] = preferredRow.NormalizedMaVatTu,
                ["phuong_an_gop"] = action,
                ["trang_thai"] = newStatus,
                ["so_dong_da_xu_ly"] = rows.Count
            };

        string auditScope = resolvedPlant is "H1" or "H2" ? resolvedPlant : "ALL";
        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, auditScope, "materials",
            targetCode ?? preferredRow.NormalizedMaVatTu,
            "RESOLVE_DUPLICATE_GROUP",
            beforeAudit,
            afterAudit,
            actorUserId,
            resolutionNote,
            ct);

        return targetCode;
    }

    private static string? ResolveTargetPlantForRows(List<QueueRowInternal> rows, MaterialUpsertOverrideDto? ov)
    {
        string? explicitPlant = ImportPipelineRepository.NormalizeTargetPlant(ov?.TargetPlant);
        if (explicitPlant is not null) return explicitPlant;

        bool anyH1 = false;
        bool anyH2 = false;
        foreach (var row in rows)
        {
            string? inferred = ImportPipelineRepository.InferTargetPlantFromBatch(row.BatchSourceType, row.BatchFileName);
            if (inferred == "H1") anyH1 = true;
            else if (inferred == "H2") anyH2 = true;
            else if (inferred == "BOTH") { anyH1 = true; anyH2 = true; }
        }

        if (anyH1 && anyH2) return "BOTH";
        if (anyH1) return "H1";
        if (anyH2) return "H2";
        return null;
    }

    private static void ValidateOverride(MaterialUpsertOverrideDto? ov)
    {
        if (ov is null) return;
        if (ov.MinQty.HasValue && ov.MinQty.Value < 0m)
            throw new BusinessRuleException(400, ErrorCodes.ErrValidation, "Định mức Min phải >= 0.");
        if (ov.MaxQty.HasValue && ov.MaxQty.Value < 0m)
            throw new BusinessRuleException(400, ErrorCodes.ErrValidation, "Định mức Max phải >= 0.");
        if (ov.MinQty.HasValue && ov.MaxQty.HasValue && ov.MaxQty.Value < ov.MinQty.Value)
            throw new BusinessRuleException(400, ErrorCodes.ErrValidation, "Định mức Max phải >= Min.");
        if ((ov.TonKhoH1.HasValue && ov.TonKhoH1.Value < 0m) || (ov.TonKhoH2.HasValue && ov.TonKhoH2.Value < 0m))
            throw new BusinessRuleException(400, ErrorCodes.ErrValidation, "Tồn kho H1/H2 phải >= 0.");
    }

    private static async Task<List<QueueRowInternal>> LoadQueueRowsForUpdateAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        long[] ids,
        CancellationToken ct)
    {
        const string loadSql = """
            SELECT
                d.queue_id, d.batch_id, d.source_row_number, d.raw_ma_vat_tu, d.normalized_ma_vat_tu,
                d.conflict_type, d.existing_ma_vat_tu, d.raw_payload::text, d.resolution_status,
                b.file_name, b.source_type
            FROM duplicate_material_queue d
            LEFT JOIN import_batches b ON b.batch_id = d.batch_id
            WHERE d.queue_id = ANY(@ids)
            ORDER BY d.queue_id ASC
            FOR UPDATE OF d;
            """;
        return await ReadQueueRowsAsync(conn, tx, loadSql, ids, ct);
    }

    private static async Task<List<QueueRowInternal>> ReadQueueRowsAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        string sql,
        long[]? ids,
        CancellationToken ct)
    {
        var rows = new List<QueueRowInternal>();
        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        if (ids is not null)
        {
            cmd.Parameters.Add("ids", NpgsqlDbType.Array | NpgsqlDbType.Bigint).Value = ids;
        }
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            rows.Add(new QueueRowInternal(
                r.GetInt64(0),
                r.GetInt64(1),
                r.GetInt32(2),
                r.GetString(3),
                r.GetString(4),
                r.GetString(5),
                r.IsDBNull(6) ? null : r.GetString(6),
                r.GetString(7),
                r.GetString(8),
                r.IsDBNull(9) ? null : r.GetString(9),
                r.IsDBNull(10) ? null : r.GetString(10)));
        }
        return rows;
    }

    private static PayloadMaterialData MergePayloadsSum(List<QueueRowInternal> rows, QueueRowInternal preferredRow)
    {
        PayloadMaterialData primary = ImportPipelineRepository.ParsePayload(preferredRow.RawPayloadJson);
        decimal? sumH1 = null;
        decimal? sumH2 = null;
        decimal? minQty = primary.MinQty;
        decimal? maxQty = primary.MaxQty;
        var mergedUsages = new Dictionary<string, (decimal Allocated, decimal Actual)>(StringComparer.OrdinalIgnoreCase);

        foreach (QueueRowInternal row in rows)
        {
            PayloadMaterialData p = ImportPipelineRepository.ParsePayload(row.RawPayloadJson);
            if (p.TonKhoH1.HasValue)
            {
                sumH1 = (sumH1 ?? 0m) + Math.Max(0m, p.TonKhoH1.Value);
            }
            if (p.TonKhoH2.HasValue)
            {
                sumH2 = (sumH2 ?? 0m) + Math.Max(0m, p.TonKhoH2.Value);
            }
            if (!minQty.HasValue && p.MinQty.HasValue) minQty = p.MinQty;
            if (!maxQty.HasValue && p.MaxQty.HasValue) maxQty = p.MaxQty;

            foreach (var (ws, (alloc, act)) in p.WorkshopUsages)
            {
                if (mergedUsages.TryGetValue(ws, out var cur))
                {
                    decimal newAlloc = cur.Allocated + Math.Max(0m, alloc);
                    decimal newAct = Math.Clamp(cur.Actual + Math.Max(0m, act), 0m, newAlloc);
                    mergedUsages[ws] = (newAlloc, newAct);
                }
                else
                {
                    decimal safeAlloc = Math.Max(0m, alloc);
                    mergedUsages[ws] = (safeAlloc, Math.Clamp(act, 0m, safeAlloc));
                }
            }
        }

        if (minQty.HasValue && maxQty.HasValue && maxQty.Value < minQty.Value)
        {
            maxQty = minQty.Value;
        }

        return primary with
        {
            MinQty = minQty,
            MaxQty = maxQty,
            TonKhoH1 = sumH1,
            TonKhoH2 = sumH2,
            WorkshopUsages = mergedUsages
        };
    }

    private static DuplicateMaterialQueueDto MapQueueRow(NpgsqlDataReader r)
    {
        ExistingMaterialSnapshot? existing = r.IsDBNull(7)
            ? null
            : new ExistingMaterialSnapshot(
                MaVatTu: r.GetString(7),
                TenVatTu: r.GetString(8),
                DonVi: r.GetString(9),
                NhaSanXuat: r.IsDBNull(10) ? null : r.GetString(10),
                DacDiemKyThuat: r.IsDBNull(23) ? null : r.GetString(23),
                TonKhoH1: r.IsDBNull(24) ? null : r.GetDecimal(24),
                TonKhoH2: r.IsDBNull(25) ? null : r.GetDecimal(25),
                MinQty: r.IsDBNull(26) ? null : r.GetDecimal(26),
                MaxQty: r.IsDBNull(27) ? null : r.GetDecimal(27),
                H1ViTri: r.IsDBNull(28) ? null : r.GetString(28),
                H2ViTri: r.IsDBNull(29) ? null : r.GetString(29),
                H1NguoiDat: r.IsDBNull(30) ? null : r.GetString(30),
                H2NguoiDat: r.IsDBNull(31) ? null : r.GetString(31),
                H1MucDich: r.IsDBNull(32) ? null : r.GetString(32),
                H2MucDich: r.IsDBNull(33) ? null : r.GetString(33),
                DanhSachXuong: r.IsDBNull(34) ? null : r.GetString(34),
                HasH1Profile: !r.IsDBNull(35) && r.GetBoolean(35),
                HasH2Profile: !r.IsDBNull(36) && r.GetBoolean(36));

        return new DuplicateMaterialQueueDto(
            QueueId: r.GetInt64(0),
            BatchId: r.GetInt64(1),
            SourceRowNumber: r.GetInt32(2),
            RawMaVatTu: r.GetString(3),
            NormalizedMaVatTu: r.GetString(4),
            ConflictType: r.GetString(5),
            ExistingMaVatTu: r.IsDBNull(6) ? null : r.GetString(6),
            ExistingMaterial: existing,
            RawPayloadJson: r.GetString(11),
            ResolutionStatus: r.GetString(12),
            ResolutionAction: r.IsDBNull(13) ? null : r.GetString(13),
            TargetMaVatTu: r.IsDBNull(14) ? null : r.GetString(14),
            ResolutionNote: r.IsDBNull(15) ? null : r.GetString(15),
            ResolvedBy: r.IsDBNull(16) ? null : r.GetString(16),
            ResolvedAt: r.IsDBNull(17) ? null : r.GetFieldValue<DateTimeOffset>(17),
            CreatedAt: r.GetFieldValue<DateTimeOffset>(18),
            BatchFileName: r.IsDBNull(19) ? null : r.GetString(19),
            BatchSourceType: r.IsDBNull(20) ? null : r.GetString(20),
            GroupTotalCount: r.GetInt32(21),
            GroupPendingCount: r.GetInt32(22));
    }

    private sealed record QueueRowInternal(
        long QueueId,
        long BatchId,
        int SourceRowNumber,
        string RawMaVatTu,
        string NormalizedMaVatTu,
        string ConflictType,
        string? ExistingMaVatTu,
        string RawPayloadJson,
        string ResolutionStatus,
        string? BatchFileName,
        string? BatchSourceType);
}
