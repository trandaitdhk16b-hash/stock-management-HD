using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Validation;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using Xunit;

namespace WmsDemo.Tests;

public sealed class ExcelReportExportTests
{
    private static List<TheKhoTongExportRowDto> SampleTheKhoRows() =>
    [
        new(1, "01-01-2634", "Rơ le trung gian 24VDC 8 chân", "Chiếc", 0m, 0m,
            5m, 15m, 5m, 5m, 0m, "DA_DAT_HANG", "DA_DAT_HANG", null,
            "K1-A01-01", "Dự phòng tủ điều khiển Robot hàn", "Trưởng kho HTMV1", "BS", "DP",
            new DateTimeOffset(2026, 11, 20, 8, 30, 0, TimeSpan.FromHours(7)),
            "K2-A01-01", "Dự phòng rơ le tủ Robot H2", "Trưởng kho HTMV2", "BS", "CTLM", "DP",
            new DateTimeOffset(2026, 11, 21, 9, 15, 0, TimeSpan.FromHours(7)),
            "MY2N-GS 24DC", 3m, 10m, 6m, 12m),
        new(2, "03-11-0092", "Băng tải PVC xanh dày 3mm", "Mét", 4.25m, 5.75m,
            12.5m, 25m, 3m, 0m, 3m, "CHO_GIAO_HANG", null, "CHO_GIAO_HANG",
            "K1-C01-04", "Băng tải thay thế định kỳ chuyền ASS", "Trưởng kho HTMV1", "ASS", "TH", null,
            "K2-C01-02", "Dự phòng băng tải chuyền Trim-Chassis", "Trưởng kho HTMV2", "ASS", "CTLM", "DP", null,
            "Rộng 600mm", 8m, 16m, 10m, 20m),
        new(3, "05-18-2654", "Đầu phun hàn MIG 1.2mm", "Chiếc", 65m, 55m,
            20m, 100m, 0m, 0m, 0m, null, null, null,
            "K1-E01-01", "Tiêu hao súng hàn", "Trưởng kho HTMV1", "BS", "TH", null,
            "K2-E01-02", "Tiêu hao súng hàn H2", "Trưởng kho HTMV2", "BS", "CTLM", "TH", null,
            "M6x45 CrZr", 20m, 50m, 30m, 40m)
    ];

    [Fact]
    public void BuildTheKhoTongWorkbook_AllScope_ProducesValidStyledXlsxWithStatusOpenOrdersAndFormulas()
    {
        byte[] bytes = ExcelReportExportEngine.BuildTheKhoTongWorkbook(
            SampleTheKhoRows(), "Quản trị viên", null,
            new DateTimeOffset(2026, 11, 27, 4, 20, 0, TimeSpan.Zero),
            warehouseScope: "ALL");

        Assert.NotEmpty(bytes);

        using var ms = new MemoryStream(bytes);
        using var doc = SpreadsheetDocument.Open(ms, false);

        var errors = new OpenXmlValidator().Validate(doc).ToList();
        Assert.Empty(errors);

        Sheet sheet = doc.WorkbookPart!.Workbook.Sheets!.Elements<Sheet>().Single();
        Assert.Equal("THE KHO TONG H1-H2", sheet.Name!.Value);

        var wsPart = (WorksheetPart)doc.WorkbookPart.GetPartById(sheet.Id!);
        var ws = wsPart.Worksheet;

        var pane = ws.Descendants<Pane>().Single();
        Assert.Equal(2D, pane.HorizontalSplit!.Value);
        Assert.Equal(5D, pane.VerticalSplit!.Value);
        Assert.Equal(PaneStateValues.Frozen, pane.State!.Value);

        Assert.Equal("A5:AB8", ws.Elements<AutoFilter>().Single().Reference!.Value);

        var merges = ws.Elements<MergeCells>().Single().Elements<MergeCell>().Select(m => m.Reference!.Value).ToList();
        Assert.Contains("A1:AB1", merges);
        Assert.Contains("A4:H4", merges);
        Assert.Contains("I4:O4", merges);
        Assert.Contains("P4:U4", merges);
        Assert.Contains("V4:AB4", merges);
        Assert.Contains("A9:E9", merges);

        var cells = ws.Descendants<Cell>().ToDictionary(c => c.CellReference!.Value!, c => c);
        Assert.Equal(CellValues.InlineString, cells["B6"].DataType!.Value);
        Assert.Equal("01-01-2634", cells["B6"].InlineString!.Text!.Text);
        Assert.Equal("MY2N-GS 24DC", cells["D6"].InlineString!.Text!.Text);
        Assert.Equal("0", cells["F6"].CellValue!.Text);
        Assert.Equal("0", cells["G6"].CellValue!.Text);
        Assert.Equal("F6+G6", cells["H6"].CellFormula!.Text);
        Assert.Equal("3", cells["I6"].CellValue!.Text);   // Min H1
        Assert.Equal("10", cells["J6"].CellValue!.Text);  // Max H1
        Assert.Equal("6", cells["K6"].CellValue!.Text);   // Min H2
        Assert.Equal("12", cells["L6"].CellValue!.Text);  // Max H2
        Assert.Equal("Hết hàng", cells["M6"].InlineString!.Text!.Text);
        Assert.Equal("5", cells["N6"].CellValue!.Text);
        Assert.Equal("Đã đặt hàng", cells["O6"].InlineString!.Text!.Text);

        Assert.Equal("Dưới Min", cells["M7"].InlineString!.Text!.Text);
        Assert.Equal("Chờ giao hàng", cells["O7"].InlineString!.Text!.Text);
        Assert.Equal("Vượt Max", cells["M8"].InlineString!.Text!.Text);

        Assert.Equal("SUM(F6:F8)", cells["F9"].CellFormula!.Text);
        Assert.Equal("69.25", cells["F9"].CellValue!.Text);
        Assert.Equal("SUM(N6:N8)", cells["N9"].CellFormula!.Text);
        Assert.Equal("8", cells["N9"].CellValue!.Text);
    }

    [Theory]
    [InlineData("H1", "THE KHO H1 - HTMV1", "A5:R8", "69.25", "5", "3", "10")]
    [InlineData("H2", "THE KHO H2 - HTMV2", "A5:S8", "60.75", "3", "6", "12")]
    public void BuildTheKhoTongWorkbook_SingleWarehouseScopes_ProduceValidXlsx(
        string scope, string expectedSheet, string expectedFilter, string expectedWhSum, string expectedOpenSum,
        string expectedMinRow6, string expectedMaxRow6)
    {
        byte[] bytes = ExcelReportExportEngine.BuildTheKhoTongWorkbook(
            SampleTheKhoRows(), "Quản trị viên", null,
            new DateTimeOffset(2026, 11, 27, 4, 20, 0, TimeSpan.Zero),
            warehouseScope: scope);

        using var ms = new MemoryStream(bytes);
        using var doc = SpreadsheetDocument.Open(ms, false);
        Assert.Empty(new OpenXmlValidator().Validate(doc).ToList());

        Sheet sheet = doc.WorkbookPart!.Workbook.Sheets!.Elements<Sheet>().Single();
        Assert.Equal(expectedSheet, sheet.Name!.Value);

        var wsPart = (WorksheetPart)doc.WorkbookPart.GetPartById(sheet.Id!);
        var ws = wsPart.Worksheet;
        Assert.Equal(expectedFilter, ws.Elements<AutoFilter>().Single().Reference!.Value);

        var cells = ws.Descendants<Cell>().ToDictionary(c => c.CellReference!.Value!, c => c);
        Assert.Equal("MY2N-GS 24DC", cells["D6"].InlineString!.Text!.Text);
        Assert.Equal(expectedMinRow6, cells["H6"].CellValue!.Text);
        Assert.Equal(expectedMaxRow6, cells["I6"].CellValue!.Text);
        Assert.Equal(expectedWhSum, cells["F9"].CellValue!.Text);
        Assert.Equal(expectedOpenSum, cells["K9"].CellValue!.Text);
    }

    [Fact]
    public void BuildBelowMinWorkbook_ProducesValidStyledXlsxWithZeroValidationErrors()
    {
        var items = new List<SparePartOverviewItemDto>
        {
            new(1, "01-01-3252", "Contactor 3 pha 32A", "LC1D32M7", "Schneider", "Tủ động lực", "Chiếc",
                0m, 6m, 0m, 0m, 4m, 2, "PS, ME",
                0m, 4m, 0m, 0m, 2m, 6m,
                10m, 20m, 2m, 3m, 5m, -5m, true, 5m)
        };

        byte[] bytes = ExcelReportExportEngine.BuildBelowMinWorkbook(
            items, "Quản trị viên", null, "PS", new DateTimeOffset(2026, 11, 27, 4, 20, 0, TimeSpan.Zero));

        using var ms = new MemoryStream(bytes);
        using var doc = SpreadsheetDocument.Open(ms, false);
        Assert.Empty(new OpenXmlValidator().Validate(doc).ToList());

        Sheet sheet = doc.WorkbookPart!.Workbook.Sheets!.Elements<Sheet>().Single();
        Assert.Equal("VAT TU DUOI MIN", sheet.Name!.Value);
    }

    [Theory]
    [InlineData("H1", "MEYCMH271126 - HTMV1", "MEYCMH271126 - HTMV1.xlsx", "File mẫu H1 - xuất đơn hàng")]
    [InlineData("H2", "MEYCMH271126 - HTMV2", "MEYCMH271126 - HTMV2.xlsx", "File mẫu H2 - xuất đơn hàng")]
    public void BuildPurchaseOrderWorkbook_MatchesTemplateFormat_PriorityGroups_DateNo_AndOpenXmlValid(
        string plant, string expectedReqNo, string expectedFileName, string expectedSheetName)
    {
        var exportTimeUtc = new DateTimeOffset(2026, 11, 27, 4, 0, 0, TimeSpan.Zero); // 27/11/2026 11:00 VN
        Assert.Equal(expectedReqNo, ExcelReportExportEngine.BuildOrderRequestNo(plant, exportTimeUtc));
        Assert.Equal(expectedFileName, ExcelReportExportEngine.BuildOrderExportFileName(plant, exportTimeUtc));

        var items = new List<PurchaseOrderExportRowDto>
        {
            new(plant, 1, "01-01-2634", "Rơ le trung gian 24VDC", "MY2N-GS", "Chiếc",
                14m, 6m, 4m, 2m, 3m, 5m, 10m, 20m, plant == "H1" ? 5m : 3m, 1,
                "Trưởng kho", "ME", "BS, PS, ME", "Dự phòng tủ Robot", null, "Ưu tiên 1"),
            new(plant, 2, "05-03-127", "Cảm biến tiệm cận M12", "E2E-X5ME1", "Chiếc",
                20m, 12m, 6m, 1m, 2m, 1m, 8m, 16m, plant == "H1" ? 5m : 6m, 2,
                "Trưởng kho", "ME", "PS, ME, ES", "Dự phòng cảm biến", null, null),
            new(plant, 3, "05-18-4301", "Van điện từ thủy lực", "DSG-01", "Chiếc",
                4m, 1m, 0m, 0m, 1m, 0m, 3m, 6m, plant == "H1" ? 2m : 3m, 3,
                "Trưởng kho", "ME", "BS, ME", "Dự phòng trạm nguồn", null, "Theo dõi mức 3")
        };

        // 1. Default purpose = null -> Cols D, E and O..S remain blank
        byte[] bytesBlankPurpose = ExcelReportExportEngine.BuildPurchaseOrderWorkbook(
            plant, items, exportTimeUtc, selectedPurpose: null);

        using (var ms = new MemoryStream(bytesBlankPurpose))
        using (var doc = SpreadsheetDocument.Open(ms, false))
        {
            Assert.Empty(new OpenXmlValidator().Validate(doc).ToList());
            Sheet sheet = doc.WorkbookPart!.Workbook.Sheets!.Elements<Sheet>().Single();
            Assert.Equal(expectedSheetName, sheet.Name!.Value);

            var wsPart = (WorksheetPart)doc.WorkbookPart.GetPartById(sheet.Id!);
            var cells = wsPart.Worksheet.Descendants<Cell>().ToDictionary(c => c.CellReference!.Value!, c => c);

            Assert.Contains(expectedReqNo, cells["D1"].InlineString!.Text!.Text);
            Assert.Contains("Ngày/ Date 27 tháng/month 11 năm/ year 2026", cells["D1"].InlineString!.Text!.Text);
            Assert.Equal("I", cells["A6"].InlineString!.Text!.Text);
            Assert.Equal("01-01-2634", cells["B7"].InlineString!.Text!.Text);
            Assert.Equal(string.Empty, cells["D7"].InlineString!.Text!.Text);
            Assert.Equal(string.Empty, cells["E7"].InlineString!.Text!.Text);
            Assert.Equal(string.Empty, cells["Q7"].InlineString!.Text!.Text); // O..S blank when not selected
            Assert.Equal(plant == "H1" ? "MAX(0,L7-(J7+I7))" : "MAX(0,L7-(K7+I7))", cells["N7"].CellFormula!.Text);
            Assert.Equal("II", cells["A8"].InlineString!.Text!.Text);
            Assert.Equal("05-03-127", cells["B9"].InlineString!.Text!.Text);
            Assert.Equal("III", cells["A10"].InlineString!.Text!.Text);
            Assert.Equal("05-18-4301", cells["B11"].InlineString!.Text!.Text);
        }

        // 2. Selectable purpose = DP -> populates Col Q with =N{r} while leaving O, P, R, S blank
        byte[] bytesWithDp = ExcelReportExportEngine.BuildPurchaseOrderWorkbook(
            plant, items, exportTimeUtc, selectedPurpose: "DP");

        using (var ms = new MemoryStream(bytesWithDp))
        using (var doc = SpreadsheetDocument.Open(ms, false))
        {
            Assert.Empty(new OpenXmlValidator().Validate(doc).ToList());
            var wsPart = (WorksheetPart)doc.WorkbookPart!.GetPartById(
                doc.WorkbookPart.Workbook.Sheets!.Elements<Sheet>().Single().Id!);
            var cells = wsPart.Worksheet.Descendants<Cell>().ToDictionary(c => c.CellReference!.Value!, c => c);

            Assert.Equal("N7", cells["Q7"].CellFormula!.Text);
            Assert.Equal(string.Empty, cells["O7"].InlineString!.Text!.Text);
        }
    }

    [Fact]
    public void BuildBelowMinWorkbook_WarehouseH2_OrdersH2StockBeforeH1AndPassesOpenXmlValidation()
    {
        var items = new List<SparePartOverviewItemDto>
        {
            new(
                Stt: 1, MaVatTu: "05-03-127", TenVatTu: "Ắc quy",
                DacDiemKyThuat: "Globe WP7.5-12, 12V/7.5Ah\nHãng Globe", NhaSanXuat: "Globe",
                TongThietBiSuDung: "UPS", DonVi: "Chiếc",
                ThietBiBs: 2m, ThietBiPs: 0m, ThietBiAss: 0m, ThietBiQc: 0m, ThietBiMe: 1m,
                SoXuongSuDung: 2, DanhSachXuong: "BS, ME",
                ThucTeBs: 1m, ThucTePs: 0m, ThucTeAss: 0m, ThucTeQc: 0m, ThucTeMe: 1m,
                TongSlThucTe: 2m, MinQty: 10m, MaxQty: 20m,
                TonKhoH1: 3m, TonKhoH2: 1m, TongTonKho: 4m,
                ChenhLechMin: -6m, IsBelowMin: true, SuggestedOrderQty: 6m)
        };

        byte[] bytes = ExcelReportExportEngine.BuildBelowMinWorkbook(
            items, "Quản trị", null, null,
            new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero),
            warehouseScope: "H2");

        using var ms = new MemoryStream(bytes);
        using var doc = SpreadsheetDocument.Open(ms, false);
        Assert.Empty(new OpenXmlValidator().Validate(doc).ToList());

        Sheet sheet = doc.WorkbookPart!.Workbook.Sheets!.Elements<Sheet>().Single();
        Assert.Equal("DUOI MIN - KHO H2", sheet.Name!.Value);

        var wsPart = (WorksheetPart)doc.WorkbookPart.GetPartById(sheet.Id!);
        var cells = wsPart.Worksheet.Descendants<Cell>().ToDictionary(c => c.CellReference!.Value!, c => c);

        // H5 must be Tồn kho H2, I5 must be Tồn kho H1 when exporting H2
        Assert.Equal("Tồn kho H2", cells["H5"].InlineString!.Text!.Text);
        Assert.Equal("Tồn kho H1", cells["I5"].InlineString!.Text!.Text);
        Assert.Equal("1", cells["H6"].CellValue!.Text); // TonKhoH2 = 1
        Assert.Equal("3", cells["I6"].CellValue!.Text); // TonKhoH1 = 3
    }

    [Fact]
    public void BuildPendingMinMaxWorkbook_WarehouseH2_OrdersH2BeforeH1AndPreservesPartialMinMax()
    {
        var items = new List<PendingMinMaxMaterialDto>
        {
            new(
                MinmaxId: 10, BatchId: 2, SourceRowNumber: 15, PlantCode: "H2",
                MaVatTu: "01-01-009", TenVatTu: "Cảm biến quang", DacDiemKyThuat: "E3Z-T61 24VDC",
                DonVi: "Chiếc", NhaSanXuat: "Omron",
                TonKhoH1: 4m, TonKhoH2: 9m,
                ExistingMinQty: 0m, ExistingMaxQty: null,
                XuongSuDung: "BS, ES", RawPayloadJson: "{}", Status: "PENDING",
                ResolvedMinQty: null, ResolvedMaxQty: null, ResolvedBy: null,
                Note: null, ResolvedAt: null,
                CreatedAt: new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero))
        };

        byte[] bytes = ExcelReportExportEngine.BuildPendingMinMaxWorkbook(
            items, "Quản trị", null, "H2",
            new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero));

        using var ms = new MemoryStream(bytes);
        using var doc = SpreadsheetDocument.Open(ms, false);
        Assert.Empty(new OpenXmlValidator().Validate(doc).ToList());

        Sheet sheet = doc.WorkbookPart!.Workbook.Sheets!.Elements<Sheet>().Single();
        Assert.Equal("BO SUNG MIN MAX H2", sheet.Name!.Value);

        var wsPart = (WorksheetPart)doc.WorkbookPart.GetPartById(sheet.Id!);
        var cells = wsPart.Worksheet.Descendants<Cell>().ToDictionary(c => c.CellReference!.Value!, c => c);

        Assert.Equal("Tồn kho H2", cells["I5"].InlineString!.Text!.Text);
        Assert.Equal("Tồn kho H1", cells["J5"].InlineString!.Text!.Text);
        Assert.Equal("9", cells["I6"].CellValue!.Text); // TonKhoH2 = 9
        Assert.Equal("4", cells["J6"].CellValue!.Text); // TonKhoH1 = 4
        Assert.Equal("0", cells["K6"].CellValue!.Text); // ExistingMinQty = 0 preserved
        Assert.Equal(string.Empty, cells["L6"].InlineString!.Text!.Text); // Missing Max highlighted blank
    }

    [Fact]
    public void BuildDailyTasksWorkbook_IncludesStaffKpiSummaryAndPassesOpenXmlValidation()
    {
        var uid = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero);
        var items = new List<StaffDailyTaskDto>
        {
            new(
                TaskId: 1, WorkDate: "2026-12-01", AssignedUserId: uid,
                AssignedUsername: "nv_kho1", AssignedFullName: "Nguyễn Văn A", AssignedRole: "STAFF",
                Title: "Kiểm kê kệ A1-A5", Description: "Đối chiếu tồn thực tế",
                WarehouseScope: "H1", WorkshopCode: "BS", Deadline: now.AddHours(2),
                Status: "COMPLETED", ScheduleStatus: "ON_TIME",
                ResultNote: "Khớp 100%", CompletedAt: now.AddHours(1), IsLocked: true,
                CreatedByUserId: uid, CreatedByName: "Quản trị", CreatedAt: now, UpdatedAt: now)
        };
        var summary = new StaffDailyTaskSummaryDto(1, 1, 0, 0, 0);
        var stats = new List<StaffTaskPerfStatDto>
        {
            new(uid, "nv_kho1", "Nguyễn Văn A", "STAFF", 1, 1, 0, 0, 0)
        };

        byte[] bytes = ExcelReportExportEngine.BuildDailyTasksWorkbook(
            items, stats, summary, "Quản trị", "2026-12-01 → 2026-12-31", "H1", now);

        using var ms = new MemoryStream(bytes);
        using var doc = SpreadsheetDocument.Open(ms, false);
        Assert.Empty(new OpenXmlValidator().Validate(doc).ToList());
        Sheet sheet = doc.WorkbookPart!.Workbook.Sheets!.Elements<Sheet>().Single();
        Assert.Equal("CONG VIEC NHAN SU", sheet.Name!.Value);

        var wsPart = (WorksheetPart)doc.WorkbookPart.GetPartById(sheet.Id!);
        var cells = wsPart.Worksheet.Descendants<Cell>().ToDictionary(c => c.CellReference!.Value!, c => c);
        Assert.Equal("Hoàn thành đúng hạn", cells["I6"].InlineString!.Text!.Text);
        Assert.Equal("Đã khóa chốt", cells["K6"].InlineString!.Text!.Text);
        Assert.Equal("BẢNG TỔNG HỢP TIẾN ĐỘ THEO TỪNG NHÂN SỰ", cells["A9"].InlineString!.Text!.Text);
    }

    [Fact]
    public void BuildAuditLogsWorkbook_TranslatesActionsAndDiffsToVietnameseAndPassesOpenXmlValidation()
    {
        var now = new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero);
        using var beforeDoc = System.Text.Json.JsonDocument.Parse("""{"ton_kho_h1":2,"min_qty":1}""");
        using var afterDoc = System.Text.Json.JsonDocument.Parse("""{"ton_kho_h1":5,"min_qty":1}""");

        var items = new List<AuditLogItemDto>
        {
            new(
                AuditId: Guid.NewGuid(), PlantCode: "H1",
                EntityTable: "warehouse_h1_stock", EntityId: "05-03-127",
                ActionCode: "UPDATE_WAREHOUSE_H1",
                BeforeDataJson: beforeDoc.RootElement.Clone(),
                AfterDataJson: afterDoc.RootElement.Clone(),
                ActorUsername: "admin_demo", ActorRole: "ADMIN",
                Reason: "Kiểm kê thực tế", CreatedAt: now)
        };

        byte[] bytes = ExcelReportExportEngine.BuildAuditLogsWorkbook(items, "Quản trị", "Kho H1", now);

        using var ms = new MemoryStream(bytes);
        using var doc = SpreadsheetDocument.Open(ms, false);
        Assert.Empty(new OpenXmlValidator().Validate(doc).ToList());
        Sheet sheet = doc.WorkbookPart!.Workbook.Sheets!.Elements<Sheet>().Single();
        Assert.Equal("NHAT KY THAO TAC", sheet.Name!.Value);

        var wsPart = (WorksheetPart)doc.WorkbookPart.GetPartById(sheet.Id!);
        var cells = wsPart.Worksheet.Descendants<Cell>().ToDictionary(c => c.CellReference!.Value!, c => c);
        Assert.Equal("Cập nhật tồn Kho H1", cells["F6"].InlineString!.Text!.Text);
        Assert.Contains("Tồn H1: 2 → 5", cells["G6"].InlineString!.Text!.Text);
    }
}
