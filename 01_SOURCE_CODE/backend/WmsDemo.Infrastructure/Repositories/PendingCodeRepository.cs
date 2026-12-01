using Npgsql;
using NpgsqlTypes;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Data;
using WmsDemo.Infrastructure.Services;

namespace WmsDemo.Infrastructure.Repositories;

public sealed class PendingCodeRepository(IDbConnectionFactory dbFactory)
{
    public async Task<(int Total, int PendingCount, IReadOnlyList<PendingCodeMaterialDto> Items)> GetPendingCodesAsync(
        string? status,
        string? issueType,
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

        string? pendScopeSql = WarehouseScopeFilter.BuildStagingQueueScopeSql(warehouse, "p", "b");
        if (pendScopeSql is not null)
        {
            where.Add(pendScopeSql);
        }

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            where.Add("UPPER(p.status) = UPPER(@status)");
            parameters.Add(("status", status.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(issueType) && !string.Equals(issueType.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            where.Add("UPPER(p.issue_type) = UPPER(@issue_type)");
            parameters.Add(("issue_type", issueType.Trim()));
        }

        if (batchId.HasValue && batchId.Value > 0)
        {
            where.Add("p.batch_id = @batch_id");
            parameters.Add(("batch_id", batchId.Value));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            where.Add("""
                (
                    COALESCE(p.raw_ma_vat_tu, '') ILIKE @q
                    OR COALESCE(p.assigned_ma_vat_tu, '') ILIKE @q
                    OR p.raw_payload::text ILIKE @q
                    OR COALESCE(p.note, '') ILIKE @q
                )
                """);
            parameters.Add(("q", $"%{q.Trim()}%"));
        }

        string whereClause = where.Count > 0 ? $"WHERE {string.Join(" AND ", where)}" : string.Empty;

        string pendingSql = pendScopeSql is not null
            ? $"""
               SELECT COUNT(*)::int
               FROM pending_code_materials p
               LEFT JOIN import_batches b ON b.batch_id = p.batch_id
               WHERE p.status = 'PENDING' AND {pendScopeSql};
               """
            : "SELECT COUNT(*)::int FROM pending_code_materials WHERE status = 'PENDING';";

        string countSql = $"""
            SELECT COUNT(*)::int
            FROM pending_code_materials p
            LEFT JOIN import_batches b ON b.batch_id = p.batch_id
            {whereClause};
            """;

        string dataSql = $"""
            SELECT
                p.pending_id,
                p.batch_id,
                p.source_row_number,
                p.raw_ma_vat_tu,
                p.issue_type,
                p.raw_payload::text,
                p.assigned_ma_vat_tu,
                p.status,
                p.assigned_by,
                p.note,
                p.assigned_at,
                p.created_at,
                b.file_name,
                b.source_type
            FROM pending_code_materials p
            LEFT JOIN import_batches b ON b.batch_id = p.batch_id
            {whereClause}
            ORDER BY CASE WHEN p.status = 'PENDING' THEN 0 ELSE 1 END,
                     p.batch_id DESC,
                     p.source_row_number ASC,
                     p.pending_id ASC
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

        var items = new List<PendingCodeMaterialDto>();
        await using (var cmd = new NpgsqlCommand(dataSql, conn))
        {
            foreach (var (name, val) in parameters) cmd.Parameters.AddWithValue(name, val);
            cmd.Parameters.AddWithValue("limit", safeSize);
            cmd.Parameters.AddWithValue("offset", offset);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                items.Add(MapPendingRow(r, hasBatchCols: true));
            }
        }

        return (total, pendingCount, items);
    }

    public async Task<PendingCodeMaterialDto?> AssignPendingCodeAsync(
        long pendingId,
        string assignedMaVatTu,
        string? note,
        Guid actorUserId,
        string actorUsername,
        string actorFullName,
        CancellationToken ct = default,
        MaterialUpsertOverrideDto? overrideData = null)
    {
        string normalizedCode = ExcelImportPipelineEngine.NormalizeCode(assignedMaVatTu);
        if (ExcelImportPipelineEngine.DetectPendingCodeIssue(normalizedCode) is not null)
        {
            throw new BusinessRuleException(
                400,
                ErrorCodes.ErrValidation,
                "assigned_ma_vat_tu không hợp lệ (rỗng, mã tạm hoặc mơ hồ).");
        }

        if (overrideData is not null)
        {
            if (overrideData.MinQty.HasValue && overrideData.MinQty.Value < 0m)
            {
                throw new BusinessRuleException(400, ErrorCodes.ErrValidation, "Định mức Min phải >= 0.");
            }
            if (overrideData.MaxQty.HasValue && overrideData.MaxQty.Value < 0m)
            {
                throw new BusinessRuleException(400, ErrorCodes.ErrValidation, "Định mức Max phải >= 0.");
            }
            if (overrideData.MinQty.HasValue && overrideData.MaxQty.HasValue && overrideData.MaxQty.Value < overrideData.MinQty.Value)
            {
                throw new BusinessRuleException(400, ErrorCodes.ErrValidation, "Định mức Max phải >= Min.");
            }
            if ((overrideData.TonKhoH1.HasValue && overrideData.TonKhoH1.Value < 0m)
                || (overrideData.TonKhoH2.HasValue && overrideData.TonKhoH2.Value < 0m))
            {
                throw new BusinessRuleException(400, ErrorCodes.ErrValidation, "Số lượng thực tế nhập kho phải >= 0.");
            }
        }

        string actorDisplay = ImportPipelineRepository.Truncate(
            string.IsNullOrWhiteSpace(actorFullName) ? actorUsername : actorFullName, 100) ?? actorUsername;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        PendingCodeMaterialDto? before = await LoadByIdForUpdateAsync(conn, tx, pendingId, ct);
        if (before is null)
        {
            return null;
        }

        if (!string.Equals(before.Status, "PENDING", StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException(
                400,
                ErrorCodes.ErrValidation,
                $"Dòng chờ gắn mã #{pendingId} đã ở trạng thái '{before.Status}', không thể gắn mã lại.");
        }

        string? batchPlant = ImportPipelineRepository.InferTargetPlantFromBatch(before.BatchSourceType, before.BatchFileName);
        string? resolvedPlant = ImportPipelineRepository.NormalizeTargetPlant(overrideData?.TargetPlant) ?? batchPlant;

        PayloadMaterialData basePayload = ImportPipelineRepository.ParsePayload(before.RawPayloadJson);
        PayloadMaterialData payload = ImportPipelineRepository.ApplyMaterialOverride(basePayload, overrideData, resolvedPlant);

        // Check if code already exists in materials
        ExistingMaterialSnapshot? existing = null;
        const string checkSql = """
            SELECT ma_vat_tu, ten_vat_tu, don_vi, nha_san_xuat
            FROM materials
            WHERE UPPER(ma_vat_tu) = UPPER(@code)
            LIMIT 1;
            """;
        await using (var chk = new NpgsqlCommand(checkSql, conn, tx))
        {
            chk.Parameters.AddWithValue("code", normalizedCode);
            await using var r = await chk.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct))
            {
                existing = new ExistingMaterialSnapshot(
                    r.GetString(0),
                    r.GetString(1),
                    r.GetString(2),
                    r.IsDBNull(3) ? null : r.GetString(3));
            }
        }

        Dictionary<string, object?>? beforeMaterialSnapshot = existing is not null
            ? await AuditLogService.LoadMaterialAuditSnapshotAsync(conn, tx, existing.MaVatTu, ct)
            : null;

        string targetStatus;
        string? storedAssignedCode;

        if (existing is null)
        {
            await ImportPipelineRepository.UpsertSingleMaterialFromPayloadAsync(
                conn, tx, normalizedCode, payload, insertOnly: true, actorUserId, actorUsername, ct, resolvedPlant);
            targetStatus = "ASSIGNED_TO_DB";
            storedAssignedCode = ImportPipelineRepository.Truncate(normalizedCode, 64);
        }
        else if (MatchesExisting(payload, existing) || overrideData is not null)
        {
            await ImportPipelineRepository.UpsertSingleMaterialFromPayloadAsync(
                conn, tx, existing.MaVatTu, payload, insertOnly: false, actorUserId, actorUsername, ct, resolvedPlant);
            targetStatus = "ASSIGNED_TO_DB";
            storedAssignedCode = existing.MaVatTu;
        }
        else
        {
            const string insertDupSql = """
                INSERT INTO duplicate_material_queue (
                    batch_id, source_row_number, raw_ma_vat_tu, normalized_ma_vat_tu,
                    conflict_type, existing_ma_vat_tu, raw_payload, resolution_status
                ) VALUES (
                    @batch_id, @row_num, @raw_code, @norm_code,
                    'CONFLICT_WITH_DB', @existing_code, @payload::jsonb, 'PENDING'
                );
                """;
            await using (var dupCmd = new NpgsqlCommand(insertDupSql, conn, tx))
            {
                dupCmd.Parameters.AddWithValue("batch_id", before.BatchId);
                dupCmd.Parameters.AddWithValue("row_num", before.SourceRowNumber);
                dupCmd.Parameters.AddWithValue("raw_code", assignedMaVatTu.Trim());
                dupCmd.Parameters.AddWithValue("norm_code", ImportPipelineRepository.Truncate(normalizedCode, 64)!);
                dupCmd.Parameters.AddWithValue("existing_code", existing.MaVatTu);
                dupCmd.Parameters.AddWithValue("payload", before.RawPayloadJson);
                await dupCmd.ExecuteNonQueryAsync(ct);
            }

            const string bumpBatchSql = """
                UPDATE import_batches
                SET duplicate_rows = duplicate_rows + 1,
                    status = 'PENDING_REVIEW'
                WHERE batch_id = @batch_id;
                """;
            await using (var bCmd = new NpgsqlCommand(bumpBatchSql, conn, tx))
            {
                bCmd.Parameters.AddWithValue("batch_id", before.BatchId);
                await bCmd.ExecuteNonQueryAsync(ct);
            }

            targetStatus = "MOVED_TO_DUPLICATE";
            storedAssignedCode = existing.MaVatTu;
        }

        const string updSql = """
            UPDATE pending_code_materials
            SET assigned_ma_vat_tu = @assigned_code,
                status = @status,
                assigned_by_user_id = @actor_id,
                assigned_by = @actor_name,
                note = COALESCE(@note, note),
                assigned_at = NOW()
            WHERE pending_id = @id;
            """;
        await using (var upd = new NpgsqlCommand(updSql, conn, tx))
        {
            upd.Parameters.Add("assigned_code", NpgsqlDbType.Varchar).Value = (object?)storedAssignedCode ?? DBNull.Value;
            upd.Parameters.AddWithValue("status", targetStatus);
            upd.Parameters.AddWithValue("actor_id", actorUserId);
            upd.Parameters.AddWithValue("actor_name", actorDisplay);
            upd.Parameters.Add("note", NpgsqlDbType.Text).Value = (object?)ImportPipelineRepository.NullIfBlank(note) ?? DBNull.Value;
            upd.Parameters.AddWithValue("id", pendingId);
            await upd.ExecuteNonQueryAsync(ct);
        }

        await ImportPipelineRepository.RefreshBatchStatusAsync(conn, tx, before.BatchId, ct);

        PendingCodeMaterialDto after = (await LoadByIdForUpdateAsync(conn, tx, pendingId, ct))!;
        Dictionary<string, object?>? afterMaterialSnapshot = storedAssignedCode is not null && targetStatus == "ASSIGNED_TO_DB"
            ? await AuditLogService.LoadMaterialAuditSnapshotAsync(conn, tx, storedAssignedCode, ct)
            : null;

        object beforeAudit = beforeMaterialSnapshot is not null
            ? beforeMaterialSnapshot
            : new Dictionary<string, object?>
            {
                ["ma_vat_tu"] = before.RawMaVatTu ?? "(Chưa có mã)",
                ["ten_vat_tu"] = basePayload.TenVatTu,
                ["dac_diem_ky_thuat"] = basePayload.DacDiemKyThuat,
                ["nha_san_xuat"] = basePayload.NhaSanXuat,
                ["don_vi"] = basePayload.DonVi,
                ["min_qty"] = basePayload.MinQty,
                ["max_qty"] = basePayload.MaxQty,
                ["ton_kho_h1"] = basePayload.TonKhoH1,
                ["ton_kho_h2"] = basePayload.TonKhoH2,
                ["trang_thai"] = before.Status
            };

        object afterAudit = afterMaterialSnapshot is not null
            ? new Dictionary<string, object?>(afterMaterialSnapshot)
            {
                ["pending_id"] = pendingId,
                ["trang_thai"] = after.Status
            }
            : new Dictionary<string, object?>
            {
                ["pending_id"] = pendingId,
                ["ma_vat_tu"] = after.AssignedMaVatTu,
                ["trang_thai"] = after.Status,
                ["ghi_chu"] = after.Note
            };

        string auditScope = resolvedPlant is "H1" or "H2" ? resolvedPlant : "ALL";
        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, auditScope, "materials", storedAssignedCode ?? pendingId.ToString(), "ASSIGN_PENDING_CODE",
            beforeAudit,
            afterAudit,
            actorUserId,
            note,
            ct);

        await tx.CommitAsync(ct);
        return after;
    }

    public async Task<PendingCodeMaterialDto?> CancelPendingCodeAsync(
        long pendingId,
        string? note,
        Guid actorUserId,
        string actorUsername,
        string actorFullName,
        CancellationToken ct = default)
    {
        string actorDisplay = ImportPipelineRepository.Truncate(
            string.IsNullOrWhiteSpace(actorFullName) ? actorUsername : actorFullName, 100) ?? actorUsername;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        PendingCodeMaterialDto? before = await LoadByIdForUpdateAsync(conn, tx, pendingId, ct);
        if (before is null)
        {
            return null;
        }

        if (!string.Equals(before.Status, "PENDING", StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException(
                400,
                ErrorCodes.ErrValidation,
                $"Dòng chờ gắn mã #{pendingId} đã ở trạng thái '{before.Status}', không thể hủy.");
        }

        const string updSql = """
            UPDATE pending_code_materials
            SET status = 'CANCELLED',
                assigned_by_user_id = @actor_id,
                assigned_by = @actor_name,
                note = COALESCE(@note, note),
                assigned_at = NOW()
            WHERE pending_id = @id;
            """;
        await using (var upd = new NpgsqlCommand(updSql, conn, tx))
        {
            upd.Parameters.AddWithValue("actor_id", actorUserId);
            upd.Parameters.AddWithValue("actor_name", actorDisplay);
            upd.Parameters.Add("note", NpgsqlDbType.Text).Value = (object?)ImportPipelineRepository.NullIfBlank(note) ?? DBNull.Value;
            upd.Parameters.AddWithValue("id", pendingId);
            await upd.ExecuteNonQueryAsync(ct);
        }

        await ImportPipelineRepository.RefreshBatchStatusAsync(conn, tx, before.BatchId, ct);

        PendingCodeMaterialDto after = (await LoadByIdForUpdateAsync(conn, tx, pendingId, ct))!;

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, "ALL", "pending_code_materials", pendingId.ToString(), "CANCEL_PENDING_CODE",
            new { ma_vat_tu = before.RawMaVatTu ?? "(Trống)", trang_thai = before.Status, loai_loi = before.IssueType },
            new { trang_thai = after.Status, ghi_chu = after.Note },
            actorUserId,
            note,
            ct);

        await tx.CommitAsync(ct);
        return after;
    }

    private static bool MatchesExisting(PayloadMaterialData payload, ExistingMaterialSnapshot existing)
    {
        static bool Eq(string a, string b) =>
            string.Equals(
                ExcelImportPipelineEngine.NormalizeCode(a),
                ExcelImportPipelineEngine.NormalizeCode(b),
                StringComparison.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(payload.TenVatTu) && !string.IsNullOrWhiteSpace(existing.TenVatTu))
        {
            if (!Eq(payload.TenVatTu, existing.TenVatTu)) return false;
        }
        if (!string.IsNullOrWhiteSpace(payload.DonVi) && !string.IsNullOrWhiteSpace(existing.DonVi))
        {
            if (!Eq(payload.DonVi, existing.DonVi)) return false;
        }
        if (!string.IsNullOrWhiteSpace(payload.NhaSanXuat) && !string.IsNullOrWhiteSpace(existing.NhaSanXuat))
        {
            if (!Eq(payload.NhaSanXuat, existing.NhaSanXuat)) return false;
        }
        return true;
    }

    private static async Task<PendingCodeMaterialDto?> LoadByIdForUpdateAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        long pendingId,
        CancellationToken ct)
    {
        const string sql = """
            SELECT
                p.pending_id, p.batch_id, p.source_row_number, p.raw_ma_vat_tu, p.issue_type,
                p.raw_payload::text, p.assigned_ma_vat_tu, p.status, p.assigned_by, p.note, p.assigned_at, p.created_at,
                b.file_name, b.source_type
            FROM pending_code_materials p
            LEFT JOIN import_batches b ON b.batch_id = p.batch_id
            WHERE p.pending_id = @id
            FOR UPDATE OF p;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("id", pendingId);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? MapPendingRow(r, hasBatchCols: true) : null;
    }

    private static PendingCodeMaterialDto MapPendingRow(NpgsqlDataReader r, bool hasBatchCols) =>
        new(
            PendingId: r.GetInt64(0),
            BatchId: r.GetInt64(1),
            SourceRowNumber: r.GetInt32(2),
            RawMaVatTu: r.IsDBNull(3) ? null : r.GetString(3),
            IssueType: r.GetString(4),
            RawPayloadJson: r.GetString(5),
            AssignedMaVatTu: r.IsDBNull(6) ? null : r.GetString(6),
            Status: r.GetString(7),
            AssignedBy: r.IsDBNull(8) ? null : r.GetString(8),
            Note: r.IsDBNull(9) ? null : r.GetString(9),
            AssignedAt: r.IsDBNull(10) ? null : r.GetFieldValue<DateTimeOffset>(10),
            CreatedAt: r.GetFieldValue<DateTimeOffset>(11),
            BatchFileName: hasBatchCols && !r.IsDBNull(12) ? r.GetString(12) : null,
            BatchSourceType: hasBatchCols && !r.IsDBNull(13) ? r.GetString(13) : null);
}
