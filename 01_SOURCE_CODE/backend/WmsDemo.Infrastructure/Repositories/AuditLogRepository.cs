using System.Globalization;
using System.Text.Json;
using Npgsql;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Data;

namespace WmsDemo.Infrastructure.Repositories;

public sealed class AuditLogRepository(IDbConnectionFactory dbFactory)
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public async Task<(int Total, IReadOnlyList<AuditLogItemDto> Items)> GetAuditLogsAsync(
        string? action,
        string? q,
        int page,
        int pageSize,
        CancellationToken ct = default,
        string? warehouse = null,
        string? fromDate = null,
        string? toDate = null)
    {
        int safePage = Math.Max(1, page);
        int safeSize = Math.Clamp(pageSize, 1, 200);
        int offset = (safePage - 1) * safeSize;

        var where = new List<string>();
        var parameters = new List<(string Name, object Value)>();

        string? wh = WarehouseScopeFilter.Normalize(warehouse);
        if (wh is not null)
        {
            where.Add("UPPER(a.plant_code) IN (@wh, 'ALL')");
            parameters.Add(("wh", wh));
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            where.Add("UPPER(a.action_code) = UPPER(@action)");
            parameters.Add(("action", action.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(fromDate)
            && DateOnly.TryParseExact(fromDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsedFrom))
        {
            var fromUtc = new DateTimeOffset(parsedFrom.ToDateTime(TimeOnly.MinValue), VietnamOffset).ToUniversalTime();
            where.Add("a.created_at >= @from_utc");
            parameters.Add(("from_utc", fromUtc));
        }

        if (!string.IsNullOrWhiteSpace(toDate)
            && DateOnly.TryParseExact(toDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsedTo))
        {
            var toExclusiveUtc = new DateTimeOffset(parsedTo.AddDays(1).ToDateTime(TimeOnly.MinValue), VietnamOffset).ToUniversalTime();
            where.Add("a.created_at < @to_utc");
            parameters.Add(("to_utc", toExclusiveUtc));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            where.Add("""
                (
                    a.entity_table ILIKE @q
                    OR a.entity_id ILIKE @q
                    OR a.action_code ILIKE @q
                    OR COALESCE(a.reason, '') ILIKE @q
                    OR u.username ILIKE @q
                    OR COALESCE(a.before_data_json::text, '') ILIKE @q
                    OR COALESCE(a.after_data_json::text, '') ILIKE @q
                )
                """);
            parameters.Add(("q", $"%{q.Trim()}%"));
        }

        string whereClause = where.Count > 0 ? $"WHERE {string.Join(" AND ", where)}" : string.Empty;

        string countSql = $"""
            SELECT COUNT(*)::int
            FROM audit_logs a
            JOIN users u ON u.user_id = a.actor_user_id
            {whereClause};
            """;

        string dataSql = $"""
            SELECT a.audit_id, a.plant_code, a.entity_table, a.entity_id, a.action_code,
                   a.before_data_json::text, a.after_data_json::text,
                   u.username, u.role, a.reason, a.created_at
            FROM audit_logs a
            JOIN users u ON u.user_id = a.actor_user_id
            {whereClause}
            ORDER BY a.created_at DESC
            LIMIT @limit OFFSET @offset;
            """;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);

        int total;
        await using (var cntCmd = new NpgsqlCommand(countSql, conn))
        {
            foreach (var (name, val) in parameters) cntCmd.Parameters.AddWithValue(name, val);
            total = Convert.ToInt32(await cntCmd.ExecuteScalarAsync(ct));
        }

        var items = new List<AuditLogItemDto>();
        await using (var cmd = new NpgsqlCommand(dataSql, conn))
        {
            foreach (var (name, val) in parameters) cmd.Parameters.AddWithValue(name, val);
            cmd.Parameters.AddWithValue("limit", safeSize);
            cmd.Parameters.AddWithValue("offset", offset);

            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                JsonElement? beforeJson = r.IsDBNull(5) ? null : JsonSerializer.Deserialize<JsonElement>(r.GetString(5));
                JsonElement? afterJson = r.IsDBNull(6) ? null : JsonSerializer.Deserialize<JsonElement>(r.GetString(6));
                items.Add(new AuditLogItemDto(
                    r.GetGuid(0),
                    r.GetString(1),
                    r.GetString(2),
                    r.GetString(3),
                    r.GetString(4),
                    beforeJson,
                    afterJson,
                    r.GetString(7),
                    r.GetString(8),
                    r.IsDBNull(9) ? null : r.GetString(9),
                    r.GetFieldValue<DateTimeOffset>(10)));
            }
        }

        return (total, items);
    }
}
