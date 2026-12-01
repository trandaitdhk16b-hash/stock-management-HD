using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using WmsDemo.Api.Auth;
using WmsDemo.Core.Domain;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
public sealed class DashboardWorkshopsController(SparePartsRepository repo) : ControllerBase
{
    [HttpGet("dashboard/summary")]
    public async Task<IActionResult> GetDashboardSummary([FromQuery] string? warehouse, CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        DashboardSummaryDto summary = await repo.GetDashboardSummaryAsync(ct, warehouse);
        return Ok(summary);
    }

    [HttpGet("workshops")]
    public async Task<IActionResult> GetWorkshops(CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        var items = await repo.GetWorkshopsAsync(ct);
        return Ok(new { items });
    }

    [HttpPost("workshops")]
    public async Task<IActionResult> CreateWorkshop([FromBody] CreateWorkshopRequest req, CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null || !RbacPolicy.IsAdmin(caller.Role))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(ErrorCodes.ErrForbiddenAdminOnly, "Chỉ ADMIN mới được phép thêm danh mục xưởng."));
        }

        if (req is null || string.IsNullOrWhiteSpace(req.WorkshopCode) || string.IsNullOrWhiteSpace(req.WorkshopName))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Bắt buộc nhập workshop_code và workshop_name."));
        }

        try
        {
            WorkshopDto created = await repo.CreateWorkshopAsync(req, caller.UserId, ct);
            return Created($"/api/v1/workshops/{created.WorkshopCode}", created);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new ApiErrorResponse(ErrorCodes.ErrValidation, $"Mã xưởng '{req.WorkshopCode.Trim().ToUpperInvariant()}' đã tồn tại."));
        }
    }

    [HttpPatch("workshops/{code}")]
    public async Task<IActionResult> UpdateWorkshop(string code, [FromBody] UpdateWorkshopRequest req, CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null || !RbacPolicy.IsAdmin(caller.Role))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(ErrorCodes.ErrForbiddenAdminOnly, "Chỉ ADMIN mới được phép cập nhật danh mục xưởng."));
        }

        if (req is null || (req.WorkshopName is not null && string.IsNullOrWhiteSpace(req.WorkshopName)))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Thông tin cập nhật xưởng không hợp lệ."));
        }

        WorkshopDto? updated = await repo.UpdateWorkshopAsync(code, req, caller.UserId, ct);
        return updated is null
            ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy xưởng '{code}'."))
            : Ok(updated);
    }
}
