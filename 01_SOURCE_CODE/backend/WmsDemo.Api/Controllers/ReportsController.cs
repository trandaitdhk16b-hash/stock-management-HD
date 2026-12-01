using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WmsDemo.Api.Auth;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/reports")]
public sealed class ReportsController(SparePartsRepository repo, PendingMinMaxRepository pendingMinMaxRepo) : ControllerBase
{
    private const string XlsxContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet("the-kho-tong/export-xlsx")]
    public async Task<IActionResult> ExportTheKhoTongXlsx(
        [FromQuery] string? q,
        [FromQuery] string? warehouse = "ALL",
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        string scope = ExcelReportExportEngine.NormalizeWarehouseScope(warehouse);
        var (items, isDemoSeedOnly) = await repo.GetAllTheKhoTongForExportAsync(q, ct, scope);
        string exportedBy = string.IsNullOrWhiteSpace(caller.FullName) ? caller.Username : caller.FullName;
        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;

        byte[] xlsxBytes = ExcelReportExportEngine.BuildTheKhoTongWorkbook(
            items, exportedBy, q, nowUtc, scope, isDemoSeedOnly);
        string stamp = nowUtc.ToOffset(TimeSpan.FromHours(7)).ToString("yyyyMMdd_HHmm");
        string filePrefix = scope switch
        {
            "H1" => "THE_KHO_H1_HTMV1",
            "H2" => "THE_KHO_H2_HTMV2",
            _ => "THE_KHO_TONG_H1_H2"
        };
        string fileName = $"{filePrefix}_{stamp}.xlsx";

        return File(xlsxBytes, XlsxContentType, fileName);
    }

    [HttpGet("below-min/export-xlsx")]
    public async Task<IActionResult> ExportBelowMinXlsx(
        [FromQuery] string? q,
        [FromQuery] string? workshop,
        [FromQuery] string? warehouse = "ALL",
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        string scope = ExcelReportExportEngine.NormalizeWarehouseScope(warehouse);
        IReadOnlyList<SparePartOverviewItemDto> items = await repo.GetAllBelowMinForExportAsync(q, workshop, ct, scope);
        string exportedBy = string.IsNullOrWhiteSpace(caller.FullName) ? caller.Username : caller.FullName;
        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;

        byte[] xlsxBytes = ExcelReportExportEngine.BuildBelowMinWorkbook(items, exportedBy, q, workshop, nowUtc, scope);
        string stamp = nowUtc.ToOffset(TimeSpan.FromHours(7)).ToString("yyyyMMdd_HHmm");
        string scopeSuffix = scope switch
        {
            "H1" => "_H1",
            "H2" => "_H2",
            _ => "_H1_H2"
        };
        string fileName = $"BAO_CAO_VAT_TU_DUOI_MIN{scopeSuffix}_{stamp}.xlsx";

        return File(xlsxBytes, XlsxContentType, fileName);
    }

    [HttpGet("pending-minmax/export-xlsx")]
    public async Task<IActionResult> ExportPendingMinMaxXlsx(
        [FromQuery] string? q,
        [FromQuery] string? warehouse = "ALL",
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        string scope = ExcelReportExportEngine.NormalizeWarehouseScope(warehouse);
        IReadOnlyList<PendingMinMaxMaterialDto> items = await pendingMinMaxRepo.GetAllPendingForExportAsync(scope, q, ct);
        string exportedBy = string.IsNullOrWhiteSpace(caller.FullName) ? caller.Username : caller.FullName;
        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;

        byte[] xlsxBytes = ExcelReportExportEngine.BuildPendingMinMaxWorkbook(items, exportedBy, q, scope, nowUtc);
        string stamp = nowUtc.ToOffset(TimeSpan.FromHours(7)).ToString("yyyyMMdd_HHmm");
        string scopeSuffix = scope switch
        {
            "H1" => "_H1",
            "H2" => "_H2",
            _ => "_H1_H2"
        };
        string fileName = $"DANH_SACH_BO_SUNG_MIN_MAX{scopeSuffix}_{stamp}.xlsx";

        return File(xlsxBytes, XlsxContentType, fileName);
    }

    [HttpGet("purchase-order/preview")]
    public async Task<IActionResult> PreviewPurchaseOrderBelowMin(
        [FromQuery] string plant = "H1",
        [FromQuery] string? q = null,
        [FromQuery] short? priority = null,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        string normalizedPlant;
        try
        {
            normalizedPlant = ExcelReportExportEngine.NormalizePlantCode(plant);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, ex.Message));
        }

        if (priority.HasValue && priority.Value is < 1 or > 3)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Mức độ ưu tiên phải là 1, 2 hoặc 3."));
        }

        IReadOnlyList<PurchaseOrderExportRowDto> items =
            await repo.GetPurchaseOrderBelowMinAsync(normalizedPlant, q, priority, ct);
        var (h1Count, h2Count) = await repo.GetPurchaseOrderBelowMinCountsAsync(ct);

        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;
        return Ok(new
        {
            plant_code = normalizedPlant,
            order_request_no = ExcelReportExportEngine.BuildOrderRequestNo(normalizedPlant, nowUtc),
            file_name = ExcelReportExportEngine.BuildOrderExportFileName(normalizedPlant, nowUtc),
            h1_below_min_count = h1Count,
            h2_below_min_count = h2Count,
            total = items.Count,
            priority_1_count = items.Count(i => i.MucDoUuTien == 1),
            priority_2_count = items.Count(i => i.MucDoUuTien == 2),
            priority_3_count = items.Count(i => i.MucDoUuTien == 3),
            items
        });
    }

    [HttpGet("purchase-order/export-xlsx")]
    public async Task<IActionResult> ExportPurchaseOrderXlsx(
        [FromQuery] string plant = "H1",
        [FromQuery] string? purpose = null,
        [FromQuery] short? priority = null,
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        string normalizedPlant;
        try
        {
            normalizedPlant = ExcelReportExportEngine.NormalizePlantCode(plant);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, ex.Message));
        }

        if (!string.IsNullOrWhiteSpace(purpose)
            && !string.Equals(purpose.Trim(), "NONE", StringComparison.OrdinalIgnoreCase)
            && ExcelReportExportEngine.NormalizePurposeCategory(purpose) is null)
        {
            return BadRequest(new ApiErrorResponse(
                ErrorCodes.ErrValidation,
                "Mục đích phân bổ (O–S) phải là NONE hoặc một trong: BD, SC, DP, CT, TH."));
        }

        if (priority.HasValue && priority.Value is < 1 or > 3)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Mức độ ưu tiên phải là 1, 2 hoặc 3."));
        }

        IReadOnlyList<PurchaseOrderExportRowDto> items =
            await repo.GetPurchaseOrderBelowMinAsync(normalizedPlant, q, priority, ct);
        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;

        byte[] xlsxBytes = ExcelReportExportEngine.BuildPurchaseOrderWorkbook(
            normalizedPlant,
            items,
            nowUtc,
            selectedPurpose: purpose);

        string fileName = ExcelReportExportEngine.BuildOrderExportFileName(normalizedPlant, nowUtc);
        return File(xlsxBytes, XlsxContentType, fileName);
    }
}
