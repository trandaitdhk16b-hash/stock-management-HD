using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WmsDemo.Api.Auth;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/pending-codes")]
public sealed class PendingCodesController(PendingCodeRepository repo) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetPendingCodes(
        [FromQuery] string? status,
        [FromQuery(Name = "issue_type")] string? issueType,
        [FromQuery(Name = "batch_id")] long? batchId,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery(Name = "page_size")] int pageSize = 200,
        [FromQuery] string? warehouse = null,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        int safePage = Math.Max(1, page);
        int safeSize = Math.Clamp(pageSize, 1, 500);
        var (total, pendingCount, items) = await repo.GetPendingCodesAsync(status, issueType, batchId, q, ct, safePage, safeSize, warehouse);
        return Ok(new { total, page = safePage, page_size = safeSize, pending_count = pendingCount, items });
    }

    [HttpPost("{pending_id:long}/assign")]
    public async Task<IActionResult> AssignPendingCode(
        [FromRoute(Name = "pending_id")] long pendingId,
        [FromBody] AssignPendingCodeRequest req,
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
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ ADMIN, MANAGER hoặc STAFF (Nhân viên Kho) mới được phép gắn mã vật tư."));
        }

        if (req is null || string.IsNullOrWhiteSpace(req.AssignedMaVatTu))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Bắt buộc nhập mã vật tư chính thức (assigned_ma_vat_tu)."));
        }

        string normalizedCode = ExcelImportPipelineEngine.NormalizeCode(req.AssignedMaVatTu);
        string? issue = ExcelImportPipelineEngine.DetectPendingCodeIssue(normalizedCode);
        if (issue is not null)
        {
            return BadRequest(new ApiErrorResponse(
                ErrorCodes.ErrValidation,
                $"Mã vật tư '{req.AssignedMaVatTu}' không hợp lệ ({issue}). Vui lòng nhập mã chính thức không phải mã tạm/mơ hồ."));
        }

        try
        {
            PendingCodeMaterialDto? updated = await repo.AssignPendingCodeAsync(
                pendingId, normalizedCode, req.Note, caller.UserId, caller.Username, caller.FullName, ct, req.OverrideData);

            return updated is null
                ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy dòng chờ gắn mã #{pendingId}."))
                : Ok(updated);
        }
        catch (BusinessRuleException ex)
        {
            return StatusCode(ex.HttpStatus, new ApiErrorResponse(ex.ErrorCode, ex.Message));
        }
    }

    [HttpPatch("{pending_id:long}/cancel")]
    public async Task<IActionResult> CancelPendingCode(
        [FromRoute(Name = "pending_id")] long pendingId,
        [FromBody] CancelPendingCodeRequest? req,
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
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ ADMIN hoặc MANAGER mới được phép hủy dòng chờ gắn mã."));
        }

        try
        {
            PendingCodeMaterialDto? updated = await repo.CancelPendingCodeAsync(
                pendingId, req?.Note, caller.UserId, caller.Username, caller.FullName, ct);

            return updated is null
                ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy dòng chờ gắn mã #{pendingId}."))
                : Ok(updated);
        }
        catch (BusinessRuleException ex)
        {
            return StatusCode(ex.HttpStatus, new ApiErrorResponse(ex.ErrorCode, ex.Message));
        }
    }
}
