namespace WmsDemo.Core.Domain;

/// <summary>
/// Standardized business error codes for WMS V2 (07_DATABASE_UD / DEC-25).
/// </summary>
public static class ErrorCodes
{
    public const string ErrUnauthorized = "ERR_UNAUTHORIZED";
    public const string ErrForbidden = "ERR_FORBIDDEN";
    public const string ErrForbiddenRole = "ERR_FORBIDDEN_ROLE";
    public const string ErrForbiddenAdminOnly = "ERR_FORBIDDEN_ADMIN_ONLY";
    public const string ErrForbiddenWarehouseH1 = "ERR_FORBIDDEN_WAREHOUSE_H1";
    public const string ErrForbiddenWarehouseH2 = "ERR_FORBIDDEN_WAREHOUSE_H2";
    public const string ErrDeviceNotApproved = "ERR_DEVICE_NOT_APPROVED";
    public const string ErrValidation = "ERR_VALIDATION";
    public const string ErrNgayCanOnlyEngineer = "ERR_NGAY_CAN_ONLY_ENGINEER";
    public const string ErrActualExceedsAllocated = "ERR_ACTUAL_EXCEEDS_ALLOCATED";
    public const string ErrNegativeStockForbidden = "ERR_NEGATIVE_STOCK_FORBIDDEN";
    public const string ErrDuplicateMaterialCode = "ERR_DUPLICATE_MATERIAL_CODE";
    public const string ErrInvalidImportFile = "ERR_INVALID_IMPORT_FILE";
    public const string ErrNotFound = "ERR_NOT_FOUND";
    public const string ErrTrackingIncomplete = "ERR_TRACKING_INCOMPLETE";
    public const string ErrImportApprovalRequired = "ERR_IMPORT_APPROVAL_REQUIRED";
}
