using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WmsDemo.Api.Auth;
using WmsDemo.Core.Domain;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/pending-minmax")]
public sealed class PendingMinMaxController(PendingMinMaxRepository repo) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetPendingMinMax(
        [FromQuery] string? status = "PENDING",
        [FromQuery] string? warehouse = null,
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery(Name = "page_size")] int pageSize = 50,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        int safePage = Math.Max(1, page);
        int safeSize = Math.Clamp(pageSize, 1, 200);
        var (total, pendingCount, h1Pending, h2Pending, items) = await repo.GetPendingMinMaxAsync(
            status, warehouse, q, safePage, safeSize, ct);

        return Ok(new
        {
            total,
            page = safePage,
            page_size = safeSize,
            pending_count = pendingCount,
            h1_pending_count = h1Pending,
            h2_pending_count = h2Pending,
            items
        });
    }

    [HttpPost("{minmax_id:long}/resolve")]
    public async Task<IActionResult> ResolvePendingMinMax(
        [FromRoute(Name = "minmax_id")] long minmaxId,
        [FromBody] ResolvePendingMinMaxRequest req,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        if (!RbacPolicy.CanAssignPendingCodes(caller.Role))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ Quản trị viên, Quản lý kho hoặc Nhân viên kho mới được phép bổ sung Min/Max."));
        }

        if (req is null)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Thiếu thông tin định mức Min/Max."));
        }

        try
        {
            PendingMinMaxMaterialDto? updated = await repo.ResolveAsync(
                minmaxId, req, caller.UserId, caller.Username, caller.FullName, ct);

            return updated is null
                ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy mục chờ bổ sung Min/Max #{minmaxId}."))
                : Ok(updated);
        }
        catch (BusinessRuleException ex)
        {
            return StatusCode(ex.HttpStatus, new ApiErrorResponse(ex.ErrorCode, ex.Message));
        }
    }

    [HttpPost("resolve-bulk")]
    public async Task<IActionResult> BulkResolvePendingMinMax(
        [FromBody] BulkResolvePendingMinMaxRequest req,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        if (!RbacPolicy.CanAssignPendingCodes(caller.Role))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ Quản trị viên, Quản lý kho hoặc Nhân viên kho mới được phép bổ sung Min/Max hàng loạt."));
        }

        if (req is null || req.Items is null || req.Items.Count == 0)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Vui lòng chọn ít nhất 1 vật tư để lưu Min/Max."));
        }

        try
        {
            BulkResolvePendingMinMaxResponse result = await repo.BulkResolveAsync(
                req, caller.UserId, caller.Username, caller.FullName, ct);
            return Ok(result);
        }
        catch (BusinessRuleException ex)
        {
            return StatusCode(ex.HttpStatus, new ApiErrorResponse(ex.ErrorCode, ex.Message));
        }
    }

    [HttpPatch("{minmax_id:long}/cancel")]
    public async Task<IActionResult> CancelPendingMinMax(
        [FromRoute(Name = "minmax_id")] long minmaxId,
        [FromBody] CancelPendingMinMaxRequest? req,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        if (!RbacPolicy.IsAdminOrManager(caller.Role))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ Quản trị viên hoặc Quản lý kho mới được hủy mục chờ bổ sung Min/Max."));
        }

        PendingMinMaxMaterialDto? cancelled = await repo.CancelAsync(
            minmaxId, req?.Note, caller.UserId, caller.Username, caller.FullName, ct);

        return cancelled is null
            ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy mục chờ bổ sung Min/Max #{minmaxId}."))
            : Ok(cancelled);
    }
}
