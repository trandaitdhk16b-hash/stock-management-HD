using System.Globalization;
using WmsDemo.Core.Domain;

namespace WmsDemo.Core.Engine;

public readonly record struct ValidationCheckResult(bool IsValid, string? ErrorCode = null, string? Message = null)
{
    public static ValidationCheckResult Ok() => new(true);
    public static ValidationCheckResult Fail(string errorCode, string message) => new(false, errorCode, message);
}

/// <summary>
/// Pure domain business rules for 07_DATABASE_UD spare parts management.
/// </summary>
public static class SparePartsRuleEngine
{
    public static readonly HashSet<string> ValidWarehouseCodes =
        new(["H1", "H2"], StringComparer.OrdinalIgnoreCase);

    public static readonly HashSet<string> ValidDuplicateWarehouseCodes =
        new(["H1", "H2", "BOTH"], StringComparer.OrdinalIgnoreCase);

    public static readonly HashSet<string> ValidOrderTypes =
        new([OrderTypes.BelowMin, OrderTypes.EngineerRequest], StringComparer.OrdinalIgnoreCase);

    public static readonly HashSet<string> ValidOrderStatuses =
        new(
        [
            OrderStatuses.DaLenDon,
            OrderStatuses.DaTiepNhan,
            OrderStatuses.DaDatHang,
            OrderStatuses.ChoGiaoHang,
            OrderStatuses.DaNhanHang,
            OrderStatuses.Huy
        ], StringComparer.OrdinalIgnoreCase);

    public static readonly HashSet<string> ValidDuplicateResolveStatuses =
        new(["RESOLVED", "REJECTED"], StringComparer.OrdinalIgnoreCase);

    public static ValidationCheckResult ValidateWorkshopUsage(decimal thietBiSuDungQty, decimal slThucTeQty)
    {
        if (thietBiSuDungQty < 0m || slThucTeQty < 0m)
        {
            return ValidationCheckResult.Fail(
                ErrorCodes.ErrValidation,
                "Số lượng thiết bị sử dụng và số lượng thực tế không được nhỏ hơn 0.");
        }

        if (slThucTeQty > thietBiSuDungQty)
        {
            return ValidationCheckResult.Fail(
                ErrorCodes.ErrActualExceedsAllocated,
                $"SL thực tế ({slThucTeQty:0.####}) không được lớn hơn SL thiết bị sử dụng ({thietBiSuDungQty:0.####}).");
        }

        return ValidationCheckResult.Ok();
    }

    public static ValidationCheckResult ValidateMinMax(decimal minQty, decimal maxQty)
    {
        if (minQty < 0m || maxQty < 0m)
        {
            return ValidationCheckResult.Fail(
                ErrorCodes.ErrValidation,
                "Định mức Min và Max không được nhỏ hơn 0.");
        }

        if (maxQty < minQty)
        {
            return ValidationCheckResult.Fail(
                ErrorCodes.ErrValidation,
                $"Định mức Max ({maxQty:0.####}) phải lớn hơn hoặc bằng Min ({minQty:0.####}).");
        }

        return ValidationCheckResult.Ok();
    }

    public static ValidationCheckResult ValidateWarehouseStock(decimal stockQty)
    {
        if (stockQty < 0m)
        {
            return ValidationCheckResult.Fail(
                ErrorCodes.ErrNegativeStockForbidden,
                "Số lượng tồn kho không được phép nhỏ hơn 0.");
        }

        return ValidationCheckResult.Ok();
    }

    public static ValidationCheckResult ValidateOrderType(string? orderType)
    {
        if (string.IsNullOrWhiteSpace(orderType) || !ValidOrderTypes.Contains(orderType.Trim()))
        {
            return ValidationCheckResult.Fail(
                ErrorCodes.ErrValidation,
                "order_type chỉ chấp nhận 'BELOW_MIN' hoặc 'ENGINEER_REQUEST'.");
        }

        return ValidationCheckResult.Ok();
    }

    public static ValidationCheckResult ValidateOrderPriority(short priority)
    {
        if (priority is < 1 or > 3)
        {
            return ValidationCheckResult.Fail(
                ErrorCodes.ErrValidation,
                "Mức độ ưu tiên (muc_do_uu_tien) chỉ chấp nhận giá trị 1, 2 hoặc 3.");
        }

        return ValidationCheckResult.Ok();
    }

    public static ValidationCheckResult ValidateOrderStatus(string? tinhTrangXuLy)
    {
        if (string.IsNullOrWhiteSpace(tinhTrangXuLy) || !ValidOrderStatuses.Contains(tinhTrangXuLy.Trim()))
        {
            return ValidationCheckResult.Fail(
                ErrorCodes.ErrValidation,
                "tinh_trang_xu_ly chỉ chấp nhận: DA_LEN_DON, DA_TIEP_NHAN, DA_DAT_HANG, CHO_GIAO_HANG, DA_NHAN_HANG hoặc HUY.");
        }

        return ValidationCheckResult.Ok();
    }

    public static ValidationCheckResult TryParseNgayCan(string? raw, out DateOnly? parsed)
    {
        parsed = null;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return ValidationCheckResult.Ok();
        }

        if (!DateOnly.TryParseExact(raw.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
        {
            return ValidationCheckResult.Fail(
                ErrorCodes.ErrValidation,
                "ngay_can phải có định dạng hợp lệ 'yyyy-MM-dd'.");
        }

        parsed = date;
        return ValidationCheckResult.Ok();
    }

    public static ValidationCheckResult ValidateNgayCanForOrderType(string orderType, DateOnly? ngayCan)
    {
        if (string.Equals(orderType.Trim(), OrderTypes.BelowMin, StringComparison.OrdinalIgnoreCase) && ngayCan.HasValue)
        {
            return ValidationCheckResult.Fail(
                ErrorCodes.ErrNgayCanOnlyEngineer,
                "Chỉ đơn loại ENGINEER_REQUEST mới được phép có ngày cần (ngay_can). Đơn BELOW_MIN phải để trống ngay_can.");
        }

        return ValidationCheckResult.Ok();
    }

    public static decimal ComputeTotalStock(decimal tonKhoH1, decimal tonKhoH2) =>
        decimal.Round(tonKhoH1 + tonKhoH2, 4, MidpointRounding.AwayFromZero);

    public static decimal ComputeMinDiff(decimal tonKhoH1, decimal tonKhoH2, decimal minQty) =>
        decimal.Round((tonKhoH1 + tonKhoH2) - minQty, 4, MidpointRounding.AwayFromZero);

    public static bool IsBelowMin(decimal tonKhoH1, decimal tonKhoH2, decimal minQty) =>
        (tonKhoH1 + tonKhoH2) < minQty;

    public static decimal ComputeSuggestedOrderQty(decimal tonKhoH1, decimal tonKhoH2, decimal minQty)
    {
        decimal shortfall = minQty - (tonKhoH1 + tonKhoH2);
        return shortfall <= 0m ? 0m : decimal.Round(shortfall, 4, MidpointRounding.AwayFromZero);
    }

    public static ValidationCheckResult ValidateDuplicateResolve(string? status, string? adminNote)
    {
        if (string.IsNullOrWhiteSpace(status) || !ValidDuplicateResolveStatuses.Contains(status.Trim()))
        {
            return ValidationCheckResult.Fail(
                ErrorCodes.ErrValidation,
                "Trạng thái xử lý trùng chỉ chấp nhận 'RESOLVED' hoặc 'REJECTED'.");
        }

        if (string.IsNullOrWhiteSpace(adminNote))
        {
            return ValidationCheckResult.Fail(
                ErrorCodes.ErrValidation,
                "Bắt buộc nhập ghi chú xử lý (admin_note) khi duyệt/từ chối mã trùng.");
        }

        return ValidationCheckResult.Ok();
    }
}
