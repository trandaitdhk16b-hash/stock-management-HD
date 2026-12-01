using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using WmsDemo.Core.Domain;

namespace WmsDemo.Core.Engine;

/// <summary>
/// High-performance SAX-streaming Smart Excel Header Tracker & Row Parser.
/// Supports 3-tier column tracking:
///   Tier 1: Numeric key row tracking (Spare H2 row 4 keys)
///   Tier 2: Normalized Vietnamese/English multi-row merged header + fuzzy matching + EX-04 protection
///   Tier 3: Manual column overrides (absolute priority)
/// </summary>
public static partial class SmartExcelHeaderTracker
{
    private const int HeaderScanMaxRows = 25;
    private const int SamplePreviewLimit = 10;
    private const int ColumnSampleValuesLimit = 3;
    private const double LowConfidenceThreshold = 0.85;
    private static readonly DateTime ExcelEpochUtc = new(1899, 12, 30, 0, 0, 0, DateTimeKind.Utc);
    private static readonly string[] WorkshopCodes = ["BS", "PS", "ASS", "QC", "ME", "ES"];

    private sealed record RawCellData(int ColIndex, string? Text, bool HasFormula, string? FormulaText, bool IsNumeric);
    private readonly record struct MergeRange(int StartRow, int EndRow, int StartCol, int EndCol);

    private static readonly Dictionary<string, string> FieldLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["stt"] = "STT",
        ["ma_vat_tu"] = "Mã vật tư",
        ["ten_vat_tu"] = "Tên vật tư",
        ["dac_diem_ky_thuat"] = "Thông số kỹ thuật",
        ["nha_san_xuat"] = "Nhà sản xuất",
        ["don_vi"] = "Đơn vị tính",
        ["tong_thiet_bi_su_dung"] = "Tổng thiết bị sử dụng",
        ["tb_bs"] = "Thiết bị sử dụng - BS",
        ["tb_ps"] = "Thiết bị sử dụng - PS",
        ["tb_ass"] = "Thiết bị sử dụng - ASS",
        ["tb_qc"] = "Thiết bị sử dụng - QC",
        ["tb_me"] = "Thiết bị sử dụng - ME",
        ["tb_es"] = "Thiết bị sử dụng - ES",
        ["tt_bs"] = "SL thực tế - BS",
        ["tt_ps"] = "SL thực tế - PS",
        ["tt_ass"] = "SL thực tế - ASS",
        ["tt_qc"] = "SL thực tế - QC",
        ["tt_me"] = "SL thực tế - ME",
        ["tt_es"] = "SL thực tế - ES",
        ["sl_thuc_te_tong"] = "Tổng SL thực tế trên chuyền",
        ["su_dung_2025"] = "Sử dụng năm 2025",
        ["su_dung_2026"] = "Sử dụng năm 2026",
        ["muc_do_uu_tien"] = "Mức độ ưu tiên (1-2-3)",
        ["xuong_su_dung"] = "Xưởng sử dụng",
        ["spare_muc_dich"] = "Mục đích sử dụng",
        ["spare_nguoi_dat"] = "Người đặt / Yêu cầu",
        ["spare_xuong_yeu_cau"] = "Xưởng / Bộ phận yêu cầu",
        ["ghi_chu"] = "Ghi chú",
        ["min_qty"] = "Định mức Min",
        ["max_qty"] = "Định mức Max",
        ["ton_kho_h1"] = "Tồn kho H1",
        ["ton_kho_h2"] = "Tồn kho H2",
        ["h1_vi_tri"] = "H1 - Vị trí",
        ["h1_muc_dich"] = "H1 - Mục đích",
        ["h1_nguoi_dat"] = "H1 - Người đặt",
        ["h1_nhom"] = "H1 - Nhóm",
        ["h1_phan_loai"] = "H1 - Phân loại",
        ["h1_thoi_gian_nhap"] = "H1 - Thời gian nhập",
        ["h2_vi_tri"] = "H2 - Vị trí",
        ["h2_muc_dich"] = "H2 - Mục đích",
        ["h2_nguoi_dat"] = "H2 - Người đặt",
        ["h2_nhom"] = "H2 - Nhóm",
        ["h2_md"] = "H2 - MĐ",
        ["h2_phan_loai"] = "H2 - Phân loại",
        ["h2_thoi_gian_nhap"] = "H2 - Thời gian nhập",
    };

    private static readonly Dictionary<int, string> SpareKeyMap = new()
    {
        [1] = "ma_vat_tu",
        [6] = "ten_vat_tu",
        [7] = "dac_diem_ky_thuat",
        [8] = "nha_san_xuat",
        [9] = "tong_thiet_bi_su_dung",
        [10] = "tb_bs",
        [11] = "tb_ps",
        [12] = "tb_ass",
        [13] = "tb_qc",
        [14] = "tb_me",
        [15] = "xuong_su_dung",
        [16] = "tt_bs",
        [17] = "tt_ps",
        [18] = "tt_ass",
        [19] = "tt_qc",
        [20] = "tt_me",
        [21] = "sl_thuc_te_tong",
        [25] = "su_dung_2025",
        [29] = "muc_do_uu_tien",
        [32] = "min_qty",
        [33] = "max_qty",
        [34] = "ton_kho_h1",
        [35] = "ton_kho_h2",
        [36] = "don_vi",
        [44] = "ghi_chu",
        [52] = "spare_muc_dich",
        [53] = "spare_nguoi_dat",
        [54] = "spare_xuong_yeu_cau",
    };

    private static readonly string[] HeaderKeywords =
    [
        "stt", "ma vat tu", "ma vt", "item no", "item code", "part no", "material code",
        "ten vat tu", "ten vt", "description", "item", "dac diem", "ky thuat", "spec",
        "nha san xuat", "nha sx", "manufacturer", "don vi", "dvt", "unit", "uom",
        "thiet bi", "actual", "thuc te", "min", "max", "ton kho", "stock",
        "noi dung h1", "noi dung h2", "vi tri", "muc dich", "nguoi dat", "nhom", "phan loai", "thoi gian",
        "bs", "ps", "ass", "qc", "me", "es", "h1", "h2", "md",
        "2025", "2026", "uu tien", "priority", "ghi chu", "note"
    ];

    public static string? DetectSpareTargetPlant(
        string? sourceType,
        string? fileName,
        string? sheetName,
        IEnumerable<string>? detectedFields = null)
    {
        string normSource = (sourceType ?? string.Empty).Trim().ToUpperInvariant();
        if (normSource == ImportSourceTypes.SPARE_H1) return "H1";
        if (normSource == ImportSourceTypes.SPARE_H2) return "H2";
        if (normSource == ImportSourceTypes.THE_KHO_TONG) return null;

        var fieldSet = detectedFields is not null
            ? new HashSet<string>(detectedFields, StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        string meta = NormalizeVietnamese($"{fileName} {sheetName}");
        bool hasSpareSignals = meta.Contains("spare")
            || fieldSet.Contains("min_qty")
            || fieldSet.Contains("max_qty")
            || fieldSet.Contains("su_dung_2025")
            || fieldSet.Contains("su_dung_2026")
            || fieldSet.Contains("muc_do_uu_tien")
            || fieldSet.Contains("tb_es")
            || fieldSet.Contains("tt_es");

        if (normSource == ImportSourceTypes.THE_KHO_H1) return hasSpareSignals ? "H1" : null;
        if (normSource == ImportSourceTypes.THE_KHO_H2) return hasSpareSignals ? "H2" : null;

        bool hasH1Hint = ContainsKeyword(meta, "h1") || ContainsKeyword(meta, "htmv1") || meta.Contains("spare h1");
        bool hasH2Hint = ContainsKeyword(meta, "h2") || ContainsKeyword(meta, "htmv2") || meta.Contains("spare h2");

        if (hasH1Hint && !hasH2Hint) return "H1";
        if (hasH2Hint && !hasH1Hint) return "H2";

        if (fieldSet.Contains("tb_es") || fieldSet.Contains("tt_es"))
        {
            return "H1";
        }

        return normSource == ImportSourceTypes.SPARE_PARTS ? "H2" : null;
    }

    public static string ComputePreviewToken(
        byte[] fileBytes,
        string detectedSourceType,
        IReadOnlyList<DetectedColumnMapping> detectedColumns)
    {
        ArgumentNullException.ThrowIfNull(fileBytes);
        string fileHashHex = Convert.ToHexString(SHA256.HashData(fileBytes)).ToLowerInvariant();
        return ComputePreviewTokenFromFileHash(fileHashHex, detectedSourceType, detectedColumns);
    }

    public static string ComputePreviewToken(
        Stream fileStream,
        string detectedSourceType,
        IReadOnlyList<DetectedColumnMapping> detectedColumns)
    {
        ArgumentNullException.ThrowIfNull(fileStream);
        string fileHashHex = ComputeStreamSha256Hex(fileStream);
        return ComputePreviewTokenFromFileHash(fileHashHex, detectedSourceType, detectedColumns);
    }

    private static string ComputeStreamSha256Hex(Stream stream)
    {
        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        byte[] hashBytes = SHA256.HashData(stream);
        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    private static string ComputePreviewTokenFromFileHash(
        string fileHashHex,
        string detectedSourceType,
        IReadOnlyList<DetectedColumnMapping> detectedColumns)
    {
        string normalizedSourceType = (detectedSourceType ?? string.Empty).Trim().ToUpperInvariant();
        IEnumerable<string> sortedPairs = (detectedColumns ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c.FieldKey) && !string.IsNullOrWhiteSpace(c.ExcelCol))
            .Select(c => $"{c.FieldKey.Trim().ToLowerInvariant()}={c.ExcelCol.Trim().ToUpperInvariant()}")
            .OrderBy(p => p, StringComparer.Ordinal);

        string payload = $"{fileHashHex}|{normalizedSourceType}|{string.Join(";", sortedPairs)}";
        byte[] tokenHash = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(tokenHash).ToLowerInvariant()[..32];
    }

    public static ImportPreviewResponse Preview(
        Stream xlsxStream,
        string fileName,
        string? requestedSourceType = null,
        Dictionary<string, string>? columnOverride = null)
    {
        ArgumentNullException.ThrowIfNull(xlsxStream);
        using Stream workingStream = PrepareReadableStream(xlsxStream, out bool ownsStream);
        try
        {
            string fileHashHex = ComputeStreamSha256Hex(workingStream);
            using SpreadsheetDocument doc = SpreadsheetDocument.Open(workingStream, false);
            var analysis = AnalyzeWorkbook(doc, fileHashHex, fileName, requestedSourceType, columnOverride, parseAllRows: false);
            return analysis.Preview;
        }
        finally
        {
            if (ownsStream)
            {
                workingStream.Dispose();
            }
        }
    }

    public static (ImportPreviewResponse Preview, IReadOnlyList<ParsedExcelRow> Rows) ParseAllRows(
        Stream xlsxStream,
        string fileName,
        string? requestedSourceType = null,
        Dictionary<string, string>? columnOverride = null)
    {
        ArgumentNullException.ThrowIfNull(xlsxStream);
        using Stream workingStream = PrepareReadableStream(xlsxStream, out bool ownsStream);
        try
        {
            string fileHashHex = ComputeStreamSha256Hex(workingStream);
            using SpreadsheetDocument doc = SpreadsheetDocument.Open(workingStream, false);
            var analysis = AnalyzeWorkbook(doc, fileHashHex, fileName, requestedSourceType, columnOverride, parseAllRows: true);
            return (analysis.Preview, analysis.Rows);
        }
        finally
        {
            if (ownsStream)
            {
                workingStream.Dispose();
            }
        }
    }

    private static Stream PrepareReadableStream(Stream input, out bool ownsStream)
    {
        if (input.CanSeek)
        {
            input.Position = 0;
            ownsStream = false;
            return new NonDisposingStreamWrapper(input);
        }

        var ms = new MemoryStream();
        input.CopyTo(ms);
        ms.Position = 0;
        ownsStream = true;
        return ms;
    }

    private static (ImportPreviewResponse Preview, List<ParsedExcelRow> Rows) AnalyzeWorkbook(
        SpreadsheetDocument doc,
        string fileHashHex,
        string fileName,
        string? requestedSourceType,
        Dictionary<string, string>? columnOverride,
        bool parseAllRows)
    {
        WorkbookPart workbookPart = doc.WorkbookPart
            ?? throw new InvalidOperationException("Workbook không hợp lệ hoặc thiếu WorkbookPart.");

        string[] sharedStrings = ReadSharedStringsSax(workbookPart);
        (Sheet selectedSheet, WorksheetPart worksheetPart) = SelectWorksheet(workbookPart, requestedSourceType, fileName);
        string sheetName = selectedSheet.Name?.Value ?? "Sheet1";

        // Pass 1 (SAX): Read top header rows (<= HeaderScanMaxRows), count total rows, collect MergeCells.
        var topRows = new Dictionary<int, Dictionary<int, RawCellData>>();
        var merges = new List<MergeRange>();
        int totalSheetRows = 0;
        int maxColInTop = 0;

        using (OpenXmlReader reader = OpenXmlReader.Create(worksheetPart))
        {
            int implicitRow = 0;
            while (reader.Read())
            {
                if (!reader.IsStartElement)
                {
                    continue;
                }

                if (reader.ElementType == typeof(Row))
                {
                    int rowIndex = ParseRowIndexAttribute(reader, ++implicitRow);
                    implicitRow = rowIndex;
                    totalSheetRows++;

                    if (rowIndex <= HeaderScanMaxRows)
                    {
                        var rowElement = (Row)reader.LoadCurrentElement()!;
                        Dictionary<int, RawCellData> cells = ExtractRowCells(rowElement, sharedStrings);
                        if (cells.Count > 0)
                        {
                            topRows[rowIndex] = cells;
                            int rowMaxCol = cells.Keys.Max();
                            if (rowMaxCol > maxColInTop)
                            {
                                maxColInTop = rowMaxCol;
                            }
                        }
                    }
                }
                else if (reader.ElementType == typeof(MergeCell))
                {
                    string? reference = GetAttributeValue(reader, "ref");
                    if (TryParseMergeRange(reference, out MergeRange range))
                    {
                        if (range.StartRow <= HeaderScanMaxRows)
                        {
                            merges.Add(range);
                            if (range.EndCol > maxColInTop)
                            {
                                maxColInTop = range.EndCol;
                            }
                        }
                    }
                }
            }
        }

        var warnings = new List<string>();
        string normalizedReqType = NormalizeRequestedSourceType(requestedSourceType);

        // Build merge-expanded header lookup grid for rows 1..HeaderScanMaxRows
        Dictionary<int, Dictionary<int, string>> expandedGrid = BuildExpandedHeaderGrid(topRows, merges);

        // Tier 1: Detect numeric key row (Spare H2 row 4 style)
        int? keyRow = DetectKeyRow(topRows);
        var mappingsByField = new Dictionary<string, DetectedColumnMapping>(StringComparer.OrdinalIgnoreCase);
        var mappingsByCol = new Dictionary<int, DetectedColumnMapping>();

        List<int> headerRows;
        if (keyRow.HasValue)
        {
            headerRows = DetectHeaderRowsAroundKeyRow(keyRow.Value, topRows, expandedGrid);
        }
        else
        {
            headerRows = DetectHeaderRowsByText(topRows, expandedGrid, maxColInTop);
        }

        // Compose per-column combined header text from headerRows (excluding pure numeric key row when text rows exist)
        var columnHeaders = BuildColumnHeaders(headerRows, keyRow, expandedGrid, maxColInTop);

        // Apply Tier 1 mappings if keyRow detected AND consistent with actual column header text
        // (Protects Spare H1.xlsx whose Row 3 numeric sequence uses a different numbering than Spare H2's SpareKeyMap)
        if (keyRow.HasValue && topRows.TryGetValue(keyRow.Value, out var keyRowCells)
            && IsKeyRowConsistentWithSpareKeyMap(keyRowCells, columnHeaders, normalizedReqType))
        {
            foreach (var (colIdx, cell) in keyRowCells.OrderBy(kv => kv.Key))
            {
                if (TryParseInt(cell.Text, out int keyNum) && SpareKeyMap.TryGetValue(keyNum, out string? fieldKey))
                {
                    string headerText = columnHeaders.TryGetValue(colIdx, out var h) && !string.IsNullOrWhiteSpace(h.Display)
                        ? h.Display
                        : $"Key {keyNum}";
                    var mapping = new DetectedColumnMapping(
                        fieldKey,
                        GetFieldLabel(fieldKey),
                        ColumnIndexToLetters(colIdx),
                        colIdx,
                        headerText,
                        "KEY_TRACKING",
                        0.98);
                    AssignMapping(mappingsByField, mappingsByCol, mapping);
                }
            }
        }

        // Determine preliminary source type hint for context-sensitive H1/H2 headers
        string preliminarySourceType = DetermineSourceType(
            normalizedReqType,
            keyRow.HasValue,
            mappingsByField.Keys,
            columnHeaders,
            fileName,
            sheetName);

        // Apply Tier 2: Normalized Vietnamese/English text header + multi-row parent-child + fuzzy matching
        for (int colIdx = 1; colIdx <= maxColInTop; colIdx++)
        {
            if (mappingsByCol.ContainsKey(colIdx))
            {
                continue;
            }

            if (!columnHeaders.TryGetValue(colIdx, out var colHeader) || string.IsNullOrWhiteSpace(colHeader.Display))
            {
                continue;
            }

            if (TryMatchColumnByHeader(colHeader, preliminarySourceType, out string fieldKey, out string matchedBy, out double confidence))
            {
                var candidate = new DetectedColumnMapping(
                    fieldKey,
                    GetFieldLabel(fieldKey),
                    ColumnIndexToLetters(colIdx),
                    colIdx,
                    colHeader.Display,
                    matchedBy,
                    confidence);

                if (!mappingsByField.TryGetValue(fieldKey, out var existing) || candidate.Confidence > existing.Confidence)
                {
                    AssignMapping(mappingsByField, mappingsByCol, candidate);
                }
            }
        }

        // Apply Tier 2b: Standalone workshop child headers (e.g., Spare H1 unmerged "SL thực tế trên TB" above PS while BS/Ass+QC/ME have blank parent)
        for (int colIdx = 1; colIdx <= maxColInTop; colIdx++)
        {
            if (mappingsByCol.ContainsKey(colIdx))
            {
                continue;
            }

            if (!columnHeaders.TryGetValue(colIdx, out var colHeader) || string.IsNullOrWhiteSpace(colHeader.Display))
            {
                continue;
            }

            if (!TryExtractWorkshopCode(colHeader.ChildNormalized, out string ws)
                || !string.IsNullOrEmpty(colHeader.ParentNormalized))
            {
                continue;
            }

            string? inferredPrefix = InferAdjacentWorkshopPrefix(colIdx, mappingsByCol);
            if (inferredPrefix is null)
            {
                continue;
            }

            string fieldKey = $"{inferredPrefix}_{ws}";
            if (!mappingsByField.ContainsKey(fieldKey))
            {
                var candidate = new DetectedColumnMapping(
                    fieldKey,
                    GetFieldLabel(fieldKey),
                    ColumnIndexToLetters(colIdx),
                    colIdx,
                    colHeader.Display,
                    "TEXT_HEADER",
                    0.92);
                AssignMapping(mappingsByField, mappingsByCol, candidate);
            }
        }

        // Finalize detected source type after Tier 1 & Tier 2
        string detectedSourceType = DetermineSourceType(
            normalizedReqType,
            keyRow.HasValue,
            mappingsByField.Keys,
            columnHeaders,
            fileName,
            sheetName);

        // EX-04 protection for Spare H2 swapped H1/H2 labels at AB / AC
        ApplyEx04Protection(detectedSourceType, fileName, sheetName, columnHeaders, mappingsByField, mappingsByCol, warnings);

        // Apply Tier 3: Manual columnOverride (absolute priority)
        if (columnOverride is { Count: > 0 })
        {
            foreach (var (rawFieldKey, rawColRef) in columnOverride)
            {
                if (string.IsNullOrWhiteSpace(rawFieldKey) || string.IsNullOrWhiteSpace(rawColRef))
                {
                    continue;
                }

                string fieldKey = rawFieldKey.Trim().ToLowerInvariant();
                if (!TryParseColumnOverride(rawColRef, out int colIdx, out string colLetters))
                {
                    warnings.Add($"Bỏ qua columnOverride không hợp lệ cho '{fieldKey}': '{rawColRef}'.");
                    continue;
                }

                string headerText = columnHeaders.TryGetValue(colIdx, out var ch) && !string.IsNullOrWhiteSpace(ch.Display)
                    ? ch.Display
                    : $"Override {colLetters}";

                var overrideMapping = new DetectedColumnMapping(
                    fieldKey,
                    GetFieldLabel(fieldKey),
                    colLetters,
                    colIdx,
                    headerText,
                    "MANUAL_OVERRIDE",
                    1.0);

                AssignMapping(mappingsByField, mappingsByCol, overrideMapping);
            }

            if (string.IsNullOrEmpty(normalizedReqType))
            {
                detectedSourceType = DetermineSourceType(
                    normalizedReqType,
                    keyRow.HasValue,
                    mappingsByField.Keys,
                    columnHeaders,
                    fileName,
                    sheetName);
            }
        }

        // Strict Column Tracking Gate: validate required fields & confidence
        var missingRequiredFields = EvaluateMissingRequiredFields(detectedSourceType, mappingsByField);
        if (missingRequiredFields.Count > 0)
        {
            string missingSummary = string.Join(", ", missingRequiredFields.Select(m => $"{m.FieldLabel} ({m.FieldKey})"));
            warnings.Add(
                $"Chưa đủ cột bắt buộc để tiếp tục ({missingSummary}). Vui lòng nối cột thủ công trước khi xem trước mô phỏng và duyệt Import.");
        }

        // Build UnmappedHeaders (ignoring blank columns such as empty column K)
        var unmappedHeaders = new List<string>();
        foreach (var (colIdx, header) in columnHeaders.OrderBy(kv => kv.Key))
        {
            if (mappingsByCol.ContainsKey(colIdx))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(header.Display))
            {
                continue;
            }

            unmappedHeaders.Add($"{ColumnIndexToLetters(colIdx)}: {header.Display}");
        }

        // Determine DataStartRow (skipping header rows, blank rows, and leading SUM/Total rows like THEKHO R4)
        int maxHeaderRow = headerRows.Count > 0 ? headerRows.Max() : 1;
        if (keyRow.HasValue && keyRow.Value > maxHeaderRow)
        {
            maxHeaderRow = keyRow.Value;
        }

        int dataStartRow = maxHeaderRow + 1;
        while (dataStartRow <= HeaderScanMaxRows)
        {
            if (!topRows.TryGetValue(dataStartRow, out var rowCells) || rowCells.Count == 0)
            {
                dataStartRow++;
                continue;
            }

            if (IsSummaryOrSumRow(rowCells, mappingsByField, isLeadingRow: true))
            {
                warnings.Add($"Đã tự động bỏ qua dòng tổng SUM/SUBTOTAL tại dòng {dataStartRow}.");
                dataStartRow++;
                continue;
            }

            break;
        }

        // Seed AllExcelColumns discovery from header rows and mapped columns
        var discoveredCols = new HashSet<int>();
        var colSampleValues = new Dictionary<int, List<string>>();

        foreach (var (colIdx, header) in columnHeaders)
        {
            if (!string.IsNullOrWhiteSpace(header.Display))
            {
                discoveredCols.Add(colIdx);
            }
        }

        foreach (int colIdx in mappingsByCol.Keys)
        {
            discoveredCols.Add(colIdx);
        }

        // Pass 2 (SAX): Stream rows from dataStartRow onward
        var parsedRows = new List<ParsedExcelRow>();
        var sampleRows = new List<Dictionary<string, string?>>();
        int estimatedDataRows = Math.Max(0, totalSheetRows - (dataStartRow - 1));

        using (OpenXmlReader reader = OpenXmlReader.Create(worksheetPart))
        {
            int implicitRow = 0;
            while (reader.Read())
            {
                if (!reader.IsStartElement || reader.ElementType != typeof(Row))
                {
                    continue;
                }

                int rowIndex = ParseRowIndexAttribute(reader, ++implicitRow);
                implicitRow = rowIndex;

                if (rowIndex < dataStartRow)
                {
                    continue;
                }

                var rowElement = (Row)reader.LoadCurrentElement()!;
                Dictionary<int, RawCellData> rowCells = ExtractRowCells(rowElement, sharedStrings);
                if (rowCells.Count == 0 || rowCells.Values.All(c => string.IsNullOrWhiteSpace(c.Text)))
                {
                    continue;
                }

                if (IsSummaryOrSumRow(rowCells, mappingsByField, isLeadingRow: false))
                {
                    warnings.Add($"Đã bỏ qua dòng tổng SUM/SUBTOTAL tại dòng {rowIndex}.");
                    continue;
                }

                // Collect discovered columns and up to 3 non-empty sample values per column
                foreach (var (colIdx, cell) in rowCells)
                {
                    if (string.IsNullOrWhiteSpace(cell.Text))
                    {
                        continue;
                    }

                    discoveredCols.Add(colIdx);
                    if (!colSampleValues.TryGetValue(colIdx, out var samples))
                    {
                        samples = new List<string>(ColumnSampleValuesLimit);
                        colSampleValues[colIdx] = samples;
                    }

                    if (samples.Count < ColumnSampleValuesLimit)
                    {
                        samples.Add(cell.Text.Trim());
                    }
                }

                if (sampleRows.Count < SamplePreviewLimit)
                {
                    sampleRows.Add(BuildSampleRowDict(rowIndex, rowCells, mappingsByField));
                }

                if (parseAllRows)
                {
                    ParsedExcelRow parsed = BuildParsedExcelRow(
                        rowIndex,
                        rowCells,
                        mappingsByField,
                        columnHeaders,
                        warnings);
                    parsedRows.Add(parsed);
                }
                else if (sampleRows.Count >= SamplePreviewLimit)
                {
                    break;
                }
            }
        }

        if (parseAllRows)
        {
            estimatedDataRows = parsedRows.Count;
        }

        var orderedColumns = mappingsByField.Values
            .OrderBy(c => c.ColIndex)
            .ToList();

        var lowConfidenceFields = orderedColumns
            .Where(c => c.Confidence < LowConfidenceThreshold
                && !string.Equals(c.MatchedBy, "MANUAL_OVERRIDE", StringComparison.OrdinalIgnoreCase))
            .ToList();

        bool canProceedToReview = missingRequiredFields.Count == 0;
        string trackingStatus = (missingRequiredFields.Count > 0 || lowConfidenceFields.Count > 0)
            ? "NEEDS_COLUMN_MAPPING"
            : "READY_FOR_PREVIEW";

        string previewToken = ComputePreviewTokenFromFileHash(fileHashHex, detectedSourceType, orderedColumns);

        var allExcelColumns = discoveredCols
            .OrderBy(colIdx => colIdx)
            .Select(colIdx => new ExcelColumnInfo(
                ExcelCol: ColumnIndexToLetters(colIdx),
                ColIndex: colIdx,
                HeaderText: columnHeaders.TryGetValue(colIdx, out var ch) ? ch.Display : string.Empty,
                SampleValues: colSampleValues.TryGetValue(colIdx, out var samples)
                    ? (IReadOnlyList<string>)samples
                    : Array.Empty<string>()))
            .ToList();

        var preview = new ImportPreviewResponse(
            FileName: fileName,
            DetectedSourceType: detectedSourceType,
            SheetName: sheetName,
            HeaderRows: headerRows,
            DataStartRow: dataStartRow,
            TotalRowsEstimated: estimatedDataRows,
            DetectedColumns: orderedColumns,
            UnmappedHeaders: unmappedHeaders,
            Warnings: warnings,
            SampleRows: sampleRows,
            TrackingStatus: trackingStatus,
            CanProceedToReview: canProceedToReview,
            PreviewToken: previewToken,
            AllExcelColumns: allExcelColumns,
            MissingRequiredFields: missingRequiredFields,
            LowConfidenceFields: lowConfidenceFields);

        return (preview, parsedRows);
    }

    private static List<MissingFieldInfo> EvaluateMissingRequiredFields(
        string detectedSourceType,
        Dictionary<string, DetectedColumnMapping> mappingsByField)
    {
        var missing = new List<MissingFieldInfo>();

        if (!mappingsByField.ContainsKey("ma_vat_tu"))
        {
            missing.Add(new MissingFieldInfo(
                "ma_vat_tu",
                "Mã vật tư",
                "Bắt buộc phải nhận diện hoặc nối thủ công cột Mã vật tư (ma_vat_tu)."));
        }

        if (string.Equals(detectedSourceType, ImportSourceTypes.SPARE_PARTS, StringComparison.OrdinalIgnoreCase))
        {
            if (!mappingsByField.ContainsKey("ten_vat_tu"))
            {
                missing.Add(new MissingFieldInfo(
                    "ten_vat_tu",
                    "Tên vật tư",
                    "File Danh mục Phụ tùng (SPARE_PARTS) bắt buộc phải có cột Tên vật tư (ten_vat_tu)."));
            }
        }
        else if (string.Equals(detectedSourceType, ImportSourceTypes.THE_KHO_TONG, StringComparison.OrdinalIgnoreCase)
            || string.Equals(detectedSourceType, ImportSourceTypes.THE_KHO_H1, StringComparison.OrdinalIgnoreCase)
            || string.Equals(detectedSourceType, ImportSourceTypes.THE_KHO_H2, StringComparison.OrdinalIgnoreCase))
        {
            if (!mappingsByField.ContainsKey("ton_kho_h1") && !mappingsByField.ContainsKey("ton_kho_h2"))
            {
                missing.Add(new MissingFieldInfo(
                    "ton_kho_h1",
                    "Tồn kho H1 / H2",
                    "Cần ít nhất 1 cột tồn kho (H1 hoặc H2) cho file Thẻ kho."));
            }
        }

        return missing;
    }

    private static string[] ReadSharedStringsSax(WorkbookPart workbookPart)
    {
        SharedStringTablePart? sstPart = workbookPart.SharedStringTablePart;
        if (sstPart is null)
        {
            return [];
        }

        var strings = new List<string>(1024);
        using OpenXmlReader reader = OpenXmlReader.Create(sstPart);
        while (reader.Read())
        {
            if (reader.IsStartElement && reader.ElementType == typeof(SharedStringItem))
            {
                var item = (SharedStringItem)reader.LoadCurrentElement()!;
                strings.Add(ExtractSharedStringText(item));
            }
        }

        return strings.ToArray();
    }

    private static string ExtractSharedStringText(SharedStringItem item)
    {
        if (item.Text is not null)
        {
            return item.Text.Text ?? string.Empty;
        }

        var sb = new StringBuilder();
        foreach (OpenXmlElement child in item.ChildElements)
        {
            if (child is Text t)
            {
                sb.Append(t.Text);
            }
            else if (child is Run run && run.Text is not null)
            {
                sb.Append(run.Text.Text);
            }
        }

        return sb.ToString();
    }

    private static (Sheet Sheet, WorksheetPart WorksheetPart) SelectWorksheet(
        WorkbookPart workbookPart,
        string? requestedSourceType,
        string fileName)
    {
        List<Sheet> sheets = workbookPart.Workbook?.Sheets?.Elements<Sheet>().ToList() ?? [];
        if (sheets.Count == 0)
        {
            throw new InvalidOperationException("Workbook không chứa worksheet nào.");
        }

        List<Sheet> visibleSheets = sheets
            .Where(s => s.State?.Value != SheetStateValues.Hidden && s.State?.Value != SheetStateValues.VeryHidden)
            .ToList();
        if (visibleSheets.Count == 0)
        {
            visibleSheets = sheets;
        }

        string reqType = NormalizeRequestedSourceType(requestedSourceType);
        string normFile = NormalizeVietnamese(fileName);
        bool isTheKhoWorkbook = reqType is ImportSourceTypes.THE_KHO_TONG or ImportSourceTypes.THE_KHO_H1 or ImportSourceTypes.THE_KHO_H2
            || normFile.Contains("the kho")
            || normFile.Contains("thekho");

        Sheet? best = null;
        int bestScore = int.MinValue;

        for (int idx = 0; idx < visibleSheets.Count; idx++)
        {
            Sheet sheet = visibleSheets[idx];
            if (string.IsNullOrWhiteSpace(sheet.Id?.Value))
            {
                continue;
            }

            if (workbookPart.GetPartById(sheet.Id.Value!) is not WorksheetPart)
            {
                continue;
            }

            string normName = NormalizeVietnamese(sheet.Name?.Value);
            int score = 0;

            // Quy tắc nghiệp vụ file Thẻ kho: Sheet 1 ("Mã vật tư") là sheet tra cứu chưa sử dụng -> chỉ lấy Sheet 2 trở đi.
            if (visibleSheets.Count >= 2 && (normName == "ma vat tu" || normName == "ma vt"))
            {
                score -= 100;
            }

            if (isTheKhoWorkbook && visibleSheets.Count >= 2)
            {
                if (idx == 0)
                {
                    score -= 50; // Sheet 1 file Thẻ kho không sử dụng
                }
                else if (idx == 1)
                {
                    score += 30; // Ưu tiên mặc định Sheet 2 cho file Thẻ kho (kể cả khi đổi tên tháng mới)
                }
            }

            if (reqType is ImportSourceTypes.SPARE_PARTS or ImportSourceTypes.SPARE_H1 or ImportSourceTypes.SPARE_H2)
            {
                if (normName.Contains("spare") || normName.Contains("phu tung") || normName.Contains("master"))
                {
                    score += 50;
                }
                else if (normName == "tong" || normName.Contains("tong hop"))
                {
                    score += 40;
                }
            }
            else if (reqType is ImportSourceTypes.THE_KHO_TONG or ImportSourceTypes.THE_KHO_H1 or ImportSourceTypes.THE_KHO_H2)
            {
                if (normName.Contains("ton kho") || normName.Contains("the kho") || normName.Contains("thekho"))
                {
                    score += 60;
                }

                if (reqType == ImportSourceTypes.THE_KHO_H1 && normName.Contains("h1"))
                {
                    score += 20;
                }
                else if (reqType == ImportSourceTypes.THE_KHO_H2 && normName.Contains("h2"))
                {
                    score += 20;
                }
            }
            else
            {
                // AUTO mode: ưu tiên sheet dữ liệu chính ("Tồn kho...", "Thẻ kho...", "Spare...", "Tổng")
                if (normName.Contains("ton kho") || normName.Contains("the kho") || normName.Contains("thekho"))
                {
                    score += 60;
                    if (isTheKhoWorkbook || normFile.Contains("ton kho"))
                    {
                        score += 20;
                    }
                }
                else if (normName.Contains("spare") || normName.Contains("phu tung") || normName == "tong")
                {
                    score += 40;
                }
            }

            // Slight preference for earlier sheets when scores tie
            if (score > bestScore)
            {
                bestScore = score;
                best = sheet;
            }
        }

        Sheet chosen = best ?? visibleSheets.First();
        var part = (WorksheetPart)workbookPart.GetPartById(chosen.Id!.Value!);
        return (chosen, part);
    }

    private static Dictionary<int, RawCellData> ExtractRowCells(Row rowElement, string[] sharedStrings)
    {
        var result = new Dictionary<int, RawCellData>();
        int nextCol = 1;

        foreach (Cell cell in rowElement.Elements<Cell>())
        {
            int colIdx = TryParseColumnIndexFromCellRef(cell.CellReference?.Value, out int parsedCol)
                ? parsedCol
                : nextCol;
            nextCol = colIdx + 1;

            string? formulaText = cell.CellFormula?.Text;
            bool hasFormula = cell.CellFormula is not null;
            (string? text, bool isNumeric) = ReadCellValue(cell, sharedStrings);

            if (text is not null || hasFormula)
            {
                result[colIdx] = new RawCellData(colIdx, text, hasFormula, formulaText, isNumeric);
            }
        }

        return result;
    }

    private static (string? Text, bool IsNumeric) ReadCellValue(Cell cell, string[] sharedStrings)
    {
        CellValues? dataType = cell.DataType?.Value;
        if (dataType == CellValues.SharedString)
        {
            string? raw = cell.CellValue?.Text;
            if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int idx)
                && idx >= 0
                && idx < sharedStrings.Length)
            {
                return (sharedStrings[idx], false);
            }

            return (raw, false);
        }

        if (dataType == CellValues.InlineString)
        {
            if (cell.InlineString is null)
            {
                return (null, false);
            }

            if (cell.InlineString.Text is not null)
            {
                return (cell.InlineString.Text.Text, false);
            }

            var sb = new StringBuilder();
            foreach (OpenXmlElement child in cell.InlineString.ChildElements)
            {
                if (child is Text t)
                {
                    sb.Append(t.Text);
                }
                else if (child is Run r && r.Text is not null)
                {
                    sb.Append(r.Text.Text);
                }
            }

            return (sb.ToString(), false);
        }

        if (dataType == CellValues.String)
        {
            return (cell.CellValue?.Text, false);
        }

        if (dataType == CellValues.Boolean)
        {
            string? v = cell.CellValue?.Text;
            return (v == "1" ? "TRUE" : v == "0" ? "FALSE" : v, false);
        }

        if (dataType == CellValues.Error)
        {
            return (cell.CellValue?.Text, false);
        }

        string? val = cell.CellValue?.Text;
        if (val is null)
        {
            return (null, false);
        }

        bool isNum = double.TryParse(val, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out _);
        return (val, isNum);
    }

    private static Dictionary<int, Dictionary<int, string>> BuildExpandedHeaderGrid(
        Dictionary<int, Dictionary<int, RawCellData>> topRows,
        List<MergeRange> merges)
    {
        var grid = new Dictionary<int, Dictionary<int, string>>();

        foreach (var (r, cells) in topRows)
        {
            var rowDict = new Dictionary<int, string>();
            foreach (var (c, cell) in cells)
            {
                if (!string.IsNullOrWhiteSpace(cell.Text))
                {
                    rowDict[c] = CleanDisplayText(cell.Text!);
                }
            }

            grid[r] = rowDict;
        }

        foreach (MergeRange m in merges)
        {
            string? topLeft = null;
            if (grid.TryGetValue(m.StartRow, out var startRowDict))
            {
                startRowDict.TryGetValue(m.StartCol, out topLeft);
            }

            if (string.IsNullOrWhiteSpace(topLeft))
            {
                continue;
            }

            int endRow = Math.Min(m.EndRow, HeaderScanMaxRows);
            for (int r = m.StartRow; r <= endRow; r++)
            {
                if (!grid.TryGetValue(r, out var rDict))
                {
                    rDict = new Dictionary<int, string>();
                    grid[r] = rDict;
                }

                for (int c = m.StartCol; c <= m.EndCol; c++)
                {
                    if (!rDict.ContainsKey(c) || string.IsNullOrWhiteSpace(rDict[c]))
                    {
                        rDict[c] = topLeft!;
                    }
                }
            }
        }

        return grid;
    }

    private static int? DetectKeyRow(Dictionary<int, Dictionary<int, RawCellData>> topRows)
    {
        int? bestRow = null;
        int bestMatches = 0;

        foreach (var (rowIdx, cells) in topRows.OrderBy(kv => kv.Key))
        {
            if (rowIdx > 15 || cells.Count < 4)
            {
                continue;
            }

            int keyMatches = 0;
            int intCells = 0;
            int textCells = 0;
            bool hasKey1 = false;
            bool hasKey6 = false;

            foreach (var cell in cells.Values)
            {
                if (string.IsNullOrWhiteSpace(cell.Text))
                {
                    continue;
                }

                if (TryParseInt(cell.Text, out int num) && num is >= 1 and <= 60)
                {
                    intCells++;
                    if (SpareKeyMap.ContainsKey(num))
                    {
                        keyMatches++;
                        if (num == 1)
                        {
                            hasKey1 = true;
                        }
                        else if (num == 6)
                        {
                            hasKey6 = true;
                        }
                    }
                }
                else
                {
                    textCells++;
                }
            }

            bool isValidKeyRow = (keyMatches >= 5 || (keyMatches >= 4 && hasKey1 && hasKey6))
                && intCells >= textCells * 2;

            if (isValidKeyRow && keyMatches > bestMatches)
            {
                bestMatches = keyMatches;
                bestRow = rowIdx;
            }
        }

        return bestRow;
    }

    private static bool IsKeyRowConsistentWithSpareKeyMap(
        Dictionary<int, RawCellData> keyRowCells,
        Dictionary<int, ColumnHeaderInfo> columnHeaders,
        string sourceTypeHint)
    {
        int agreements = 0;
        int conflicts = 0;

        foreach (var (colIdx, cell) in keyRowCells)
        {
            if (!TryParseInt(cell.Text, out int keyNum) || !SpareKeyMap.TryGetValue(keyNum, out string? expectedField))
            {
                continue;
            }

            if (!columnHeaders.TryGetValue(colIdx, out var header) || string.IsNullOrWhiteSpace(header.Display))
            {
                continue;
            }

            if (!TryMatchColumnByHeader(header, sourceTypeHint, out string textField, out _, out _))
            {
                continue;
            }

            bool isStockSwap = (expectedField is "ton_kho_h1" or "ton_kho_h2")
                && (textField is "ton_kho_h1" or "ton_kho_h2");
            if (string.Equals(expectedField, textField, StringComparison.OrdinalIgnoreCase) || isStockSwap)
            {
                agreements++;
            }
            else
            {
                conflicts++;
            }
        }

        // If headers have no text (synthetic key-only test), conflicts == 0 -> allow KEY_TRACKING.
        // If headers disagree heavily (e.g. Spare H1.xlsx Row 3 numeric sequence), reject SpareKeyMap.
        return conflicts == 0 || agreements >= conflicts * 2;
    }

    private static string? InferAdjacentWorkshopPrefix(
        int colIdx,
        Dictionary<int, DetectedColumnMapping> mappingsByCol)
    {
        for (int delta = 1; delta <= 3; delta++)
        {
            if (mappingsByCol.TryGetValue(colIdx - delta, out var left))
            {
                if (left.FieldKey.StartsWith("tt_", StringComparison.OrdinalIgnoreCase))
                {
                    return "tt";
                }

                if (left.FieldKey.StartsWith("tb_", StringComparison.OrdinalIgnoreCase))
                {
                    return "tb";
                }
            }

            if (mappingsByCol.TryGetValue(colIdx + delta, out var right))
            {
                if (right.FieldKey.StartsWith("tt_", StringComparison.OrdinalIgnoreCase))
                {
                    return "tt";
                }

                if (right.FieldKey.StartsWith("tb_", StringComparison.OrdinalIgnoreCase))
                {
                    return "tb";
                }
            }
        }

        return null;
    }

    private static List<int> DetectHeaderRowsAroundKeyRow(
        int keyRow,
        Dictionary<int, Dictionary<int, RawCellData>> topRows,
        Dictionary<int, Dictionary<int, string>> expandedGrid)
    {
        var result = new List<int> { keyRow };

        for (int r = keyRow + 1; r <= Math.Min(keyRow + 3, HeaderScanMaxRows); r++)
        {
            int score = ScoreRowAsHeader(r, topRows, expandedGrid);
            if (score >= 3)
            {
                result.Add(r);
            }
            else if (result.Count > 1)
            {
                break;
            }
        }

        return result.OrderBy(x => x).ToList();
    }

    private static List<int> DetectHeaderRowsByText(
        Dictionary<int, Dictionary<int, RawCellData>> topRows,
        Dictionary<int, Dictionary<int, string>> expandedGrid,
        int maxCol)
    {
        if (topRows.Count == 0)
        {
            return [1];
        }

        var rowScores = new Dictionary<int, int>();
        int bestRow = 1;
        int bestScore = -1;

        foreach (int r in topRows.Keys.Where(k => k <= 15).OrderBy(k => k))
        {
            int score = ScoreRowAsHeader(r, topRows, expandedGrid);
            rowScores[r] = score;
            if (score > bestScore)
            {
                bestScore = score;
                bestRow = r;
            }
        }

        if (bestScore <= 0)
        {
            return [topRows.Keys.Min()];
        }

        var selected = new HashSet<int> { bestRow };

        // Check parent rows above (up to 2 rows above)
        for (int prev = bestRow - 1; prev >= Math.Max(1, bestRow - 2); prev--)
        {
            if (rowScores.TryGetValue(prev, out int s) && s >= 2 && IsLikelyGroupOrHeaderRow(prev, expandedGrid))
            {
                selected.Add(prev);
            }
            else
            {
                break;
            }
        }

        // Check child row below (e.g., parent row had NỘI DUNG H1 / TỒN KHO, child row has Vị trí / H1 / H2 / BS..ME)
        for (int next = bestRow + 1; next <= Math.Min(HeaderScanMaxRows, bestRow + 2); next++)
        {
            if (rowScores.TryGetValue(next, out int s) && s >= 3 && IsLikelyChildHeaderRow(next, topRows, expandedGrid))
            {
                selected.Add(next);
            }
            else
            {
                break;
            }
        }

        // Cap to max 3 rows
        return selected.OrderBy(r => r).TakeLast(3).ToList();
    }

    private static int ScoreRowAsHeader(
        int rowIdx,
        Dictionary<int, Dictionary<int, RawCellData>> topRows,
        Dictionary<int, Dictionary<int, string>> expandedGrid)
    {
        if (!expandedGrid.TryGetValue(rowIdx, out var rowDict) || rowDict.Count == 0)
        {
            return 0;
        }

        // Use raw cell count if available to avoid over-scoring a single title cell merged across 30 columns
        int rawNonEmpty = topRows.TryGetValue(rowIdx, out var rawCells)
            ? rawCells.Values.Count(c => !string.IsNullOrWhiteSpace(c.Text))
            : rowDict.Count;

        if (rawNonEmpty <= 1 && rowIdx == 1)
        {
            // Single sheet title banner on row 1 (e.g. "BẢNG TỒN KHO THÁNG 11")
            return 0;
        }

        if (rowIdx <= 2 && rawNonEmpty <= 2 && rowDict.Count >= 8)
        {
            // Wide report banner row (e.g. A1:B1 Company Name + C1:AF1 "THẺ KHO TỔNG HTMV1+ HTMV2 THÁNG 11-2026")
            return 0;
        }

        int score = 0;
        int numericCount = 0;
        var countedTexts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (topRows.TryGetValue(rowIdx, out var raw))
        {
            foreach (var cell in raw.Values)
            {
                if (string.IsNullOrWhiteSpace(cell.Text))
                {
                    continue;
                }

                if (cell.IsNumeric && !cell.HasFormula)
                {
                    numericCount++;
                    continue;
                }

                string norm = NormalizeVietnamese(cell.Text);
                if (string.IsNullOrEmpty(norm))
                {
                    continue;
                }

                if (HeaderKeywords.Any(kw => ContainsKeyword(norm, kw)))
                {
                    score += countedTexts.Add(norm) ? 2 : 1;
                }
            }
        }

        if (numericCount > rawNonEmpty / 2 && rawNonEmpty >= 3)
        {
            score -= numericCount;
        }

        return Math.Max(0, score);
    }

    private static bool IsLikelyGroupOrHeaderRow(int rowIdx, Dictionary<int, Dictionary<int, string>> expandedGrid)
    {
        if (!expandedGrid.TryGetValue(rowIdx, out var dict))
        {
            return false;
        }

        int distinctNonEmpty = dict.Values.Where(v => !string.IsNullOrWhiteSpace(v)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        return distinctNonEmpty >= 2;
    }

    private static bool IsLikelyChildHeaderRow(
        int rowIdx,
        Dictionary<int, Dictionary<int, RawCellData>> topRows,
        Dictionary<int, Dictionary<int, string>> expandedGrid)
    {
        if (!topRows.TryGetValue(rowIdx, out var raw) || raw.Count == 0)
        {
            return false;
        }

        int numericCells = raw.Values.Count(c => c.IsNumeric || c.HasFormula);
        int textCells = raw.Values.Count(c => !string.IsNullOrWhiteSpace(c.Text) && !c.IsNumeric && !c.HasFormula);
        if (textCells == 0 || numericCells > textCells)
        {
            return false;
        }

        int totalNonEmpty = raw.Values.Count(c => !string.IsNullOrWhiteSpace(c.Text));
        if (totalNonEmpty == 0)
        {
            return false;
        }

        int keywordCells = 0;
        foreach (var cell in raw.Values)
        {
            if (string.IsNullOrWhiteSpace(cell.Text) || cell.IsNumeric || cell.HasFormula)
            {
                continue;
            }

            string norm = NormalizeVietnamese(cell.Text);
            if (HeaderKeywords.Any(kw => ContainsKeyword(norm, kw)))
            {
                keywordCells++;
            }
        }

        // A genuine child header row should have the majority (>= 50%) of its non-empty cells as header keywords,
        // and no decimal/numeric data mixed in unless it is a pure label row.
        if (keywordCells * 2 < totalNonEmpty)
        {
            return false;
        }

        return ScoreRowAsHeader(rowIdx, topRows, expandedGrid) >= 3;
    }

    private sealed record ColumnHeaderInfo(string Display, string ParentNormalized, string ChildNormalized, string CombinedNormalized);

    private static Dictionary<int, ColumnHeaderInfo> BuildColumnHeaders(
        List<int> headerRows,
        int? keyRow,
        Dictionary<int, Dictionary<int, string>> expandedGrid,
        int maxCol)
    {
        var textHeaderRows = headerRows.Where(r => !keyRow.HasValue || r != keyRow.Value).ToList();
        if (textHeaderRows.Count == 0)
        {
            textHeaderRows = headerRows;
        }

        var result = new Dictionary<int, ColumnHeaderInfo>();

        for (int col = 1; col <= maxCol; col++)
        {
            var segments = new List<string>();
            foreach (int r in textHeaderRows)
            {
                if (expandedGrid.TryGetValue(r, out var rDict) && rDict.TryGetValue(col, out string? txt) && !string.IsNullOrWhiteSpace(txt))
                {
                    string clean = CleanDisplayText(txt);
                    if (segments.Count == 0 || !string.Equals(segments[^1], clean, StringComparison.OrdinalIgnoreCase))
                    {
                        segments.Add(clean);
                    }
                }
            }

            if (segments.Count == 0)
            {
                continue;
            }

            string display = string.Join(" / ", segments);
            string childNorm = NormalizeVietnamese(segments[^1]);
            string parentNorm = segments.Count > 1
                ? NormalizeVietnamese(string.Join(" ", segments.Take(segments.Count - 1)))
                : string.Empty;
            string combinedNorm = NormalizeVietnamese(string.Join(" ", segments));

            result[col] = new ColumnHeaderInfo(display, parentNorm, childNorm, combinedNorm);
        }

        return result;
    }

    private static bool TryMatchColumnByHeader(
        ColumnHeaderInfo header,
        string sourceTypeHint,
        out string fieldKey,
        out string matchedBy,
        out double confidence)
    {
        string comb = header.CombinedNormalized;
        string parent = header.ParentNormalized;
        string child = header.ChildNormalized;

        // 1. Workshop columns (6 workshops: BS, PS, ASS, QC, ME, ES)
        bool isStockLike = comb.Contains("ton") || comb.Contains("stock") || HasWarehouseContext(comb, "h1") || HasWarehouseContext(comb, "h2");
        if (!isStockLike && (TryExtractWorkshopCode(child, out string ws) || TryExtractWorkshopCode(comb, out ws)))
        {
            bool isActual = comb.Contains("actual") || comb.Contains("thuc te") || comb.Contains("sl thuc te")
                || comb.StartsWith("tt ") || parent.Contains("actual") || parent.Contains("thuc te");
            bool isAllocated = comb.Contains("thiet bi") || comb.Contains("equipment") || comb.Contains("allocated")
                || comb.Contains("phan bo") || comb.StartsWith("tb ")
                || parent.Contains("thiet bi") || parent.Contains("equipment") || parent.Contains("su dung");

            if (isActual)
            {
                fieldKey = $"tt_{ws}";
                matchedBy = "TEXT_HEADER";
                confidence = 0.93;
                return true;
            }

            if (isAllocated)
            {
                fieldKey = $"tb_{ws}";
                matchedBy = "TEXT_HEADER";
                confidence = 0.93;
                return true;
            }
        }

        // 2. Warehouse Content H1 / H2 context-aware fields (THEKHO)
        bool isH1Context = HasWarehouseContext(parent, "h1") || HasWarehouseContext(comb, "h1")
            || (sourceTypeHint == ImportSourceTypes.THE_KHO_H1 && !HasWarehouseContext(comb, "h2") && !HasWarehouseContext(parent, "h2"));
        bool isH2Context = HasWarehouseContext(parent, "h2") || HasWarehouseContext(comb, "h2")
            || (sourceTypeHint == ImportSourceTypes.THE_KHO_H2 && !HasWarehouseContext(comb, "h1") && !HasWarehouseContext(parent, "h1"));

        if (isH1Context && !isH2Context)
        {
            if (MatchWarehouseContentField(child, comb, "h1", out fieldKey, out matchedBy, out confidence))
            {
                return true;
            }
        }
        else if (isH2Context && !isH1Context)
        {
            if (MatchWarehouseContentField(child, comb, "h2", out fieldKey, out matchedBy, out confidence))
            {
                return true;
            }
        }

        // 3. Stock H1 / H2
        if (IsStockHeader(comb, parent, child, "h1"))
        {
            fieldKey = "ton_kho_h1";
            matchedBy = "TEXT_HEADER";
            confidence = 0.94;
            return true;
        }

        if (IsStockHeader(comb, parent, child, "h2"))
        {
            fieldKey = "ton_kho_h2";
            matchedBy = "TEXT_HEADER";
            confidence = 0.94;
            return true;
        }

        // 4. Exact/high-confidence master fields
        if (MatchesAnyExact(comb, child, ["stt", "tt", "no", "no.", "so tt", "so thu tu", "#"]))
        {
            fieldKey = "stt";
            matchedBy = "TEXT_HEADER";
            confidence = 0.92;
            return true;
        }

        if (MatchesAnyExact(comb, child, [
                "ma vat tu", "ma vt", "mavattu", "ma hang", "ma linh kien", "ma sp",
                "item no", "item no.", "item code", "part no", "part no.", "part number",
                "material code", "material no", "sku", "code", "ma so"
            ]))
        {
            fieldKey = "ma_vat_tu";
            matchedBy = "TEXT_HEADER";
            confidence = 0.95;
            return true;
        }

        if (MatchesAnyExact(comb, child, [
                "ten vat tu", "ten vt", "tenvattu", "ten hang", "ten linh kien", "ten san pham",
                "item", "item name", "description", "material name", "part name", "name", "dien giai", "mo ta"
            ])
            || comb.Contains("ten vat tu"))
        {
            fieldKey = "ten_vat_tu";
            matchedBy = "TEXT_HEADER";
            confidence = 0.94;
            return true;
        }

        if (MatchesAnyExact(comb, child, [
                "dac diem ky thuat", "dac diem", "quy cach", "thong so ky thuat", "thong so",
                "spec", "specification", "specifications", "model", "ky thuat", "kich thuoc"
            ])
            || comb.Contains("dac diem ky thuat"))
        {
            fieldKey = "dac_diem_ky_thuat";
            matchedBy = "TEXT_HEADER";
            confidence = 0.92;
            return true;
        }

        if (MatchesAnyExact(comb, child, [
                "nha san xuat", "nha sx", "nsx", "hang san xuat", "hang sx",
                "manufacturer", "maker", "brand", "vendor", "supplier", "nha cung cap", "xuat xu"
            ])
            || comb.Contains("nha sx") || comb.Contains("nha san xuat"))
        {
            fieldKey = "nha_san_xuat";
            matchedBy = "TEXT_HEADER";
            confidence = 0.92;
            return true;
        }

        if (MatchesAnyExact(comb, child, [
                "don vi", "don vi tinh", "dvt", "dv", "unit", "uom", "unit of measure", "unit don vi"
            ])
            || (comb.Contains("don vi") && ContainsKeyword(comb, "unit")))
        {
            fieldKey = "don_vi";
            matchedBy = "TEXT_HEADER";
            confidence = 0.94;
            return true;
        }

        if (MatchesAnyExact(comb, child, [
                "tong thiet bi su dung", "tong thiet bi", "thiet bi su dung", "total equipment", "equipment used"
            ]))
        {
            fieldKey = "tong_thiet_bi_su_dung";
            matchedBy = "TEXT_HEADER";
            confidence = 0.90;
            return true;
        }

        if (MatchesAnyExact(comb, child, [
                "min", "min qty", "min stock", "ton min", "dinh muc min", "sl min",
                "minimum", "toi thieu", "muc toi thieu", "safety stock", "min quantity"
            ]))
        {
            fieldKey = "min_qty";
            matchedBy = "TEXT_HEADER";
            confidence = 0.94;
            return true;
        }

        if (MatchesAnyExact(comb, child, [
                "max", "max qty", "max stock", "ton max", "dinh muc max", "sl max",
                "maximum", "toi da", "muc toi da", "max quantity"
            ]))
        {
            fieldKey = "max_qty";
            matchedBy = "TEXT_HEADER";
            confidence = 0.94;
            return true;
        }

        // 4b. Spare H1/H2 usage 2025/2026, priority (1-2-3), total actual, workshop summary, purpose, requester, note
        if (child == "2025" || (comb.Contains("2025") && (comb.Contains("su dung") || comb.Contains("usage"))))
        {
            fieldKey = "su_dung_2025";
            matchedBy = "TEXT_HEADER";
            confidence = 0.94;
            return true;
        }

        if (child == "2026" || (comb.Contains("2026") && (comb.Contains("su dung") || comb.Contains("usage"))))
        {
            fieldKey = "su_dung_2026";
            matchedBy = "TEXT_HEADER";
            confidence = 0.94;
            return true;
        }

        if (comb.Contains("uu tien") || comb.Contains("priority"))
        {
            fieldKey = "muc_do_uu_tien";
            matchedBy = "TEXT_HEADER";
            confidence = 0.94;
            return true;
        }

        if ((child == "tong" || child == "total") && (parent.Contains("thuc te") || parent.Contains("actual") || comb == "tong"))
        {
            fieldKey = "sl_thuc_te_tong";
            matchedBy = "TEXT_HEADER";
            confidence = 0.90;
            return true;
        }

        if (MatchesAnyExact(comb, child, ["xuong phong ban", "xuong su dung", "xuong"])
            && !comb.Contains("nguoi can dat") && !parent.Contains("trich xuat"))
        {
            fieldKey = "xuong_su_dung";
            matchedBy = "TEXT_HEADER";
            confidence = 0.90;
            return true;
        }

        if (MatchesAnyExact(comb, child, ["note", "ghi chu", "note ghi chu", "remark"]))
        {
            fieldKey = "ghi_chu";
            matchedBy = "TEXT_HEADER";
            confidence = 0.90;
            return true;
        }

        if (!isH1Context && !isH2Context)
        {
            if (child.Contains("muc dich") || comb.Contains("muc dich su dung"))
            {
                fieldKey = "spare_muc_dich";
                matchedBy = "TEXT_HEADER";
                confidence = 0.90;
                return true;
            }

            if (child.Contains("nguoi dat") || child.Contains("nguoi yeu cau"))
            {
                fieldKey = "spare_nguoi_dat";
                matchedBy = "TEXT_HEADER";
                confidence = 0.90;
                return true;
            }

            if (child == "xuong" && (comb.Contains("nguoi can dat") || parent.Contains("trich xuat")))
            {
                fieldKey = "spare_xuong_yeu_cau";
                matchedBy = "TEXT_HEADER";
                confidence = 0.90;
                return true;
            }
        }

        // 5. Fuzzy contains rules (lower confidence)
        if (comb.Contains("ma vat tu") || comb.Contains("item no") || comb.Contains("part no") || comb.Contains("material code"))
        {
            fieldKey = "ma_vat_tu";
            matchedBy = "FUZZY_TEXT";
            confidence = 0.82;
            return true;
        }

        if (comb.Contains("ten vat tu") || comb.Contains("description") || comb.Contains("item name"))
        {
            fieldKey = "ten_vat_tu";
            matchedBy = "FUZZY_TEXT";
            confidence = 0.80;
            return true;
        }

        if (comb.Contains("ky thuat") || comb.Contains("spec") || comb.Contains("quy cach"))
        {
            fieldKey = "dac_diem_ky_thuat";
            matchedBy = "FUZZY_TEXT";
            confidence = 0.78;
            return true;
        }

        if (comb.Contains("san xuat") || comb.Contains("manufactur") || comb.Contains("maker"))
        {
            fieldKey = "nha_san_xuat";
            matchedBy = "FUZZY_TEXT";
            confidence = 0.78;
            return true;
        }

        if (comb.Contains("don vi") || ContainsKeyword(comb, "dvt") || ContainsKeyword(comb, "unit") || ContainsKeyword(comb, "uom"))
        {
            fieldKey = "don_vi";
            matchedBy = "FUZZY_TEXT";
            confidence = 0.78;
            return true;
        }

        if (ContainsKeyword(comb, "min") && (comb.Contains("qty") || comb.Contains("stock") || comb.Contains("ton") || comb.Contains("dinh muc") || comb.Contains("sl")))
        {
            fieldKey = "min_qty";
            matchedBy = "FUZZY_TEXT";
            confidence = 0.80;
            return true;
        }

        if (ContainsKeyword(comb, "max") && (comb.Contains("qty") || comb.Contains("stock") || comb.Contains("ton") || comb.Contains("dinh muc") || comb.Contains("sl")))
        {
            fieldKey = "max_qty";
            matchedBy = "FUZZY_TEXT";
            confidence = 0.80;
            return true;
        }

        fieldKey = string.Empty;
        matchedBy = string.Empty;
        confidence = 0;
        return false;
    }

    private static bool MatchWarehouseContentField(
        string child,
        string combined,
        string prefix,
        out string fieldKey,
        out string matchedBy,
        out double confidence)
    {
        // Note: check "muc dich" BEFORE "md" so Mục đích never collides with MĐ
        if (child.Contains("vi tri") || child.Contains("location") || child.Contains("bin") || child.Contains("rack"))
        {
            fieldKey = $"{prefix}_vi_tri";
            matchedBy = "TEXT_HEADER";
            confidence = 0.93;
            return true;
        }

        if (child.Contains("muc dich") || child.Contains("purpose") || child.Contains("ly do"))
        {
            fieldKey = $"{prefix}_muc_dich";
            matchedBy = "TEXT_HEADER";
            confidence = 0.93;
            return true;
        }

        if (child.Contains("nguoi dat") || child.Contains("requester") || child.Contains("order by") || child.Contains("nguoi yeu cau"))
        {
            fieldKey = $"{prefix}_nguoi_dat";
            matchedBy = "TEXT_HEADER";
            confidence = 0.93;
            return true;
        }

        if (child.Contains("nhom") || child.Contains("group") || child.Contains("xuong") || child.Contains("bo phan"))
        {
            fieldKey = $"{prefix}_nhom";
            matchedBy = "TEXT_HEADER";
            confidence = 0.92;
            return true;
        }

        if (prefix == "h2" && (child == "md" || child == "m d" || child == "m.d" || ContainsKeyword(child, "md")))
        {
            fieldKey = "h2_md";
            matchedBy = "TEXT_HEADER";
            confidence = 0.93;
            return true;
        }

        if (child.Contains("phan loai") || child.Contains("category") || child == "loai")
        {
            fieldKey = $"{prefix}_phan_loai";
            matchedBy = "TEXT_HEADER";
            confidence = 0.93;
            return true;
        }

        bool isLeadTimeHeader = child.Contains("dap ung") || combined.Contains("dap ung")
            || child.Contains("lead time") || combined.Contains("lead time")
            || combined.Contains("ncc");

        if (!isLeadTimeHeader && (child.Contains("thoi gian") || child.Contains("ngay nhap") || child.Contains("import date") || child.Contains("received date") || child == "ngay"))
        {
            fieldKey = $"{prefix}_thoi_gian_nhap";
            matchedBy = "TEXT_HEADER";
            confidence = 0.92;
            return true;
        }

        // Combined fallback (single-row headers like "H1 Vị trí", "H2 MĐ")
        if (combined.Contains("vi tri"))
        {
            fieldKey = $"{prefix}_vi_tri";
            matchedBy = "FUZZY_TEXT";
            confidence = 0.82;
            return true;
        }

        if (combined.Contains("muc dich"))
        {
            fieldKey = $"{prefix}_muc_dich";
            matchedBy = "FUZZY_TEXT";
            confidence = 0.82;
            return true;
        }

        if (combined.Contains("nguoi dat"))
        {
            fieldKey = $"{prefix}_nguoi_dat";
            matchedBy = "FUZZY_TEXT";
            confidence = 0.82;
            return true;
        }

        if (combined.Contains("nhom"))
        {
            fieldKey = $"{prefix}_nhom";
            matchedBy = "FUZZY_TEXT";
            confidence = 0.80;
            return true;
        }

        if (prefix == "h2" && ContainsKeyword(combined, "md"))
        {
            fieldKey = "h2_md";
            matchedBy = "FUZZY_TEXT";
            confidence = 0.82;
            return true;
        }

        if (combined.Contains("phan loai"))
        {
            fieldKey = $"{prefix}_phan_loai";
            matchedBy = "FUZZY_TEXT";
            confidence = 0.82;
            return true;
        }

        if (!isLeadTimeHeader && (combined.Contains("thoi gian") || combined.Contains("ngay nhap")))
        {
            fieldKey = $"{prefix}_thoi_gian_nhap";
            matchedBy = "FUZZY_TEXT";
            confidence = 0.80;
            return true;
        }

        fieldKey = string.Empty;
        matchedBy = string.Empty;
        confidence = 0;
        return false;
    }

    private static bool HasWarehouseContext(string text, string wh)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        string padded = $" {text} ";
        if (wh == "h1")
        {
            return ContainsKeyword(text, "h1")
                || ContainsKeyword(text, "htmv1")
                || padded.Contains(" kho 1 ", StringComparison.Ordinal)
                || padded.Contains(" nha may 1 ", StringComparison.Ordinal);
        }

        return ContainsKeyword(text, "h2")
            || ContainsKeyword(text, "htmv2")
            || padded.Contains(" kho 2 ", StringComparison.Ordinal)
            || padded.Contains(" nha may 2 ", StringComparison.Ordinal);
    }

    private static bool IsStockHeader(string comb, string parent, string child, string wh)
    {
        bool hasWh = HasWarehouseContext(comb, wh);
        if (!hasWh)
        {
            return false;
        }

        // Exclude "NỘI DUNG H1/H2" content columns
        if (comb.Contains("noi dung") || parent.Contains("noi dung"))
        {
            return false;
        }

        if (comb.Contains("ton") || comb.Contains("stock") || comb.Contains("qty") || comb.Contains("so luong") || comb.Contains("kho"))
        {
            return true;
        }

        // Direct child "H1" / "H2" under stock/blank parent
        return child == wh || child == (wh == "h1" ? "htmv1" : "htmv2");
    }

    private static void ApplyEx04Protection(
        string detectedSourceType,
        string fileName,
        string sheetName,
        Dictionary<int, ColumnHeaderInfo> columnHeaders,
        Dictionary<string, DetectedColumnMapping> mappingsByField,
        Dictionary<int, DetectedColumnMapping> mappingsByCol,
        List<string> warnings)
    {
        if (detectedSourceType != ImportSourceTypes.SPARE_PARTS && detectedSourceType != ImportSourceTypes.SPARE_H2)
        {
            return;
        }

        const int colAb = 28; // AB
        const int colAc = 29; // AC

        if (!columnHeaders.TryGetValue(colAb, out var abHeader) || !columnHeaders.TryGetValue(colAc, out var acHeader))
        {
            return;
        }

        bool abSaysH1 = HasWarehouseContext(abHeader.CombinedNormalized, "h1") && !HasWarehouseContext(abHeader.CombinedNormalized, "h2");
        bool acSaysH2 = HasWarehouseContext(acHeader.CombinedNormalized, "h2") && !HasWarehouseContext(acHeader.CombinedNormalized, "h1");
        bool abSaysH2 = HasWarehouseContext(abHeader.CombinedNormalized, "h2") && !HasWarehouseContext(abHeader.CombinedNormalized, "h1");
        bool acSaysH1 = HasWarehouseContext(acHeader.CombinedNormalized, "h1") && !HasWarehouseContext(acHeader.CombinedNormalized, "h2");

        string normFile = NormalizeVietnamese(fileName);
        string normSheet = NormalizeVietnamese(sheetName);
        bool looksLikeSpareH2 = normFile.Contains("spare") || normSheet.Contains("spare")
            || mappingsByField.Values.Any(m => m.MatchedBy == "KEY_TRACKING")
            || mappingsByField.ContainsKey("tb_bs")
            || mappingsByField.ContainsKey("min_qty");

        if (!looksLikeSpareH2)
        {
            return;
        }

        if (abSaysH2 && acSaysH1)
        {
            // Spare H2 đã chuẩn nhãn tiêu đề (AB = H2, AC = H1) -> ánh xạ chuẩn AB -> ton_kho_h2, AC -> ton_kho_h1
            // (không để SpareKeyMap[34]/[35] đảo ngược lại).
            AssignMapping(mappingsByField, mappingsByCol, new DetectedColumnMapping(
                "ton_kho_h2", GetFieldLabel("ton_kho_h2"), "AB", colAb, abHeader.Display, "TEXT_HEADER", 0.99));
            AssignMapping(mappingsByField, mappingsByCol, new DetectedColumnMapping(
                "ton_kho_h1", GetFieldLabel("ton_kho_h1"), "AC", colAc, acHeader.Display, "TEXT_HEADER", 0.99));
            return;
        }

        if (abSaysH1 && acSaysH2)
        {
            var abMapping = new DetectedColumnMapping(
                "ton_kho_h2",
                GetFieldLabel("ton_kho_h2"),
                "AB",
                colAb,
                abHeader.Display,
                "EX04_PROTECTION",
                0.99);

            var acMapping = new DetectedColumnMapping(
                "ton_kho_h1",
                GetFieldLabel("ton_kho_h1"),
                "AC",
                colAc,
                acHeader.Display,
                "EX04_PROTECTION",
                0.99);

            AssignMapping(mappingsByField, mappingsByCol, abMapping);
            AssignMapping(mappingsByField, mappingsByCol, acMapping);

            warnings.Add(
                "EX-04: Phát hiện nhãn cột Spare H2 bản cũ bị đảo (AB='H1' / AC='H2'). Hệ thống đã tự động bảo vệ và ánh xạ chuẩn AB -> ton_kho_h2, AC -> ton_kho_h1.");
        }
    }

    private static string DetermineSourceType(
        string normalizedReqType,
        bool hasKeyRow,
        IEnumerable<string> detectedFields,
        Dictionary<int, ColumnHeaderInfo> columnHeaders,
        string fileName,
        string sheetName)
    {
        if (!string.IsNullOrEmpty(normalizedReqType))
        {
            return normalizedReqType;
        }

        var fields = new HashSet<string>(detectedFields, StringComparer.OrdinalIgnoreCase);
        bool hasWorkshop = fields.Any(f => f.StartsWith("tb_", StringComparison.OrdinalIgnoreCase) || f.StartsWith("tt_", StringComparison.OrdinalIgnoreCase));
        bool hasH1Content = fields.Any(f => f.StartsWith("h1_", StringComparison.OrdinalIgnoreCase));
        bool hasH2Content = fields.Any(f => f.StartsWith("h2_", StringComparison.OrdinalIgnoreCase));
        bool hasBothStock = fields.Contains("ton_kho_h1") && fields.Contains("ton_kho_h2");

        string combinedMeta = NormalizeVietnamese($"{fileName} {sheetName}");
        bool hasTheKhoHeader = columnHeaders.Values.Any(h => h.CombinedNormalized.Contains("noi dung h1") || h.CombinedNormalized.Contains("noi dung h2"));

        if (hasKeyRow || hasWorkshop)
        {
            return ImportSourceTypes.SPARE_PARTS;
        }

        if ((hasH1Content && hasH2Content) || hasTheKhoHeader || combinedMeta.Contains("the kho") || combinedMeta.Contains("thekho") || combinedMeta.Contains("ton kho thang"))
        {
            if (hasH1Content && !hasH2Content && !fields.Contains("ton_kho_h2"))
            {
                return ImportSourceTypes.THE_KHO_H1;
            }

            if (hasH2Content && !hasH1Content && !fields.Contains("ton_kho_h1"))
            {
                return ImportSourceTypes.THE_KHO_H2;
            }

            return ImportSourceTypes.THE_KHO_TONG;
        }

        if (hasH1Content && !hasH2Content && !fields.Contains("ton_kho_h2"))
        {
            return ImportSourceTypes.THE_KHO_H1;
        }

        if (hasH2Content && !hasH1Content && !fields.Contains("ton_kho_h1"))
        {
            return ImportSourceTypes.THE_KHO_H2;
        }

        if (fields.Contains("min_qty") || fields.Contains("max_qty") || combinedMeta.Contains("spare"))
        {
            return ImportSourceTypes.SPARE_PARTS;
        }

        if (hasBothStock)
        {
            return ImportSourceTypes.THE_KHO_TONG;
        }

        return ImportSourceTypes.SPARE_PARTS;
    }

    private static bool IsSummaryOrSumRow(
        Dictionary<int, RawCellData> rowCells,
        Dictionary<string, DetectedColumnMapping> mappingsByField,
        bool isLeadingRow)
    {
        string? rawCode = GetCellTextByField(rowCells, mappingsByField, "ma_vat_tu");
        string? rawName = GetCellTextByField(rowCells, mappingsByField, "ten_vat_tu");
        string? rawStt = GetCellTextByField(rowCells, mappingsByField, "stt");

        string normCode = NormalizeVietnamese(rawCode);
        string normName = NormalizeVietnamese(rawName);
        string normStt = NormalizeVietnamese(rawStt);

        if (IsTotalLabel(normCode) || IsTotalLabel(normName) || IsTotalLabel(normStt))
        {
            return true;
        }

        bool hasCodeOrNameMapping = mappingsByField.ContainsKey("ma_vat_tu") || mappingsByField.ContainsKey("ten_vat_tu");
        bool codeBlank = string.IsNullOrWhiteSpace(rawCode);
        bool nameBlank = string.IsNullOrWhiteSpace(rawName);
        if (codeBlank && nameBlank)
        {
            bool hasSumFormula = rowCells.Values.Any(c =>
                c.HasFormula && c.FormulaText is not null &&
                (c.FormulaText.Contains("SUM", StringComparison.OrdinalIgnoreCase)
                 || c.FormulaText.Contains("SUBTOTAL", StringComparison.OrdinalIgnoreCase)));

            if (hasSumFormula && (hasCodeOrNameMapping || rowCells.Values.All(c => c.HasFormula || c.IsNumeric || string.IsNullOrWhiteSpace(c.Text))))
            {
                return true;
            }

            if (isLeadingRow && hasCodeOrNameMapping)
            {
                // THEKHO Row 4 style: blank code & name, large numeric stock/qty totals
                decimal? h1 = GetDecimalByField(rowCells, mappingsByField, "ton_kho_h1");
                decimal? h2 = GetDecimalByField(rowCells, mappingsByField, "ton_kho_h2");
                int numericCount = rowCells.Values.Count(c => c.IsNumeric);
                if (h1.HasValue || h2.HasValue || numericCount >= 1)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsTotalLabel(string norm)
    {
        if (string.IsNullOrEmpty(norm))
        {
            return false;
        }

        return norm is "tong" or "tong cong" or "total" or "grand total" or "sum" or "subtotal" or "cong";
    }

    private static Dictionary<string, string?> BuildSampleRowDict(
        int rowIndex,
        Dictionary<int, RawCellData> rowCells,
        Dictionary<string, DetectedColumnMapping> mappingsByField)
    {
        var dict = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["_row"] = rowIndex.ToString(CultureInfo.InvariantCulture)
        };

        foreach (var (fieldKey, mapping) in mappingsByField.OrderBy(kv => kv.Value.ColIndex))
        {
            rowCells.TryGetValue(mapping.ColIndex, out RawCellData? cell);
            if (fieldKey is "h1_thoi_gian_nhap" or "h2_thoi_gian_nhap")
            {
                DateTimeOffset? dt = ParseExcelDate(cell);
                dict[fieldKey] = dt?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? cell?.Text?.Trim();
            }
            else
            {
                dict[fieldKey] = cell?.Text?.Trim();
            }
        }

        return dict;
    }

    private static ParsedExcelRow BuildParsedExcelRow(
        int rowIndex,
        Dictionary<int, RawCellData> rowCells,
        Dictionary<string, DetectedColumnMapping> mappingsByField,
        Dictionary<int, ColumnHeaderInfo> columnHeaders,
        List<string> warnings)
    {
        string? rawCode = GetCellTextByField(rowCells, mappingsByField, "ma_vat_tu");
        string? normalizedCode = rawCode is null ? null : ExcelImportPipelineEngine.NormalizeCode(rawCode);
        if (string.IsNullOrEmpty(normalizedCode))
        {
            normalizedCode = null;
        }

        int? stt = GetIntByField(rowCells, mappingsByField, "stt");
        string? tenVatTu = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "ten_vat_tu"));
        string? dacDiem = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "dac_diem_ky_thuat"));
        string? nhaSanXuat = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "nha_san_xuat"));
        string? donVi = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "don_vi"));
        string? tongThietBi = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "tong_thiet_bi_su_dung"));

        decimal? minQty = GetDecimalByField(rowCells, mappingsByField, "min_qty");
        decimal? maxQty = GetDecimalByField(rowCells, mappingsByField, "max_qty");
        decimal? tonKhoH1 = GetDecimalByField(rowCells, mappingsByField, "ton_kho_h1");
        decimal? tonKhoH2 = GetDecimalByField(rowCells, mappingsByField, "ton_kho_h2");

        string? h1ViTri = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "h1_vi_tri"));
        string? h1MucDich = CleanPurposeText(GetCellTextByField(rowCells, mappingsByField, "h1_muc_dich"));
        string? h1NguoiDat = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "h1_nguoi_dat"));
        string? h1Nhom = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "h1_nhom"));
        string? h1PhanLoai = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "h1_phan_loai"));
        DateTimeOffset? h1ThoiGian = GetDateByField(rowCells, mappingsByField, "h1_thoi_gian_nhap");

        string? h2ViTri = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "h2_vi_tri"));
        string? h2MucDich = CleanPurposeText(GetCellTextByField(rowCells, mappingsByField, "h2_muc_dich"));
        string? h2NguoiDat = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "h2_nguoi_dat"));
        string? h2Nhom = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "h2_nhom"));
        string? h2Md = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "h2_md"));
        string? h2PhanLoai = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "h2_phan_loai"));
        DateTimeOffset? h2ThoiGian = GetDateByField(rowCells, mappingsByField, "h2_thoi_gian_nhap");

        decimal? suDung2025 = GetDecimalByField(rowCells, mappingsByField, "su_dung_2025");
        decimal? suDung2026 = GetDecimalByField(rowCells, mappingsByField, "su_dung_2026");
        int? rawPriority = GetIntByField(rowCells, mappingsByField, "muc_do_uu_tien");
        short? mucDoUuTien = rawPriority is >= 1 and <= 3 ? (short)rawPriority.Value : null;
        decimal? slThucTeTong = GetDecimalByField(rowCells, mappingsByField, "sl_thuc_te_tong");
        string? xuongSuDung = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "xuong_su_dung"));
        string? spareMucDich = CleanPurposeText(GetCellTextByField(rowCells, mappingsByField, "spare_muc_dich"));
        string? spareNguoiDat = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "spare_nguoi_dat"));
        string? spareXuongYeuCau = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "spare_xuong_yeu_cau"));
        string? ghiChu = CleanNullableText(GetCellTextByField(rowCells, mappingsByField, "ghi_chu"));

        var rawPayload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["source_row_number"] = rowIndex
        };

        foreach (var (fieldKey, mapping) in mappingsByField)
        {
            if (rowCells.TryGetValue(mapping.ColIndex, out var c) && !string.IsNullOrWhiteSpace(c.Text))
            {
                rawPayload[fieldKey] = c.Text.Trim();
            }
        }

        // Preserve any unmapped non-empty columns in RawPayload
        var mappedColIndices = new HashSet<int>(mappingsByField.Values.Select(m => m.ColIndex));
        foreach (var (colIdx, cell) in rowCells.OrderBy(kv => kv.Key))
        {
            if (mappedColIndices.Contains(colIdx) || string.IsNullOrWhiteSpace(cell.Text))
            {
                continue;
            }

            string key = columnHeaders.TryGetValue(colIdx, out var ch) && !string.IsNullOrWhiteSpace(ch.Display)
                ? $"col_{ColumnIndexToLetters(colIdx)}_{ch.Display}"
                : $"col_{ColumnIndexToLetters(colIdx)}";
            rawPayload[key] = cell.Text.Trim();
        }

        // Parse 5 independent workshops safely (BS, PS, ASS, QC, ME; keep sl_thuc_te <= thiet_bi invariant)
        var workshopUsages = new Dictionary<string, (decimal Allocated, decimal Actual)>(StringComparer.OrdinalIgnoreCase);
        foreach (string ws in WorkshopCodes)
        {
            string[] tbKeys = [$"tb_{ws.ToLowerInvariant()}"];
            string[] ttKeys = [$"tt_{ws.ToLowerInvariant()}"];

            bool hasAnyCol = tbKeys.Any(mappingsByField.ContainsKey) || ttKeys.Any(mappingsByField.ContainsKey);
            if (!hasAnyCol)
            {
                continue;
            }

            bool hasAnyValue = false;
            bool tbIsNonNumericText = false;
            decimal allocated = 0m;
            foreach (string tbKey in tbKeys)
            {
                string? rawTb = GetCellTextByField(rowCells, mappingsByField, tbKey);
                if (string.IsNullOrWhiteSpace(rawTb)) continue;
                hasAnyValue = true;
                if (TryParseDecimal(rawTb, out decimal parsedTb))
                {
                    if (parsedTb > 0m) allocated += parsedTb;
                }
                else
                {
                    tbIsNonNumericText = true;
                    rawPayload[$"raw_{tbKey}_text"] = rawTb.Trim();
                }
            }

            decimal actual = 0m;
            foreach (string ttKey in ttKeys)
            {
                string? rawTt = GetCellTextByField(rowCells, mappingsByField, ttKey);
                if (string.IsNullOrWhiteSpace(rawTt)) continue;
                hasAnyValue = true;
                if (TryParseDecimal(rawTt, out decimal parsedTt))
                {
                    if (parsedTt > 0m) actual += parsedTt;
                }
                else
                {
                    rawPayload[$"raw_{ttKey}_text"] = rawTt.Trim();
                }
            }

            if (!hasAnyValue)
            {
                continue;
            }

            if (actual > allocated)
            {
                if (tbIsNonNumericText)
                {
                    allocated = actual;
                }
                else
                {
                    actual = allocated;
                }
            }

            workshopUsages[ws] = (allocated, actual);
        }

        return new ParsedExcelRow(
            SourceRowNumber: rowIndex,
            RawMaVatTu: rawCode,
            NormalizedMaVatTu: normalizedCode,
            Stt: stt,
            TenVatTu: tenVatTu,
            DacDiemKyThuat: dacDiem,
            NhaSanXuat: nhaSanXuat,
            DonVi: donVi,
            TongThietBiSuDung: tongThietBi,
            MinQty: minQty,
            MaxQty: maxQty,
            TonKhoH1: tonKhoH1,
            TonKhoH2: tonKhoH2,
            H1ViTri: h1ViTri,
            H1MucDich: h1MucDich,
            H1NguoiDat: h1NguoiDat,
            H1Nhom: h1Nhom,
            H1PhanLoai: h1PhanLoai,
            H1ThoiGianNhap: h1ThoiGian,
            H2ViTri: h2ViTri,
            H2MucDich: h2MucDich,
            H2NguoiDat: h2NguoiDat,
            H2Nhom: h2Nhom,
            H2Md: h2Md,
            H2PhanLoai: h2PhanLoai,
            H2ThoiGianNhap: h2ThoiGian,
            WorkshopUsages: workshopUsages,
            RawPayload: rawPayload,
            SuDung2025: suDung2025,
            SuDung2026: suDung2026,
            MucDoUuTien: mucDoUuTien,
            SlThucTeTong: slThucTeTong,
            XuongSuDung: xuongSuDung,
            SpareMucDich: spareMucDich,
            SpareNguoiDat: spareNguoiDat,
            SpareXuongYeuCau: spareXuongYeuCau,
            GhiChu: ghiChu);
    }

    private static string? GetCellTextByField(
        Dictionary<int, RawCellData> rowCells,
        Dictionary<string, DetectedColumnMapping> mappingsByField,
        string fieldKey)
    {
        if (!mappingsByField.TryGetValue(fieldKey, out var map))
        {
            return null;
        }

        return rowCells.TryGetValue(map.ColIndex, out var cell) ? cell.Text : null;
    }

    private static int? GetIntByField(
        Dictionary<int, RawCellData> rowCells,
        Dictionary<string, DetectedColumnMapping> mappingsByField,
        string fieldKey)
    {
        string? raw = GetCellTextByField(rowCells, mappingsByField, fieldKey);
        return TryParseInt(raw, out int value) ? value : null;
    }

    private static decimal? GetDecimalByField(
        Dictionary<int, RawCellData> rowCells,
        Dictionary<string, DetectedColumnMapping> mappingsByField,
        string fieldKey)
    {
        string? raw = GetCellTextByField(rowCells, mappingsByField, fieldKey);
        return TryParseDecimal(raw, out decimal value) ? value : null;
    }

    private static DateTimeOffset? GetDateByField(
        Dictionary<int, RawCellData> rowCells,
        Dictionary<string, DetectedColumnMapping> mappingsByField,
        string fieldKey)
    {
        if (!mappingsByField.TryGetValue(fieldKey, out var map))
        {
            return null;
        }

        return rowCells.TryGetValue(map.ColIndex, out var cell) ? ParseExcelDate(cell) : null;
    }

    public static DateTimeOffset? ParseExcelDate(string? rawText, bool isNumeric = false)
    {
        if (string.IsNullOrWhiteSpace(rawText))
        {
            return null;
        }

        string trimmed = rawText.Trim();

        // Excel Serial Date (e.g. 45721 -> 2025-03-05 UTC)
        if ((isNumeric || SerialNumberRegex().IsMatch(trimmed))
            && double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double serial)
            && serial >= 1d
            && serial <= 2958465d)
        {
            DateTime utc = ExcelEpochUtc.AddDays(serial);
            return new DateTimeOffset(utc, TimeSpan.Zero);
        }

        string[] exactFormats =
        [
            "yyyy-MM-dd",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-ddTHH:mm:ss",
            "yyyy-MM-ddTHH:mm:ssZ",
            "dd/MM/yyyy",
            "d/M/yyyy",
            "dd/M/yyyy",
            "d/MM/yyyy",
            "dd-MM-yyyy",
            "d-M-yyyy",
            "dd/MM/yyyy HH:mm",
            "dd/MM/yyyy HH:mm:ss",
            "MM/dd/yyyy"
        ];

        if (DateTimeOffset.TryParseExact(
            trimmed,
            exactFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out DateTimeOffset exactDt))
        {
            return exactDt;
        }

        if (DateTimeOffset.TryParse(
            trimmed,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out DateTimeOffset parsed))
        {
            return parsed;
        }

        return null;
    }

    private static DateTimeOffset? ParseExcelDate(RawCellData? cell)
        => cell is null ? null : ParseExcelDate(cell.Text, cell.IsNumeric);

    private static bool TryParseInt(string? raw, out int value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        string trimmed = raw.Trim();
        if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        if (double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double d)
            && Math.Abs(d - Math.Round(d)) < 1e-6
            && d >= int.MinValue
            && d <= int.MaxValue)
        {
            value = (int)Math.Round(d);
            return true;
        }

        return false;
    }

    private static bool TryParseDecimal(string? raw, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        string cleaned = raw.Replace('\u00A0', ' ').Trim();
        if (decimal.TryParse(cleaned, NumberStyles.Number | NumberStyles.Float, CultureInfo.InvariantCulture, out decimal direct))
        {
            value = decimal.Round(direct, 4, MidpointRounding.AwayFromZero);
            return true;
        }

        // Vietnamese decimal format like "12,5" (single comma, no dot, not 3-digit thousand group)
        if (cleaned.Contains(',') && !cleaned.Contains('.'))
        {
            string[] parts = cleaned.Split(',');
            if (parts.Length == 2 && parts[1].Length != 3)
            {
                string swapped = cleaned.Replace(',', '.');
                if (decimal.TryParse(swapped, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal viDec))
                {
                    value = decimal.Round(viDec, 4, MidpointRounding.AwayFromZero);
                    return true;
                }
            }
        }

        return false;
    }

    private static void AssignMapping(
        Dictionary<string, DetectedColumnMapping> byField,
        Dictionary<int, DetectedColumnMapping> byCol,
        DetectedColumnMapping mapping)
    {
        if (byField.TryGetValue(mapping.FieldKey, out var prevForField))
        {
            byCol.Remove(prevForField.ColIndex);
        }

        if (byCol.TryGetValue(mapping.ColIndex, out var prevForCol))
        {
            byField.Remove(prevForCol.FieldKey);
        }

        byField[mapping.FieldKey] = mapping;
        byCol[mapping.ColIndex] = mapping;
    }

    private static string GetFieldLabel(string fieldKey)
        => FieldLabels.TryGetValue(fieldKey, out string? label) ? label : fieldKey;

    private static string NormalizeRequestedSourceType(string? requested)
    {
        if (string.IsNullOrWhiteSpace(requested))
        {
            return string.Empty;
        }

        string trimmed = requested.Trim().ToUpperInvariant();
        return ImportSourceTypes.All.Contains(trimmed) ? trimmed : string.Empty;
    }

    private static bool TryExtractWorkshopCode(string text, out string ws)
    {
        ws = string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        if (ContainsKeyword(text, "bs") || text.Contains("body shop"))
        {
            ws = "bs";
            return true;
        }

        if (ContainsKeyword(text, "ps") || text.Contains("paint shop"))
        {
            ws = "ps";
            return true;
        }

        if (text.Contains("ass qc") || text.Contains("ass+qc") || text.Contains("ass/qc") || text.Contains("ass&qc")
            || ContainsKeyword(text, "ass") || ContainsKeyword(text, "assy") || text.Contains("assembly"))
        {
            ws = "ass";
            return true;
        }

        if (ContainsKeyword(text, "qc") || text.Contains("quality"))
        {
            ws = "qc";
            return true;
        }

        if (ContainsKeyword(text, "me") || text.Contains("maintenance"))
        {
            ws = "me";
            return true;
        }

        if (ContainsKeyword(text, "es") || text.Contains("energy"))
        {
            ws = "es";
            return true;
        }

        return false;
    }

    private static bool MatchesAnyExact(string combined, string child, string[] candidates)
    {
        foreach (string c in candidates)
        {
            if (string.Equals(combined, c, StringComparison.Ordinal)
                || string.Equals(child, c, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsKeyword(string normalizedText, string keyword)
    {
        if (string.IsNullOrEmpty(normalizedText) || string.IsNullOrEmpty(keyword))
        {
            return false;
        }

        if (keyword.Contains(' '))
        {
            return normalizedText.Contains(keyword, StringComparison.Ordinal);
        }

        string padded = $" {normalizedText} ";
        return padded.Contains($" {keyword} ", StringComparison.Ordinal);
    }

    internal static string NormalizeVietnamese(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        string replaced = input
            .Replace('\u00A0', ' ')
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Replace('\t', ' ')
            .Replace('Đ', 'D')
            .Replace('đ', 'd');

        string decomposed = replaced.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        bool prevSpace = true;

        foreach (char ch in decomposed)
        {
            UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            char lower = char.ToLowerInvariant(ch);
            if (char.IsLetterOrDigit(lower) || lower == '#')
            {
                sb.Append(lower);
                prevSpace = false;
            }
            else if (!prevSpace)
            {
                sb.Append(' ');
                prevSpace = true;
            }
        }

        return sb.ToString().Trim();
    }

    private static string CleanDisplayText(string input)
    {
        string replaced = input
            .Replace('\u00A0', ' ')
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Replace('\t', ' ');
        return MultiSpaceRegex().Replace(replaced, " ").Trim();
    }

    private static string? CleanNullableText(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        string cleaned = input.Replace('\u00A0', ' ').Trim();
        return cleaned.Length == 0 ? null : cleaned;
    }

    private static string? CleanPurposeText(string? input)
    {
        string? cleaned = CleanNullableText(input);
        if (cleaned is null) return null;
        return string.Equals(cleaned, "bla", StringComparison.OrdinalIgnoreCase) ? null : cleaned;
    }

    private static int ParseRowIndexAttribute(OpenXmlReader reader, int fallback)
    {
        string? rAttr = GetAttributeValue(reader, "r");
        return int.TryParse(rAttr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int r) && r > 0
            ? r
            : fallback;
    }

    private static string? GetAttributeValue(OpenXmlReader reader, string localName)
    {
        foreach (OpenXmlAttribute attr in reader.Attributes)
        {
            if (string.Equals(attr.LocalName, localName, StringComparison.Ordinal))
            {
                return attr.Value;
            }
        }

        return null;
    }

    private static bool TryParseMergeRange(string? reference, out MergeRange range)
    {
        range = default;
        if (string.IsNullOrWhiteSpace(reference))
        {
            return false;
        }

        int colon = reference.IndexOf(':');
        if (colon <= 0 || colon >= reference.Length - 1)
        {
            return false;
        }

        if (!TryParseCellRef(reference[..colon], out int startRow, out int startCol)
            || !TryParseCellRef(reference[(colon + 1)..], out int endRow, out int endCol))
        {
            return false;
        }

        range = new MergeRange(
            Math.Min(startRow, endRow),
            Math.Max(startRow, endRow),
            Math.Min(startCol, endCol),
            Math.Max(startCol, endCol));
        return true;
    }

    private static bool TryParseCellRef(string cellRef, out int row, out int col)
    {
        row = 0;
        col = 0;
        if (string.IsNullOrWhiteSpace(cellRef))
        {
            return false;
        }

        int i = 0;
        while (i < cellRef.Length && char.IsLetter(cellRef[i]))
        {
            col = col * 26 + (char.ToUpperInvariant(cellRef[i]) - 'A' + 1);
            i++;
        }

        if (col <= 0 || i >= cellRef.Length)
        {
            return false;
        }

        return int.TryParse(cellRef[i..], NumberStyles.Integer, CultureInfo.InvariantCulture, out row) && row > 0;
    }

    private static bool TryParseColumnIndexFromCellRef(string? cellRef, out int colIndex)
    {
        colIndex = 0;
        if (string.IsNullOrWhiteSpace(cellRef))
        {
            return false;
        }

        int i = 0;
        while (i < cellRef.Length && char.IsLetter(cellRef[i]))
        {
            colIndex = colIndex * 26 + (char.ToUpperInvariant(cellRef[i]) - 'A' + 1);
            i++;
        }

        return colIndex > 0;
    }

    private static bool TryParseColumnOverride(string rawCol, out int colIndex, out string colLetters)
    {
        colIndex = 0;
        colLetters = string.Empty;
        string trimmed = rawCol.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(trimmed))
        {
            return false;
        }

        if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int numericIdx) && numericIdx > 0)
        {
            colIndex = numericIdx;
            colLetters = ColumnIndexToLetters(numericIdx);
            return true;
        }

        foreach (char ch in trimmed)
        {
            if (ch is < 'A' or > 'Z')
            {
                return false;
            }

            colIndex = colIndex * 26 + (ch - 'A' + 1);
        }

        if (colIndex <= 0)
        {
            return false;
        }

        colLetters = trimmed;
        return true;
    }

    public static string ColumnIndexToLetters(int colIndex)
    {
        if (colIndex <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(colIndex));
        }

        var chars = new Stack<char>();
        int n = colIndex;
        while (n > 0)
        {
            int rem = (n - 1) % 26;
            chars.Push((char)('A' + rem));
            n = (n - 1) / 26;
        }

        return new string(chars.ToArray());
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiSpaceRegex();

    [GeneratedRegex(@"^\d+(\.\d+)?$")]
    private static partial Regex SerialNumberRegex();

    /// <summary>
    /// Wraps a caller-owned stream so disposing SpreadsheetDocument does not close the caller's stream.
    /// </summary>
    private sealed class NonDisposingStreamWrapper(Stream inner) : Stream
    {
        public override bool CanRead => inner.CanRead;
        public override bool CanSeek => inner.CanSeek;
        public override bool CanWrite => inner.CanWrite;
        public override long Length => inner.Length;
        public override long Position { get => inner.Position; set => inner.Position = value; }
        public override void Flush() => inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);
        public override void SetLength(long value) => inner.SetLength(value);
        public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);
        protected override void Dispose(bool disposing)
        {
            // Intentionally do not dispose inner stream owned by caller.
        }
    }
}
