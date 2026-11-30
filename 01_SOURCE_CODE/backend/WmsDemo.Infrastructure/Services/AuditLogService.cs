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
}
