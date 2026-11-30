using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using WmsDemo.Api.Auth;
using WmsDemo.Core.Domain;
using WmsDemo.Infrastructure.Data;
using WmsDemo.Infrastructure.Repositories;
using WmsDemo.Infrastructure.Services;

namespace WmsDemo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/admin")]
public sealed class AdminController(AdminRepository adminRepo, IDbConnectionFactory? dbFactory = null) : ControllerBase
{
    private static readonly HashSet<string> ValidRoles = Roles.All;
    private static readonly HashSet<string> ValidPlantScopes = new(["HTMV1", "HTMV2", "ALL"], StringComparer.OrdinalIgnoreCase);

    internal static readonly string[] ResettableCoreTables =
    [
        "orders",
        "warehouse_h1_stock",
        "warehouse_h2_stock",
        "material_min_max",
        "material_workshop_usage",
        "duplicate_material_queue",
        "pending_code_materials",
        "import_batches",
        "materials"
    ];

    internal const string TruncateCoreDataSql = """
        TRUNCATE TABLE
            orders,
            warehouse_h1_stock,
            warehouse_h2_stock,
            material_min_max,
            material_workshop_usage,
            duplicate_material_queue,
            pending_code_materials,
            import_batches,
            materials
        RESTART IDENTITY CASCADE;
        """;

    private IActionResult ForbiddenAdminOnly() =>
        StatusCode(StatusCodes.Status403Forbidden,
            new ApiErrorResponse(ErrorCodes.ErrForbiddenAdminOnly, "Chỉ tài khoản ADMIN mới được phép thực hiện thao tác quản trị này."));

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null || !RbacPolicy.IsAdmin(caller.Role))
        {
            return ForbiddenAdminOnly();
        }

        var users = await adminRepo.GetUsersAsync(ct);
        return Ok(new { items = users });
    }

    [HttpPost("users")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest req, CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null || !RbacPolicy.IsAdmin(caller.Role))
        {
            return ForbiddenAdminOnly();
        }

        if (req is null ||
            string.IsNullOrWhiteSpace(req.Username) ||
            string.IsNullOrWhiteSpace(req.FullName) ||
            string.IsNullOrWhiteSpace(req.Password) ||
            string.IsNullOrWhiteSpace(req.Role) ||
            !ValidRoles.Contains(req.Role) ||
            string.IsNullOrWhiteSpace(req.HomePlantCode) ||
            !ValidPlantScopes.Contains(req.HomePlantCode))
        {
            return BadRequest(new ApiErrorResponse(
                ErrorCodes.ErrValidation,
                "Bắt buộc nhập đủ username, full_name, password, role (ADMIN|MANAGER|STAFF|ENGINEER) và home_plant_code (HTMV1|HTMV2|ALL)."));
        }

        try
        {
            UserSummaryDto created = await adminRepo.CreateUserAsync(req, caller.UserId, ct);
            return Created($"/api/v1/admin/users/{created.UserId}", created);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new ApiErrorResponse(ErrorCodes.ErrValidation, "Username đã tồn tại."));
        }
    }

    [HttpPatch("users/{userId:guid}")]
    public async Task<IActionResult> UpdateUser(Guid userId, [FromBody] UpdateUserRequest req, CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null || !RbacPolicy.IsAdmin(caller.Role))
        {
            return ForbiddenAdminOnly();
        }

        if (req is null ||
            (req.FullName is not null && string.IsNullOrWhiteSpace(req.FullName)) ||
            (req.Role is not null && !ValidRoles.Contains(req.Role)) ||
            (req.HomePlantCode is not null && !ValidPlantScopes.Contains(req.HomePlantCode)))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Thông tin cập nhật user không hợp lệ."));
        }

        UserSummaryDto? updated = await adminRepo.UpdateUserAsync(userId, req, caller.UserId, ct);
        return updated is null
            ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, "Không tìm thấy tài khoản."))
            : Ok(updated);
    }

    [HttpGet("devices")]
    public async Task<IActionResult> GetDevices(CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null || !RbacPolicy.IsAdmin(caller.Role))
        {
            return ForbiddenAdminOnly();
        }

        var devices = await adminRepo.GetDevicesAsync(ct);
        return Ok(new { items = devices });
    }

    [HttpPost("devices")]
    public async Task<IActionResult> RegisterDevice([FromBody] RegisterDeviceRequest req, CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null || !RbacPolicy.IsAdmin(caller.Role))
        {
            return ForbiddenAdminOnly();
        }

        if (req is null || string.IsNullOrWhiteSpace(req.DeviceFingerprint) || string.IsNullOrWhiteSpace(req.DeviceName))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Device fingerprint và tên thiết bị bắt buộc."));
        }

        try
        {
            DeviceDto created = await adminRepo.CreateDeviceAsync(req, caller.UserId, ct);
            return Created($"/api/v1/admin/devices/{created.DeviceId}", created);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new ApiErrorResponse(ErrorCodes.ErrValidation, "Device fingerprint đã đăng ký."));
        }
    }

    [HttpPatch("devices/{deviceId:guid}")]
    public async Task<IActionResult> UpdateDevice(Guid deviceId, [FromBody] UpdateDeviceRequest req, CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null || !RbacPolicy.IsAdmin(caller.Role))
        {
            return ForbiddenAdminOnly();
        }

        DeviceDto? updated = await adminRepo.UpdateDeviceAsync(deviceId, req, caller.UserId, ct);
        return updated is null
            ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, "Không tìm thấy thiết bị."))
            : Ok(updated);
    }

    [HttpPost("reset-core-data")]
    public async Task<IActionResult> ResetCoreData([FromBody] ResetCoreDataRequest req, CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null || !RbacPolicy.IsAdmin(caller.Role))
        {
            return ForbiddenAdminOnly();
        }

        if (req is null ||
            !string.Equals(req.ConfirmCode?.Trim(), "RESET_DATA", StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(req.Reason))
        {
            return BadRequest(new ApiErrorResponse(
                ErrorCodes.ErrValidation,
                "Bắt buộc nhập confirm_code = 'RESET_DATA' và lý do (reason) khi xóa sạch dữ liệu lõi."));
        }

        if (dbFactory is null)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ApiErrorResponse(ErrorCodes.ErrValidation, "Thiếu kết nối cơ sở dữ liệu."));
        }

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        await using (var cmd = new NpgsqlCommand(TruncateCoreDataSql, conn, tx))
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }

        DateTimeOffset resetAt = DateTimeOffset.UtcNow;

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, "ALL", "materials", "CORE_DATA_RESET", "RESET_CORE_DATA",
            null,
            new { cleared_tables = ResettableCoreTables, reset_at = resetAt },
            caller.UserId,
            req.Reason.Trim(),
            ct);

        await tx.CommitAsync(ct);

        return Ok(new
        {
            cleared_tables = ResettableCoreTables,
            reset_at = resetAt
        });
    }
}
