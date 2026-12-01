using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WmsDemo.Api.Auth;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/duplicates")]
public sealed class DuplicatesController(DuplicateStagingRepository repo) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetDuplicates(
        [FromQuery] string? status,
        [FromQuery(Name = "conflict_type")] string? conflictType,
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
        var (total, pendingCount, items) = await repo.GetDuplicatesAsync(status, conflictType, batchId, q, ct, safePage, safeSize, warehouse);
        return Ok(new { total, page = safePage, page_size = safeSize, pending_count = pendingCount, items });
    }

    [HttpPost("resolve-group")]
    public async Task<IActionResult> ResolveDuplicateGroup(
        [FromBody] ResolveDuplicateGroupRequest req,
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
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ ADMIN hoặc MANAGER mới được phép duyệt gộp/xử lý mã vật tư trùng."));
        }

        if (req is null || req.QueueIds is null || req.QueueIds.Count == 0)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Bắt buộc chọn ít nhất 1 bản ghi (queue_ids) để xử lý."));
        }

        if (string.IsNullOrWhiteSpace(req.ResolutionAction) ||
            !DuplicateResolutionActions.All.Contains(req.ResolutionAction.Trim()))
        {
            return BadRequest(new ApiErrorResponse(
                ErrorCodes.ErrValidation,
                "resolution_action chỉ chấp nhận: MERGE_SUM, MERGE_OVERWRITE, ASSIGN_NEW_CODE hoặc IGNORE."));
        }

        string action = req.ResolutionAction.Trim().ToUpperInvariant();
        if (action == DuplicateResolutionActions.ASSIGN_NEW_CODE)
        {
            if (string.IsNullOrWhiteSpace(req.TargetMaVatTu))
            {
                return BadRequest(new ApiErrorResponse(
                    ErrorCodes.ErrValidation,
                    "Hành động ASSIGN_NEW_CODE bắt buộc nhập mã vật tư mới (target_ma_vat_tu)."));
            }

            string normalized = ExcelImportPipelineEngine.NormalizeCode(req.TargetMaVatTu);
            if (ExcelImportPipelineEngine.DetectPendingCodeIssue(normalized) is not null)
            {
                return BadRequest(new ApiErrorResponse(
                    ErrorCodes.ErrValidation,
                    "target_ma_vat_tu không hợp lệ (trống, mã tạm hoặc mơ hồ)."));
            }
        }
        else if (!string.IsNullOrWhiteSpace(req.TargetMaVatTu))
        {
            string normalized = ExcelImportPipelineEngine.NormalizeCode(req.TargetMaVatTu);
            if (ExcelImportPipelineEngine.DetectPendingCodeIssue(normalized) is not null)
            {
                return BadRequest(new ApiErrorResponse(
                    ErrorCodes.ErrValidation,
                    "target_ma_vat_tu không hợp lệ (trống, mã tạm hoặc mơ hồ)."));
            }
        }

        try
        {
            var (resolvedCount, resolutionAction, targetMaVatTu) = await repo.ResolveDuplicateGroupAsync(
                req, caller.UserId, caller.Username, caller.FullName, ct);

            return Ok(new
            {
                resolved_count = resolvedCount,
                resolution_action = resolutionAction,
                target_ma_vat_tu = targetMaVatTu
            });
        }
        catch (BusinessRuleException ex)
        {
            return StatusCode(ex.HttpStatus, new ApiErrorResponse(ex.ErrorCode, ex.Message));
        }
    }

    [HttpPost("resolve-bulk")]
    public async Task<IActionResult> ResolveDuplicateBulk(
        [FromBody] ResolveDuplicateBulkRequest req,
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
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ ADMIN hoặc MANAGER mới được phép đồng bộ hàng loạt mã vật tư trùng."));
        }

        if (req is null || (!req.ApplyAllPending && (req.QueueIds is null || req.QueueIds.Count == 0)))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Bắt buộc chọn ít nhất 1 dòng hoặc chọn Đồng bộ tất cả."));
        }

        if (string.IsNullOrWhiteSpace(req.ResolutionAction) ||
            !DuplicateResolutionActions.All.Contains(req.ResolutionAction.Trim()))
        {
            return BadRequest(new ApiErrorResponse(
                ErrorCodes.ErrValidation,
                "resolution_action chỉ chấp nhận: MERGE_SUM, MERGE_OVERWRITE hoặc IGNORE."));
        }

        try
        {
            var (resolvedGroups, resolvedRows, updatedCodes) = await repo.ResolveDuplicateBulkAsync(
                req, caller.UserId, caller.Username, caller.FullName, ct);

            return Ok(new
            {
                resolved_groups = resolvedGroups,
                resolved_rows = resolvedRows,
                updated_codes = updatedCodes
            });
        }
        catch (BusinessRuleException ex)
        {
            return StatusCode(ex.HttpStatus, new ApiErrorResponse(ex.ErrorCode, ex.Message));
        }
    }
}
