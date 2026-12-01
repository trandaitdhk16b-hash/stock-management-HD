using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WmsDemo.Api.Auth;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/warehouses")]
public sealed class WarehousesController(SparePartsRepository repo) : ControllerBase
{
    [HttpGet("/api/v1/the-kho-tong")]
    public async Task<IActionResult> GetTheKhoTong(
        [FromQuery] string? q,
        [FromQuery] string? codes,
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
        string[]? codeFilter = string.IsNullOrWhiteSpace(codes)
            ? null
            : codes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                   .Distinct(StringComparer.OrdinalIgnoreCase)
                   .Take(200)
                   .ToArray();

        var (total, items) = await repo.GetTheKhoTongAsync(q, safePage, safeSize, ct, codeFilter, warehouse);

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

    [HttpPatch("h1/{ma_vat_tu}")]
    public async Task<IActionResult> UpdateWarehouseH1(
        [FromRoute(Name = "ma_vat_tu")] string maVatTu,
        [FromBody] UpdateWarehouseH1Request req,
        CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        if (!RbacPolicy.CanEditWarehouseH1(caller.Role, caller.PlantScope))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(
                    ErrorCodes.ErrForbiddenWarehouseH1,
                    "Chỉ ADMIN hoặc tài khoản kho thuộc nhà máy HTMV1 (không phải ENGINEER) mới được phép cập nhật Kho H1."));
        }

        if (req is null || (req.TonKhoH1 is null && req.ViTri is null && req.PhanLoai is null))
        {
            return BadRequest(new ApiErrorResponse(
                ErrorCodes.ErrValidation,
                "Cần truyền ít nhất một trường cập nhật Kho H1 (ton_kho_h1, vi_tri hoặc phan_loai)."));
        }

        if (req.TonKhoH1.HasValue)
        {
            var check = SparePartsRuleEngine.ValidateWarehouseStock(req.TonKhoH1.Value);
            if (!check.IsValid)
            {
                return BadRequest(new ApiErrorResponse(check.ErrorCode!, check.Message!));
            }
        }

        WarehouseStockUpdateResponse? updated = await repo.UpdateWarehouseH1StockAsync(
            maVatTu, req, caller.UserId, caller.Username, ct);

        return updated is null
            ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy vật tư '{maVatTu}'."))
            : Ok(updated);
    }

    [HttpPatch("h2/{ma_vat_tu}")]
    public async Task<IActionResult> UpdateWarehouseH2(
        [FromRoute(Name = "ma_vat_tu")] string maVatTu,
        [FromBody] UpdateWarehouseH2Request req,
        CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        if (!RbacPolicy.CanEditWarehouseH2(caller.Role, caller.PlantScope))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(
                    ErrorCodes.ErrForbiddenWarehouseH2,
                    "Chỉ ADMIN hoặc tài khoản kho thuộc nhà máy HTMV2 (không phải ENGINEER) mới được phép cập nhật Kho H2."));
        }

        if (req is null || (req.TonKhoH2 is null && req.ViTri is null && req.Md is null && req.PhanLoai is null))
        {
            return BadRequest(new ApiErrorResponse(
                ErrorCodes.ErrValidation,
                "Cần truyền ít nhất một trường cập nhật Kho H2 (ton_kho_h2, vi_tri, md hoặc phan_loai)."));
        }

        if (req.TonKhoH2.HasValue)
        {
            var check = SparePartsRuleEngine.ValidateWarehouseStock(req.TonKhoH2.Value);
            if (!check.IsValid)
            {
                return BadRequest(new ApiErrorResponse(check.ErrorCode!, check.Message!));
            }
        }

        WarehouseStockUpdateResponse? updated = await repo.UpdateWarehouseH2StockAsync(
            maVatTu, req, caller.UserId, caller.Username, ct);

        return updated is null
            ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy vật tư '{maVatTu}'."))
            : Ok(updated);
    }
}
