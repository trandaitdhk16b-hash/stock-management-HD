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
        int pageSize = 200)
    {
        int safePage = Math.Max(1, page);
        int safeSize = Math.Clamp(pageSize, 1, 500);
        int offset = (safePage - 1) * safeSize;

        var where = new List<string>();
        var parameters = new List<(string Name, object Value)>();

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

        const string pendingSql = "SELECT COUNT(*)::int FROM duplicate_material_queue WHERE resolution_status = 'PENDING';";

        string countSql = $"""
            SELECT COUNT(*)::int
            FROM duplicate_material_queue d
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
                d.created_at
            FROM duplicate_material_queue d
            LEFT JOIN materials m ON m.ma_vat_tu = COALESCE(d.existing_ma_vat_tu, d.normalized_ma_vat_tu)
            {whereClause}
            ORDER BY CASE WHEN d.resolution_status = 'PENDING' THEN 0 ELSE 1 END,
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
        long[] ids = req.QueueIds.Distinct().ToArray();
        string action = req.ResolutionAction.Trim().ToUpperInvariant();
        string actorDisplay = ImportPipelineRepository.Truncate(
            string.IsNullOrWhiteSpace(actorFullName) ? actorUsername : actorFullName, 100) ?? actorUsername;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        const string loadSql = """
            SELECT
                queue_id, batch_id, source_row_number, raw_ma_vat_tu, normalized_ma_vat_tu,
                conflict_type, existing_ma_vat_tu, raw_payload::text, resolution_status
            FROM duplicate_material_queue
            WHERE queue_id = ANY(@ids)
            ORDER BY queue_id ASC
            FOR UPDATE;
            """;

        var rows = new List<QueueRowInternal>();
        await using (var cmd = new NpgsqlCommand(loadSql, conn, tx))
        {
            cmd.Parameters.Add("ids", NpgsqlDbType.Array | NpgsqlDbType.Bigint).Value = ids;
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
                    r.GetString(8)));
            }
        }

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

        string? targetCode = null;
        string newStatus = action == DuplicateResolutionActions.IGNORE ? "IGNORED" : "RESOLVED";

        if (action == DuplicateResolutionActions.MERGE_SUM)
        {
            targetCode = !string.IsNullOrWhiteSpace(req.TargetMaVatTu)
                ? ExcelImportPipelineEngine.NormalizeCode(req.TargetMaVatTu)
                : preferredRow.NormalizedMaVatTu;

            if (ExcelImportPipelineEngine.DetectPendingCodeIssue(targetCode) is not null)
            {
                throw new BusinessRuleException(
                    400,
                    ErrorCodes.ErrValidation,
                    "target_ma_vat_tu không hợp lệ (rỗng, mã tạm hoặc mơ hồ).");
            }

            PayloadMaterialData merged = MergePayloadsSum(rows, preferredRow);
            await ImportPipelineRepository.UpsertSingleMaterialFromPayloadAsync(
                conn, tx, targetCode, merged, insertOnly: false, actorUserId, actorUsername, ct);
        }
        else if (action == DuplicateResolutionActions.MERGE_OVERWRITE)
        {
            targetCode = !string.IsNullOrWhiteSpace(req.TargetMaVatTu)
                ? ExcelImportPipelineEngine.NormalizeCode(req.TargetMaVatTu)
                : preferredRow.NormalizedMaVatTu;

            if (ExcelImportPipelineEngine.DetectPendingCodeIssue(targetCode) is not null)
            {
                throw new BusinessRuleException(
                    400,
                    ErrorCodes.ErrValidation,
                    "target_ma_vat_tu không hợp lệ (rỗng, mã tạm hoặc mơ hồ).");
            }

            PayloadMaterialData chosen = ImportPipelineRepository.ParsePayload(preferredRow.RawPayloadJson);
            await ImportPipelineRepository.UpsertSingleMaterialFromPayloadAsync(
                conn, tx, targetCode, chosen, insertOnly: false, actorUserId, actorUsername, ct);
        }
        else if (action == DuplicateResolutionActions.ASSIGN_NEW_CODE)
        {
            if (string.IsNullOrWhiteSpace(req.TargetMaVatTu))
            {
                throw new BusinessRuleException(
                    400,
                    ErrorCodes.ErrValidation,
                    "Hành động ASSIGN_NEW_CODE bắt buộc nhập target_ma_vat_tu.");
            }

            targetCode = ExcelImportPipelineEngine.NormalizeCode(req.TargetMaVatTu);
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

            await ImportPipelineRepository.UpsertSingleMaterialFromPayloadAsync(
                conn, tx, targetCode, chosen, insertOnly: true, actorUserId, actorUsername, ct);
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
            upd.Parameters.Add("note", NpgsqlDbType.Text).Value = (object?)ImportPipelineRepository.NullIfBlank(req.ResolutionNote) ?? DBNull.Value;
            upd.Parameters.AddWithValue("actor_id", actorUserId);
            upd.Parameters.AddWithValue("actor_name", actorDisplay);
            upd.Parameters.Add("ids", NpgsqlDbType.Array | NpgsqlDbType.Bigint).Value = rows.Select(r => r.QueueId).ToArray();
            await upd.ExecuteNonQueryAsync(ct);
        }

        foreach (long batchId in rows.Select(r => r.BatchId).Distinct())
        {
            await ImportPipelineRepository.RefreshBatchStatusAsync(conn, tx, batchId, ct);
        }

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, "ALL", "duplicate_material_queue",
            string.Join(",", rows.Select(r => r.QueueId)),
            "RESOLVE_DUPLICATE_GROUP",
            new { queue_ids = rows.Select(r => r.QueueId).ToArray(), normalized_codes = rows.Select(r => r.NormalizedMaVatTu).Distinct().ToArray() },
            new { resolution_status = newStatus, resolution_action = action, target_ma_vat_tu = targetCode, resolved_count = rows.Count },
            actorUserId,
            req.ResolutionNote,
            ct);

        await tx.CommitAsync(ct);
        return (rows.Count, action, targetCode);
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
                r.GetString(7),
                r.GetString(8),
                r.GetString(9),
                r.IsDBNull(10) ? null : r.GetString(10));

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
            CreatedAt: r.GetFieldValue<DateTimeOffset>(18));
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
        string ResolutionStatus);
}
