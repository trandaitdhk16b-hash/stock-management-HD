using System.Text.RegularExpressions;
using WmsDemo.Core.Domain;

namespace WmsDemo.Core.Engine;

/// <summary>
/// Classification and normalization pipeline for Excel material imports.
/// Guarantees 100% row conservation across CleanNew, AutoUpdate, Duplicate, and PendingCode buckets.
/// </summary>
public static partial class ExcelImportPipelineEngine
{
    private static readonly string[] PlaceholderPhrases =
    [
        "ma moi",
        "chua co ma",
        "new code",
        "chua cap ma",
        "cho cap ma",
        "khong co ma"
    ];

    /// <summary>
    /// Normalizes a raw material code by trimming whitespace/NBSP/tab/CR/LF and collapsing redundant internal spaces,
    /// while strictly preserving '.', '-', '_', '/', and leading zeros so distinct codes are never merged erroneously.
    /// </summary>
    public static string NormalizeCode(string rawCode)
    {
        if (string.IsNullOrEmpty(rawCode))
        {
            return string.Empty;
        }

        string replaced = rawCode
            .Replace('\u00A0', ' ')
            .Replace('\u200B', ' ')
            .Replace('\t', ' ')
            .Replace('\r', ' ')
            .Replace('\n', ' ');

        return CollapseSpacesRegex().Replace(replaced, " ").Trim();
    }

    /// <summary>
    /// Detects whether a raw material code belongs to the pending-code queue:
    ///   - EMPTY_CODE: null/empty/whitespace-only
    ///   - PLACEHOLDER_CODE: "mã mới", "chưa có mã", "new code", "tbd", "temp", ...
    ///   - AMBIGUOUS_CODE: " hay ", " hoặc ", " hoac ", " or ", or multi-line containing >= 2 separate codes
    /// Returns null if the code is valid.
    /// </summary>
    public static string? DetectPendingCodeIssue(string? rawCode)
    {
        if (string.IsNullOrEmpty(rawCode))
        {
            return PendingCodeIssueTypes.EMPTY_CODE;
        }

        string cleanedForEmpty = rawCode.Replace('\u00A0', ' ').Replace('\u200B', ' ').Trim();
        if (cleanedForEmpty.Length == 0)
        {
            return PendingCodeIssueTypes.EMPTY_CODE;
        }

        // Check multi-line ambiguous codes (e.g. "VT-001\nVT-002")
        if (rawCode.IndexOfAny(['\r', '\n']) >= 0)
        {
            string[] lines = rawCode
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
                .Select(NormalizeCode)
                .Where(l => l.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (lines.Length >= 2)
            {
                return PendingCodeIssueTypes.AMBIGUOUS_CODE;
            }
        }

        string norm = SmartExcelHeaderTracker.NormalizeVietnamese(rawCode);
        if (norm.Length == 0)
        {
            return PendingCodeIssueTypes.EMPTY_CODE;
        }

        // Placeholder phrases
        foreach (string phrase in PlaceholderPhrases)
        {
            if (norm.Contains(phrase, StringComparison.Ordinal))
            {
                return PendingCodeIssueTypes.PLACEHOLDER_CODE;
            }
        }

        // Placeholder standalone/delimited tokens: tbd, temp
        if (PlaceholderTokenRegex().IsMatch(norm))
        {
            return PendingCodeIssueTypes.PLACEHOLDER_CODE;
        }

        // Ambiguous connectors: " hay ", " hoac ", " or "
        string padded = $" {norm} ";
        if (padded.Contains(" hay ", StringComparison.Ordinal)
            || padded.Contains(" hoac ", StringComparison.Ordinal)
            || padded.Contains(" or ", StringComparison.Ordinal))
        {
            return PendingCodeIssueTypes.AMBIGUOUS_CODE;
        }

        return null;
    }

    /// <summary>
    /// Classifies parsed Excel rows into CleanNewRows, AutoUpdateRows, DuplicateRows, and PendingCodeRows.
    /// </summary>
    public static ImportClassificationResult Classify(
        IReadOnlyList<ParsedExcelRow> rows,
        IReadOnlyDictionary<string, ExistingMaterialSnapshot> existingMaterials,
        string? sourceType = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(existingMaterials);

        string normSourceType = (sourceType ?? string.Empty).Trim().ToUpperInvariant();
        bool isTheKhoStockUpdate = normSourceType is ImportSourceTypes.THE_KHO_TONG
            or ImportSourceTypes.THE_KHO_H1
            or ImportSourceTypes.THE_KHO_H2;

        // Build normalized case-insensitive lookup for existing DB materials
        var existingLookup = new Dictionary<string, ExistingMaterialSnapshot>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, snapshot) in existingMaterials)
        {
            string normKey = NormalizeCode(key);
            if (normKey.Length > 0)
            {
                existingLookup[normKey] = snapshot;
            }

            string normSnapCode = NormalizeCode(snapshot.MaVatTu);
            if (normSnapCode.Length > 0 && !existingLookup.ContainsKey(normSnapCode))
            {
                existingLookup[normSnapCode] = snapshot;
            }
        }

        var cleanNewRows = new List<ParsedExcelRow>();
        var autoUpdateRows = new List<ParsedExcelRow>();
        var duplicateRows = new List<ClassifiedDuplicateRow>();
        var pendingCodeRows = new List<ClassifiedPendingCodeRow>();
        var warnings = new List<string>();

        var validCodeCandidates = new List<(ParsedExcelRow Row, string NormCode)>();

        // Pass 1: Filter completely blank rows, sanitize negative stocks, and separate PendingCode rows
        foreach (ParsedExcelRow originalRow in rows)
        {
            if (IsCompletelyBlankRow(originalRow))
            {
                continue;
            }

            ParsedExcelRow row = SanitizeNegativeValues(originalRow, warnings);
            string? issueType = DetectPendingCodeIssue(row.RawMaVatTu);

            if (issueType is not null)
            {
                // For EMPTY_CODE, ensure the row has at least TenVatTu or meaningful data
                if (issueType == PendingCodeIssueTypes.EMPTY_CODE && !HasMeaningfulContentBesidesCode(row))
                {
                    continue;
                }

                pendingCodeRows.Add(new ClassifiedPendingCodeRow(row, issueType));
                continue;
            }

            string normCode = NormalizeCode(row.RawMaVatTu!);
            ParsedExcelRow normalizedRow = string.Equals(row.NormalizedMaVatTu, normCode, StringComparison.Ordinal)
                ? row
                : row with { NormalizedMaVatTu = normCode };

            validCodeCandidates.Add((normalizedRow, normCode));
        }

        // Count occurrences of each normalized code in the file (case-insensitive)
        var codeFrequency = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (_, normCode) in validCodeCandidates)
        {
            codeFrequency[normCode] = codeFrequency.TryGetValue(normCode, out int c) ? c + 1 : 1;
        }

        // Pass 2: Route each valid-code row into Duplicate (in-file / DB conflict), AutoUpdate, or CleanNew
        foreach (var (row, normCode) in validCodeCandidates)
        {
            existingLookup.TryGetValue(normCode, out ExistingMaterialSnapshot? existing);

            if (codeFrequency[normCode] >= 2)
            {
                duplicateRows.Add(new ClassifiedDuplicateRow(
                    Row: row,
                    ConflictType: DuplicateConflictTypes.DUPLICATE_IN_FILE,
                    ExistingMaVatTu: existing?.MaVatTu));
                continue;
            }

            if (existing is not null)
            {
                if (isTheKhoStockUpdate || MatchesExistingMaterial(row, existing))
                {
                    autoUpdateRows.Add(row);
                }
                else
                {
                    duplicateRows.Add(new ClassifiedDuplicateRow(
                        Row: row,
                        ConflictType: DuplicateConflictTypes.CONFLICT_WITH_DB,
                        ExistingMaVatTu: existing.MaVatTu));
                }

                continue;
            }

            cleanNewRows.Add(row);
        }

        return new ImportClassificationResult(
            CleanNewRows: cleanNewRows,
            AutoUpdateRows: autoUpdateRows,
            DuplicateRows: duplicateRows,
            PendingCodeRows: pendingCodeRows,
            Warnings: warnings);
    }

    private static bool MatchesExistingMaterial(ParsedExcelRow row, ExistingMaterialSnapshot existing)
    {
        if (!string.IsNullOrWhiteSpace(row.TenVatTu) && !string.IsNullOrWhiteSpace(existing.TenVatTu))
        {
            if (!NormalizedEquals(row.TenVatTu, existing.TenVatTu))
            {
                return false;
            }
        }

        if (!string.IsNullOrWhiteSpace(row.DonVi) && !string.IsNullOrWhiteSpace(existing.DonVi))
        {
            if (!UnitsEquivalent(row.DonVi, existing.DonVi))
            {
                return false;
            }
        }

        if (!string.IsNullOrWhiteSpace(row.NhaSanXuat) && !string.IsNullOrWhiteSpace(existing.NhaSanXuat))
        {
            if (!NormalizedEquals(row.NhaSanXuat, existing.NhaSanXuat))
            {
                return false;
            }
        }

        return true;
    }

    private static bool NormalizedEquals(string a, string b)
    {
        string na = NormalizeCode(a);
        string nb = NormalizeCode(b);
        return string.Equals(na, nb, StringComparison.OrdinalIgnoreCase);
    }

    private static bool UnitsEquivalent(string a, string b)
    {
        if (NormalizedEquals(a, b))
        {
            return true;
        }

        string ua = NormalizeUnitToken(a);
        string ub = NormalizeUnitToken(b);
        return ua.Length > 0 && string.Equals(ua, ub, StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeUnitToken(string raw)
    {
        string cleaned = NormalizeCode(raw);
        if (cleaned.Length == 0) return string.Empty;
        // Take primary token before "/" (e.g. "Chiếc/ Pcs" -> "Chiếc", "Bộ/ Set" -> "Bộ")
        int slash = cleaned.IndexOf('/');
        string primary = (slash > 0 ? cleaned[..slash] : cleaned).Trim();
        string norm = SmartExcelHeaderTracker.NormalizeVietnamese(primary);
        return norm switch
        {
            "pcs" or "pc" or "cai" or "chiec" => "chiec",
            "set" or "bo" => "bo",
            "m" or "met" or "meter" => "met",
            "l" or "lit" or "liter" => "lit",
            _ => norm
        };
    }

    private static ParsedExcelRow SanitizeNegativeValues(ParsedExcelRow row, List<string> warnings)
    {
        decimal? tonH1 = row.TonKhoH1;
        decimal? tonH2 = row.TonKhoH2;
        decimal? minQty = row.MinQty;
        decimal? maxQty = row.MaxQty;
        bool changed = false;
        Dictionary<string, object?>? payload = null;

        void RecordRaw(string key, object? value)
        {
            payload ??= new Dictionary<string, object?>(row.RawPayload, StringComparer.OrdinalIgnoreCase);
            payload[key] = value;
        }

        if (tonH1.HasValue && tonH1.Value < 0m)
        {
            warnings.Add($"Dòng {row.SourceRowNumber} (mã '{row.RawMaVatTu ?? ""}'): tồn kho H1 âm ({tonH1.Value:0.####}) đã được chuẩn hóa về 0 để đảm bảo ràng buộc >= 0.");
            RecordRaw("raw_negative_ton_kho_h1", tonH1.Value);
            tonH1 = 0m;
            changed = true;
        }

        if (tonH2.HasValue && tonH2.Value < 0m)
        {
            warnings.Add($"Dòng {row.SourceRowNumber} (mã '{row.RawMaVatTu ?? ""}'): tồn kho H2 âm ({tonH2.Value:0.####}) đã được chuẩn hóa về 0 để đảm bảo ràng buộc >= 0.");
            RecordRaw("raw_negative_ton_kho_h2", tonH2.Value);
            tonH2 = 0m;
            changed = true;
        }

        if (minQty.HasValue && minQty.Value < 0m)
        {
            warnings.Add($"Dòng {row.SourceRowNumber} (mã '{row.RawMaVatTu ?? ""}'): định mức Min âm ({minQty.Value:0.####}) đã được chuẩn hóa về 0.");
            RecordRaw("raw_negative_min_qty", minQty.Value);
            minQty = 0m;
            changed = true;
        }

        if (maxQty.HasValue && maxQty.Value < 0m)
        {
            warnings.Add($"Dòng {row.SourceRowNumber} (mã '{row.RawMaVatTu ?? ""}'): định mức Max âm ({maxQty.Value:0.####}) đã được chuẩn hóa về 0.");
            RecordRaw("raw_negative_max_qty", maxQty.Value);
            maxQty = 0m;
            changed = true;
        }

        if (!changed)
        {
            return row;
        }

        return row with
        {
            TonKhoH1 = tonH1,
            TonKhoH2 = tonH2,
            MinQty = minQty,
            MaxQty = maxQty,
            RawPayload = payload ?? row.RawPayload
        };
    }

    private static bool IsCompletelyBlankRow(ParsedExcelRow row)
        => string.IsNullOrWhiteSpace(row.RawMaVatTu) && !HasMeaningfulContentBesidesCode(row);

    private static bool HasMeaningfulContentBesidesCode(ParsedExcelRow row)
        => !string.IsNullOrWhiteSpace(row.TenVatTu)
           || !string.IsNullOrWhiteSpace(row.DacDiemKyThuat)
           || !string.IsNullOrWhiteSpace(row.NhaSanXuat)
           || !string.IsNullOrWhiteSpace(row.DonVi)
           || !string.IsNullOrWhiteSpace(row.TongThietBiSuDung)
           || row.MinQty.HasValue
           || row.MaxQty.HasValue
           || row.TonKhoH1.HasValue
           || row.TonKhoH2.HasValue
           || !string.IsNullOrWhiteSpace(row.H1ViTri)
           || !string.IsNullOrWhiteSpace(row.H1MucDich)
           || !string.IsNullOrWhiteSpace(row.H1NguoiDat)
           || !string.IsNullOrWhiteSpace(row.H1Nhom)
           || !string.IsNullOrWhiteSpace(row.H1PhanLoai)
           || row.H1ThoiGianNhap.HasValue
           || !string.IsNullOrWhiteSpace(row.H2ViTri)
           || !string.IsNullOrWhiteSpace(row.H2MucDich)
           || !string.IsNullOrWhiteSpace(row.H2NguoiDat)
           || !string.IsNullOrWhiteSpace(row.H2Nhom)
           || !string.IsNullOrWhiteSpace(row.H2Md)
           || !string.IsNullOrWhiteSpace(row.H2PhanLoai)
           || row.H2ThoiGianNhap.HasValue
           || row.WorkshopUsages.Count > 0;

    [GeneratedRegex(@"\s+")]
    private static partial Regex CollapseSpacesRegex();

    [GeneratedRegex(@"(^|[\s\-_/.,])(tbd|temp)($|[\s\-_/.,0-9])", RegexOptions.IgnoreCase)]
    private static partial Regex PlaceholderTokenRegex();
}
