using System.Text.Json;
using Npgsql;
using WmsDemo.Core.Domain;
using WmsDemo.Infrastructure.Data;

namespace WmsDemo.Infrastructure.Repositories;

public sealed record AuthUserRecord(
    Guid UserId,
    string Username,
    string PasswordHash,
    string FullName,
    string Role,
    string HomePlantCode,
    IReadOnlyList<string> Permissions,
    bool IsActive,
    DateTimeOffset CreatedAt);

public sealed class AuthRepository(IDbConnectionFactory dbFactory)
{
    public async Task<AuthUserRecord?> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        const string sql = """
            SELECT user_id, username, password_hash, full_name, role, home_plant_code, permissions_json::text, is_active, created_at
            FROM users
            WHERE username = @username
            LIMIT 1;
            """;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("username", username.Trim());

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? MapAuthUser(reader) : null;
    }

    public async Task<UserSummaryDto?> GetUserSummaryByIdAsync(Guid userId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT user_id, username, full_name, role, home_plant_code, permissions_json::text, is_active, created_at
            FROM users
            WHERE user_id = @user_id
            LIMIT 1;
            """;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("user_id", userId);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return null;
        }

        var perms = ParsePermissions(reader.GetString(5));
        return new UserSummaryDto(
            reader.GetGuid(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            perms,
            reader.GetBoolean(6),
            reader.GetFieldValue<DateTimeOffset>(7));
    }

    public async Task<string> ResolveAndTouchDeviceAsync(
        string? deviceFingerprint,
        string? remoteIp,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(deviceFingerprint))
        {
            return "APPROVED";
        }

        const string selectSql = """
            SELECT device_id, approval_status
            FROM devices
            WHERE device_fingerprint = @fp
            LIMIT 1;
            """;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(selectSql, conn);
        cmd.Parameters.AddWithValue("fp", deviceFingerprint.Trim());

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            // Unknown fingerprint in Demo convenience mode allowed unless explicitly registered as PENDING/REVOKED
            return "APPROVED";
        }

        Guid deviceId = reader.GetGuid(0);
        string status = reader.GetString(1);
        await reader.CloseAsync();

        if (!string.IsNullOrWhiteSpace(remoteIp))
        {
            const string updateSql = "UPDATE devices SET last_seen_ip = @ip WHERE device_id = @id;";
            await using var upd = new NpgsqlCommand(updateSql, conn);
            upd.Parameters.AddWithValue("ip", remoteIp);
            upd.Parameters.AddWithValue("id", deviceId);
            await upd.ExecuteNonQueryAsync(ct);
        }

        return status;
    }

    private static AuthUserRecord MapAuthUser(NpgsqlDataReader reader) =>
        new(
            reader.GetGuid(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5),
            ParsePermissions(reader.GetString(6)),
            reader.GetBoolean(7),
            reader.GetFieldValue<DateTimeOffset>(8));

    internal static IReadOnlyList<string> ParsePermissions(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Array.Empty<string>();
        }

        return JsonSerializer.Deserialize<List<string>>(json) ?? [];
    }
}
