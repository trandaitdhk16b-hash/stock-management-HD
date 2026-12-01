using System.Text.Json;
using System.Text.Json.Serialization;

namespace WmsDemo.Core.Domain;

public static class Roles
{
    public const string Admin = "ADMIN";
    public const string Manager = "MANAGER";
    public const string Staff = "STAFF";
    public const string Engineer = "ENGINEER";

    public static readonly HashSet<string> All =
        new([Admin, Manager, Staff, Engineer], StringComparer.OrdinalIgnoreCase);
}

public static class OrderTypes
{
    public const string BelowMin = "BELOW_MIN";
    public const string EngineerRequest = "ENGINEER_REQUEST";
}

public static class OrderStatuses
{
    public const string DaLenDon = "DA_LEN_DON";
    public const string DaTiepNhan = "DA_TIEP_NHAN";
    public const string DaDatHang = "DA_DAT_HANG";
    public const string ChoGiaoHang = "CHO_GIAO_HANG";
    public const string DaNhanHang = "DA_NHAN_HANG";
    public const string Huy = "HUY";
}

public static class Permissions
{
    public const string ViewOverview = "VIEW_OVERVIEW";
    public const string ManageMaterials = "MANAGE_MATERIALS";
    public const string EditWarehouseH1 = "EDIT_WAREHOUSE_H1";
    public const string EditWarehouseH2 = "EDIT_WAREHOUSE_H2";
    public const string ManageOrders = "MANAGE_ORDERS";
    public const string CreateOrder = "CREATE_ORDER";
    public const string CreateEngineerOrder = "CREATE_ENGINEER_ORDER";
    public const string ViewOrders = "VIEW_ORDERS";
    public const string ResolveDuplicates = "RESOLVE_DUPLICATES";
    public const string AssignPendingCodes = "ASSIGN_PENDING_CODES";
    public const string ManageAdmin = "MANAGE_ADMIN";
}

/// <summary>
/// Centralized RBAC policy checks for WMS V2 (07_DATABASE_UD / DEC-25).
/// </summary>
public static class RbacPolicy
{
    public static bool IsAdmin(string role) =>
        string.Equals(role, Roles.Admin, StringComparison.OrdinalIgnoreCase);

    public static bool IsAdminOrManager(string role) =>
        IsAdmin(role) || string.Equals(role, Roles.Manager, StringComparison.OrdinalIgnoreCase);

    public static bool IsEngineer(string role) =>
        string.Equals(role, Roles.Engineer, StringComparison.OrdinalIgnoreCase);

    public static bool CanAssignPendingCodes(string role) =>
        IsAdminOrManager(role) || string.Equals(role, Roles.Staff, StringComparison.OrdinalIgnoreCase);

    public static bool CanEditWarehouseH1(string role, string homePlantCode)
    {
        if (IsEngineer(role))
        {
            return false;
        }

        return IsAdmin(role)
            || string.Equals(homePlantCode, "HTMV1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(homePlantCode, "ALL", StringComparison.OrdinalIgnoreCase);
    }

    public static bool CanEditWarehouseH2(string role, string homePlantCode)
    {
        if (IsEngineer(role))
        {
            return false;
        }

        return IsAdmin(role)
            || string.Equals(homePlantCode, "HTMV2", StringComparison.OrdinalIgnoreCase)
            || string.Equals(homePlantCode, "ALL", StringComparison.OrdinalIgnoreCase);
    }

    public static bool CanProcessOrderForWarehouse(string role, string homePlantCode, string khoYeuCau)
    {
        if (IsAdminOrManager(role))
        {
            return true;
        }

        if (IsEngineer(role))
        {
            return false;
        }

        if (string.Equals(khoYeuCau, "H1", StringComparison.OrdinalIgnoreCase))
        {
            return CanEditWarehouseH1(role, homePlantCode);
        }

        if (string.Equals(khoYeuCau, "H2", StringComparison.OrdinalIgnoreCase))
        {
            return CanEditWarehouseH2(role, homePlantCode);
        }

        return false;
    }
}

public sealed record ApiErrorResponse(string ErrorCode, string Message, object? Details = null);

public sealed class BusinessRuleException(int httpStatus, string errorCode, string message) : Exception(message)
{
    public int HttpStatus { get; } = httpStatus;
    public string ErrorCode { get; } = errorCode;
}

// ---------- Auth & Admin ----------

public sealed record LoginRequest(
    string Username,
    string Password,
    string? DeviceFingerprint,
    string? DeviceName,
    string? NodeId);

public sealed record UserSummaryDto(
    Guid UserId,
    string Username,
    string FullName,
    string Role,
    string HomePlantCode,
    IReadOnlyList<string> Permissions,
    bool IsActive,
    DateTimeOffset CreatedAt);

public sealed record LoginResponse(
    string AccessToken,
    int ExpiresIn,
    UserSummaryDto User,
    string DeviceStatus,
    string NodeId);

public sealed record CreateUserRequest(
    string Username,
    string Password,
    string FullName,
    string Role,
    string HomePlantCode,
    IReadOnlyList<string>? Permissions);

public sealed record UpdateUserRequest(
    string? FullName,
    string? Role,
    string? HomePlantCode,
    IReadOnlyList<string>? Permissions,
    bool? IsActive);

public sealed record DeviceDto(
    Guid DeviceId,
    string DeviceFingerprint,
    string DeviceName,
    string PlantCode,
    Guid? AssignedUserId,
    string ApprovalStatus,
    DateTimeOffset RequestedAt,
    Guid? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    string? LastSeenIp);

public sealed record RegisterDeviceRequest(
    string DeviceFingerprint,
    string DeviceName,
    string PlantCode,
    Guid? AssignedUserId,
    string? ApprovalStatus);

public sealed record UpdateDeviceRequest(
    string? DeviceName,
    string? PlantCode,
    Guid? AssignedUserId,
    string? ApprovalStatus);

// ---------- Audit Logs ----------

public sealed record AuditLogItemDto(
    Guid AuditId,
    string PlantCode,
    string EntityTable,
    string EntityId,
    string ActionCode,
    JsonElement? BeforeDataJson,
    JsonElement? AfterDataJson,
    string ActorUsername,
    string ActorRole,
    string? Reason,
    DateTimeOffset CreatedAt);

// ---------- Dashboard & Workshops ----------

public sealed record WorkshopStatDto(
    string WorkshopCode,
    string WorkshopName,
    int MaterialCount,
    decimal TotalAllocatedQty,
    decimal TotalActualQty);

public sealed record DashboardSummaryDto(
    int TotalMaterials,
    int TotalWorkshops,
    decimal TotalStockH1,
    decimal TotalStockH2,
    decimal TotalStockAll,
    int BelowMinCount,
    int OpenOrdersCount,
    int BelowMinOrdersCount,
    int EngineerOrdersCount,
    int ReceivedOrdersCount,
    int PendingDuplicatesCount,
    IReadOnlyList<WorkshopStatDto> WorkshopStats,
    int PendingCodesCount = 0,
    [property: JsonPropertyName("pending_minmax_count")] int PendingMinMaxCount = 0);

public sealed record WorkshopDto(
    string WorkshopCode,
    string WorkshopName,
    short SortOrder,
    bool IsActive);

public sealed record CreateWorkshopRequest(
    string WorkshopCode,
    string WorkshopName,
    short? SortOrder,
    bool? IsActive);

public sealed record UpdateWorkshopRequest(
    string? WorkshopName,
    short? SortOrder,
    bool? IsActive);

// ---------- Overview, Materials & The Kho Tong ----------

public sealed record SparePartOverviewItemDto(
    int? Stt,
    string MaVatTu,
    string TenVatTu,
    string? DacDiemKyThuat,
    string? NhaSanXuat,
    string? TongThietBiSuDung,
    string DonVi,
    decimal ThietBiBs,
    decimal ThietBiPs,
    decimal ThietBiAss,
    decimal ThietBiQc,
    decimal ThietBiMe,
    int SoXuongSuDung,
    string? DanhSachXuong,
    decimal ThucTeBs,
    decimal ThucTePs,
    decimal ThucTeAss,
    decimal ThucTeQc,
    decimal ThucTeMe,
    decimal TongSlThucTe,
    decimal MinQty,
    decimal MaxQty,
    decimal TonKhoH1,
    decimal TonKhoH2,
    decimal TongTonKho,
    decimal ChenhLechMin,
    bool IsBelowMin,
    decimal SuggestedOrderQty,
    DateTimeOffset? UpdatedAt = null,
    bool HasH1Scope = false,
    bool HasH2Scope = false,
    decimal ThietBiEs = 0m,
    decimal ThucTeEs = 0m);

public sealed record TheKhoTongItemDto(
    int? Stt,
    string MaVatTu,
    string TenVatTu,
    string DonVi,
    decimal TonKhoH1,
    decimal TonKhoH2,
    string? H1ViTri,
    string? H1MucDich,
    string? H1NguoiDat,
    string? H1Nhom,
    string? H1PhanLoai,
    DateTimeOffset? H1ThoiGianNhap,
    string? H2ViTri,
    string? H2MucDich,
    string? H2NguoiDat,
    string? H2Nhom,
    string? H2Md,
    string? H2PhanLoai,
    DateTimeOffset? H2ThoiGianNhap,
    string? DacDiemKyThuat = null);

public sealed record TheKhoTongExportRowDto(
    int? Stt,
    string MaVatTu,
    string TenVatTu,
    string DonVi,
    decimal TonKhoH1,
    decimal TonKhoH2,
    decimal MinQty,
    decimal MaxQty,
    decimal OpenOrderQtyAll,
    decimal OpenOrderQtyH1,
    decimal OpenOrderQtyH2,
    string? LatestOpenOrderStatusAll,
    string? LatestOpenOrderStatusH1,
    string? LatestOpenOrderStatusH2,
    string? H1ViTri,
    string? H1MucDich,
    string? H1NguoiDat,
    string? H1Nhom,
    string? H1PhanLoai,
    DateTimeOffset? H1ThoiGianNhap,
    string? H2ViTri,
    string? H2MucDich,
    string? H2NguoiDat,
    string? H2Nhom,
    string? H2Md,
    string? H2PhanLoai,
    DateTimeOffset? H2ThoiGianNhap,
    string? DacDiemKyThuat = null,
    decimal? MinQtyH1 = null,
    decimal? MaxQtyH1 = null,
    decimal? MinQtyH2 = null,
    decimal? MaxQtyH2 = null);

public sealed record PurchaseOrderExportRowDto(
    string PlantCode,
    int? Stt,
    string MaVatTu,
    string TenVatTu,
    string? DacDiemKyThuat,
    string DonVi,
    decimal SlThucTeChuyen,
    decimal SuDung2025,
    decimal SuDung2026,
    decimal DangMuaQty,
    decimal TonKhoH1,
    decimal TonKhoH2,
    decimal MinQty,
    decimal MaxQty,
    decimal SlCanDat,
    short MucDoUuTien,
    string? NguoiYeuCau,
    string? BoPhanYeuCau,
    string? XuongSuDung,
    string? MucDichSuDung,
    string? PurposeCategory,
    string? GhiChu);

public sealed record WarehouseH1ContentDto(
    string? ViTri,
    string? MucDich,
    string? NguoiDat,
    string? Nhom,
    string? PhanLoai,
    DateTimeOffset? ThoiGianNhap,
    long? LastOrderId,
    string? UpdatedBy,
    DateTimeOffset? UpdatedAt);

public sealed record WarehouseH2ContentDto(
    string? ViTri,
    string? MucDich,
    string? NguoiDat,
    string? Nhom,
    string? Md,
    string? PhanLoai,
    DateTimeOffset? ThoiGianNhap,
    long? LastOrderId,
    string? UpdatedBy,
    DateTimeOffset? UpdatedAt);

public sealed record MaterialWorkshopUsageDto(
    string WorkshopCode,
    string WorkshopName,
    decimal ThietBiSuDungQty,
    decimal SlThucTeQty,
    DateTimeOffset UpdatedAt);

public sealed record MaterialDetailDto(
    int? Stt,
    string MaVatTu,
    string TenVatTu,
    string? DacDiemKyThuat,
    string? NhaSanXuat,
    string? TongThietBiSuDung,
    string DonVi,
    decimal ThietBiBs,
    decimal ThietBiPs,
    decimal ThietBiAss,
    decimal ThietBiQc,
    decimal ThietBiMe,
    int SoXuongSuDung,
    string? DanhSachXuong,
    decimal ThucTeBs,
    decimal ThucTePs,
    decimal ThucTeAss,
    decimal ThucTeQc,
    decimal ThucTeMe,
    decimal TongSlThucTe,
    decimal MinQty,
    decimal MaxQty,
    decimal TonKhoH1,
    decimal TonKhoH2,
    decimal TongTonKho,
    decimal ChenhLechMin,
    bool IsBelowMin,
    decimal SuggestedOrderQty,
    WarehouseH1ContentDto? H1Content,
    WarehouseH2ContentDto? H2Content,
    IReadOnlyList<MaterialWorkshopUsageDto> Usages,
    IReadOnlyList<OrderDto> RecentOrders,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record WorkshopUsageInput(
    string WorkshopCode,
    decimal ThietBiSuDungQty,
    decimal SlThucTeQty);

public sealed record CreateMaterialRequest(
    string MaVatTu,
    int? Stt,
    string TenVatTu,
    string? DacDiemKyThuat,
    string? NhaSanXuat,
    string DonVi,
    string? TongThietBiSuDung,
    decimal? MinQty,
    decimal? MaxQty,
    decimal? TonKhoH1,
    decimal? TonKhoH2,
    IReadOnlyList<WorkshopUsageInput>? Usages);

public sealed record UpdateMaterialRequest(
    int? Stt,
    string? TenVatTu,
    string? DacDiemKyThuat,
    string? NhaSanXuat,
    string? DonVi,
    string? TongThietBiSuDung);

public sealed record UpdateMaterialWorkshopsRequest(
    IReadOnlyList<WorkshopUsageInput> Usages);

public sealed record UpdateMinMaxRequest(
    decimal MinQty,
    decimal MaxQty);

public sealed record MinMaxUpdateResponse(
    string MaVatTu,
    decimal MinQty,
    decimal MaxQty,
    decimal TonKhoH1,
    decimal TonKhoH2,
    decimal TongTonKho,
    decimal ChenhLechMin,
    bool IsBelowMin,
    decimal SuggestedOrderQty,
    string? UpdatedBy,
    DateTimeOffset UpdatedAt);

// ---------- Warehouses ----------

public sealed record UpdateWarehouseH1Request(
    decimal? TonKhoH1 = null,
    string? ViTri = null,
    string? PhanLoai = null,
    string? Reason = null);

public sealed record UpdateWarehouseH2Request(
    decimal? TonKhoH2 = null,
    string? ViTri = null,
    string? Md = null,
    string? PhanLoai = null,
    string? Reason = null);

public sealed record WarehouseStockUpdateResponse(
    string MaVatTu,
    decimal TonKhoH1,
    decimal TonKhoH2,
    decimal TongTonKho,
    decimal MinQty,
    decimal ChenhLechMin,
    bool IsBelowMin,
    decimal SuggestedOrderQty,
    string? ViTri,
    string? PhanLoai,
    string? Md,
    string? MucDich,
    string? NguoiDat,
    string? Nhom,
    DateTimeOffset? ThoiGianNhap,
    string? UpdatedBy,
    DateTimeOffset UpdatedAt);

// ---------- Orders (Table 7: BELOW_MIN & ENGINEER_REQUEST) ----------

public sealed record OrderDto(
    long OrderId,
    string OrderType,
    string MaVatTu,
    string TenVatTu,
    string DonVi,
    string KhoYeuCau,
    decimal? CurrentStockSnapshot,
    decimal? MinQtySnapshot,
    decimal SlCanDat,
    short MucDoUuTien,
    string? MucDichSuDung,
    string? ThongTinCanSua,
    string? NgayCan,
    Guid? NguoiDatUserId,
    string? NguoiDat,
    string? XuongYeuCau,
    string TinhTrangXuLy,
    DateTimeOffset? NgayNhan,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record CreateOrderRequest(
    string MaVatTu,
    string KhoYeuCau,
    string? OrderType = null,
    decimal? SlCanDat = null,
    short? MucDoUuTien = null,
    string? MucDichSuDung = null,
    string? ThongTinCanSua = null,
    string? NgayCan = null,
    string? XuongYeuCau = null);

public sealed record ScanBelowMinRequest(
    string KhoYeuCau,
    short? MucDoUuTien = null);

public sealed record ScanBelowMinResponse(
    int CreatedCount,
    int SkippedExistingCount,
    string KhoYeuCau);

public sealed record UpdateOrderRequest(
    string? KhoYeuCau = null,
    decimal? SlCanDat = null,
    short? MucDoUuTien = null,
    string? MucDichSuDung = null,
    string? ThongTinCanSua = null,
    string? NgayCan = null,
    string? XuongYeuCau = null,
    string? TinhTrangXuLy = null);

// ---------- Duplicate Code Staging ----------

public sealed record DuplicateStagingDto(
    long StagingId,
    string MaVatTu,
    string? SourceFileName,
    int? SourceRowIndex,
    string? WarehouseCode,
    string? TenVatTu,
    string? DacDiemKyThuat,
    string? DonVi,
    decimal? RawTonKho,
    string? DuplicateReason,
    string Status,
    string? ResolvedByUsername,
    DateTimeOffset? ResolvedAt,
    string? AdminNote,
    DateTimeOffset CreatedAt);

public sealed record CreateDuplicateStagingRequest(
    string MaVatTu,
    string? SourceFileName,
    int? SourceRowIndex,
    string? WarehouseCode,
    string? TenVatTu,
    string? DacDiemKyThuat,
    string? DonVi,
    decimal? RawTonKho,
    string? DuplicateReason);

public sealed record ResolveDuplicateStagingRequest(
    string Status,
    string AdminNote);
