using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WmsDemo.Api.Auth;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/imports")]
public sealed class ImportsController(ImportPipelineRepository repo) : ControllerBase
{
    [HttpPost("preview")]
    [RequestSizeLimit(52_428_800)]
    public async Task<IActionResult> PreviewImport(
        [FromForm] IFormFile? file,
        [FromForm(Name = "source_type")] string? sourceType,
        [FromForm(Name = "column_mapping_json")] string? columnMappingJson,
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
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ ADMIN hoặc MANAGER mới được phép xem trước (preview) file import Excel."));
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Bắt buộc tải lên tệp Excel (.xlsx) hợp lệ."));
        }

        if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrInvalidImportFile, "Chỉ hỗ trợ định dạng tệp Excel .xlsx."));
        }

        if (!TryParseColumnOverride(columnMappingJson, out Dictionary<string, string>? columnOverride, out string? mappingError))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, mappingError!));
        }

        try
        {
            using var ms = new MemoryStream((int)Math.Min(file.Length, int.MaxValue));
            await file.CopyToAsync(ms, ct);
            ms.Position = 0;

            ImportPreviewResponse preview = SmartExcelHeaderTracker.Preview(ms, file.FileName, sourceType, columnOverride);
            return Ok(preview);
        }
        catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or FormatException)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrInvalidImportFile, $"Không thể đọc cấu trúc tệp Excel: {ex.Message}"));
        }
    }

    [HttpPost("simulate")]
    [RequestSizeLimit(52_428_800)]
    public async Task<IActionResult> SimulateImport(
        [FromForm] IFormFile? file,
        [FromForm(Name = "source_type")] string? sourceType,
        [FromForm(Name = "column_mapping_json")] string? columnMappingJson,
        [FromForm(Name = "reset_before_import")] bool resetBeforeImport = false,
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
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ ADMIN hoặc MANAGER mới được phép chạy Demo mô phỏng import Excel."));
        }

        if (resetBeforeImport && !RbacPolicy.IsAdmin(caller.Role))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(ErrorCodes.ErrForbiddenAdminOnly, "Chỉ tài khoản ADMIN mới được phép bật tùy chọn xóa sạch dữ liệu cũ trước khi import (reset_before_import)."));
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Bắt buộc tải lên tệp Excel (.xlsx) hợp lệ."));
        }

        if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrInvalidImportFile, "Chỉ hỗ trợ định dạng tệp Excel .xlsx."));
        }

        if (!TryParseColumnOverride(columnMappingJson, out Dictionary<string, string>? columnOverride, out string? mappingError))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, mappingError!));
        }

        ImportPreviewResponse preview;
        IReadOnlyList<ParsedExcelRow> rows;

        try
        {
            using var ms = new MemoryStream((int)Math.Min(file.Length, int.MaxValue));
            await file.CopyToAsync(ms, ct);
            ms.Position = 0;

            (preview, rows) = SmartExcelHeaderTracker.ParseAllRows(ms, file.FileName, sourceType, columnOverride);
        }
        catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or FormatException)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrInvalidImportFile, $"Không thể phân tích tệp Excel: {ex.Message}"));
        }

        if (!preview.CanProceedToReview)
        {
            return UnprocessableEntity(new
            {
                error_code = ErrorCodes.ErrTrackingIncomplete,
                message = "Không thể tracking đủ các cột bắt buộc. Vui lòng nối cột thủ công trước khi chạy Demo.",
                tracking_status = preview.TrackingStatus,
                missing_required_fields = preview.MissingRequiredFields ?? [],
                all_excel_columns = preview.AllExcelColumns ?? [],
                detected_columns = preview.DetectedColumns,
                warnings = preview.Warnings
            });
        }

        ImportSimulationResponse simulation = await repo.SimulateImportAsync(preview, rows, resetBeforeImport, ct);
        return Ok(simulation);
    }

    [HttpPost("execute")]
    [RequestSizeLimit(52_428_800)]
    public async Task<IActionResult> ExecuteImport(
        [FromForm] IFormFile? file,
        [FromForm(Name = "source_type")] string? sourceType,
        [FromForm(Name = "column_mapping_json")] string? columnMappingJson,
        [FromForm(Name = "reset_before_import")] bool resetBeforeImport = false,
        [FromForm(Name = "preview_token")] string? previewToken = null,
        [FromForm(Name = "user_approved")] bool userApproved = false,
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
                new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Chỉ ADMIN hoặc MANAGER mới được phép thực thi import Excel."));
        }

        if (resetBeforeImport && !RbacPolicy.IsAdmin(caller.Role))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(ErrorCodes.ErrForbiddenAdminOnly, "Chỉ tài khoản ADMIN mới được phép bật tùy chọn xóa sạch dữ liệu cũ trước khi import (reset_before_import)."));
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Bắt buộc tải lên tệp Excel (.xlsx) hợp lệ."));
        }

        if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrInvalidImportFile, "Chỉ hỗ trợ định dạng tệp Excel .xlsx."));
        }

        if (!TryParseColumnOverride(columnMappingJson, out Dictionary<string, string>? columnOverride, out string? mappingError))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, mappingError!));
        }

        var sw = Stopwatch.StartNew();
        ImportPreviewResponse preview;
        IReadOnlyList<ParsedExcelRow> rows;

        try
        {
            using var ms = new MemoryStream((int)Math.Min(file.Length, int.MaxValue));
            await file.CopyToAsync(ms, ct);
            ms.Position = 0;

            (preview, rows) = SmartExcelHeaderTracker.ParseAllRows(ms, file.FileName, sourceType, columnOverride);
        }
        catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or FormatException)
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrInvalidImportFile, $"Không thể phân tích tệp Excel: {ex.Message}"));
        }

        // Cổng 1: Cấm tuyệt đối ghi DB khi chưa tracking đủ cột bắt buộc
        if (!preview.CanProceedToReview)
        {
            return UnprocessableEntity(new
            {
                error_code = ErrorCodes.ErrTrackingIncomplete,
                message = "Không thể tracking đủ các cột bắt buộc. Vui lòng nối cột thủ công và chạy Demo xem trước trước khi import vào Database.",
                tracking_status = preview.TrackingStatus,
                missing_required_fields = preview.MissingRequiredFields ?? [],
                all_excel_columns = preview.AllExcelColumns ?? [],
                detected_columns = preview.DetectedColumns,
                warnings = preview.Warnings
            });
        }

        // Cổng 2: Cấm tuyệt đối ghi DB khi chưa chạy Demo xem trước và chưa có người dùng duyệt với preview_token hợp lệ
        if (!userApproved
            || string.IsNullOrWhiteSpace(previewToken)
            || !string.Equals(previewToken.Trim(), preview.PreviewToken, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new ApiErrorResponse(
                ErrorCodes.ErrImportApprovalRequired,
                "Bắt buộc chạy Demo xem trước và xác nhận duyệt (user_approved=true + preview_token hợp lệ) trước khi đẩy dữ liệu vào Database!"));
        }

        string effectiveSourceType = !string.IsNullOrWhiteSpace(sourceType) && ImportSourceTypes.All.Contains(sourceType.Trim())
            ? sourceType.Trim().ToUpperInvariant()
            : preview.DetectedSourceType;

        ImportExecuteResponse result = await repo.ExecuteImportAsync(
            fileName: file.FileName,
            sourceType: effectiveSourceType,
            sheetName: preview.SheetName,
            detectedColumns: preview.DetectedColumns,
            parsedRows: rows,
            parserWarnings: preview.Warnings,
            resetBeforeImport: resetBeforeImport,
            actorUserId: caller.UserId,
            actorUsername: caller.Username,
            actorFullName: caller.FullName,
            stopwatch: sw,
            ct: ct);

        return Created($"/api/v1/imports/batches/{result.BatchId}", result);
    }

    [HttpGet("batches")]
    public async Task<IActionResult> GetImportBatches(
        [FromQuery] int page = 1,
        [FromQuery(Name = "page_size")] int pageSize = 20,
        CancellationToken ct = default)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        int safePage = Math.Max(1, page);
        int safeSize = Math.Clamp(pageSize, 1, 100);
        var (total, items) = await repo.GetImportBatchesAsync(safePage, safeSize, ct);

        return Ok(new
        {
            total,
            page = safePage,
            page_size = safeSize,
            items
        });
    }

    private static bool TryParseColumnOverride(
        string? rawJson,
        out Dictionary<string, string>? result,
        out string? error)
    {
        result = null;
        error = null;

        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return true;
        }

        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                error = "column_mapping_json phải là JSON object dạng { \"field_key\": \"A\" }.";
                return false;
            }

            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (JsonProperty prop in doc.RootElement.EnumerateObject())
            {
                string val = prop.Value.ValueKind == JsonValueKind.String
                    ? prop.Value.GetString()?.Trim() ?? string.Empty
                    : prop.Value.ToString().Trim();
                if (!string.IsNullOrWhiteSpace(prop.Name) && !string.IsNullOrWhiteSpace(val))
                {
                    map[prop.Name.Trim()] = val;
                }
            }

            result = map;
            return true;
        }
        catch (JsonException)
        {
            error = "column_mapping_json không đúng định dạng JSON hợp lệ.";
            return false;
        }
    }
}
