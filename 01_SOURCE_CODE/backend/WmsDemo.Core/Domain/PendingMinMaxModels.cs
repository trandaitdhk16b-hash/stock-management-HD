namespace WmsDemo.Core.Domain;

public sealed record PendingMinMaxMaterialDto(
    long MinmaxId,
    long? BatchId,
    int? SourceRowNumber,
    string PlantCode,
    string MaVatTu,
    string TenVatTu,
    string? DacDiemKyThuat,
    string DonVi,
    string? NhaSanXuat,
    decimal TonKhoH1,
    decimal TonKhoH2,
    decimal? ExistingMinQty,
    decimal? ExistingMaxQty,
    string? XuongSuDung,
    string RawPayloadJson,
    string Status,
    decimal? ResolvedMinQty,
    decimal? ResolvedMaxQty,
    string? ResolvedBy,
    string? Note,
    DateTimeOffset? ResolvedAt,
    DateTimeOffset CreatedAt);

public sealed record ResolvePendingMinMaxRequest(
    decimal MinQty,
    decimal MaxQty,
    string? Note = null,
    MaterialUpsertOverrideDto? OverrideData = null);

public sealed record BulkResolvePendingMinMaxItem(
    long MinmaxId,
    decimal MinQty,
    decimal MaxQty,
    string? Note = null);

public sealed record BulkResolvePendingMinMaxRequest(
    IReadOnlyList<BulkResolvePendingMinMaxItem> Items,
    string? Note = null);

public sealed record BulkResolvePendingMinMaxResponse(
    int ResolvedCount,
    IReadOnlyList<string> UpdatedCodes);

public sealed record CancelPendingMinMaxRequest(string? Note = null);
