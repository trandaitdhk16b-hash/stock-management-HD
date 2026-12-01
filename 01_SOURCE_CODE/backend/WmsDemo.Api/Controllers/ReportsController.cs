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
public sealed class ReportsController(
    SparePartsRepository repo,
    PendingMinMaxRepository pendingMinMaxRepo,
    DailyTasksRepository dailyTasksRepo,
    AuditLogRepository auditLogRepo) : ControllerBase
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

    [HttpGet("daily-tasks/export-xlsx")]
    public async Task<IActionResult> ExportDailyTasksXlsx(
        [FromQuery(Name = "user_id")] Guid? userId,
        [FromQuery(Name = "from_date")] string? fromDate,
        [FromQuery(Name = "to_date")] string? toDate,
        [FromQuery] string? warehouse = "ALL",
        [FromQuery(Name = "schedule_status")] string? scheduleStatus = null,
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        bool isAdmin = RbacPolicy.IsAdmin(caller.Role);
        string scope = ExcelReportExportEngine.NormalizeWarehouseScope(warehouse);
        var (summary, items, _, staffStats) = await dailyTasksRepo.GetTasksAsync(
            caller.UserId, isAdmin, userId, null, scope, scheduleStatus, q, ct, fromDate, toDate);

        string exportedBy = string.IsNullOrWhiteSpace(caller.FullName) ? caller.Username : caller.FullName;
        string rangeLabel = (!string.IsNullOrWhiteSpace(fromDate) || !string.IsNullOrWhiteSpace(toDate))
            ? $"{(string.IsNullOrWhiteSpace(fromDate) ? "Đầu kỳ" : fromDate)} → {(string.IsNullOrWhiteSpace(toDate) ? "Hiện tại" : toDate)}"
            : "Tất cả thời gian";

        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;
        byte[] xlsxBytes = ExcelReportExportEngine.BuildDailyTasksWorkbook(
            items, staffStats, summary, exportedBy, rangeLabel, scope, nowUtc);
        string stamp = nowUtc.ToOffset(TimeSpan.FromHours(7)).ToString("yyyyMMdd_HHmm");
        string fileName = $"BAO_CAO_CONG_VIEC_NHAN_SU_{stamp}.xlsx";
        return File(xlsxBytes, XlsxContentType, fileName);
    }

    [HttpGet("audit-logs/export-xlsx")]
    public async Task<IActionResult> ExportAuditLogsXlsx(
        [FromQuery] string? action,
        [FromQuery] string? q,
        [FromQuery] string? warehouse = "ALL",
        [FromQuery(Name = "from_date")] string? fromDate = null,
        [FromQuery(Name = "to_date")] string? toDate = null,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        string scope = ExcelReportExportEngine.NormalizeWarehouseScope(warehouse);
        var (_, items) = await auditLogRepo.GetAuditLogsAsync(
            action, q, page: 1, pageSize: 200, ct, scope, fromDate, toDate);

        string exportedBy = string.IsNullOrWhiteSpace(caller.FullName) ? caller.Username : caller.FullName;
        var parts = new List<string>
        {
            scope == "H1" ? "Kho H1" : scope == "H2" ? "Kho H2" : "Tất cả kho (H1 & H2)"
        };
        if (!string.IsNullOrWhiteSpace(fromDate) || !string.IsNullOrWhiteSpace(toDate))
        {
            parts.Add($"Ngày: {(string.IsNullOrWhiteSpace(fromDate) ? "..." : fromDate)} → {(string.IsNullOrWhiteSpace(toDate) ? "..." : toDate)}");
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            parts.Add($"Từ khóa: \"{q.Trim()}\"");
        }

        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;
        byte[] xlsxBytes = ExcelReportExportEngine.BuildAuditLogsWorkbook(
            items, exportedBy, string.Join(" • ", parts), nowUtc);
        string stamp = nowUtc.ToOffset(TimeSpan.FromHours(7)).ToString("yyyyMMdd_HHmm");
        string fileName = $"NHAT_KY_THAO_TAC_KHO_{stamp}.xlsx";
        return File(xlsxBytes, XlsxContentType, fileName);
    }
}
