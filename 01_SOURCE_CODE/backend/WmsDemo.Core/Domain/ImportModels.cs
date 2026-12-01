namespace WmsDemo.Core.Domain;

public static class ImportSourceTypes
{
    public const string SPARE_PARTS = "SPARE_PARTS";
    public const string SPARE_H1 = "SPARE_H1";
    public const string SPARE_H2 = "SPARE_H2";
    public const string THE_KHO_TONG = "THE_KHO_TONG";
    public const string THE_KHO_H1 = "THE_KHO_H1";
    public const string THE_KHO_H2 = "THE_KHO_H2";

    public static readonly HashSet<string> All =
        new([SPARE_PARTS, SPARE_H1, SPARE_H2, THE_KHO_TONG, THE_KHO_H1, THE_KHO_H2], StringComparer.OrdinalIgnoreCase);
}

public static class DuplicateConflictTypes
{
    public const string DUPLICATE_IN_FILE = "DUPLICATE_IN_FILE";
    public const string CONFLICT_WITH_DB = "CONFLICT_WITH_DB";
}

public static class DuplicateResolutionActions
{
    public const string MERGE_SUM = "MERGE_SUM";
    public const string MERGE_OVERWRITE = "MERGE_OVERWRITE";
    public const string ASSIGN_NEW_CODE = "ASSIGN_NEW_CODE";
    public const string IGNORE = "IGNORE";

    public static readonly HashSet<string> All =
        new([MERGE_SUM, MERGE_OVERWRITE, ASSIGN_NEW_CODE, IGNORE], StringComparer.OrdinalIgnoreCase);
}

public static class PendingCodeIssueTypes
{
    public const string PLACEHOLDER_CODE = "PLACEHOLDER_CODE";
    public const string EMPTY_CODE = "EMPTY_CODE";
    public const string AMBIGUOUS_CODE = "AMBIGUOUS_CODE";
}

public sealed record DetectedColumnMapping(
    string FieldKey,
    string FieldLabel,
    string ExcelCol,
    int ColIndex,
    string HeaderText,
    string MatchedBy,
    double Confidence);

public sealed record ExcelColumnInfo(
    string ExcelCol,
    int ColIndex,
    string HeaderText,
    IReadOnlyList<string> SampleValues);

public sealed record MissingFieldInfo(
    string FieldKey,
    string FieldLabel,
    string Reason);

public sealed record ImportPreviewResponse(
    string FileName,
    string DetectedSourceType,
    string SheetName,
    IReadOnlyList<int> HeaderRows,
    int DataStartRow,
    int TotalRowsEstimated,
    IReadOnlyList<DetectedColumnMapping> DetectedColumns,
    IReadOnlyList<string> UnmappedHeaders,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<Dictionary<string, string?>> SampleRows,
    string TrackingStatus = "READY_FOR_PREVIEW",
    bool CanProceedToReview = true,
    string PreviewToken = "",
    IReadOnlyList<ExcelColumnInfo>? AllExcelColumns = null,
    IReadOnlyList<MissingFieldInfo>? MissingRequiredFields = null,
    IReadOnlyList<DetectedColumnMapping>? LowConfidenceFields = null);

public sealed record ImportSimulationRowDto(
    int SourceRowNumber,
    string? RawMaVatTu,
    string? NormalizedMaVatTu,
    string? TenVatTu,
    string? DonVi,
    string? NhaSanXuat,
    decimal? TonKhoH1,
    decimal? TonKhoH2,
    decimal? MinQty,
    decimal? MaxQty,
    string Category,
    string? DetailNote,
    ExistingMaterialSnapshot? ExistingMaterial,
    string? DacDiemKyThuat = null,
    string? TongThietBiSuDung = null,
    string? WorkshopSummary = null,
    string? H1ViTri = null,
    string? H2ViTri = null);

public sealed record ImportSimulationResponse(
    string PreviewToken,
    string FileName,
    string DetectedSourceType,
    string SheetName,
    string TrackingStatus,
    bool CanApprove,
    IReadOnlyList<MissingFieldInfo> MissingRequiredFields,
    IReadOnlyList<DetectedColumnMapping> LowConfidenceFields,
    IReadOnlyList<DetectedColumnMapping> DetectedColumns,
    IReadOnlyList<ExcelColumnInfo> AllExcelColumns,
    IReadOnlyList<string> UnmappedHeaders,
    IReadOnlyList<string> Warnings,
    int TotalRows,
    int CleanNewCount,
    int AutoUpdateCount,
    int DuplicateInFileCount,
    int ConflictWithDbCount,
    int PendingCodeCount,
    IReadOnlyList<ImportSimulationRowDto> SampleCleanNew,
    IReadOnlyList<ImportSimulationRowDto> SampleAutoUpdate,
    IReadOnlyList<ImportSimulationRowDto> SampleDuplicates,
    IReadOnlyList<ImportSimulationRowDto> SamplePendingCodes);

public sealed record ParsedExcelRow(
    int SourceRowNumber,
    string? RawMaVatTu,
    string? NormalizedMaVatTu,
    int? Stt,
    string? TenVatTu,
    string? DacDiemKyThuat,
    string? NhaSanXuat,
    string? DonVi,
    string? TongThietBiSuDung,
    decimal? MinQty,
    decimal? MaxQty,
    decimal? TonKhoH1,
    decimal? TonKhoH2,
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
    Dictionary<string, (decimal Allocated, decimal Actual)> WorkshopUsages,
    Dictionary<string, object?> RawPayload,
    decimal? SuDung2025 = null,
    decimal? SuDung2026 = null,
    short? MucDoUuTien = null,
    decimal? SlThucTeTong = null,
    string? XuongSuDung = null,
    string? SpareMucDich = null,
    string? SpareNguoiDat = null,
    string? SpareXuongYeuCau = null,
    string? GhiChu = null);

public sealed record ExistingMaterialSnapshot(
    string MaVatTu,
    string TenVatTu,
    string DonVi,
    string? NhaSanXuat,
    string? DacDiemKyThuat = null,
    decimal? TonKhoH1 = null,
    decimal? TonKhoH2 = null,
    decimal? MinQty = null,
    decimal? MaxQty = null,
    string? H1ViTri = null,
    string? H2ViTri = null,
    string? H1NguoiDat = null,
    string? H2NguoiDat = null,
    string? H1MucDich = null,
    string? H2MucDich = null,
    string? DanhSachXuong = null,
    bool HasH1Profile = false,
    bool HasH2Profile = false);

public sealed record MaterialUpsertOverrideDto(
    string? TenVatTu = null,
    string? DacDiemKyThuat = null,
    string? NhaSanXuat = null,
    string? DonVi = null,
    string? TongThietBiSuDung = null,
    decimal? MinQty = null,
    decimal? MaxQty = null,
    decimal? TonKhoH1 = null,
    decimal? TonKhoH2 = null,
    string? TargetPlant = null,
    string? NguoiDat = null,
    string? MucDich = null,
    string? ViTri = null,
    string? XuongSuDung = null,
    short? MucDoUuTien = null,
    string? GhiChu = null);

public sealed record ClassifiedDuplicateRow(
    ParsedExcelRow Row,
    string ConflictType,
    string? ExistingMaVatTu);

public sealed record ClassifiedPendingCodeRow(
    ParsedExcelRow Row,
    string IssueType);

public sealed record ImportClassificationResult(
    IReadOnlyList<ParsedExcelRow> CleanNewRows,
    IReadOnlyList<ParsedExcelRow> AutoUpdateRows,
    IReadOnlyList<ClassifiedDuplicateRow> DuplicateRows,
    IReadOnlyList<ClassifiedPendingCodeRow> PendingCodeRows,
    IReadOnlyList<string> Warnings);

public sealed record ImportBatchDto(
    long BatchId,
    string SourceType,
    string FileName,
    string? SheetName,
    int TotalRows,
    int CleanRows,
    int AutoUpdatedRows,
    int DuplicateRows,
    int PendingCodeRows,
    string Status,
    string? ImportedBy,
    DateTimeOffset CreatedAt);

public sealed record ImportExecuteResponse(
    long BatchId,
    string FileName,
    string SourceType,
    string SheetName,
    string Status,
    int TotalRows,
    int CleanRows,
    int AutoUpdatedRows,
    int DuplicateRows,
    int PendingCodeRows,
    long DurationMs,
    IReadOnlyList<string> Warnings);

public sealed record DuplicateMaterialQueueDto(
    long QueueId,
    long BatchId,
    int SourceRowNumber,
    string RawMaVatTu,
    string NormalizedMaVatTu,
    string ConflictType,
    string? ExistingMaVatTu,
    ExistingMaterialSnapshot? ExistingMaterial,
    string RawPayloadJson,
    string ResolutionStatus,
    string? ResolutionAction,
    string? TargetMaVatTu,
    string? ResolutionNote,
    string? ResolvedBy,
    DateTimeOffset? ResolvedAt,
    DateTimeOffset CreatedAt,
    string? BatchFileName = null,
    string? BatchSourceType = null,
    int GroupTotalCount = 1,
    int GroupPendingCount = 0);

public sealed record ResolveDuplicateGroupRequest(
    IReadOnlyList<long> QueueIds,
    string ResolutionAction,
    string? TargetMaVatTu,
    string? ResolutionNote,
    long? PreferredQueueId,
    MaterialUpsertOverrideDto? OverrideData = null);

public sealed record ResolveDuplicateBulkRequest(
    IReadOnlyList<long>? QueueIds,
    string ResolutionAction,
    string? ResolutionNote = null,
    bool ApplyAllPending = false);

public sealed record PendingCodeMaterialDto(
    long PendingId,
    long BatchId,
    int SourceRowNumber,
    string? RawMaVatTu,
    string IssueType,
    string RawPayloadJson,
    string? AssignedMaVatTu,
    string Status,
    string? AssignedBy,
    string? Note,
    DateTimeOffset? AssignedAt,
    DateTimeOffset CreatedAt,
    string? BatchFileName = null,
    string? BatchSourceType = null);

public sealed record AssignPendingCodeRequest(
    string AssignedMaVatTu,
    string? Note,
    MaterialUpsertOverrideDto? OverrideData = null);

public sealed record CancelPendingCodeRequest(
    string? Note);

public sealed record ResetCoreDataRequest(
    string ConfirmCode,
    string Reason);
