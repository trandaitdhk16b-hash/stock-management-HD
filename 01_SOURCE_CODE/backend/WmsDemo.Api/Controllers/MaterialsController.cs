using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using WmsDemo.Api.Auth;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
public sealed class MaterialsController(SparePartsRepository repo) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview(
        [FromQuery] string? q,
        [FromQuery] string? workshop,
        [FromQuery(Name = "below_min_only")] bool belowMinOnly = false,
        [FromQuery] int page = 1,
        [FromQuery(Name = "page_size")] int pageSize = 50,
        [FromQuery] string? warehouse = null,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        int safePage = Math.Max(1, page);
        int safeSize = Math.Clamp(pageSize, 1, 200);
        var (total, items) = await repo.GetOverviewAsync(q, workshop, belowMinOnly, safePage, safeSize, ct, warehouse);

        return Ok(new
        {
            total,
            page = safePage,
            page_size = safeSize,
            can_edit_h1 = RbacPolicy.CanEditWarehouseH1(caller.Role, caller.PlantScope),
            can_edit_h2 = RbacPolicy.CanEditWarehouseH2(caller.Role, caller.PlantScope),
            items
        });
    }

    [HttpGet("materials/{ma_vat_tu}")]
    public async Task<IActionResult> GetMaterial([FromRoute(Name = "ma_vat_tu")] string maVatTu, CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        MaterialDetailDto? detail = await repo.GetMaterialDetailAsync(maVatTu, ct);
        return detail is null
            ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy vật tư '{maVatTu}'."))
            : Ok(detail);
    }

    [HttpPost("materials")]
    public async Task<IActionResult> CreateMaterial([FromBody] CreateMaterialRequest req, CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        if (!RbacPolicy.IsAdminOrManager(caller.Role))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ ADMIN hoặc MANAGER mới được phép tạo mới vật tư."));
        }

        if (req is null ||
            string.IsNullOrWhiteSpace(req.MaVatTu) ||
            string.IsNullOrWhiteSpace(req.TenVatTu) ||
            string.IsNullOrWhiteSpace(req.DonVi))
        {
            return BadRequest(new ApiErrorResponse(
                ErrorCodes.ErrValidation,
                "Bắt buộc nhập ma_vat_tu, ten_vat_tu và don_vi."));
        }

        decimal minQty = req.MinQty ?? 0m;
        decimal maxQty = req.MaxQty ?? minQty;
        var minMaxCheck = SparePartsRuleEngine.ValidateMinMax(minQty, maxQty);
        if (!minMaxCheck.IsValid)
        {
            return BadRequest(new ApiErrorResponse(minMaxCheck.ErrorCode!, minMaxCheck.Message!));
        }

        var h1Check = SparePartsRuleEngine.ValidateWarehouseStock(req.TonKhoH1 ?? 0m);
        if (!h1Check.IsValid)
        {
            return BadRequest(new ApiErrorResponse(h1Check.ErrorCode!, h1Check.Message!));
        }

        var h2Check = SparePartsRuleEngine.ValidateWarehouseStock(req.TonKhoH2 ?? 0m);
        if (!h2Check.IsValid)
        {
            return BadRequest(new ApiErrorResponse(h2Check.ErrorCode!, h2Check.Message!));
        }

        if (req.Usages is not null)
        {
            foreach (var usage in req.Usages)
            {
                if (string.IsNullOrWhiteSpace(usage.WorkshopCode))
                {
                    return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "workshop_code không được để trống."));
                }

                var usageCheck = SparePartsRuleEngine.ValidateWorkshopUsage(usage.ThietBiSuDungQty, usage.SlThucTeQty);
                if (!usageCheck.IsValid)
                {
                    return BadRequest(new ApiErrorResponse(usageCheck.ErrorCode!, usageCheck.Message!));
                }
            }
        }

        try
        {
            MaterialDetailDto created = await repo.CreateMaterialAsync(req, caller.UserId, caller.Username, ct);
            return Created($"/api/v1/materials/{Uri.EscapeDataString(created.MaVatTu)}", created);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new ApiErrorResponse(
                ErrorCodes.ErrDuplicateMaterialCode,
                $"Mã vật tư '{req.MaVatTu.Trim()}' đã tồn tại trong danh mục chính."));
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Mã xưởng (workshop_code) không tồn tại."));
        }
    }

    [HttpPatch("materials/{ma_vat_tu}")]
    public async Task<IActionResult> UpdateMaterial(
        [FromRoute(Name = "ma_vat_tu")] string maVatTu,
        [FromBody] UpdateMaterialRequest req,
        CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        if (!RbacPolicy.IsAdminOrManager(caller.Role))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ ADMIN hoặc MANAGER mới được phép chỉnh sửa thông tin vật tư."));
        }

        if (req is null ||
            (req.TenVatTu is not null && string.IsNullOrWhiteSpace(req.TenVatTu)) ||
            (req.DonVi is not null && string.IsNullOrWhiteSpace(req.DonVi)))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Thông tin cập nhật vật tư không hợp lệ."));
        }

        MaterialDetailDto? updated = await repo.UpdateMaterialAsync(maVatTu, req, caller.UserId, ct);
        return updated is null
            ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy vật tư '{maVatTu}'."))
            : Ok(updated);
    }

    [HttpPut("materials/{ma_vat_tu}/workshops")]
    public async Task<IActionResult> UpdateMaterialWorkshops(
        [FromRoute(Name = "ma_vat_tu")] string maVatTu,
        [FromBody] UpdateMaterialWorkshopsRequest req,
        CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        if (!RbacPolicy.IsAdminOrManager(caller.Role))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ ADMIN hoặc MANAGER mới được phép cập nhật phân bổ xưởng."));
        }

        if (req?.Usages is null || req.Usages.Count == 0)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Danh sách phân bổ xưởng (usages) không được để trống."));
        }

        foreach (var usage in req.Usages)
        {
            if (string.IsNullOrWhiteSpace(usage.WorkshopCode))
            {
                return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "workshop_code không được để trống."));
            }

            var check = SparePartsRuleEngine.ValidateWorkshopUsage(usage.ThietBiSuDungQty, usage.SlThucTeQty);
            if (!check.IsValid)
            {
                return BadRequest(new ApiErrorResponse(check.ErrorCode!, check.Message!));
            }
        }

        try
        {
            MaterialDetailDto? updated = await repo.UpdateMaterialWorkshopsAsync(maVatTu, req.Usages, caller.UserId, ct);
            return updated is null
                ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy vật tư '{maVatTu}'."))
                : Ok(updated);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Mã xưởng (workshop_code) không tồn tại."));
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.CheckViolation)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrActualExceedsAllocated, "Vi phạm ràng buộc SL thực tế <= SL thiết bị sử dụng."));
        }
    }

    [HttpPut("materials/{ma_vat_tu}/min-max")]
    public async Task<IActionResult> UpdateMinMax(
        [FromRoute(Name = "ma_vat_tu")] string maVatTu,
        [FromBody] UpdateMinMaxRequest req,
        CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        if (!RbacPolicy.IsAdminOrManager(caller.Role))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ ADMIN hoặc MANAGER mới được phép cập nhật định mức Min/Max."));
        }

        if (req is null)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Thiếu dữ liệu min_qty / max_qty."));
        }

        var check = SparePartsRuleEngine.ValidateMinMax(req.MinQty, req.MaxQty);
        if (!check.IsValid)
        {
            return BadRequest(new ApiErrorResponse(check.ErrorCode!, check.Message!));
        }

        MinMaxUpdateResponse? updated = await repo.UpdateMinMaxAsync(maVatTu, req.MinQty, req.MaxQty, caller.UserId, caller.Username, ct);
        return updated is null
            ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy vật tư '{maVatTu}'."))
            : Ok(updated);
    }
}
