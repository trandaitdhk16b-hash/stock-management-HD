using System.Text.Json;
using Npgsql;
using NpgsqlTypes;
using WmsDemo.Infrastructure.Data;

namespace WmsDemo.Infrastructure.Services;

public sealed class AuditLogService(IDbConnectionFactory dbFactory)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public async Task WriteAsync(
        string plantCode,
        string entityTable,
        string entityId,
        string actionCode,
        object? beforeData,
        object? afterData,
        Guid actorUserId,
        string? reason = null,
        CancellationToken ct = default)
    {
        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await WriteOnConnectionAsync(
            conn, null, plantCode, entityTable, entityId, actionCode,
            beforeData, afterData, actorUserId, reason, ct);
    }

    public static async Task WriteOnConnectionAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction? tx,
        string plantCode,
        string entityTable,
        string entityId,
        string actionCode,
        object? beforeData,
        object? afterData,
        Guid actorUserId,
        string? reason = null,
        CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO audit_logs (
                plant_code, entity_table, entity_id, action_code,
                before_data_json, after_data_json, actor_user_id, reason
            ) VALUES (
                @plant_code, @entity_table, @entity_id, @action_code,
                @before_json, @after_json, @actor_user_id, @reason
            );
            """;

        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("plant_code", string.IsNullOrWhiteSpace(plantCode) ? "ALL" : plantCode.Trim().ToUpperInvariant());
        cmd.Parameters.AddWithValue("entity_table", entityTable);
        cmd.Parameters.AddWithValue("entity_id", entityId);
        cmd.Parameters.AddWithValue("action_code", actionCode);

        var pBefore = cmd.Parameters.Add("before_json", NpgsqlDbType.Jsonb);
        pBefore.Value = beforeData is null ? DBNull.Value : JsonSerializer.Serialize(beforeData, JsonOptions);

        var pAfter = cmd.Parameters.Add("after_json", NpgsqlDbType.Jsonb);
        pAfter.Value = afterData is null ? DBNull.Value : JsonSerializer.Serialize(afterData, JsonOptions);

        cmd.Parameters.AddWithValue("actor_user_id", actorUserId);
        cmd.Parameters.Add("reason", NpgsqlDbType.Text).Value =
            string.IsNullOrWhiteSpace(reason) ? DBNull.Value : reason.Trim();

        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>
    /// Captures a complete, standardized before/after snapshot of a material across core tables
    /// (materials, H1/H2 stock, Min/Max, plant profiles, and workshops) for clear Audit Log diffs.
    /// Returns null if the material does not yet exist in public.materials.
    /// </summary>
    public static async Task<Dictionary<string, object?>?> LoadMaterialAuditSnapshotAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction? tx,
        string maVatTu,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(maVatTu))
        {
            return null;
        }

        const string sql = """
            SELECT
                m.ma_vat_tu,
                m.ten_vat_tu,
                m.dac_diem_ky_thuat,
                m.nha_san_xuat,
                m.don_vi,
                m.tong_thiet_bi_su_dung,
                COALESCE(mm.min_qty, 0::numeric(18,4)) AS min_qty,
                COALESCE(mm.max_qty, 0::numeric(18,4)) AS max_qty,
                COALESCE(h1.ton_kho_h1, 0::numeric(18,4)) AS ton_kho_h1,
                h1.vi_tri AS vi_tri_h1,
                h1.nguoi_dat AS nguoi_dat_h1,
                h1.muc_dich AS muc_dich_h1,
                COALESCE(h2.ton_kho_h2, 0::numeric(18,4)) AS ton_kho_h2,
                h2.vi_tri AS vi_tri_h2,
                h2.nguoi_dat AS nguoi_dat_h2,
                h2.muc_dich AS muc_dich_h2,
                (
                    SELECT string_agg(w.workshop_code, ', ' ORDER BY w.workshop_code)
                    FROM material_workshop_usage w
                    WHERE w.ma_vat_tu = m.ma_vat_tu
                      AND (w.thiet_bi_su_dung_qty > 0 OR w.sl_thuc_te_qty > 0)
                ) AS xuong_su_dung,
                (
                    SELECT string_agg(p.plant_code, ', ' ORDER BY p.plant_code)
                    FROM material_plant_profiles p
                    WHERE p.ma_vat_tu = m.ma_vat_tu
                ) AS kho_spare
            FROM materials m
            LEFT JOIN material_min_max mm ON mm.ma_vat_tu = m.ma_vat_tu
            LEFT JOIN warehouse_h1_stock h1 ON h1.ma_vat_tu = m.ma_vat_tu
            LEFT JOIN warehouse_h2_stock h2 ON h2.ma_vat_tu = m.ma_vat_tu
            WHERE UPPER(m.ma_vat_tu) = UPPER(@code)
            LIMIT 1;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("code", maVatTu.Trim());
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct))
        {
            return null;
        }

        return new Dictionary<string, object?>
        {
            ["ma_vat_tu"] = r.GetString(0),
            ["ten_vat_tu"] = r.GetString(1),
            ["dac_diem_ky_thuat"] = r.IsDBNull(2) ? null : r.GetString(2),
            ["nha_san_xuat"] = r.IsDBNull(3) ? null : r.GetString(3),
            ["don_vi"] = r.GetString(4),
            ["tong_thiet_bi_su_dung"] = r.IsDBNull(5) ? null : r.GetString(5),
            ["min_qty"] = r.GetDecimal(6),
            ["max_qty"] = r.GetDecimal(7),
            ["ton_kho_h1"] = r.GetDecimal(8),
            ["vi_tri_h1"] = r.IsDBNull(9) ? null : r.GetString(9),
            ["nguoi_dat_h1"] = r.IsDBNull(10) ? null : r.GetString(10),
            ["muc_dich_h1"] = r.IsDBNull(11) ? null : r.GetString(11),
            ["ton_kho_h2"] = r.GetDecimal(12),
            ["vi_tri_h2"] = r.IsDBNull(13) ? null : r.GetString(13),
            ["nguoi_dat_h2"] = r.IsDBNull(14) ? null : r.GetString(14),
            ["muc_dich_h2"] = r.IsDBNull(15) ? null : r.GetString(15),
            ["xuong_su_dung"] = r.IsDBNull(16) ? null : r.GetString(16),
            ["kho_spare"] = r.IsDBNull(17) ? null : r.GetString(17)
        };
    }
}
