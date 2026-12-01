using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WmsDemo.Api.Auth;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/orders")]
public sealed class OrdersController(OrderRepository orderRepo) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetOrders(
        [FromQuery(Name = "order_type")] string? orderType,
        [FromQuery(Name = "tinh_trang_xu_ly")] string? tinhTrangXuLy,
        [FromQuery(Name = "kho_yeu_cau")] string? khoYeuCau,
        [FromQuery] string? warehouse,
        [FromQuery(Name = "muc_do_uu_tien")] short? mucDoUuTien,
        [FromQuery] string? q,
        [FromQuery] bool mine = false,
        [FromQuery] int page = 1,
        [FromQuery(Name = "page_size")] int pageSize = 50,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        string? effectiveKho = !string.IsNullOrWhiteSpace(khoYeuCau)
            ? khoYeuCau
            : WarehouseScopeFilter.Normalize(warehouse);

        int safePage = Math.Max(1, page);
        int safeSize = Math.Clamp(pageSize, 1, 200);
        var (total, items) = await orderRepo.GetOrdersAsync(
            orderType, tinhTrangXuLy, effectiveKho, mucDoUuTien, q, mine, caller.UserId, safePage, safeSize, ct);

        return Ok(new { total, page = safePage, page_size = safeSize, items });
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest req, CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        if (req is null ||
            string.IsNullOrWhiteSpace(req.MaVatTu) ||
            string.IsNullOrWhiteSpace(req.KhoYeuCau) ||
            !SparePartsRuleEngine.ValidWarehouseCodes.Contains(req.KhoYeuCau.Trim()))
        {
            return BadRequest(new ApiErrorResponse(
                ErrorCodes.ErrValidation,
                "Bắt buộc nhập ma_vat_tu và kho_yeu_cau ('H1' hoặc 'H2')."));
        }

        string resolvedOrderType = string.IsNullOrWhiteSpace(req.OrderType)
            ? (RbacPolicy.IsEngineer(caller.Role) ? OrderTypes.EngineerRequest : OrderTypes.BelowMin)
            : req.OrderType.Trim().ToUpperInvariant();

        var typeCheck = SparePartsRuleEngine.ValidateOrderType(resolvedOrderType);
        if (!typeCheck.IsValid)
        {
            return BadRequest(new ApiErrorResponse(typeCheck.ErrorCode!, typeCheck.Message!));
        }

        short priority = req.MucDoUuTien ?? 2;
        var priorityCheck = SparePartsRuleEngine.ValidateOrderPriority(priority);
        if (!priorityCheck.IsValid)
        {
            return BadRequest(new ApiErrorResponse(priorityCheck.ErrorCode!, priorityCheck.Message!));
        }

        var parseNgayCan = SparePartsRuleEngine.TryParseNgayCan(req.NgayCan, out DateOnly? parsedNgayCan);
        if (!parseNgayCan.IsValid)
        {
            return BadRequest(new ApiErrorResponse(parseNgayCan.ErrorCode!, parseNgayCan.Message!));
        }

        var ngayCanCheck = SparePartsRuleEngine.ValidateNgayCanForOrderType(resolvedOrderType, parsedNgayCan);
        if (!ngayCanCheck.IsValid)
        {
            return BadRequest(new ApiErrorResponse(ngayCanCheck.ErrorCode!, ngayCanCheck.Message!));
        }

        if (req.SlCanDat.HasValue && req.SlCanDat.Value <= 0m)
        {
            return BadRequest(new ApiErrorResponse(
                ErrorCodes.ErrValidation,
                "Số lượng cần đặt (sl_can_dat) phải lớn hơn 0."));
        }

        try
        {
            string displayName = string.IsNullOrWhiteSpace(caller.FullName) ? caller.Username : caller.FullName;
            OrderDto? created = await orderRepo.CreateOrderAsync(
                req, resolvedOrderType, priority, parsedNgayCan, caller.UserId, displayName, ct);
            return created is null
                ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy vật tư '{req.MaVatTu}'."))
                : Created($"/api/v1/orders/{created.OrderId}", created);
        }
        catch (BusinessRuleException ex)
        {
            return StatusCode(ex.HttpStatus, new ApiErrorResponse(ex.ErrorCode, ex.Message));
        }
    }

    [HttpPost("scan-below-min")]
    public async Task<IActionResult> ScanBelowMin([FromBody] ScanBelowMinRequest req, CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        if (!RbacPolicy.IsAdminOrManager(caller.Role))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ ADMIN hoặc MANAGER mới được phép quét cảnh báo tồn dưới Min."));
        }

        if (req is null ||
            string.IsNullOrWhiteSpace(req.KhoYeuCau) ||
            !SparePartsRuleEngine.ValidWarehouseCodes.Contains(req.KhoYeuCau.Trim()))
        {
            return BadRequest(new ApiErrorResponse(
                ErrorCodes.ErrValidation,
                "kho_yeu_cau chỉ chấp nhận 'H1' hoặc 'H2'."));
        }

        short priority = req.MucDoUuTien ?? 2;
        var priorityCheck = SparePartsRuleEngine.ValidateOrderPriority(priority);
        if (!priorityCheck.IsValid)
        {
            return BadRequest(new ApiErrorResponse(priorityCheck.ErrorCode!, priorityCheck.Message!));
        }

        string displayName = string.IsNullOrWhiteSpace(caller.FullName) ? caller.Username : caller.FullName;
        ScanBelowMinResponse result = await orderRepo.ScanBelowMinAsync(req.KhoYeuCau, priority, caller.UserId, displayName, ct);
        return Ok(result);
    }

    [HttpPatch("{order_id:long}")]
    public async Task<IActionResult> UpdateOrder(
        [FromRoute(Name = "order_id")] long orderId,
        [FromBody] UpdateOrderRequest req,
        CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        if (req is null)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Thiếu dữ liệu cập nhật đơn đặt hàng."));
        }

        if (req.KhoYeuCau is not null && !SparePartsRuleEngine.ValidWarehouseCodes.Contains(req.KhoYeuCau.Trim()))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "kho_yeu_cau chỉ chấp nhận 'H1' hoặc 'H2'."));
        }

        if (req.SlCanDat.HasValue && req.SlCanDat.Value <= 0m)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "sl_can_dat phải lớn hơn 0."));
        }

        if (req.MucDoUuTien.HasValue)
        {
            var priorityCheck = SparePartsRuleEngine.ValidateOrderPriority(req.MucDoUuTien.Value);
            if (!priorityCheck.IsValid)
            {
                return BadRequest(new ApiErrorResponse(priorityCheck.ErrorCode!, priorityCheck.Message!));
            }
        }

        if (req.TinhTrangXuLy is not null)
        {
            var statusCheck = SparePartsRuleEngine.ValidateOrderStatus(req.TinhTrangXuLy);
            if (!statusCheck.IsValid)
            {
                return BadRequest(new ApiErrorResponse(statusCheck.ErrorCode!, statusCheck.Message!));
            }
        }

        var parseNgayCan = SparePartsRuleEngine.TryParseNgayCan(req.NgayCan, out DateOnly? parsedNgayCan);
        if (!parseNgayCan.IsValid)
        {
            return BadRequest(new ApiErrorResponse(parseNgayCan.ErrorCode!, parseNgayCan.Message!));
        }

        // Fast-fail RBAC checks before DB roundtrip
        if (RbacPolicy.IsEngineer(caller.Role) && req.TinhTrangXuLy is not null)
        {
            string normalizedStatus = req.TinhTrangXuLy.Trim().ToUpperInvariant();
            if (normalizedStatus != OrderStatuses.DaLenDon && normalizedStatus != OrderStatuses.Huy)
            {
                return StatusCode(StatusCodes.Status403Forbidden,
                    new ApiErrorResponse(
                        ErrorCodes.ErrForbidden,
                        "Kỹ sư không được phép tự chuyển đơn sang trạng thái xử lý kho hoặc DA_NHAN_HANG."));
            }
        }
        else if (!RbacPolicy.IsAdminOrManager(caller.Role) && !RbacPolicy.IsEngineer(caller.Role) && req.KhoYeuCau is not null)
        {
            if (!RbacPolicy.CanProcessOrderForWarehouse(caller.Role, caller.PlantScope, req.KhoYeuCau))
            {
                return StatusCode(StatusCodes.Status403Forbidden,
                    new ApiErrorResponse(
                        ErrorCodes.ErrForbidden,
                        $"Tài khoản thuộc nhà máy {caller.PlantScope} không có quyền xử lý đơn của Kho {req.KhoYeuCau.Trim().ToUpperInvariant()}."));
            }
        }

        try
        {
            OrderDto? updated = await orderRepo.UpdateOrderAsync(
                orderId, req, parsedNgayCan, caller.UserId, caller.Role, caller.PlantScope, ct);
            return updated is null
                ? NotFound(new ApiErrorResponse(ErrorCodes.ErrNotFound, $"Không tìm thấy đơn đặt hàng #{orderId}."))
                : Ok(updated);
        }
        catch (BusinessRuleException ex)
        {
            return StatusCode(ex.HttpStatus, new ApiErrorResponse(ex.ErrorCode, ex.Message));
        }
    }
}
