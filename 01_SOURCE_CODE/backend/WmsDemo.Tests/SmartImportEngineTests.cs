using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;

namespace WmsDemo.Tests;

public sealed class SmartImportEngineTests
{
    private sealed record CellSpec(int ColIndex, object Value, bool UseInlineString = false, string? Formula = null);

    private static MemoryStream BuildWorkbook(
        string sheetName,
        IReadOnlyDictionary<int, IReadOnlyList<CellSpec>> rows,
        IReadOnlyList<string>? mergeRefs = null)
    {
        var ms = new MemoryStream();
        using (SpreadsheetDocument doc = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook, true))
        {
            WorkbookPart wbPart = doc.AddWorkbookPart();
            wbPart.Workbook = new Workbook();

            WorksheetPart wsPart = wbPart.AddNewPart<WorksheetPart>();
            var sheetData = new SheetData();

            var sharedStrings = new List<string>();
            var sharedStringIndex = new Dictionary<string, int>(StringComparer.Ordinal);

            int GetOrAddSharedString(string s)
            {
                if (!sharedStringIndex.TryGetValue(s, out int idx))
                {
                    idx = sharedStrings.Count;
                    sharedStrings.Add(s);
                    sharedStringIndex[s] = idx;
                }

                return idx;
            }

            foreach (var (rowNum, cellSpecs) in rows.OrderBy(kv => kv.Key))
            {
                var row = new Row { RowIndex = (uint)rowNum };
                foreach (CellSpec spec in cellSpecs.OrderBy(c => c.ColIndex))
                {
                    string cellRef = $"{SmartExcelHeaderTracker.ColumnIndexToLetters(spec.ColIndex)}{rowNum}";
                    var cell = new Cell { CellReference = cellRef };

                    if (!string.IsNullOrEmpty(spec.Formula))
                    {
                        cell.CellFormula = new CellFormula(spec.Formula);
                    }

                    switch (spec.Value)
                    {
                        case int intVal:
                            cell.CellValue = new CellValue(intVal.ToString(CultureInfo.InvariantCulture));
                            break;
                        case long longVal:
                            cell.CellValue = new CellValue(longVal.ToString(CultureInfo.InvariantCulture));
                            break;
                        case decimal decVal:
                            cell.CellValue = new CellValue(decVal.ToString(CultureInfo.InvariantCulture));
                            break;
                        case double dblVal:
                            cell.CellValue = new CellValue(dblVal.ToString(CultureInfo.InvariantCulture));
                            break;
                        case string strVal when spec.UseInlineString:
                            cell.DataType = CellValues.InlineString;
                            cell.InlineString = new InlineString(new Text(strVal));
                            break;
                        case string strVal:
                            int sIdx = GetOrAddSharedString(strVal);
                            cell.DataType = CellValues.SharedString;
                            cell.CellValue = new CellValue(sIdx.ToString(CultureInfo.InvariantCulture));
                            break;
                        default:
                            int fallbackIdx = GetOrAddSharedString(spec.Value?.ToString() ?? string.Empty);
                            cell.DataType = CellValues.SharedString;
                            cell.CellValue = new CellValue(fallbackIdx.ToString(CultureInfo.InvariantCulture));
                            break;
                    }

                    row.Append(cell);
                }

                sheetData.Append(row);
            }

            var worksheet = new Worksheet(sheetData);
            if (mergeRefs is { Count: > 0 })
            {
                var mergeCells = new MergeCells { Count = (uint)mergeRefs.Count };
                foreach (string r in mergeRefs)
                {
                    mergeCells.Append(new MergeCell { Reference = r });
                }

                worksheet.Append(mergeCells);
            }

            wsPart.Worksheet = worksheet;
            wsPart.Worksheet.Save();

            if (sharedStrings.Count > 0)
            {
                SharedStringTablePart sstPart = wbPart.AddNewPart<SharedStringTablePart>();
                var sst = new SharedStringTable { Count = (uint)sharedStrings.Count, UniqueCount = (uint)sharedStrings.Count };
                foreach (string s in sharedStrings)
                {
                    sst.Append(new SharedStringItem(new Text(s)));
                }

                sstPart.SharedStringTable = sst;
                sstPart.SharedStringTable.Save();
            }

            Sheets sheets = wbPart.Workbook.AppendChild(new Sheets());
            sheets.Append(new Sheet
            {
                Id = wbPart.GetIdOfPart(wsPart),
                SheetId = 1,
                Name = sheetName
            });

            wbPart.Workbook.Save();
        }

        ms.Position = 0;
        return ms;
    }

    [Fact]
    public void SpareH2_KeyRow4_MapsKeyColumnsWithKeyTrackingAndParsesValues()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [1] = [new(1, "BẢNG QUẢN LÝ PHỤ TÙNG SPARE PARTS")],
            [4] = [
                new(1, 1), new(2, 6), new(3, 7), new(4, 8), new(5, 9),
                new(6, 10), new(7, 11), new(8, 12), new(9, 13), new(10, 14),
                new(11, 16), new(12, 17), new(13, 18), new(14, 19), new(15, 20),
                new(16, 32), new(17, 33), new(18, 34), new(19, 35), new(20, 36)
            ],
            [5] = [
                new(1, "Mã VT"), new(2, "Tên vật tư"), new(3, "Đặc điểm KT"), new(4, "Nhà SX"), new(5, "Tổng TB"),
                new(6, "BS"), new(7, "PS"), new(8, "ASS"), new(9, "QC"), new(10, "ME"),
                new(11, "BS"), new(12, "PS"), new(13, "ASS"), new(14, "QC"), new(15, "ME"),
                new(16, "Min"), new(17, "Max"), new(18, "Tồn H1"), new(19, "Tồn H2"), new(20, "ĐVT")
            ],
            [6] = [
                new(1, "VT-001"), new(2, "Cảm biến tiệm cận"), new(3, "M12 24VDC"), new(4, "Omron"), new(5, "10 máy"),
                new(6, 4), new(7, 2), new(8, 0), new(9, 1), new(10, 3),
                new(11, 3), new(12, 2), new(13, 0), new(14, 1), new(15, 2),
                new(16, 5m), new(17, 20m), new(18, 7.5m), new(19, 4.25m), new(20, "Cái")
            ]
        };

        using MemoryStream ms = BuildWorkbook("Spare_H2", rows);
        var (preview, parsedRows) = SmartExcelHeaderTracker.ParseAllRows(ms, "Spare_H2.xlsx");

        Assert.Equal(ImportSourceTypes.SPARE_PARTS, preview.DetectedSourceType);
        Assert.Contains(4, preview.HeaderRows);
        Assert.Equal(6, preview.DataStartRow);
        Assert.All(preview.DetectedColumns, c =>
        {
            Assert.Equal("KEY_TRACKING", c.MatchedBy);
            Assert.Equal(0.98, c.Confidence);
        });

        ParsedExcelRow row = Assert.Single(parsedRows);
        Assert.Equal("VT-001", row.NormalizedMaVatTu);
        Assert.Equal("Cảm biến tiệm cận", row.TenVatTu);
        Assert.Equal("M12 24VDC", row.DacDiemKyThuat);
        Assert.Equal("Omron", row.NhaSanXuat);
        Assert.Equal("Cái", row.DonVi);
        Assert.Equal(5m, row.MinQty);
        Assert.Equal(20m, row.MaxQty);
        Assert.Equal(7.5m, row.TonKhoH1);
        Assert.Equal(4.25m, row.TonKhoH2);
        Assert.Equal((4m, 3m), row.WorkshopUsages["BS"]);
        Assert.Equal((0m, 0m), row.WorkshopUsages["ASS"]);
        Assert.Equal((1m, 1m), row.WorkshopUsages["QC"]);
        Assert.Equal((3m, 2m), row.WorkshopUsages["ME"]);
    }

    [Fact]
    public void SpareH2_Ex04SwappedLabelsAB_AC_ProtectsAndMapsCorrectly()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [5] = [
                new(1, "Mã vật tư"), new(2, "Tên vật tư"), new(3, "ĐVT"),
                new(26, "Min"), new(27, "Max"), new(28, "TỒN KHO")
            ],
            [6] = [
                new(28, "H1"), // AB6 mislabeled H1 (actually H2 stock)
                new(29, "H2")  // AC6 mislabeled H2 (actually H1 stock)
            ],
            [7] = [
                new(1, "SP-EX04"), new(2, "Van điện từ"), new(3, "Bộ"),
                new(26, 2), new(27, 10), new(28, 15), new(29, 30)
            ]
        };

        using MemoryStream ms = BuildWorkbook("Spare H2", rows, ["AB5:AC5"]);
        var (preview, parsedRows) = SmartExcelHeaderTracker.ParseAllRows(ms, "Spare_H2_2026.xlsx");

        Assert.Equal(ImportSourceTypes.SPARE_PARTS, preview.DetectedSourceType);
        Assert.Contains(preview.Warnings, w => w.Contains("EX-04", StringComparison.OrdinalIgnoreCase));

        DetectedColumnMapping h2Col = Assert.Single(preview.DetectedColumns, c => c.FieldKey == "ton_kho_h2");
        DetectedColumnMapping h1Col = Assert.Single(preview.DetectedColumns, c => c.FieldKey == "ton_kho_h1");
        Assert.Equal("AB", h2Col.ExcelCol);
        Assert.Equal("AC", h1Col.ExcelCol);

        ParsedExcelRow row = Assert.Single(parsedRows);
        Assert.Equal(15m, row.TonKhoH2);
        Assert.Equal(30m, row.TonKhoH1);
    }

    [Fact]
    public void TheKho_MergedTwoRowHeaders_SkipsRow4Sum_ParsesSerialDateAndH2Md()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [2] = [
                new(1, "STT"), new(2, "Mã vật tư"), new(3, "Tên vật tư"), new(4, "ĐVT"),
                new(5, "TỒN KHO"),
                new(20, "NỘI DUNG H1"), // T..Y
                new(26, "NỘI DUNG H2")  // Z..AF
            ],
            [3] = [
                new(5, "H1"), new(6, "H2"),
                // Col 11 (K) intentionally blank
                new(20, "Vị trí"), new(21, "Mục đích"), new(22, "Người đặt"), new(23, "Nhóm"), new(24, "Phân loại"), new(25, "Thời gian nhập"),
                new(26, "Vị trí"), new(27, "Mục đích"), new(28, "Người đặt"), new(29, "Nhóm"), new(30, "MĐ"), new(31, "Phân loại"), new(32, "Thời gian nhập")
            ],
            [4] = [
                // Row 4 SUM total row (no code, no name, large stock totals)
                new(5, 99999, Formula: "SUBTOTAL(9,E5:E5000)"),
                new(6, 88888, Formula: "SUBTOTAL(9,F5:F5000)")
            ],
            [5] = [
                new(1, 1), new(2, "TK-001"), new(3, "Dầu thủy lực"), new(4, "Lít"),
                new(5, 120.5m), new(6, 45m),
                new(11, "Ghi chú ẩn cột K"),
                new(20, "A-01-02"), new(21, "Bảo trì định kỳ"), new(22, "Nguyễn Văn A"), new(23, "ME"), new(24, "A"), new(25, 45721),
                new(26, "B-02-05"), new(27, "Sửa chữa dây chuyền"), new(28, "Trần Văn B"), new(29, "BS"), new(30, "MD-99"), new(31, "B"), new(32, "15/03/2025")
            ]
        };

        using MemoryStream ms = BuildWorkbook(
            "Tồn kho tháng 11",
            rows,
            ["A2:A3", "B2:B3", "C2:C3", "D2:D3", "E2:F2", "T2:Y2", "Z2:AF2"]);

        var (preview, parsedRows) = SmartExcelHeaderTracker.ParseAllRows(ms, "THEKHO_T11.xlsx");

        Assert.Equal(ImportSourceTypes.THE_KHO_TONG, preview.DetectedSourceType);
        Assert.Equal(5, preview.DataStartRow);
        Assert.Contains(preview.Warnings, w => w.Contains("dòng 4", StringComparison.OrdinalIgnoreCase));

        ParsedExcelRow row = Assert.Single(parsedRows);
        Assert.Equal(5, row.SourceRowNumber);
        Assert.Equal("TK-001", row.NormalizedMaVatTu);
        Assert.Equal(120.5m, row.TonKhoH1);
        Assert.Equal(45m, row.TonKhoH2);
        Assert.Equal("A-01-02", row.H1ViTri);
        Assert.Equal("Bảo trì định kỳ", row.H1MucDich);
        Assert.Equal("Nguyễn Văn A", row.H1NguoiDat);
        Assert.Equal("ME", row.H1Nhom);
        Assert.Equal("A", row.H1PhanLoai);
        Assert.Equal(new DateTimeOffset(2025, 3, 5, 0, 0, 0, TimeSpan.Zero), row.H1ThoiGianNhap);

        Assert.Equal("B-02-05", row.H2ViTri);
        Assert.Equal("Sửa chữa dây chuyền", row.H2MucDich);
        Assert.Equal("Trần Văn B", row.H2NguoiDat);
        Assert.Equal("BS", row.H2Nhom);
        Assert.Equal("MD-99", row.H2Md);
        Assert.Equal("B", row.H2PhanLoai);
        Assert.Equal(new DateTimeOffset(2025, 3, 15, 0, 0, 0, TimeSpan.Zero), row.H2ThoiGianNhap);
    }

    [Fact]
    public void CustomShuffledMixedEnglishVietnameseHeaders_Matches100Percent()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [1] = [
                new(1, "Unit"),
                new(2, "Min Stock"),
                new(3, "Stock H2"),
                new(4, "Description"),
                new(5, "Item No"),
                new(6, "Stock H1"),
                new(7, "Manufacturer"),
                new(8, "Max Stock"),
                new(9, "Spec")
            ],
            [2] = [
                new(1, "PCS"),
                new(2, 10),
                new(3, 8),
                new(4, "Bạc đạn cầu 6205"),
                new(5, "BRG-6205-2RS"),
                new(6, 12),
                new(7, "SKF"),
                new(8, 30),
                new(9, "25x52x15mm")
            ]
        };

        using MemoryStream ms = BuildWorkbook("CustomExport", rows);
        var (preview, parsedRows) = SmartExcelHeaderTracker.ParseAllRows(ms, "vendor_export.xlsx");

        Assert.Equal(9, preview.DetectedColumns.Count);
        Assert.Empty(preview.UnmappedHeaders);

        ParsedExcelRow row = Assert.Single(parsedRows);
        Assert.Equal("BRG-6205-2RS", row.NormalizedMaVatTu);
        Assert.Equal("Bạc đạn cầu 6205", row.TenVatTu);
        Assert.Equal("PCS", row.DonVi);
        Assert.Equal("SKF", row.NhaSanXuat);
        Assert.Equal("25x52x15mm", row.DacDiemKyThuat);
        Assert.Equal(10m, row.MinQty);
        Assert.Equal(30m, row.MaxQty);
        Assert.Equal(12m, row.TonKhoH1);
        Assert.Equal(8m, row.TonKhoH2);
    }

    [Fact]
    public void ManualColumnOverride_TakesAbsolutePriority()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [1] = [new(1, "ColA"), new(2, "ColB"), new(3, "ColC"), new(4, "ColD")],
            [2] = [new(1, "OVR-100"), new(2, "Động cơ servo"), new(3, "Cái"), new(4, 25)]
        };

        var overrides = new Dictionary<string, string>
        {
            ["ma_vat_tu"] = "A",
            ["ten_vat_tu"] = "b",
            ["don_vi"] = "C",
            ["ton_kho_h1"] = "D"
        };

        using MemoryStream ms = BuildWorkbook("RawSheet", rows);
        var (preview, parsedRows) = SmartExcelHeaderTracker.ParseAllRows(ms, "custom.xlsx", columnOverride: overrides);

        Assert.All(preview.DetectedColumns, c =>
        {
            Assert.Equal("MANUAL_OVERRIDE", c.MatchedBy);
            Assert.Equal(1.0, c.Confidence);
        });

        ParsedExcelRow row = Assert.Single(parsedRows);
        Assert.Equal("OVR-100", row.NormalizedMaVatTu);
        Assert.Equal("Động cơ servo", row.TenVatTu);
        Assert.Equal("Cái", row.DonVi);
        Assert.Equal(25m, row.TonKhoH1);
    }

    [Fact]
    public void NonNumericWorkshopText_FallsBackSafelyWithoutErrorAndKeepsInvariant()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [2] = [
                new(1, "Mã vật tư"), new(2, "Tên vật tư"), new(3, "ĐVT"),
                new(4, "Thiết bị sử dụng"), new(6, "Actual quantity used")
            ],
            [3] = [
                new(4, "BS"), new(5, "PS"),
                new(6, "BS"), new(7, "PS")
            ],
            [4] = [
                new(1, "WS-01"), new(2, "Súng hàn"), new(3, "Bộ"),
                new(4, "Robot Line 1"), new(5, 2),
                new(6, 5), new(7, 9) // PS actual 9 > allocated 2 -> clamped safely
            ]
        };

        using MemoryStream ms = BuildWorkbook("Spare", rows, ["A2:A3", "B2:B3", "C2:C3", "D2:E2", "F2:G2"]);
        var (_, parsedRows) = SmartExcelHeaderTracker.ParseAllRows(ms, "legacy_spare.xlsx");

        ParsedExcelRow row = Assert.Single(parsedRows);
        Assert.True(row.WorkshopUsages["BS"].Actual <= row.WorkshopUsages["BS"].Allocated);
        Assert.True(row.WorkshopUsages["PS"].Actual <= row.WorkshopUsages["PS"].Allocated);
        Assert.Equal((2m, 2m), row.WorkshopUsages["PS"]);
        Assert.Equal("Robot Line 1", row.RawPayload["raw_tb_bs_text"]);
    }

    [Fact]
    public void NormalizeCode_TrimsNbspAndSpaces_PreservesLeadingZerosAndPunctuation()
    {
        Assert.Equal("00123.A-B_C/9", ExcelImportPipelineEngine.NormalizeCode(" \u00A0\t 00123.A-B_C/9 \r\n "));
        Assert.Equal("VT 001", ExcelImportPipelineEngine.NormalizeCode("  VT   \u00A0  001  "));
        Assert.NotEqual(
            ExcelImportPipelineEngine.NormalizeCode("00123"),
            ExcelImportPipelineEngine.NormalizeCode("123"));
    }

    [Theory]
    [InlineData(null, PendingCodeIssueTypes.EMPTY_CODE)]
    [InlineData("", PendingCodeIssueTypes.EMPTY_CODE)]
    [InlineData("   \u00A0\t  ", PendingCodeIssueTypes.EMPTY_CODE)]
    [InlineData("Mã mới T11", PendingCodeIssueTypes.PLACEHOLDER_CODE)]
    [InlineData("CHƯA CÓ MÃ", PendingCodeIssueTypes.PLACEHOLDER_CODE)]
    [InlineData("New Code 2026", PendingCodeIssueTypes.PLACEHOLDER_CODE)]
    [InlineData("TBD", PendingCodeIssueTypes.PLACEHOLDER_CODE)]
    [InlineData("TEMP-001", PendingCodeIssueTypes.PLACEHOLDER_CODE)]
    [InlineData("VT-001 hay VT-002", PendingCodeIssueTypes.AMBIGUOUS_CODE)]
    [InlineData("VT-001 hoặc VT-002", PendingCodeIssueTypes.AMBIGUOUS_CODE)]
    [InlineData("VT-001 hoac VT-002", PendingCodeIssueTypes.AMBIGUOUS_CODE)]
    [InlineData("VT-001 or VT-002", PendingCodeIssueTypes.AMBIGUOUS_CODE)]
    [InlineData("VT-001\nVT-002", PendingCodeIssueTypes.AMBIGUOUS_CODE)]
    [InlineData("VT-001.A/2026", null)]
    [InlineData("00123-TEMPLATE", null)]
    public void DetectPendingCodeIssue_ClassifiesAllEdgeCasesAccurately(string? rawCode, string? expectedIssue)
    {
        Assert.Equal(expectedIssue, ExcelImportPipelineEngine.DetectPendingCodeIssue(rawCode));
    }

    [Fact]
    public void Classify_DuplicateInFile_PushesEntireGroupToDuplicateQueue()
    {
        var parsed = new List<ParsedExcelRow>
        {
            MakeRow(2, "DUP-01", "Vòng bi A", "Cái", "SKF", 5, 2),
            MakeRow(3, " DUP-01 ", "Vòng bi A", "Cái", "SKF", 3, 1),
            MakeRow(4, "dup-01", "Vòng bi A (bản 3)", "Cái", "SKF", 1, 0),
            MakeRow(5, "CLEAN-01", "Dây curoa", "Sợi", "Gates", 10, 4)
        };

        ImportClassificationResult result = ExcelImportPipelineEngine.Classify(
            parsed,
            new Dictionary<string, ExistingMaterialSnapshot>());

        Assert.Single(result.CleanNewRows);
        Assert.Equal("CLEAN-01", result.CleanNewRows[0].NormalizedMaVatTu);

        Assert.Equal(3, result.DuplicateRows.Count);
        Assert.All(result.DuplicateRows, d => Assert.Equal(DuplicateConflictTypes.DUPLICATE_IN_FILE, d.ConflictType));
        Assert.Equal([2, 3, 4], result.DuplicateRows.Select(d => d.Row.SourceRowNumber).ToArray());
    }

    [Fact]
    public void Classify_ExistingMaterial_SeparatesAutoUpdateVsConflictWithDb()
    {
        var existing = new Dictionary<string, ExistingMaterialSnapshot>
        {
            ["MAT-01"] = new("MAT-01", "Cảm biến quang", "Cái", "Omron"),
            ["MAT-02"] = new("MAT-02", "Van khí nén", "Bộ", "SMC"),
            ["MAT-03"] = new("MAT-03", "Ống hơi PU8", "Mét", "Festo")
        };

        var parsed = new List<ParsedExcelRow>
        {
            // Exact match (case/space normalized) -> AUTO_UPDATE
            MakeRow(2, "MAT-01", "  cảm biến   quang ", "cái", "omron", 12, 5),
            // Stock-only update (NhaSanXuat null in THEKHO, Name & Unit match) -> AUTO_UPDATE
            MakeRow(3, "MAT-03", "Ống hơi PU8", "Mét", null, 50, 20),
            // Different Name -> CONFLICT_WITH_DB
            MakeRow(4, "MAT-02", "Van thủy lực cao áp", "Bộ", "SMC", 2, 1)
        };

        ImportClassificationResult result = ExcelImportPipelineEngine.Classify(parsed, existing);

        Assert.Empty(result.CleanNewRows);
        Assert.Equal(2, result.AutoUpdateRows.Count);
        Assert.Contains(result.AutoUpdateRows, r => r.NormalizedMaVatTu == "MAT-01");
        Assert.Contains(result.AutoUpdateRows, r => r.NormalizedMaVatTu == "MAT-03");

        ClassifiedDuplicateRow conflict = Assert.Single(result.DuplicateRows);
        Assert.Equal(DuplicateConflictTypes.CONFLICT_WITH_DB, conflict.ConflictType);
        Assert.Equal("MAT-02", conflict.ExistingMaVatTu);
    }

    [Fact]
    public void Classify_NegativeStock_ClampsToZeroAndEmitsWarning()
    {
        var parsed = new List<ParsedExcelRow>
        {
            MakeRow(10, "NEG-01", "Bulong M8", "Con", "Local", -5m, -2.5m)
        };

        ImportClassificationResult result = ExcelImportPipelineEngine.Classify(
            parsed,
            new Dictionary<string, ExistingMaterialSnapshot>());

        ParsedExcelRow clean = Assert.Single(result.CleanNewRows);
        Assert.Equal(0m, clean.TonKhoH1);
        Assert.Equal(0m, clean.TonKhoH2);
        Assert.Equal(-5m, clean.RawPayload["raw_negative_ton_kho_h1"]);
        Assert.Equal(-2.5m, clean.RawPayload["raw_negative_ton_kho_h2"]);
        Assert.Equal(2, result.Warnings.Count);
    }

    [Fact]
    public void Classify_EndToEndMixedWorkbook_Conserves100PercentOfNonBlankRows()
    {
        var existing = new Dictionary<string, ExistingMaterialSnapshot>
        {
            ["EX-SAME"] = new("EX-SAME", "Relay trung gian", "Cái", "Omron"),
            ["EX-DIFF"] = new("EX-DIFF", "Contactor 32A", "Cái", "Schneider")
        };

        var parsed = new List<ParsedExcelRow>
        {
            MakeRow(2, "NEW-001", "Công tắc hành trình", "Cái", "Omron", 4, 2),
            MakeRow(3, "EX-SAME", "Relay trung gian", "Cái", "Omron", 8, 3),
            MakeRow(4, "EX-DIFF", "Contactor 32A", "Bộ", "Schneider", 1, 1), // Unit differs -> CONFLICT_WITH_DB
            MakeRow(5, "DUP-99", "Lọc dầu", "Cái", "Bosch", 3, 1),
            MakeRow(6, "DUP-99", "Lọc dầu", "Cái", "Bosch", 2, 0),
            MakeRow(7, "Mã mới T11", "Vật tư mới chờ mã", "Cái", null, 5, 0),
            MakeRow(8, "", "Vật tư trống mã", "Hộp", null, 2, 0),
            MakeRow(9, "A-01 hay A-02", "Vật tư phân vân mã", "Cái", null, 1, 0),
            MakeRow(10, null, null, null, null, null, null) // completely blank -> ignored
        };

        ImportClassificationResult result = ExcelImportPipelineEngine.Classify(parsed, existing);

        Assert.Single(result.CleanNewRows);
        Assert.Single(result.AutoUpdateRows);
        Assert.Equal(3, result.DuplicateRows.Count); // 1 CONFLICT_WITH_DB + 2 DUPLICATE_IN_FILE
        Assert.Equal(3, result.PendingCodeRows.Count); // PLACEHOLDER + EMPTY + AMBIGUOUS

        int totalClassified = result.CleanNewRows.Count
            + result.AutoUpdateRows.Count
            + result.DuplicateRows.Count
            + result.PendingCodeRows.Count;
        Assert.Equal(8, totalClassified); // 100% conservation of all 8 non-blank rows
    }

    [Fact]
    public void PreviewAndParse_TheKhoH1SingleWarehouse_AutoDetectsSourceTypeAndInlineStrings()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [1] = [
                new(1, "Mã VT", UseInlineString: true),
                new(2, "Tên vật tư", UseInlineString: true),
                new(3, "ĐVT", UseInlineString: true),
                new(4, "Tồn kho H1", UseInlineString: true),
                new(5, "Vị trí", UseInlineString: true),
                new(6, "Phân loại", UseInlineString: true)
            ],
            [2] = [
                new(1, "H1-ONLY-01", UseInlineString: true),
                new(2, "Dây đai răng", UseInlineString: true),
                new(3, "Sợi", UseInlineString: true),
                new(4, 18.5m),
                new(5, "Kệ H1-03", UseInlineString: true),
                new(6, "Thiết yếu", UseInlineString: true)
            ]
        };

        using MemoryStream ms = BuildWorkbook("Kho_H1", rows);
        var (preview, parsedRows) = SmartExcelHeaderTracker.ParseAllRows(ms, "TheKho_H1.xlsx", ImportSourceTypes.THE_KHO_H1);

        Assert.Equal(ImportSourceTypes.THE_KHO_H1, preview.DetectedSourceType);
        Assert.Single(preview.SampleRows);

        ParsedExcelRow row = Assert.Single(parsedRows);
        Assert.Equal("H1-ONLY-01", row.NormalizedMaVatTu);
        Assert.Equal(18.5m, row.TonKhoH1);
        Assert.Equal("Kệ H1-03", row.H1ViTri);
        Assert.Equal("Thiết yếu", row.H1PhanLoai);
    }

    [Fact]
    public void Preview_DoesNotDisposeCallerMemoryStream()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [1] = [new(1, "Item No"), new(2, "Description"), new(3, "Unit")],
            [2] = [new(1, "M-01"), new(2, "Bulong"), new(3, "Cái")]
        };

        using MemoryStream ms = BuildWorkbook("Sheet1", rows);
        ImportPreviewResponse preview = SmartExcelHeaderTracker.Preview(ms, "test.xlsx");

        Assert.True(ms.CanRead);
        Assert.True(ms.CanSeek);
        Assert.Equal(1, preview.TotalRowsEstimated);

        var (_, allRows) = SmartExcelHeaderTracker.ParseAllRows(ms, "test.xlsx");
        Assert.Single(allRows);
    }

    [Fact]
    public void StrictTrackingGate_UnknownHeaders_NeedsColumnMappingAndExposesAllExcelColumnsWithSamples()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [1] = [new(1, "Cot_X"), new(2, "Cot_Y"), new(3, "Cot_Z")],
            [2] = [new(1, "VT-101"), new(2, "Cảm biến áp suất"), new(3, 12)],
            [3] = [new(1, "VT-102"), new(2, "Van điều áp"), new(3, 8)],
            [4] = [new(1, "VT-103"), new(2, "Xy lanh khí nén"), new(3, 5)],
            [5] = [new(1, "VT-104"), new(2, "Ống hơi PU"), new(3, 20)]
        };

        using MemoryStream ms = BuildWorkbook("UnknownSheet", rows);
        ImportPreviewResponse preview = SmartExcelHeaderTracker.Preview(ms, "unknown_headers.xlsx");

        Assert.Equal("NEEDS_COLUMN_MAPPING", preview.TrackingStatus);
        Assert.False(preview.CanProceedToReview);
        Assert.NotNull(preview.MissingRequiredFields);
        Assert.Contains(preview.MissingRequiredFields!, m => m.FieldKey == "ma_vat_tu");
        Assert.Contains(preview.Warnings, w => w.Contains("nối cột thủ công", StringComparison.OrdinalIgnoreCase));

        Assert.NotNull(preview.AllExcelColumns);
        Assert.Equal(3, preview.AllExcelColumns!.Count);

        ExcelColumnInfo colA = preview.AllExcelColumns[0];
        Assert.Equal("A", colA.ExcelCol);
        Assert.Equal(1, colA.ColIndex);
        Assert.Equal("Cot_X", colA.HeaderText);
        Assert.Equal(["VT-101", "VT-102", "VT-103"], colA.SampleValues);

        ExcelColumnInfo colB = preview.AllExcelColumns[1];
        Assert.Equal("B", colB.ExcelCol);
        Assert.Equal(2, colB.ColIndex);
        Assert.Equal("Cot_Y", colB.HeaderText);
        Assert.Equal(["Cảm biến áp suất", "Van điều áp", "Xy lanh khí nén"], colB.SampleValues);

        ExcelColumnInfo colC = preview.AllExcelColumns[2];
        Assert.Equal("C", colC.ExcelCol);
        Assert.Equal(3, colC.ColIndex);
        Assert.Equal("Cot_Z", colC.HeaderText);
        Assert.Equal(["12", "8", "5"], colC.SampleValues);
    }

    [Fact]
    public void StrictTrackingGate_WithManualColumnOverride_BecomesReadyAndPreviewTokenMatchesAcrossPreviewAndParseAllRows()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [1] = [new(1, "Cot_X"), new(2, "Cot_Y"), new(3, "Cot_Z")],
            [2] = [new(1, "VT-201"), new(2, "Biến tần 2.2kW"), new(3, 4)],
            [3] = [new(1, "VT-202"), new(2, "Khởi động từ"), new(3, 10)]
        };

        var overrides = new Dictionary<string, string>
        {
            ["ma_vat_tu"] = "A",
            ["ten_vat_tu"] = "B",
            ["ton_kho_h1"] = "C"
        };

        using MemoryStream ms = BuildWorkbook("UnknownSheet", rows);
        byte[] fileBytes = ms.ToArray();

        ImportPreviewResponse previewOnly = SmartExcelHeaderTracker.Preview(ms, "unknown_headers.xlsx", columnOverride: overrides);
        var (previewFromParse, parsedRows) = SmartExcelHeaderTracker.ParseAllRows(ms, "unknown_headers.xlsx", columnOverride: overrides);

        Assert.Equal("READY_FOR_PREVIEW", previewOnly.TrackingStatus);
        Assert.True(previewOnly.CanProceedToReview);
        Assert.NotNull(previewOnly.MissingRequiredFields);
        Assert.Empty(previewOnly.MissingRequiredFields!);
        Assert.NotNull(previewOnly.LowConfidenceFields);
        Assert.Empty(previewOnly.LowConfidenceFields!);

        Assert.False(string.IsNullOrWhiteSpace(previewOnly.PreviewToken));
        Assert.Equal(32, previewOnly.PreviewToken.Length);
        Assert.Equal(previewOnly.PreviewToken, previewFromParse.PreviewToken);

        string tokenFromBytes = SmartExcelHeaderTracker.ComputePreviewToken(fileBytes, previewOnly.DetectedSourceType, previewOnly.DetectedColumns);
        string tokenFromStream = SmartExcelHeaderTracker.ComputePreviewToken(ms, previewOnly.DetectedSourceType, previewOnly.DetectedColumns);
        Assert.Equal(previewOnly.PreviewToken, tokenFromBytes);
        Assert.Equal(previewOnly.PreviewToken, tokenFromStream);

        Assert.Equal(2, parsedRows.Count);
        Assert.Equal("VT-201", parsedRows[0].NormalizedMaVatTu);
        Assert.Equal("Biến tần 2.2kW", parsedRows[0].TenVatTu);
        Assert.Equal(4m, parsedRows[0].TonKhoH1);
    }

    [Fact]
    public void StrictTrackingGate_TheKhoTongMissingBothStockColumns_BlocksReviewAndReportsMissingStock()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [1] = [new(1, "Mã vật tư"), new(2, "Tên vật tư"), new(3, "ĐVT")],
            [2] = [new(1, "TK-900"), new(2, "Mỡ chịu nhiệt"), new(3, "Hộp")]
        };

        using MemoryStream ms = BuildWorkbook("TonKho", rows);
        ImportPreviewResponse preview = SmartExcelHeaderTracker.Preview(
            ms,
            "THEKHO_TONG_T11.xlsx",
            requestedSourceType: ImportSourceTypes.THE_KHO_TONG);

        Assert.Equal(ImportSourceTypes.THE_KHO_TONG, preview.DetectedSourceType);
        Assert.Equal("NEEDS_COLUMN_MAPPING", preview.TrackingStatus);
        Assert.False(preview.CanProceedToReview);
        Assert.NotNull(preview.MissingRequiredFields);

        MissingFieldInfo missingStock = Assert.Single(preview.MissingRequiredFields!);
        Assert.Equal("ton_kho_h1", missingStock.FieldKey);
        Assert.Equal("Tồn kho H1 / H2", missingStock.FieldLabel);
        Assert.Contains("tồn kho", missingStock.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void StrictTrackingGate_ChangingColumnOverride_ChangesPreviewTokenDeterministically()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [1] = [new(1, "Cot_X"), new(2, "Cot_Y"), new(3, "Cot_Z"), new(4, "Cot_W")],
            [2] = [new(1, "VT-301"), new(2, "Rơ le nhiệt"), new(3, 7), new(4, 9)]
        };

        var overrideV1 = new Dictionary<string, string>
        {
            ["ma_vat_tu"] = "A",
            ["ten_vat_tu"] = "B",
            ["ton_kho_h1"] = "C"
        };

        var overrideV2 = new Dictionary<string, string>
        {
            ["ma_vat_tu"] = "A",
            ["ten_vat_tu"] = "B",
            ["ton_kho_h1"] = "D"
        };

        using MemoryStream ms = BuildWorkbook("CustomSheet", rows);
        ImportPreviewResponse preview1 = SmartExcelHeaderTracker.Preview(ms, "custom.xlsx", columnOverride: overrideV1);
        ImportPreviewResponse preview2 = SmartExcelHeaderTracker.Preview(ms, "custom.xlsx", columnOverride: overrideV2);
        ImportPreviewResponse preview1Again = SmartExcelHeaderTracker.Preview(ms, "custom.xlsx", columnOverride: overrideV1);

        Assert.False(string.IsNullOrWhiteSpace(preview1.PreviewToken));
        Assert.False(string.IsNullOrWhiteSpace(preview2.PreviewToken));
        Assert.NotEqual(preview1.PreviewToken, preview2.PreviewToken);
        Assert.Equal(preview1.PreviewToken, preview1Again.PreviewToken);
    }

    [Fact]
    public void TheKhoTong_AutoMode_SkipsSheet1MaVatTuAndSelectsSheet2WithWideBanner()
    {
        using var ms = new MemoryStream();
        using (var doc = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook, true))
        {
            var wbPart = doc.AddWorkbookPart();
            wbPart.Workbook = new Workbook();
            var sheets = wbPart.Workbook.AppendChild(new Sheets());

            // Sheet 1: "Mã vật tư" (4 cols A..D — unused lookup sheet)
            var ws1Part = wbPart.AddNewPart<WorksheetPart>();
            var sd1 = new SheetData();
            sd1.Append(new Row(
                new Cell { CellReference = "A1", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("STT")) },
                new Cell { CellReference = "B1", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("Mã vật tư")) },
                new Cell { CellReference = "C1", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("Tên vật tư")) },
                new Cell { CellReference = "D1", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("ĐVT")) })
            { RowIndex = 1 });
            ws1Part.Worksheet = new Worksheet(sd1);
            sheets.Append(new Sheet { Id = wbPart.GetIdOfPart(ws1Part), SheetId = 1, Name = "Mã vật tư" });

            // Sheet 2: "Tháng 12.2026" (renamed month without "Tồn kho", Row 1 wide banner A1:B1 + C1:J1)
            var ws2Part = wbPart.AddNewPart<WorksheetPart>();
            var sd2 = new SheetData();
            sd2.Append(new Row(
                new Cell { CellReference = "A1", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("CÔNG TY HYUNDAI")) },
                new Cell { CellReference = "C1", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("THẺ KHO TỔNG HTMV1+ HTMV2 THÁNG 12-2026")) })
            { RowIndex = 1 });
            sd2.Append(new Row(
                new Cell { CellReference = "A2", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("STT")) },
                new Cell { CellReference = "B2", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("Mã VT")) },
                new Cell { CellReference = "C2", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("Tên vật tư")) },
                new Cell { CellReference = "D2", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("ĐVT")) },
                new Cell { CellReference = "E2", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("H1")) },
                new Cell { CellReference = "F2", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("H2")) },
                new Cell { CellReference = "G2", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("NỘI DUNG H1")) },
                new Cell { CellReference = "I2", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("NỘI DUNG H2")) })
            { RowIndex = 2 });
            sd2.Append(new Row(
                new Cell { CellReference = "G3", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("Vị trí")) },
                new Cell { CellReference = "H3", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("Mục đích")) },
                new Cell { CellReference = "I3", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("Vị trí")) },
                new Cell { CellReference = "J3", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("MĐ")) })
            { RowIndex = 3 });
            sd2.Append(new Row(
                new Cell { CellReference = "A5", CellValue = new CellValue("1") },
                new Cell { CellReference = "B5", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("01-01-2634")) },
                new Cell { CellReference = "C5", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("Ắc quy")) },
                new Cell { CellReference = "D5", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("Chiếc")) },
                new Cell { CellReference = "E5", CellValue = new CellValue("4") },
                new Cell { CellReference = "F5", CellValue = new CellValue("6") },
                new Cell { CellReference = "G5", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("K1-A01")) },
                new Cell { CellReference = "I5", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("K2-A01")) },
                new Cell { CellReference = "J5", DataType = CellValues.InlineString, InlineString = new InlineString(new Text("CTLM")) })
            { RowIndex = 5 });

            var merges = new MergeCells(
                new MergeCell { Reference = "A1:B1" },
                new MergeCell { Reference = "C1:J1" },
                new MergeCell { Reference = "G2:H2" },
                new MergeCell { Reference = "I2:J2" });
            ws2Part.Worksheet = new Worksheet(sd2, merges);
            sheets.Append(new Sheet { Id = wbPart.GetIdOfPart(ws2Part), SheetId = 2, Name = "Tháng 12.2026" });
            wbPart.Workbook.Save();
        }

        ms.Position = 0;
        ImportPreviewResponse preview = SmartExcelHeaderTracker.Preview(ms, "6.THẺ KHO TỔNG H1+H2 THÁNG 12.2026.xlsx", requestedSourceType: null);

        Assert.Equal("Tháng 12.2026", preview.SheetName);
        Assert.Equal(ImportSourceTypes.THE_KHO_TONG, preview.DetectedSourceType);
        Assert.Equal("READY_FOR_PREVIEW", preview.TrackingStatus);
        Assert.DoesNotContain(1, preview.HeaderRows);
        Assert.Equal("E", preview.DetectedColumns.Single(c => c.FieldKey == "ton_kho_h1").ExcelCol);
        Assert.Equal("F", preview.DetectedColumns.Single(c => c.FieldKey == "ton_kho_h2").ExcelCol);
        Assert.Equal("J", preview.DetectedColumns.Single(c => c.FieldKey == "h2_md").ExcelCol);
    }

    [Fact]
    public void Classify_TheKhoTong_AutoUpdatesExistingCodeEvenWhenNameOrUnitDiffers()
    {
        var existing = new Dictionary<string, ExistingMaterialSnapshot>
        {
            ["01-01-2634"] = new("01-01-2634", "Ắc quy xe nâng", "Chiếc/\nPcs", "GS")
        };

        var parsed = new List<ParsedExcelRow>
        {
            MakeRow(5, "01-01-2634", "Ắc quy (Thẻ kho rút gọn)", "Chiếc", null, 4m, 6m)
        };

        ImportClassificationResult result = ExcelImportPipelineEngine.Classify(
            parsed,
            existing,
            ImportSourceTypes.THE_KHO_TONG);

        Assert.Single(result.AutoUpdateRows);
        Assert.Empty(result.DuplicateRows);
        Assert.Equal("01-01-2634", result.AutoUpdateRows[0].NormalizedMaVatTu);
    }

    [Fact]
    public void Classify_SpareParts_TreatsBilingualUnitsAsEquivalent_WhileDifferentUnitStillConflicts()
    {
        var existing = new Dictionary<string, ExistingMaterialSnapshot>
        {
            ["VT-BI-01"] = new("VT-BI-01", "Cảm biến tiệm cận", "Chiếc/\nPcs", "Omron"),
            ["VT-BI-02"] = new("VT-BI-02", "Bộ lọc khí", "Bộ/\nSet", "SMC")
        };

        var parsed = new List<ParsedExcelRow>
        {
            MakeRow(2, "VT-BI-01", "Cảm biến tiệm cận", "Chiếc", "Omron", 5m, 0m),
            MakeRow(3, "VT-BI-02", "Bộ lọc khí", "Chiếc", "SMC", 2m, 0m) // Bộ vs Chiếc -> still conflict
        };

        ImportClassificationResult result = ExcelImportPipelineEngine.Classify(
            parsed,
            existing,
            ImportSourceTypes.SPARE_H2);

        Assert.Single(result.AutoUpdateRows);
        Assert.Equal("VT-BI-01", result.AutoUpdateRows[0].NormalizedMaVatTu);
        Assert.Single(result.DuplicateRows);
        Assert.Equal("VT-BI-02", result.DuplicateRows[0].Row.NormalizedMaVatTu);
        Assert.Equal(DuplicateConflictTypes.CONFLICT_WITH_DB, result.DuplicateRows[0].ConflictType);
    }

    [Fact]
    public void SmartHeaderTracker_DoesNotMapLeadTimeToThoiGianNhap_AndStripsBlaPurpose()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [1] = [
                new(1, "Mã VT"),
                new(2, "Tên vật tư"),
                new(3, "Đặc điểm kỹ thuật"),
                new(4, "ĐVT"),
                new(5, "Tồn H1"),
                new(6, "Mục đích"),
                new(7, "Thời gian đáp ứng (NCC xác nhận- giao)")
            ],
            [2] = [
                new(1, "SP-001"),
                new(2, "Van điện từ"),
                new(3, "24VDC 5/2"),
                new(4, "Cái"),
                new(5, 10m),
                new(6, "Bla"),
                new(7, "30 ngày")
            ]
        };

        using MemoryStream ms = BuildWorkbook("Spare_H1", rows);
        var (preview, parsedRows) = SmartExcelHeaderTracker.ParseAllRows(ms, "Spare H1.xlsx", ImportSourceTypes.SPARE_H1);

        Assert.Contains(preview.DetectedColumns, c => c.FieldKey == "dac_diem_ky_thuat" && c.FieldLabel == "Thông số kỹ thuật");
        Assert.DoesNotContain(preview.DetectedColumns, c => c.FieldKey == "h1_thoi_gian_nhap" || c.FieldKey == "h2_thoi_gian_nhap");

        ParsedExcelRow row = Assert.Single(parsedRows);
        Assert.Equal("24VDC 5/2", row.DacDiemKyThuat);
        Assert.Null(row.H1MucDich);
        Assert.Null(row.H1ThoiGianNhap);
    }

    [Fact]
    public void SpareH2_FixedHeaders_AB_H2_AC_H1_WithKeyRow4_MapsCorrectlyWithoutEx04Warning()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [4] = [
                new(1, 1), new(2, 6), new(3, 7), new(4, 36),
                new(26, 32), new(27, 33), new(28, 34), new(29, 35)
            ],
            [5] = [
                new(1, "Mã vật tư"), new(2, "Tên vật tư"), new(3, "Đặc điểm kỹ thuật"), new(4, "ĐVT"),
                new(26, "Min"), new(27, "Max"), new(28, "TỒN KHO")
            ],
            [6] = [
                new(28, "H2"), // AB6 fixed text: H2 (holds H2 stock)
                new(29, "H1")  // AC6 fixed text: H1 (holds H1 stock)
            ],
            [7] = [
                new(1, "05-03-127"), new(2, "Ắc quy"), new(3, "Globe WP7.5-12, 12V/7.5Ah\nHãng Globe"), new(4, "Chiếc"),
                new(26, 2), new(27, 8), new(28, 12), new(29, 4)
            ]
        };

        using MemoryStream ms = BuildWorkbook("Tổng", rows, ["AB5:AC5"]);
        var (preview, parsedRows) = SmartExcelHeaderTracker.ParseAllRows(ms, "Spare H2.xlsx");

        Assert.Equal(ImportSourceTypes.SPARE_PARTS, preview.DetectedSourceType);
        Assert.DoesNotContain(preview.Warnings, w => w.Contains("EX-04", StringComparison.OrdinalIgnoreCase));

        DetectedColumnMapping h2Col = Assert.Single(preview.DetectedColumns, c => c.FieldKey == "ton_kho_h2");
        DetectedColumnMapping h1Col = Assert.Single(preview.DetectedColumns, c => c.FieldKey == "ton_kho_h1");
        Assert.Equal("AB", h2Col.ExcelCol);
        Assert.Equal("AC", h1Col.ExcelCol);

        ParsedExcelRow row = Assert.Single(parsedRows);
        Assert.Equal(12m, row.TonKhoH2);
        Assert.Equal(4m, row.TonKhoH1);
        Assert.Equal("Globe WP7.5-12, 12V/7.5Ah\nHãng Globe", row.DacDiemKyThuat);
    }

    [Fact]
    public void SpareParts_BlankMinMax_Vs_ExplicitZero_DistinguishesNullFromZero()
    {
        var rows = new Dictionary<int, IReadOnlyList<CellSpec>>
        {
            [5] = [
                new(1, "Mã vật tư"), new(2, "Tên vật tư"), new(3, "ĐVT"),
                new(4, "Min"), new(5, "Max"), new(6, "Tồn H1"), new(7, "Tồn H2")
            ],
            [6] = [
                // Explicit 0 / 0 -> NOT missing Min/Max
                new(1, "MM-ZERO"), new(2, "Bulong M8"), new(3, "Cái"),
                new(4, 0), new(5, 0), new(6, 5), new(7, 0)
            ],
            [7] = [
                // Blank Min & Blank Max -> Missing Min/Max
                new(1, "MM-BLANK"), new(2, "Gioăng cao su"), new(3, "Cái"),
                new(6, 2), new(7, 3)
            ],
            [8] = [
                // Min = 0, Max = blank -> Missing Max
                new(1, "MM-HALF"), new(2, "Đệm vênh M10"), new(3, "Cái"),
                new(4, 0), new(6, 1), new(7, 0)
            ]
        };

        using MemoryStream ms = BuildWorkbook("Tổng", rows);
        var (_, parsedRows) = SmartExcelHeaderTracker.ParseAllRows(ms, "Spare H1.xlsx");

        Assert.Equal(3, parsedRows.Count);
        ParsedExcelRow zeroRow = parsedRows[0];
        Assert.Equal(0m, zeroRow.MinQty);
        Assert.Equal(0m, zeroRow.MaxQty);
        Assert.False(zeroRow.MinQty is null || zeroRow.MaxQty is null);

        ParsedExcelRow blankRow = parsedRows[1];
        Assert.Null(blankRow.MinQty);
        Assert.Null(blankRow.MaxQty);
        Assert.True(blankRow.MinQty is null || blankRow.MaxQty is null);

        ParsedExcelRow halfRow = parsedRows[2];
        Assert.Equal(0m, halfRow.MinQty);
        Assert.Null(halfRow.MaxQty);
        Assert.True(halfRow.MinQty is null || halfRow.MaxQty is null);
    }

    private static ParsedExcelRow MakeRow(
        int rowNum,
        string? rawCode,
        string? tenVatTu,
        string? donVi,
        string? nhaSanXuat,
        decimal? tonH1,
        decimal? tonH2)
    {
        string? norm = rawCode is null ? null : ExcelImportPipelineEngine.NormalizeCode(rawCode);
        if (string.IsNullOrEmpty(norm))
        {
            norm = null;
        }

        return new ParsedExcelRow(
            SourceRowNumber: rowNum,
            RawMaVatTu: rawCode,
            NormalizedMaVatTu: norm,
            Stt: rowNum,
            TenVatTu: tenVatTu,
            DacDiemKyThuat: null,
            NhaSanXuat: nhaSanXuat,
            DonVi: donVi,
            TongThietBiSuDung: null,
            MinQty: null,
            MaxQty: null,
            TonKhoH1: tonH1,
            TonKhoH2: tonH2,
            H1ViTri: null,
            H1MucDich: null,
            H1NguoiDat: null,
            H1Nhom: null,
            H1PhanLoai: null,
            H1ThoiGianNhap: null,
            H2ViTri: null,
            H2MucDich: null,
            H2NguoiDat: null,
            H2Nhom: null,
            H2Md: null,
            H2PhanLoai: null,
            H2ThoiGianNhap: null,
            WorkshopUsages: new Dictionary<string, (decimal Allocated, decimal Actual)>(),
            RawPayload: new Dictionary<string, object?>());
    }
}
