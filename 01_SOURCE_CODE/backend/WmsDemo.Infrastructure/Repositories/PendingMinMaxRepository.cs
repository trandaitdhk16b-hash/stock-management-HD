using System.Text.Json;
using Npgsql;
using NpgsqlTypes;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Data;
using WmsDemo.Infrastructure.Services;

namespace WmsDemo.Infrastructure.Repositories;

public sealed class PendingMinMaxRepository(IDbConnectionFactory dbFactory)
{
    private static volatile bool _schemaEnsured;

    public static async Task EnsureSchemaOnConnectionAsync(NpgsqlConnection conn, NpgsqlTransaction? tx = null, CancellationToken ct = default)
    {
        if (_schemaEnsured) return;

        const string ddl = """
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
            """;

        await using var cmd = new NpgsqlCommand(ddl, conn, tx);
        await cmd.ExecuteNonQueryAsync(ct);
        _schemaEnsured = true;
    }

    public async Task<(int Total, int PendingCount, int H1PendingCount, int H2PendingCount, IReadOnlyList<PendingMinMaxMaterialDto> Items)> GetPendingMinMaxAsync(
        string? status,
        string? warehouse,
        string? q,
        int page = 1,
        int pageSize = 50,
        CancellationToken ct = default)
    {
        int safePage = Math.Max(1, page);
        int safeSize = Math.Clamp(pageSize, 1, 200);
        int offset = (safePage - 1) * safeSize;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await EnsureSchemaOnConnectionAsync(conn, null, ct);

        var where = new List<string>();
        var parameters = new List<(string Name, object Value)>();

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            where.Add("UPPER(p.status) = UPPER(@status)");
            parameters.Add(("status", status.Trim()));
        }

        string? wh = WarehouseScopeFilter.Normalize(warehouse);
        if (wh is not null)
        {
            where.Add("UPPER(p.plant_code) IN (@wh, 'BOTH')");
            parameters.Add(("wh", wh));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            where.Add("""
                (
                    p.ma_vat_tu ILIKE @q
                    OR p.ten_vat_tu ILIKE @q
                    OR COALESCE(p.dac_diem_ky_thuat, '') ILIKE @q
                    OR COALESCE(p.nha_san_xuat, '') ILIKE @q
                    OR COALESCE(p.xuong_su_dung, '') ILIKE @q
                )
                """);
            parameters.Add(("q", $"%{q.Trim()}%"));
        }

        string whereClause = where.Count > 0 ? $"WHERE {string.Join(" AND ", where)}" : string.Empty;
        string whStatsFilter = wh is not null ? $"AND UPPER(plant_code) IN ('{wh}', 'BOTH')" : string.Empty;

        string countsSql = $"""
            SELECT
                (SELECT COUNT(*)::int FROM pending_minmax_materials WHERE status = 'PENDING' {whStatsFilter}) AS pending_scoped,
                (SELECT COUNT(*)::int FROM pending_minmax_materials WHERE status = 'PENDING' AND UPPER(plant_code) IN ('H1', 'BOTH')) AS h1_pending,
                (SELECT COUNT(*)::int FROM pending_minmax_materials WHERE status = 'PENDING' AND UPPER(plant_code) IN ('H2', 'BOTH')) AS h2_pending;
            """;

        int pendingCount = 0, h1Pending = 0, h2Pending = 0;
        await using (var sCmd = new NpgsqlCommand(countsSql, conn))
        await using (var r = await sCmd.ExecuteReaderAsync(ct))
        {
            if (await r.ReadAsync(ct))
            {
                pendingCount = r.GetInt32(0);
                h1Pending = r.GetInt32(1);
                h2Pending = r.GetInt32(2);
            }
        }

        string countSql = $"SELECT COUNT(*)::int FROM pending_minmax_materials p {whereClause};";
        int total;
        await using (var cntCmd = new NpgsqlCommand(countSql, conn))
        {
            foreach (var (name, val) in parameters) cntCmd.Parameters.AddWithValue(name, val);
            total = Convert.ToInt32(await cntCmd.ExecuteScalarAsync(ct));
        }

        string dataSql = $"""
            SELECT
                p.minmax_id, p.batch_id, p.source_row_number, p.plant_code,
                p.ma_vat_tu, p.ten_vat_tu, p.dac_diem_ky_thuat, p.don_vi, p.nha_san_xuat,
                COALESCE(h1.ton_kho_h1, p.ton_kho_h1) AS ton_kho_h1,
                COALESCE(h2.ton_kho_h2, p.ton_kho_h2) AS ton_kho_h2,
                p.existing_min_qty, p.existing_max_qty, p.xuong_su_dung,
                p.raw_payload::text, p.status,
                p.resolved_min_qty, p.resolved_max_qty, p.resolved_by, p.note,
                p.resolved_at, p.created_at
            FROM pending_minmax_materials p
            LEFT JOIN warehouse_h1_stock h1 ON h1.ma_vat_tu = p.ma_vat_tu
            LEFT JOIN warehouse_h2_stock h2 ON h2.ma_vat_tu = p.ma_vat_tu
            {whereClause}
            ORDER BY CASE WHEN p.status = 'PENDING' THEN 0 ELSE 1 END,
                     p.plant_code ASC,
                     p.ma_vat_tu ASC
            LIMIT @limit OFFSET @offset;
            """;

        var items = new List<PendingMinMaxMaterialDto>();
        await using (var cmd = new NpgsqlCommand(dataSql, conn))
        {
            foreach (var (name, val) in parameters) cmd.Parameters.AddWithValue(name, val);
            cmd.Parameters.AddWithValue("limit", safeSize);
            cmd.Parameters.AddWithValue("offset", offset);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                items.Add(MapRow(r));
            }
        }

        return (total, pendingCount, h1Pending, h2Pending, items);
    }

    public async Task<PendingMinMaxMaterialDto?> ResolveAsync(
        long minmaxId,
        ResolvePendingMinMaxRequest req,
        Guid actorUserId,
        string actorUsername,
        string actorFullName,
        CancellationToken ct = default)
    {
        var check = SparePartsRuleEngine.ValidateMinMax(req.MinQty, req.MaxQty);
        if (!check.IsValid)
        {
            throw new BusinessRuleException(400, check.ErrorCode!, check.Message!);
        }

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        await EnsureSchemaOnConnectionAsync(conn, tx, ct);

        PendingMinMaxMaterialDto? updated = await ResolveSingleOnTxAsync(
            conn, tx, minmaxId, req.MinQty, req.MaxQty, req.Note, req.OverrideData,
            actorUserId, actorUsername, actorFullName, ct);

        if (updated is null)
        {
            return null;
        }

        await tx.CommitAsync(ct);
        return updated;
    }

    public async Task<BulkResolvePendingMinMaxResponse> BulkResolveAsync(
        BulkResolvePendingMinMaxRequest req,
        Guid actorUserId,
        string actorUsername,
        string actorFullName,
        CancellationToken ct = default)
    {
        if (req.Items is null || req.Items.Count == 0)
        {
            throw new BusinessRuleException(400, ErrorCodes.ErrValidation, "Chưa chọn mục nào để lưu bổ sung Min/Max.");
        }

        foreach (var item in req.Items)
        {
            var check = SparePartsRuleEngine.ValidateMinMax(item.MinQty, item.MaxQty);
            if (!check.IsValid)
            {
                throw new BusinessRuleException(400, check.ErrorCode!, $"Mục #{item.MinmaxId}: {check.Message}");
            }
        }

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        await EnsureSchemaOnConnectionAsync(conn, tx, ct);

        var updatedCodes = new List<string>();
        foreach (var item in req.Items)
        {
            string? note = string.IsNullOrWhiteSpace(item.Note) ? req.Note : item.Note;
            PendingMinMaxMaterialDto? resolved = await ResolveSingleOnTxAsync(
                conn, tx, item.MinmaxId, item.MinQty, item.MaxQty, note, null,
                actorUserId, actorUsername, actorFullName, ct);
            if (resolved is not null)
            {
                updatedCodes.Add(resolved.MaVatTu);
            }
        }

        await tx.CommitAsync(ct);
        return new BulkResolvePendingMinMaxResponse(updatedCodes.Count, updatedCodes);
    }

    public async Task<PendingMinMaxMaterialDto?> CancelAsync(
        long minmaxId,
        string? note,
        Guid actorUserId,
        string actorUsername,
        string actorFullName,
        CancellationToken ct = default)
    {
        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        await EnsureSchemaOnConnectionAsync(conn, tx, ct);

        string actorDisplay = string.IsNullOrWhiteSpace(actorFullName) ? actorUsername : actorFullName;
        const string updSql = """
            UPDATE pending_minmax_materials
            SET status = 'CANCELLED',
                resolved_by_user_id = @uid,
                resolved_by = @uname,
                note = COALESCE(@note, note),
                resolved_at = NOW()
            WHERE minmax_id = @id AND status = 'PENDING'
            RETURNING
                minmax_id, batch_id, source_row_number, plant_code,
                ma_vat_tu, ten_vat_tu, dac_diem_ky_thuat, don_vi, nha_san_xuat,
                ton_kho_h1, ton_kho_h2, existing_min_qty, existing_max_qty, xuong_su_dung,
                raw_payload::text, status, resolved_min_qty, resolved_max_qty,
                resolved_by, note, resolved_at, created_at;
            """;

        PendingMinMaxMaterialDto? cancelled = null;
        await using (var cmd = new NpgsqlCommand(updSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("id", minmaxId);
            cmd.Parameters.AddWithValue("uid", actorUserId);
            cmd.Parameters.AddWithValue("uname", actorDisplay.Length > 100 ? actorDisplay[..100] : actorDisplay);
            cmd.Parameters.Add("note", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(note) ? DBNull.Value : note.Trim();
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct))
            {
                cancelled = MapRow(r);
            }
        }

        if (cancelled is null) return null;

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, cancelled.PlantCode == "BOTH" ? "ALL" : cancelled.PlantCode,
            "pending_minmax_materials", cancelled.MaVatTu, "CANCEL_PENDING_MINMAX",
            new { ma_vat_tu = cancelled.MaVatTu, trang_thai = "Chờ bổ sung Min/Max" },
            new { ma_vat_tu = cancelled.MaVatTu, trang_thai = "Đã hủy", ghi_chu = note },
            actorUserId, note, ct);

        await tx.CommitAsync(ct);
        return cancelled;
    }

    private static async Task<PendingMinMaxMaterialDto?> ResolveSingleOnTxAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        long minmaxId,
        decimal minQty,
        decimal maxQty,
        string? note,
        MaterialUpsertOverrideDto? overrideData,
        Guid actorUserId,
        string actorUsername,
        string actorFullName,
        CancellationToken ct)
    {
        const string selectSql = """
            SELECT
                minmax_id, batch_id, source_row_number, plant_code,
                ma_vat_tu, ten_vat_tu, dac_diem_ky_thuat, don_vi, nha_san_xuat,
                ton_kho_h1, ton_kho_h2, existing_min_qty, existing_max_qty, xuong_su_dung,
                raw_payload::text, status, resolved_min_qty, resolved_max_qty,
                resolved_by, note, resolved_at, created_at
            FROM pending_minmax_materials
            WHERE minmax_id = @id
            FOR UPDATE;
            """;

        PendingMinMaxMaterialDto? current = null;
        await using (var cmd = new NpgsqlCommand(selectSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("id", minmaxId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct))
            {
                current = MapRow(r);
            }
        }

        if (current is null)
        {
            return null;
        }

        if (!string.Equals(current.Status, "PENDING", StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException(409, ErrorCodes.ErrValidation, $"Mục '{current.MaVatTu}' đã được xử lý trước đó.");
        }

        decimal safeMin = Math.Max(0m, decimal.Round(minQty, 4));
        decimal safeMax = Math.Max(safeMin, decimal.Round(maxQty, 4));

        Dictionary<string, object?>? beforeSnap = await AuditLogService.LoadMaterialAuditSnapshotAsync(conn, tx, current.MaVatTu, ct);

        PayloadMaterialData parsedPayload = ImportPipelineRepository.ParsePayload(current.RawPayloadJson);
        PayloadMaterialData basePayload = parsedPayload with
        {
            TenVatTu = string.IsNullOrWhiteSpace(parsedPayload.TenVatTu) ? current.TenVatTu : parsedPayload.TenVatTu,
            DacDiemKyThuat = string.IsNullOrWhiteSpace(parsedPayload.DacDiemKyThuat) ? current.DacDiemKyThuat : parsedPayload.DacDiemKyThuat,
            DonVi = string.IsNullOrWhiteSpace(parsedPayload.DonVi) ? current.DonVi : parsedPayload.DonVi,
            NhaSanXuat = string.IsNullOrWhiteSpace(parsedPayload.NhaSanXuat) ? current.NhaSanXuat : parsedPayload.NhaSanXuat,
            TonKhoH1 = !parsedPayload.TonKhoH1.HasValue && current.TonKhoH1 > 0 ? current.TonKhoH1 : parsedPayload.TonKhoH1,
            TonKhoH2 = !parsedPayload.TonKhoH2.HasValue && current.TonKhoH2 > 0 ? current.TonKhoH2 : parsedPayload.TonKhoH2,
            XuongSuDung = string.IsNullOrWhiteSpace(parsedPayload.XuongSuDung) ? current.XuongSuDung : parsedPayload.XuongSuDung
        };

        var mergedOverride = overrideData is null
            ? new MaterialUpsertOverrideDto(MinQty: safeMin, MaxQty: safeMax, TargetPlant: current.PlantCode)
            : overrideData with
            {
                MinQty = safeMin,
                MaxQty = safeMax,
                TargetPlant = string.IsNullOrWhiteSpace(overrideData.TargetPlant) ? current.PlantCode : overrideData.TargetPlant
            };

        PayloadMaterialData finalPayload = ImportPipelineRepository.ApplyMaterialOverride(
            basePayload, mergedOverride, current.PlantCode);

        string effectivePlant = string.IsNullOrWhiteSpace(mergedOverride.TargetPlant)
            ? current.PlantCode
            : mergedOverride.TargetPlant.Trim().ToUpperInvariant();

        // Push complete material + explicit Min/Max into DB memory (materials, material_min_max, H1/H2 stock, material_plant_profiles)
        await ImportPipelineRepository.UpsertSingleMaterialFromPayloadAsync(
            conn, tx, current.MaVatTu, finalPayload, insertOnly: false,
            actorUserId, actorUsername, ct, targetPlant: effectivePlant);

        // Explicitly ensure material_min_max and material_plant_profiles accept 0 when user explicitly entered 0!
        const string explicitMinMaxSql = """
            INSERT INTO material_min_max (ma_vat_tu, min_qty, max_qty, updated_by_user_id, updated_by, updated_at)
            VALUES (@ma, @min_q, @max_q, @uid, @uname, NOW())
            ON CONFLICT (ma_vat_tu) DO UPDATE SET
                min_qty = EXCLUDED.min_qty,
                max_qty = EXCLUDED.max_qty,
                updated_by_user_id = EXCLUDED.updated_by_user_id,
                updated_by = EXCLUDED.updated_by,
                updated_at = NOW();
            """;
        await using (var mmCmd = new NpgsqlCommand(explicitMinMaxSql, conn, tx))
        {
            mmCmd.Parameters.AddWithValue("ma", current.MaVatTu);
            mmCmd.Parameters.AddWithValue("min_q", safeMin);
            mmCmd.Parameters.AddWithValue("max_q", safeMax);
            mmCmd.Parameters.AddWithValue("uid", actorUserId);
            mmCmd.Parameters.AddWithValue("uname", actorUsername.Length > 64 ? actorUsername[..64] : actorUsername);
            await mmCmd.ExecuteNonQueryAsync(ct);
        }

        string[] targetPlants = effectivePlant == "BOTH" ? ["H1", "H2"] : [effectivePlant == "H2" ? "H2" : "H1"];
        foreach (string pc in targetPlants)
        {
            const string profileMinMaxSql = """
                INSERT INTO material_plant_profiles (
                    ma_vat_tu, plant_code, min_qty, max_qty, ten_vat_tu_rieng, dac_diem_ky_thuat_rieng,
                    updated_by_user_id, updated_by, updated_at
                )
                VALUES (@ma, @pc, @min_q, @max_q, @ten, @spec, @uid, @uname, NOW())
                ON CONFLICT (ma_vat_tu, plant_code) DO UPDATE SET
                    min_qty = EXCLUDED.min_qty,
                    max_qty = EXCLUDED.max_qty,
                    ten_vat_tu_rieng = COALESCE(NULLIF(EXCLUDED.ten_vat_tu_rieng, ''), material_plant_profiles.ten_vat_tu_rieng),
                    dac_diem_ky_thuat_rieng = COALESCE(NULLIF(EXCLUDED.dac_diem_ky_thuat_rieng, ''), material_plant_profiles.dac_diem_ky_thuat_rieng),
                    updated_by_user_id = EXCLUDED.updated_by_user_id,
                    updated_by = EXCLUDED.updated_by,
                    updated_at = NOW();
                """;
            await using var pCmd = new NpgsqlCommand(profileMinMaxSql, conn, tx);
            pCmd.Parameters.AddWithValue("ma", current.MaVatTu);
            pCmd.Parameters.AddWithValue("pc", pc);
            pCmd.Parameters.AddWithValue("min_q", safeMin);
            pCmd.Parameters.AddWithValue("max_q", safeMax);
            pCmd.Parameters.Add("ten", NpgsqlDbType.Text).Value = (object?)finalPayload.TenVatTu ?? DBNull.Value;
            pCmd.Parameters.Add("spec", NpgsqlDbType.Text).Value = (object?)finalPayload.DacDiemKyThuat ?? DBNull.Value;
            pCmd.Parameters.AddWithValue("uid", actorUserId);
            pCmd.Parameters.AddWithValue("uname", actorUsername.Length > 100 ? actorUsername[..100] : actorUsername);
            await pCmd.ExecuteNonQueryAsync(ct);
        }

        string actorDisplay = string.IsNullOrWhiteSpace(actorFullName) ? actorUsername : actorFullName;
        const string markResolvedSql = """
            UPDATE pending_minmax_materials
            SET status = 'RESOLVED',
                resolved_min_qty = @min_q,
                resolved_max_qty = @max_q,
                resolved_by_user_id = @uid,
                resolved_by = @uname,
                note = COALESCE(@note, note),
                resolved_at = NOW()
            WHERE minmax_id = @id
            RETURNING
                minmax_id, batch_id, source_row_number, plant_code,
                ma_vat_tu, ten_vat_tu, dac_diem_ky_thuat, don_vi, nha_san_xuat,
                ton_kho_h1, ton_kho_h2, existing_min_qty, existing_max_qty, xuong_su_dung,
                raw_payload::text, status, resolved_min_qty, resolved_max_qty,
                resolved_by, note, resolved_at, created_at;
            """;

        PendingMinMaxMaterialDto updated;
        await using (var uCmd = new NpgsqlCommand(markResolvedSql, conn, tx))
        {
            uCmd.Parameters.AddWithValue("id", minmaxId);
            uCmd.Parameters.AddWithValue("min_q", safeMin);
            uCmd.Parameters.AddWithValue("max_q", safeMax);
            uCmd.Parameters.AddWithValue("uid", actorUserId);
            uCmd.Parameters.AddWithValue("uname", actorDisplay.Length > 100 ? actorDisplay[..100] : actorDisplay);
            uCmd.Parameters.Add("note", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(note) ? DBNull.Value : note.Trim();
            await using var r = await uCmd.ExecuteReaderAsync(ct);
            await r.ReadAsync(ct);
            updated = MapRow(r);
        }

        Dictionary<string, object?>? afterSnap = await AuditLogService.LoadMaterialAuditSnapshotAsync(conn, tx, current.MaVatTu, ct);
        var auditBefore = beforeSnap is not null
            ? new Dictionary<string, object?>(beforeSnap)
            : new Dictionary<string, object?>
            {
                ["ma_vat_tu"] = current.MaVatTu,
                ["ten_vat_tu"] = current.TenVatTu,
                ["min_qty"] = current.ExistingMinQty,
                ["max_qty"] = current.ExistingMaxQty,
            };
        auditBefore["trang_thai"] = "Chờ bổ sung Min/Max";

        var auditAfter = afterSnap is not null
            ? new Dictionary<string, object?>(afterSnap)
            : new Dictionary<string, object?> { ["ma_vat_tu"] = current.MaVatTu };
        auditAfter["min_qty"] = safeMin;
        auditAfter["max_qty"] = safeMax;
        auditAfter["trang_thai"] = "Đã bổ sung Min/Max & lưu kho";

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, effectivePlant == "BOTH" ? "ALL" : effectivePlant,
            "materials", current.MaVatTu, "RESOLVE_PENDING_MINMAX",
            auditBefore, auditAfter, actorUserId,
            string.IsNullOrWhiteSpace(note) ? $"Bổ sung định mức Min={safeMin:0.##}, Max={safeMax:0.##}" : note.Trim(),
            ct);

        return updated;
    }

    public static async Task UpsertMissingMinMaxRowsOnTxAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        long? batchId,
        string plantCode,
        IReadOnlyList<ParsedExcelRow> missingRows,
        CancellationToken ct)
    {
        if (missingRows.Count == 0) return;

        await EnsureSchemaOnConnectionAsync(conn, tx, ct);

        string safePlant = plantCode is "H1" or "H2" ? plantCode : "BOTH";
        const string sql = """
            INSERT INTO pending_minmax_materials (
                batch_id, source_row_number, plant_code, ma_vat_tu, ten_vat_tu,
                dac_diem_ky_thuat, don_vi, nha_san_xuat, ton_kho_h1, ton_kho_h2,
                existing_min_qty, existing_max_qty, xuong_su_dung, raw_payload, status
            )
            VALUES (
                @batch_id, @row_num, @plant, @ma, @ten,
                @spec, @dv, @nsx, @h1, @h2,
                @ex_min, @ex_max, @ws, @payload, 'PENDING'
            )
            ON CONFLICT (UPPER(ma_vat_tu), plant_code) WHERE status = 'PENDING' DO UPDATE SET
                batch_id = COALESCE(EXCLUDED.batch_id, pending_minmax_materials.batch_id),
                ten_vat_tu = COALESCE(NULLIF(EXCLUDED.ten_vat_tu, ''), pending_minmax_materials.ten_vat_tu),
                dac_diem_ky_thuat = COALESCE(NULLIF(EXCLUDED.dac_diem_ky_thuat, ''), pending_minmax_materials.dac_diem_ky_thuat),
                don_vi = COALESCE(NULLIF(EXCLUDED.don_vi, ''), pending_minmax_materials.don_vi),
                nha_san_xuat = COALESCE(NULLIF(EXCLUDED.nha_san_xuat, ''), pending_minmax_materials.nha_san_xuat),
                ton_kho_h1 = GREATEST(EXCLUDED.ton_kho_h1, pending_minmax_materials.ton_kho_h1),
                ton_kho_h2 = GREATEST(EXCLUDED.ton_kho_h2, pending_minmax_materials.ton_kho_h2),
                existing_min_qty = COALESCE(EXCLUDED.existing_min_qty, pending_minmax_materials.existing_min_qty),
                existing_max_qty = COALESCE(EXCLUDED.existing_max_qty, pending_minmax_materials.existing_max_qty),
                xuong_su_dung = COALESCE(NULLIF(EXCLUDED.xuong_su_dung, ''), pending_minmax_materials.xuong_su_dung),
                raw_payload = EXCLUDED.raw_payload;
            """;

        foreach (ParsedExcelRow r in missingRows)
        {
            string code = (r.NormalizedMaVatTu ?? ExcelImportPipelineEngine.NormalizeCode(r.RawMaVatTu ?? string.Empty)).Trim();
            if (code.Length == 0) continue;
            if (code.Length > 64) code = code[..64];

            string ten = string.IsNullOrWhiteSpace(r.TenVatTu) ? code : r.TenVatTu.Trim();
            string dv = string.IsNullOrWhiteSpace(r.DonVi) ? "Chiếc" : r.DonVi.Trim();
            if (dv.Length > 32) dv = dv[..32];

            string? ws = string.IsNullOrWhiteSpace(r.XuongSuDung) ? null : r.XuongSuDung.Trim();
            if (ws is not null && ws.Length > 120) ws = ws[..120];

            string payloadJson = JsonSerializer.Serialize(new
            {
                stt = r.Stt,
                ma_vat_tu = code,
                ten_vat_tu = ten,
                dac_diem_ky_thuat = r.DacDiemKyThuat,
                nha_san_xuat = r.NhaSanXuat,
                don_vi = dv,
                tong_thiet_bi_su_dung = r.TongThietBiSuDung,
                ton_kho_h1 = r.TonKhoH1,
                ton_kho_h2 = r.TonKhoH2,
                min_qty = r.MinQty,
                max_qty = r.MaxQty,
                xuong_su_dung = ws,
                spare_nguoi_dat = r.SpareNguoiDat,
                spare_muc_dich = r.SpareMucDich,
                ghi_chu = r.GhiChu
            }, ImportPipelineRepository.JsonOptions);

            await using var cmd = new NpgsqlCommand(sql, conn, tx);
            cmd.Parameters.Add("batch_id", NpgsqlDbType.Bigint).Value = batchId.HasValue ? batchId.Value : DBNull.Value;
            cmd.Parameters.Add("row_num", NpgsqlDbType.Integer).Value = r.SourceRowNumber > 0 ? r.SourceRowNumber : DBNull.Value;
            cmd.Parameters.AddWithValue("plant", safePlant);
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.AddWithValue("ten", ten);
            cmd.Parameters.Add("spec", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(r.DacDiemKyThuat) ? DBNull.Value : r.DacDiemKyThuat.Trim();
            cmd.Parameters.AddWithValue("dv", dv);
            cmd.Parameters.Add("nsx", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(r.NhaSanXuat) ? DBNull.Value : r.NhaSanXuat.Trim();
            cmd.Parameters.AddWithValue("h1", Math.Max(0m, r.TonKhoH1 ?? 0m));
            cmd.Parameters.AddWithValue("h2", Math.Max(0m, r.TonKhoH2 ?? 0m));
            cmd.Parameters.Add("ex_min", NpgsqlDbType.Numeric).Value = r.MinQty.HasValue ? r.MinQty.Value : DBNull.Value;
            cmd.Parameters.Add("ex_max", NpgsqlDbType.Numeric).Value = r.MaxQty.HasValue ? r.MaxQty.Value : DBNull.Value;
            cmd.Parameters.Add("ws", NpgsqlDbType.Varchar).Value = (object?)ws ?? DBNull.Value;
            cmd.Parameters.Add("payload", NpgsqlDbType.Jsonb).Value = payloadJson;
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    public async Task<IReadOnlyList<PendingMinMaxMaterialDto>> GetAllPendingForExportAsync(
        string? warehouse,
        string? q,
        CancellationToken ct = default)
    {
        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await EnsureSchemaOnConnectionAsync(conn, null, ct);

        var where = new List<string> { "p.status = 'PENDING'" };
        var parameters = new List<(string Name, object Value)>();

        string? wh = WarehouseScopeFilter.Normalize(warehouse);
        if (wh is not null)
        {
            where.Add("UPPER(p.plant_code) IN (@wh, 'BOTH')");
            parameters.Add(("wh", wh));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            where.Add("""
                (
                    p.ma_vat_tu ILIKE @q
                    OR p.ten_vat_tu ILIKE @q
                    OR COALESCE(p.dac_diem_ky_thuat, '') ILIKE @q
                    OR COALESCE(p.nha_san_xuat, '') ILIKE @q
                    OR COALESCE(p.xuong_su_dung, '') ILIKE @q
                )
                """);
            parameters.Add(("q", $"%{q.Trim()}%"));
        }

        string sql = $"""
            SELECT
                p.minmax_id, p.batch_id, p.source_row_number, p.plant_code,
                p.ma_vat_tu, p.ten_vat_tu, p.dac_diem_ky_thuat, p.don_vi, p.nha_san_xuat,
                p.ton_kho_h1, p.ton_kho_h2, p.existing_min_qty, p.existing_max_qty, p.xuong_su_dung,
                p.raw_payload::text, p.status, p.resolved_min_qty, p.resolved_max_qty,
                p.resolved_by, p.note, p.resolved_at, p.created_at
            FROM pending_minmax_materials p
            WHERE {string.Join(" AND ", where)}
            ORDER BY p.plant_code ASC, p.ma_vat_tu ASC
            LIMIT 50000;
            """;

        var items = new List<PendingMinMaxMaterialDto>();
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var (name, val) in parameters) cmd.Parameters.AddWithValue(name, val);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            items.Add(MapRow(r));
        }

        return items;
    }

    private static PendingMinMaxMaterialDto MapRow(NpgsqlDataReader r) =>
        new(
            MinmaxId: r.GetInt64(0),
            BatchId: r.IsDBNull(1) ? null : r.GetInt64(1),
            SourceRowNumber: r.IsDBNull(2) ? null : r.GetInt32(2),
            PlantCode: r.GetString(3),
            MaVatTu: r.GetString(4),
            TenVatTu: r.GetString(5),
            DacDiemKyThuat: r.IsDBNull(6) ? null : r.GetString(6),
            DonVi: r.GetString(7),
            NhaSanXuat: r.IsDBNull(8) ? null : r.GetString(8),
            TonKhoH1: r.GetDecimal(9),
            TonKhoH2: r.GetDecimal(10),
            ExistingMinQty: r.IsDBNull(11) ? null : r.GetDecimal(11),
            ExistingMaxQty: r.IsDBNull(12) ? null : r.GetDecimal(12),
            XuongSuDung: r.IsDBNull(13) ? null : r.GetString(13),
            RawPayloadJson: r.GetString(14),
            Status: r.GetString(15),
            ResolvedMinQty: r.IsDBNull(16) ? null : r.GetDecimal(16),
            ResolvedMaxQty: r.IsDBNull(17) ? null : r.GetDecimal(17),
            ResolvedBy: r.IsDBNull(18) ? null : r.GetString(18),
            Note: r.IsDBNull(19) ? null : r.GetString(19),
            ResolvedAt: r.IsDBNull(20) ? null : r.GetFieldValue<DateTimeOffset>(20),
            CreatedAt: r.GetFieldValue<DateTimeOffset>(21));
}
