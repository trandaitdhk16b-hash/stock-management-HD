using System.Text.Json;
using Npgsql;
using NpgsqlTypes;
using WmsDemo.Core.Domain;
using WmsDemo.Infrastructure.Data;
using WmsDemo.Infrastructure.Services;

namespace WmsDemo.Infrastructure.Repositories;

public sealed class AdminRepository(IDbConnectionFactory dbFactory)
{
    public async Task<IReadOnlyList<UserSummaryDto>> GetUsersAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT user_id, username, full_name, role, home_plant_code, permissions_json::text, is_active, created_at
            FROM users
            ORDER BY created_at ASC, username ASC;
            """;

        var list = new List<UserSummaryDto>();
        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(new UserSummaryDto(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                AuthRepository.ParsePermissions(reader.GetString(5)),
                reader.GetBoolean(6),
                reader.GetFieldValue<DateTimeOffset>(7)));
        }
        return list;
    }

    public async Task<UserSummaryDto> CreateUserAsync(
        CreateUserRequest req,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        string passwordHash = BCrypt.Net.BCrypt.HashPassword(req.Password, workFactor: 11);
        IReadOnlyList<string> perms = req.Permissions ?? DefaultPermissionsForRole(req.Role, req.HomePlantCode);
        string permsJson = JsonSerializer.Serialize(perms);

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        const string sql = """
            INSERT INTO users (username, password_hash, full_name, role, home_plant_code, permissions_json, is_active, created_by)
            VALUES (@username, @password_hash, @full_name, @role, @home_plant_code, @permissions_json, TRUE, @created_by)
            RETURNING user_id, username, full_name, role, home_plant_code, permissions_json::text, is_active, created_at;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("username", req.Username.Trim());
        cmd.Parameters.AddWithValue("password_hash", passwordHash);
        cmd.Parameters.AddWithValue("full_name", req.FullName.Trim());
        cmd.Parameters.AddWithValue("role", req.Role.ToUpperInvariant());
        cmd.Parameters.AddWithValue("home_plant_code", req.HomePlantCode.ToUpperInvariant());
        cmd.Parameters.Add("permissions_json", NpgsqlDbType.Jsonb).Value = permsJson;
        cmd.Parameters.AddWithValue("created_by", actorUserId);

        UserSummaryDto created;
        await using (var reader = await cmd.ExecuteReaderAsync(ct))
        {
            await reader.ReadAsync(ct);
            created = new UserSummaryDto(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                AuthRepository.ParsePermissions(reader.GetString(5)),
                reader.GetBoolean(6),
                reader.GetFieldValue<DateTimeOffset>(7));
        }

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, created.HomePlantCode, "users", created.UserId.ToString(), "CREATE_USER",
            null, new { created.Username, created.Role, created.HomePlantCode, created.Permissions },
            actorUserId, ct: ct);

        await tx.CommitAsync(ct);
        return created;
    }

    public async Task<UserSummaryDto?> UpdateUserAsync(
        Guid userId,
        UpdateUserRequest req,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        const string selectSql = """
            SELECT user_id, username, full_name, role, home_plant_code, permissions_json::text, is_active, created_at
            FROM users WHERE user_id = @user_id LIMIT 1;
            """;

        UserSummaryDto? before = null;
        await using (var sel = new NpgsqlCommand(selectSql, conn, tx))
        {
            sel.Parameters.AddWithValue("user_id", userId);
            await using var r = await sel.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct))
            {
                before = new UserSummaryDto(
                    r.GetGuid(0), r.GetString(1), r.GetString(2), r.GetString(3),
                    r.GetString(4), AuthRepository.ParsePermissions(r.GetString(5)),
                    r.GetBoolean(6), r.GetFieldValue<DateTimeOffset>(7));
            }
        }

        if (before is null)
        {
            return null;
        }

        string newFullName = req.FullName?.Trim() ?? before.FullName;
        string newRole = req.Role?.ToUpperInvariant() ?? before.Role;
        string newPlant = req.HomePlantCode?.ToUpperInvariant() ?? before.HomePlantCode;
        IReadOnlyList<string> newPerms = req.Permissions ?? before.Permissions;
        bool newActive = req.IsActive ?? before.IsActive;

        const string updateSql = """
            UPDATE users
            SET full_name = @full_name,
                role = @role,
                home_plant_code = @home_plant_code,
                permissions_json = @permissions_json,
                is_active = @is_active
            WHERE user_id = @user_id
            RETURNING user_id, username, full_name, role, home_plant_code, permissions_json::text, is_active, created_at;
            """;

        await using var upd = new NpgsqlCommand(updateSql, conn, tx);
        upd.Parameters.AddWithValue("user_id", userId);
        upd.Parameters.AddWithValue("full_name", newFullName);
        upd.Parameters.AddWithValue("role", newRole);
        upd.Parameters.AddWithValue("home_plant_code", newPlant);
        upd.Parameters.Add("permissions_json", NpgsqlDbType.Jsonb).Value = JsonSerializer.Serialize(newPerms);
        upd.Parameters.AddWithValue("is_active", newActive);

        UserSummaryDto after;
        await using (var r = await upd.ExecuteReaderAsync(ct))
        {
            await r.ReadAsync(ct);
            after = new UserSummaryDto(
                r.GetGuid(0), r.GetString(1), r.GetString(2), r.GetString(3),
                r.GetString(4), AuthRepository.ParsePermissions(r.GetString(5)),
                r.GetBoolean(6), r.GetFieldValue<DateTimeOffset>(7));
        }

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, after.HomePlantCode, "users", userId.ToString(), "UPDATE_USER",
            before, after, actorUserId, ct: ct);

        await tx.CommitAsync(ct);
        return after;
    }

    public async Task<IReadOnlyList<DeviceDto>> GetDevicesAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT device_id, device_fingerprint, device_name, plant_code, assigned_user_id,
                   approval_status, requested_at, approved_by, approved_at, last_seen_ip
            FROM devices
            ORDER BY requested_at DESC;
            """;

        var list = new List<DeviceDto>();
        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(MapDevice(reader));
        }
        return list;
    }

    public async Task<DeviceDto> CreateDeviceAsync(
        RegisterDeviceRequest req,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        string status = string.IsNullOrWhiteSpace(req.ApprovalStatus)
            ? "PENDING"
            : req.ApprovalStatus.ToUpperInvariant();

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        const string sql = """
            INSERT INTO devices (
                device_fingerprint, device_name, plant_code, assigned_user_id,
                approval_status, approved_by, approved_at
            ) VALUES (
                @fp, @name, @plant, @assigned,
                @status, @approved_by, @approved_at
            )
            RETURNING device_id, device_fingerprint, device_name, plant_code, assigned_user_id,
                      approval_status, requested_at, approved_by, approved_at, last_seen_ip;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("fp", req.DeviceFingerprint.Trim());
        cmd.Parameters.AddWithValue("name", req.DeviceName.Trim());
        cmd.Parameters.AddWithValue("plant", req.PlantCode.ToUpperInvariant());
        cmd.Parameters.Add("assigned", NpgsqlDbType.Uuid).Value = (object?)req.AssignedUserId ?? DBNull.Value;
        cmd.Parameters.AddWithValue("status", status);
        cmd.Parameters.Add("approved_by", NpgsqlDbType.Uuid).Value = status == "APPROVED" ? actorUserId : DBNull.Value;
        cmd.Parameters.Add("approved_at", NpgsqlDbType.TimestampTz).Value = status == "APPROVED" ? DateTimeOffset.UtcNow : DBNull.Value;

        DeviceDto created;
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            await r.ReadAsync(ct);
            created = MapDevice(r);
        }

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, created.PlantCode, "devices", created.DeviceId.ToString(), "REGISTER_DEVICE",
            null, created, actorUserId, ct: ct);

        await tx.CommitAsync(ct);
        return created;
    }

    public async Task<DeviceDto?> UpdateDeviceAsync(
        Guid deviceId,
        UpdateDeviceRequest req,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        const string selSql = """
            SELECT device_id, device_fingerprint, device_name, plant_code, assigned_user_id,
                   approval_status, requested_at, approved_by, approved_at, last_seen_ip
            FROM devices WHERE device_id = @id LIMIT 1;
            """;

        DeviceDto? before = null;
        await using (var sel = new NpgsqlCommand(selSql, conn, tx))
        {
            sel.Parameters.AddWithValue("id", deviceId);
            await using var r = await sel.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct))
            {
                before = MapDevice(r);
            }
        }

        if (before is null)
        {
            return null;
        }

        string newStatus = req.ApprovalStatus?.ToUpperInvariant() ?? before.ApprovalStatus;
        string newName = req.DeviceName?.Trim() ?? before.DeviceName;
        string newPlant = req.PlantCode?.ToUpperInvariant() ?? before.PlantCode;
        Guid? newUser = req.AssignedUserId ?? before.AssignedUserId;

        const string updSql = """
            UPDATE devices
            SET device_name = @name,
                plant_code = @plant,
                assigned_user_id = @assigned,
                approval_status = @status,
                approved_by = CASE WHEN @status = 'APPROVED' THEN @actor ELSE approved_by END,
                approved_at = CASE WHEN @status = 'APPROVED' THEN NOW() ELSE approved_at END,
                revoked_by = CASE WHEN @status = 'REVOKED' THEN @actor ELSE revoked_by END,
                revoked_at = CASE WHEN @status = 'REVOKED' THEN NOW() ELSE revoked_at END
            WHERE device_id = @id
            RETURNING device_id, device_fingerprint, device_name, plant_code, assigned_user_id,
                      approval_status, requested_at, approved_by, approved_at, last_seen_ip;
            """;

        await using var upd = new NpgsqlCommand(updSql, conn, tx);
        upd.Parameters.AddWithValue("id", deviceId);
        upd.Parameters.AddWithValue("name", newName);
        upd.Parameters.AddWithValue("plant", newPlant);
        upd.Parameters.Add("assigned", NpgsqlDbType.Uuid).Value = (object?)newUser ?? DBNull.Value;
        upd.Parameters.AddWithValue("status", newStatus);
        upd.Parameters.AddWithValue("actor", actorUserId);

        DeviceDto after;
        await using (var r = await upd.ExecuteReaderAsync(ct))
        {
            await r.ReadAsync(ct);
            after = MapDevice(r);
        }

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, after.PlantCode, "devices", deviceId.ToString(), "UPDATE_DEVICE_STATUS",
            before, after, actorUserId, ct: ct);

        await tx.CommitAsync(ct);
        return after;
    }

    private static DeviceDto MapDevice(NpgsqlDataReader r) =>
        new(
            r.GetGuid(0),
            r.GetString(1),
            r.GetString(2),
            r.GetString(3),
            r.IsDBNull(4) ? null : r.GetGuid(4),
            r.GetString(5),
            r.GetFieldValue<DateTimeOffset>(6),
            r.IsDBNull(7) ? null : r.GetGuid(7),
            r.IsDBNull(8) ? null : r.GetFieldValue<DateTimeOffset>(8),
            r.IsDBNull(9) ? null : r.GetString(9));

    public static IReadOnlyList<string> DefaultPermissionsForRole(string role, string homePlantCode)
    {
        string r = role.ToUpperInvariant();
        string p = homePlantCode.ToUpperInvariant();

        if (r == Roles.Admin)
        {
            return
            [
                Permissions.ViewOverview,
                Permissions.ManageMaterials,
                Permissions.EditWarehouseH1,
                Permissions.EditWarehouseH2,
                Permissions.ManageOrders,
                Permissions.ResolveDuplicates,
                Permissions.AssignPendingCodes,
                Permissions.ManageAdmin
            ];
        }

        if (r == Roles.Engineer)
        {
            return
            [
                Permissions.ViewOverview,
                Permissions.CreateEngineerOrder,
                Permissions.ViewOrders
            ];
        }

        if (r == Roles.Manager)
        {
            var managerPerms = new List<string>
            {
                Permissions.ViewOverview,
                Permissions.ManageMaterials
            };
            if (p is "HTMV1" or "ALL") managerPerms.Add(Permissions.EditWarehouseH1);
            if (p is "HTMV2" or "ALL") managerPerms.Add(Permissions.EditWarehouseH2);
            managerPerms.Add(Permissions.ManageOrders);
            managerPerms.Add(Permissions.ResolveDuplicates);
            managerPerms.Add(Permissions.AssignPendingCodes);
            return managerPerms;
        }

        var staffPerms = new List<string> { Permissions.ViewOverview };
        if (p is "HTMV1" or "ALL") staffPerms.Add(Permissions.EditWarehouseH1);
        if (p is "HTMV2" or "ALL") staffPerms.Add(Permissions.EditWarehouseH2);
        staffPerms.Add(Permissions.CreateOrder);
        staffPerms.Add(Permissions.AssignPendingCodes);
        return staffPerms;
    }
}
