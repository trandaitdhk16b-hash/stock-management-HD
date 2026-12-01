using System.Globalization;
using System.Text.Json;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using WmsDemo.Core.Domain;

namespace WmsDemo.Core.Engine;

/// <summary>
/// Tạo file Excel (.xlsx) hoàn thiện, trình bày chỉnh chu chuẩn in ấn / báo cáo quản trị
/// bằng DocumentFormat.OpenXml (ISO/IEC 29500):
/// - Hỗ trợ 3 chế độ xuất Thẻ kho: Tổng H1+H2 (ALL), Chỉ Kho H1 (H1), Chỉ Kho H2 (H2)
/// - Kèm đầy đủ Định mức Min/Max, Cột Trạng thái tồn kho tô màu (Hết hàng / Dưới Min / Đủ tồn / Vượt Max),
///   SL đang đặt (chưa về) & Tình trạng đơn đặt hàng gần nhất
/// - Bảo toàn 100% số 0 ở đầu Mã vật tư (TEXT), số lượng chính xác theo NUMERIC(18,4) từ DB & công thức Excel thật
/// - Cố định tiêu đề & cột mã vật tư (Freeze Panes), AutoFilter, lặp tiêu đề khi in khổ ngang A4 Fit 1 trang rộng.
/// </summary>
public static class ExcelReportExportEngine
{
    private static readonly TimeSpan VietnamUtcOffset = TimeSpan.FromHours(7);

    // Style indices matching BuildStylesheet() below
    private const uint StyleTitleBanner = 1;
    private const uint StyleSubtitle = 2;
    private const uint StyleGroupGeneral = 3;
    private const uint StyleGroupH1 = 4;
    private const uint StyleGroupH2 = 5;
    private const uint StyleColHeaderGeneral = 6;
    private const uint StyleColHeaderH1 = 7;
    private const uint StyleColHeaderH2 = 8;

    // Even-row data styles (white #FFFFFF)
    private const uint StyleCenterEven = 9;
    private const uint StyleLeftWrapEven = 10;
    private const uint StyleCodeEven = 11;
    private const uint StyleNumGeneralEven = 12;
    private const uint StyleNumH1Even = 13;
    private const uint StyleNumH2Even = 14;
    private const uint StyleNumTotalEven = 15;
    private const uint StyleNumDangerEven = 16;
    private const uint StyleNumSuccessEven = 17;
    private const uint StyleIntCenterEven = 18;

    // Odd-row data styles (soft tint #F8FAFC)
    private const uint StyleCenterOdd = 19;
    private const uint StyleLeftWrapOdd = 20;
    private const uint StyleCodeOdd = 21;
    private const uint StyleNumGeneralOdd = 22;
    private const uint StyleNumH1Odd = 23;
    private const uint StyleNumH2Odd = 24;
    private const uint StyleNumTotalOdd = 25;
    private const uint StyleNumDangerOdd = 26;
    private const uint StyleNumSuccessOdd = 27;
    private const uint StyleIntCenterOdd = 28;

    // Summary footer styles
    private const uint StyleFooterLabel = 29;
    private const uint StyleFooterNum = 30;
    private const uint StyleFooterNumH1 = 31;
    private const uint StyleFooterNumH2 = 32;
    private const uint StyleFooterEmpty = 33;
    private const uint StyleFooterNumSuccess = 34;

    // Stock status & open order badge styles
    private const uint StyleStatusOutOfStock = 35;  // Red fill #FEE2E2 / text #B91C1C
    private const uint StyleStatusBelowMin = 36;    // Amber fill #FEF3C7 / text #B45309
    private const uint StyleStatusNormal = 37;      // Green fill #DCFCE7 / text #047857
    private const uint StyleStatusOverMax = 38;     // Purple fill #EDE9FE / text #6D28D9
    private const uint StyleGroupStatus = 39;       // Amber-slate group header #92400E
    private const uint StyleColHeaderStatus = 40;   // Soft amber col header #FEF3C7
    private const uint StyleNumOrderEven = 41;      // Amber bold numeric (open order qty)
    private const uint StyleNumOrderOdd = 42;
    private const uint StyleFooterNumOrder = 43;

    // Purchase Order (ME/QT.02-BM.18) styles
    private const uint StylePoHeaderTitle = 44;     // Bold navy on soft blue #EAF1FB, wrap, center, thin border
    private const uint StylePoHeaderMeta = 45;      // Regular dark on #F8FAFC, wrap, left, thin border
    private const uint StylePoSectionNum = 46;      // Bold dark on #DBEAFE, center, thin border
    private const uint StylePoSectionTitle = 47;    // Bold navy on #DBEAFE, left, thin border
    private const uint StylePoSignHeader = 48;      // Bold dark, no fill/border, center
    private const uint StylePoSignName = 49;        // Bold italic dark, no fill/border, center

    public static string NormalizePlantCode(string? plant)
    {
        string p = (plant ?? string.Empty).Trim().ToUpperInvariant();
        return p switch
        {
            "H1" or "HTMV1" => "H1",
            "H2" or "HTMV2" => "H2",
            _ => throw new ArgumentException("plant phải là H1 (HTMV1) hoặc H2 (HTMV2).", nameof(plant))
        };
    }

    public static string? NormalizePurposeCategory(string? purpose)
    {
        if (string.IsNullOrWhiteSpace(purpose)) return null;
        string p = purpose.Trim().ToUpperInvariant();
        return p is "BD" or "SC" or "DP" or "CT" or "TH" ? p : null;
    }

    public static string BuildOrderRequestNo(string plantCode, DateTimeOffset exportedAtUtc)
    {
        string plant = NormalizePlantCode(plantCode);
        DateTimeOffset vnTime = exportedAtUtc.ToOffset(VietnamUtcOffset);
        string plantTag = plant == "H1" ? "HTMV1" : "HTMV2";
        return $"MEYCMH{vnTime:ddMMyy} - {plantTag}";
    }

    public static string BuildOrderExportFileName(string plantCode, DateTimeOffset exportedAtUtc) =>
        $"{BuildOrderRequestNo(plantCode, exportedAtUtc)}.xlsx";

    public static string NormalizeWarehouseScope(string? warehouse)
    {
        if (string.IsNullOrWhiteSpace(warehouse)) return "ALL";
        string w = warehouse.Trim().ToUpperInvariant();
        return w is "H1" or "H2" ? w : "ALL";
    }

    public static (string Label, uint StyleIndex) EvaluateStockStatus(decimal totalStock, decimal minQty, decimal maxQty)
    {
        if (totalStock <= 0m) return ("Hết hàng", StyleStatusOutOfStock);
        if (minQty > 0m && totalStock < minQty) return ("Dưới Min", StyleStatusBelowMin);
        if (maxQty > 0m && totalStock > maxQty) return ("Vượt Max", StyleStatusOverMax);
        return ("Đủ tồn", StyleStatusNormal);
    }

    public static string FormatOrderStatusVi(string? status) => status?.Trim().ToUpperInvariant() switch
    {
        "DA_LEN_DON" => "Đã lên đơn",
        "DA_TIEP_NHAN" => "Đã tiếp nhận",
        "DA_DAT_HANG" => "Đã đặt hàng",
        "CHO_GIAO_HANG" => "Chờ giao hàng",
        "DA_NHAN_HANG" => "Đã nhận hàng",
        "HUY" => "Đã hủy",
        null or "" => "—",
        _ => status
    };

    public static byte[] BuildTheKhoTongWorkbook(
        IReadOnlyList<TheKhoTongExportRowDto> items,
        string exportedBy,
        string? searchFilter,
        DateTimeOffset exportedAtUtc,
        string warehouseScope = "ALL",
        bool isDemoSeedOnly = false)
    {
        string scope = NormalizeWarehouseScope(warehouseScope);
        return scope switch
        {
            "H1" => BuildSingleWarehouseWorkbook(items, isH1: true, exportedBy, searchFilter, exportedAtUtc, isDemoSeedOnly),
            "H2" => BuildSingleWarehouseWorkbook(items, isH1: false, exportedBy, searchFilter, exportedAtUtc, isDemoSeedOnly),
            _ => BuildCombinedWarehouseWorkbook(items, exportedBy, searchFilter, exportedAtUtc, isDemoSeedOnly)
        };
    }

    private static byte[] BuildCombinedWarehouseWorkbook(
        IReadOnlyList<TheKhoTongExportRowDto> items,
        string exportedBy,
        string? searchFilter,
        DateTimeOffset exportedAtUtc,
        bool isDemoSeedOnly)
    {
        using var ms = new MemoryStream();
        using (var doc = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook, true))
        {
            WorkbookPart wbPart = doc.AddWorkbookPart();
            wbPart.Workbook = new Workbook();

            WorkbookStylesPart stylesPart = wbPart.AddNewPart<WorkbookStylesPart>();
            stylesPart.Stylesheet = BuildStylesheet();
            stylesPart.Stylesheet.Save();

            WorksheetPart wsPart = wbPart.AddNewPart<WorksheetPart>();
            var sheetData = new SheetData();

            const string sheetName = "THE KHO TONG H1-H2";
            const int totalCols = 28; // A..AB
            DateTimeOffset vnTime = exportedAtUtc.ToOffset(VietnamUtcOffset);

            double[] colWidths =
            [
                0,
                7,   // A: STT
                18,  // B: Mã vật tư
                32,  // C: Tên vật tư
                28,  // D: Thông số kỹ thuật
                10,  // E: ĐVT
                13,  // F: Tồn kho H1
                13,  // G: Tồn kho H2
                15,  // H: Tổng tồn (H1+H2)
                11,  // I: Min H1
                11,  // J: Max H1
                11,  // K: Min H2
                11,  // L: Max H2
                15,  // M: Trạng thái tồn kho
                14,  // N: SL đang đặt (chưa về)
                17,  // O: Tình trạng đơn gần nhất
                14,  // P: H1 Vị trí
                28,  // Q: H1 Mục đích
                22,  // R: H1 Người đặt
                11,  // S: H1 Nhóm
                12,  // T: H1 Phân loại
                18,  // U: H1 Thời gian nhập
                14,  // V: H2 Vị trí
                28,  // W: H2 Mục đích
                22,  // X: H2 Người đặt
                11,  // Y: H2 Nhóm
                12,  // Z: H2 MĐ
                12,  // AA: H2 Phân loại
                18,  // AB: H2 Thời gian nhập
            ];

            // Row 1: Title Banner (A1:AB1)
            sheetData.AppendChild(BuildMergedBannerRow(
                1, totalCols,
                "BẢNG TỔNG HỢP THẺ KHO VẬT TƯ DỰ PHÒNG — NHÀ MÁY HTMV1 & HTMV2",
                StyleTitleBanner, 32));

            // Row 2: Subtitle Metadata (A2:AB2)
            string filterLabel = string.IsNullOrWhiteSpace(searchFilter)
                ? "Tất cả vật tư"
                : $"Từ khóa: \"{searchFilter.Trim()}\"";
            string sourceTag = isDemoSeedOnly ? "   |   Nguồn: Dữ liệu mẫu Demo (chưa import file thực tế)" : string.Empty;
            string subtitle =
                $"Ngày xuất: {vnTime:dd/MM/yyyy HH:mm}   |   Người xuất: {exportedBy}   |   Phạm vi: Tổng H1 & H2   |   Tổng mã VT: {items.Count.ToString("N0", CultureInfo.InvariantCulture)}   |   Bộ lọc: {filterLabel}{sourceTag}";
            sheetData.AppendChild(BuildMergedBannerRow(2, totalCols, subtitle, StyleSubtitle, 21));

            // Row 3: Thin spacer row
            sheetData.AppendChild(new Row { RowIndex = 3, Height = 8, CustomHeight = true });

            // Row 4: Group Headers (A4:H4 General | I4:O4 Định mức H1/H2 & Trạng thái | P4:U4 H1 | V4:AB4 H2)
            var groupRow = new Row { RowIndex = 4, Height = 25, CustomHeight = true };
            for (int c = 1; c <= totalCols; c++)
            {
                uint st = c <= 8 ? StyleGroupGeneral : c <= 15 ? StyleGroupStatus : c <= 21 ? StyleGroupH1 : StyleGroupH2;
                string txt = c switch
                {
                    1 => "THÔNG TIN VẬT TƯ, THÔNG SỐ KỸ THUẬT & TỒN KHO (H1 / H2)",
                    9 => "ĐỊNH MỨC MIN/MAX RIÊNG (H1 & H2), TRẠNG THÁI & ĐƠN ĐANG ĐẶT",
                    16 => "NỘI DUNG KHO H1 (HTMV1)",
                    22 => "NỘI DUNG KHO H2 (HTMV2)",
                    _ => string.Empty
                };
                groupRow.AppendChild(MakeTextCell(c, 4, txt, st));
            }
            sheetData.AppendChild(groupRow);

            // Row 5: Column Headers
            string[] headers =
            [
                "STT",
                "Mã vật tư",
                "Tên vật tư",
                "Thông số kỹ thuật",
                "ĐVT",
                "Tồn kho H1",
                "Tồn kho H2",
                "Tổng tồn\n(H1 + H2)",
                "Min\n(H1)",
                "Max\n(H1)",
                "Min\n(H2)",
                "Max\n(H2)",
                "Trạng thái\ntồn kho",
                "SL đang đặt\n(chưa về)",
                "Tình trạng đơn\ngần nhất",
                "Vị trí\n(H1)",
                "Mục đích\n(H1)",
                "Người đặt\n(H1)",
                "Nhóm\n(H1)",
                "Phân loại\n(H1)",
                "Thời gian nhập\n(H1)",
                "Vị trí\n(H2)",
                "Mục đích\n(H2)",
                "Người đặt\n(H2)",
                "Nhóm\n(H2)",
                "MĐ\n(H2)",
                "Phân loại\n(H2)",
                "Thời gian nhập\n(H2)"
            ];
            var headerRow = new Row { RowIndex = 5, Height = 30, CustomHeight = true };
            for (int c = 1; c <= totalCols; c++)
            {
                uint st = c <= 8 ? StyleColHeaderGeneral
                    : c is 9 or 10 ? StyleColHeaderH1
                    : c is 11 or 12 ? StyleColHeaderH2
                    : c <= 15 ? StyleColHeaderStatus
                    : c <= 21 ? StyleColHeaderH1
                    : StyleColHeaderH2;
                headerRow.AppendChild(MakeTextCell(c, 5, headers[c - 1], st));
            }
            sheetData.AppendChild(headerRow);

            // Data Rows
            decimal sumH1 = 0m, sumH2 = 0m, sumOpenOrders = 0m;
            uint firstDataRow = 6;
            uint currentRow = firstDataRow;

            for (int i = 0; i < items.Count; i++)
            {
                TheKhoTongExportRowDto item = items[i];
                bool odd = (i % 2) == 1;
                sumH1 += item.TonKhoH1;
                sumH2 += item.TonKhoH2;
                sumOpenOrders += item.OpenOrderQtyAll;
                decimal totalStock = item.TonKhoH1 + item.TonKhoH2;
                decimal minH1 = item.MinQtyH1 ?? item.MinQty;
                decimal maxH1 = item.MaxQtyH1 ?? item.MaxQty;
                decimal minH2 = item.MinQtyH2 ?? item.MinQty;
                decimal maxH2 = item.MaxQtyH2 ?? item.MaxQty;
                decimal combinedMin = item.MinQtyH1.HasValue || item.MinQtyH2.HasValue ? (minH1 + minH2) : item.MinQty;
                decimal combinedMax = item.MaxQtyH1.HasValue || item.MaxQtyH2.HasValue ? (maxH1 + maxH2) : item.MaxQty;
                var (statusLabel, statusStyle) = EvaluateStockStatus(totalStock, combinedMin, combinedMax);

                int maxWrapLines = Math.Max(
                    Math.Max(EstimateLines(item.TenVatTu, 30), EstimateLines(item.DacDiemKyThuat, 26)),
                    Math.Max(EstimateLines(item.H1MucDich, 26), EstimateLines(item.H2MucDich, 26)));
                double rowHeight = Math.Max(22, Math.Min(64, maxWrapLines * 15.5 + 6));

                var row = new Row { RowIndex = currentRow, Height = rowHeight, CustomHeight = true };
                int sttVal = item.Stt ?? (i + 1);

                row.AppendChild(MakeNumberCell(1, currentRow, sttVal, odd ? StyleIntCenterOdd : StyleIntCenterEven));
                row.AppendChild(MakeTextCell(2, currentRow, item.MaVatTu, odd ? StyleCodeOdd : StyleCodeEven));
                row.AppendChild(MakeTextCell(3, currentRow, item.TenVatTu, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(4, currentRow, item.DacDiemKyThuat ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(5, currentRow, item.DonVi, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeNumberCell(6, currentRow, item.TonKhoH1, odd ? StyleNumH1Odd : StyleNumH1Even));
                row.AppendChild(MakeNumberCell(7, currentRow, item.TonKhoH2, odd ? StyleNumH2Odd : StyleNumH2Even));
                row.AppendChild(MakeFormulaNumberCell(
                    8, currentRow, $"F{currentRow}+G{currentRow}", totalStock,
                    odd ? StyleNumTotalOdd : StyleNumTotalEven));

                row.AppendChild(MakeNumberCell(9, currentRow, minH1, odd ? StyleNumH1Odd : StyleNumH1Even));
                row.AppendChild(MakeNumberCell(10, currentRow, maxH1, odd ? StyleNumH1Odd : StyleNumH1Even));
                row.AppendChild(MakeNumberCell(11, currentRow, minH2, odd ? StyleNumH2Odd : StyleNumH2Even));
                row.AppendChild(MakeNumberCell(12, currentRow, maxH2, odd ? StyleNumH2Odd : StyleNumH2Even));
                row.AppendChild(MakeTextCell(13, currentRow, statusLabel, statusStyle));
                row.AppendChild(MakeNumberCell(
                    14, currentRow, item.OpenOrderQtyAll,
                    item.OpenOrderQtyAll > 0m
                        ? (odd ? StyleNumOrderOdd : StyleNumOrderEven)
                        : (odd ? StyleNumGeneralOdd : StyleNumGeneralEven)));
                row.AppendChild(MakeTextCell(
                    15, currentRow, FormatOrderStatusVi(item.LatestOpenOrderStatusAll),
                    odd ? StyleCenterOdd : StyleCenterEven));

                row.AppendChild(MakeTextCell(16, currentRow, item.H1ViTri ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(17, currentRow, item.H1MucDich ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(18, currentRow, item.H1NguoiDat ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(19, currentRow, item.H1Nhom ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(20, currentRow, item.H1PhanLoai ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(21, currentRow, FormatVnTime(item.H1ThoiGianNhap), odd ? StyleCenterOdd : StyleCenterEven));

                row.AppendChild(MakeTextCell(22, currentRow, item.H2ViTri ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(23, currentRow, item.H2MucDich ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(24, currentRow, item.H2NguoiDat ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(25, currentRow, item.H2Nhom ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(26, currentRow, item.H2Md ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(27, currentRow, item.H2PhanLoai ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(28, currentRow, FormatVnTime(item.H2ThoiGianNhap), odd ? StyleCenterOdd : StyleCenterEven));

                sheetData.AppendChild(row);

                GrowWidth(colWidths, 2, item.MaVatTu, 14, 24);
                GrowWidth(colWidths, 3, item.TenVatTu, 26, 44);
                GrowWidth(colWidths, 4, item.DacDiemKyThuat, 22, 42);
                GrowWidth(colWidths, 5, item.DonVi, 9, 14);
                GrowWidth(colWidths, 16, item.H1ViTri, 12, 20);
                GrowWidth(colWidths, 17, item.H1MucDich, 22, 38);
                GrowWidth(colWidths, 18, item.H1NguoiDat, 18, 28);
                GrowWidth(colWidths, 22, item.H2ViTri, 12, 20);
                GrowWidth(colWidths, 23, item.H2MucDich, 22, 38);
                GrowWidth(colWidths, 24, item.H2NguoiDat, 18, 28);

                currentRow++;
            }

            uint lastDataRow = items.Count > 0 ? currentRow - 1 : firstDataRow;
            uint footerRowIdx = items.Count > 0 ? currentRow : firstDataRow;

            // Summary Total Footer Row
            var footerRow = new Row { RowIndex = footerRowIdx, Height = 26, CustomHeight = true };
            string totalLabel = $"TỔNG CỘNG ({items.Count.ToString("N0", CultureInfo.InvariantCulture)} VẬT TƯ)";
            for (int c = 1; c <= totalCols; c++)
            {
                if (c == 1)
                    footerRow.AppendChild(MakeTextCell(c, footerRowIdx, totalLabel, StyleFooterLabel));
                else if (c <= 5)
                    footerRow.AppendChild(MakeTextCell(c, footerRowIdx, string.Empty, StyleFooterLabel));
                else if (c == 6)
                    footerRow.AppendChild(items.Count > 0
                        ? MakeFormulaNumberCell(6, footerRowIdx, $"SUM(F{firstDataRow}:F{lastDataRow})", sumH1, StyleFooterNumH1)
                        : MakeNumberCell(6, footerRowIdx, 0m, StyleFooterNumH1));
                else if (c == 7)
                    footerRow.AppendChild(items.Count > 0
                        ? MakeFormulaNumberCell(7, footerRowIdx, $"SUM(G{firstDataRow}:G{lastDataRow})", sumH2, StyleFooterNumH2)
                        : MakeNumberCell(7, footerRowIdx, 0m, StyleFooterNumH2));
                else if (c == 8)
                    footerRow.AppendChild(items.Count > 0
                        ? MakeFormulaNumberCell(8, footerRowIdx, $"SUM(H{firstDataRow}:H{lastDataRow})", sumH1 + sumH2, StyleFooterNum)
                        : MakeNumberCell(8, footerRowIdx, 0m, StyleFooterNum));
                else if (c == 14)
                    footerRow.AppendChild(items.Count > 0
                        ? MakeFormulaNumberCell(14, footerRowIdx, $"SUM(N{firstDataRow}:N{lastDataRow})", sumOpenOrders, StyleFooterNumOrder)
                        : MakeNumberCell(14, footerRowIdx, 0m, StyleFooterNumOrder));
                else
                    footerRow.AppendChild(MakeTextCell(c, footerRowIdx, string.Empty, StyleFooterEmpty));
            }
            sheetData.AppendChild(footerRow);

            var mergeCells = new MergeCells(
                new MergeCell { Reference = "A1:AB1" },
                new MergeCell { Reference = "A2:AB2" },
                new MergeCell { Reference = "A4:H4" },
                new MergeCell { Reference = "I4:O4" },
                new MergeCell { Reference = "P4:U4" },
                new MergeCell { Reference = "V4:AB4" },
                new MergeCell { Reference = $"A{footerRowIdx}:E{footerRowIdx}" });

            FinalizeSingleSheetWorkbook(wbPart, wsPart, sheetData, colWidths, totalCols, sheetName, lastDataRow, items.Count > 0, mergeCells);
        }

        return ms.ToArray();
    }

    private static byte[] BuildSingleWarehouseWorkbook(
        IReadOnlyList<TheKhoTongExportRowDto> items,
        bool isH1,
        string exportedBy,
        string? searchFilter,
        DateTimeOffset exportedAtUtc,
        bool isDemoSeedOnly)
    {
        using var ms = new MemoryStream();
        using (var doc = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook, true))
        {
            WorkbookPart wbPart = doc.AddWorkbookPart();
            wbPart.Workbook = new Workbook();

            WorkbookStylesPart stylesPart = wbPart.AddNewPart<WorkbookStylesPart>();
            stylesPart.Stylesheet = BuildStylesheet();
            stylesPart.Stylesheet.Save();

            WorksheetPart wsPart = wbPart.AddNewPart<WorksheetPart>();
            var sheetData = new SheetData();

            string sheetName = isH1 ? "THE KHO H1 - HTMV1" : "THE KHO H2 - HTMV2";
            string whCode = isH1 ? "H1" : "H2";
            string plantName = isH1 ? "NHÀ MÁY HTMV1 (KHO H1)" : "NHÀ MÁY HTMV2 (KHO H2)";
            int totalCols = isH1 ? 18 : 19; // H1: A..R | H2: A..S
            DateTimeOffset vnTime = exportedAtUtc.ToOffset(VietnamUtcOffset);

            double[] colWidths = isH1
                ? [0, 7, 18, 32, 28, 10, 14, 14, 12, 12, 15, 14, 17, 14, 28, 22, 11, 12, 18]
                : [0, 7, 18, 32, 28, 10, 14, 14, 12, 12, 15, 14, 17, 14, 28, 22, 11, 12, 12, 18];

            string lastColLetter = ColumnLetter(totalCols);

            // Row 1: Title Banner
            sheetData.AppendChild(BuildMergedBannerRow(
                1, totalCols,
                $"THẺ KHO VẬT TƯ DỰ PHÒNG — {plantName}",
                StyleTitleBanner, 32));

            // Row 2: Subtitle Metadata
            string filterLabel = string.IsNullOrWhiteSpace(searchFilter)
                ? "Tất cả vật tư"
                : $"Từ khóa: \"{searchFilter.Trim()}\"";
            string sourceTag = isDemoSeedOnly ? "   |   Nguồn: Dữ liệu mẫu Demo (chưa import file thực tế)" : string.Empty;
            string subtitle =
                $"Ngày xuất: {vnTime:dd/MM/yyyy HH:mm}   |   Người xuất: {exportedBy}   |   Phạm vi: Chỉ Kho {whCode}   |   Tổng mã VT: {items.Count.ToString("N0", CultureInfo.InvariantCulture)}   |   Bộ lọc: {filterLabel}{sourceTag}";
            sheetData.AppendChild(BuildMergedBannerRow(2, totalCols, subtitle, StyleSubtitle, 21));

            // Row 3: Spacer
            sheetData.AppendChild(new Row { RowIndex = 3, Height = 8, CustomHeight = true });

            // Row 4: Group Headers (A4:G4 Thông tin & TSKT | H4:L4 Định mức riêng & Trạng thái | M4.. Nội dung H1/H2)
            uint whGroupStyle = isH1 ? StyleGroupH1 : StyleGroupH2;
            uint whColStyle = isH1 ? StyleColHeaderH1 : StyleColHeaderH2;
            var groupRow = new Row { RowIndex = 4, Height = 25, CustomHeight = true };
            for (int c = 1; c <= totalCols; c++)
            {
                uint st = c <= 7 ? StyleGroupGeneral : c <= 12 ? StyleGroupStatus : whGroupStyle;
                string txt = c switch
                {
                    1 => $"THÔNG TIN VẬT TƯ, THÔNG SỐ KỸ THUẬT & TỒN KHO {whCode}",
                    8 => $"ĐỊNH MỨC RIÊNG {whCode}, TRẠNG THÁI & ĐƠN ĐANG ĐẶT ({whCode})",
                    13 => isH1 ? "NỘI DUNG KHO H1 (HTMV1)" : "NỘI DUNG KHO H2 (HTMV2)",
                    _ => string.Empty
                };
                groupRow.AppendChild(MakeTextCell(c, 4, txt, st));
            }
            sheetData.AppendChild(groupRow);

            // Row 5: Column Headers
            string[] headers = isH1
                ? [
                    "STT", "Mã vật tư", "Tên vật tư", "Thông số kỹ thuật", "ĐVT", "Tồn kho H1", "Tổng tồn\n(H1 + H2)",
                    "Định mức\nMin (H1)", "Định mức\nMax (H1)", "Trạng thái\ntồn H1", "SL đang đặt\nKho H1", "Tình trạng đơn\nKho H1",
                    "Vị trí\n(H1)", "Mục đích\n(H1)", "Người đặt\n(H1)", "Nhóm\n(H1)", "Phân loại\n(H1)", "Thời gian nhập\n(H1)"
                  ]
                : [
                    "STT", "Mã vật tư", "Tên vật tư", "Thông số kỹ thuật", "ĐVT", "Tồn kho H2", "Tổng tồn\n(H1 + H2)",
                    "Định mức\nMin (H2)", "Định mức\nMax (H2)", "Trạng thái\ntồn H2", "SL đang đặt\nKho H2", "Tình trạng đơn\nKho H2",
                    "Vị trí\n(H2)", "Mục đích\n(H2)", "Người đặt\n(H2)", "Nhóm\n(H2)", "MĐ\n(H2)", "Phân loại\n(H2)", "Thời gian nhập\n(H2)"
                  ];

            var headerRow = new Row { RowIndex = 5, Height = 30, CustomHeight = true };
            for (int c = 1; c <= totalCols; c++)
            {
                uint st = c <= 7 ? StyleColHeaderGeneral : c <= 12 ? StyleColHeaderStatus : whColStyle;
                headerRow.AppendChild(MakeTextCell(c, 5, headers[c - 1], st));
            }
            sheetData.AppendChild(headerRow);

            // Data Rows
            decimal sumWh = 0m, sumTotal = 0m, sumOpen = 0m;
            uint firstDataRow = 6;
            uint currentRow = firstDataRow;

            for (int i = 0; i < items.Count; i++)
            {
                TheKhoTongExportRowDto item = items[i];
                bool odd = (i % 2) == 1;
                decimal whStock = isH1 ? item.TonKhoH1 : item.TonKhoH2;
                decimal whMin = isH1 ? (item.MinQtyH1 ?? item.MinQty) : (item.MinQtyH2 ?? item.MinQty);
                decimal whMax = isH1 ? (item.MaxQtyH1 ?? item.MaxQty) : (item.MaxQtyH2 ?? item.MaxQty);
                decimal totalStock = item.TonKhoH1 + item.TonKhoH2;
                decimal openQty = isH1 ? item.OpenOrderQtyH1 : item.OpenOrderQtyH2;
                string? openStatus = isH1 ? item.LatestOpenOrderStatusH1 : item.LatestOpenOrderStatusH2;
                sumWh += whStock;
                sumTotal += totalStock;
                sumOpen += openQty;

                var (statusLabel, statusStyle) = EvaluateStockStatus(whStock, whMin, whMax);

                string? mucDich = isH1 ? item.H1MucDich : item.H2MucDich;
                int maxWrapLines = Math.Max(
                    Math.Max(EstimateLines(item.TenVatTu, 30), EstimateLines(item.DacDiemKyThuat, 26)),
                    EstimateLines(mucDich, 26));
                double rowHeight = Math.Max(22, Math.Min(64, maxWrapLines * 15.5 + 6));

                var row = new Row { RowIndex = currentRow, Height = rowHeight, CustomHeight = true };
                int sttVal = item.Stt ?? (i + 1);

                row.AppendChild(MakeNumberCell(1, currentRow, sttVal, odd ? StyleIntCenterOdd : StyleIntCenterEven));
                row.AppendChild(MakeTextCell(2, currentRow, item.MaVatTu, odd ? StyleCodeOdd : StyleCodeEven));
                row.AppendChild(MakeTextCell(3, currentRow, item.TenVatTu, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(4, currentRow, item.DacDiemKyThuat ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(5, currentRow, item.DonVi, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeNumberCell(
                    6, currentRow, whStock,
                    isH1 ? (odd ? StyleNumH1Odd : StyleNumH1Even) : (odd ? StyleNumH2Odd : StyleNumH2Even)));
                row.AppendChild(MakeNumberCell(7, currentRow, totalStock, odd ? StyleNumTotalOdd : StyleNumTotalEven));
                row.AppendChild(MakeNumberCell(8, currentRow, whMin, odd ? StyleNumGeneralOdd : StyleNumGeneralEven));
                row.AppendChild(MakeNumberCell(9, currentRow, whMax, odd ? StyleNumGeneralOdd : StyleNumGeneralEven));
                row.AppendChild(MakeTextCell(10, currentRow, statusLabel, statusStyle));
                row.AppendChild(MakeNumberCell(
                    11, currentRow, openQty,
                    openQty > 0m ? (odd ? StyleNumOrderOdd : StyleNumOrderEven) : (odd ? StyleNumGeneralOdd : StyleNumGeneralEven)));
                row.AppendChild(MakeTextCell(12, currentRow, FormatOrderStatusVi(openStatus), odd ? StyleCenterOdd : StyleCenterEven));

                if (isH1)
                {
                    row.AppendChild(MakeTextCell(13, currentRow, item.H1ViTri ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                    row.AppendChild(MakeTextCell(14, currentRow, item.H1MucDich ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                    row.AppendChild(MakeTextCell(15, currentRow, item.H1NguoiDat ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                    row.AppendChild(MakeTextCell(16, currentRow, item.H1Nhom ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                    row.AppendChild(MakeTextCell(17, currentRow, item.H1PhanLoai ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                    row.AppendChild(MakeTextCell(18, currentRow, FormatVnTime(item.H1ThoiGianNhap), odd ? StyleCenterOdd : StyleCenterEven));
                    GrowWidth(colWidths, 13, item.H1ViTri, 12, 20);
                    GrowWidth(colWidths, 14, item.H1MucDich, 22, 38);
                    GrowWidth(colWidths, 15, item.H1NguoiDat, 18, 28);
                }
                else
                {
                    row.AppendChild(MakeTextCell(13, currentRow, item.H2ViTri ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                    row.AppendChild(MakeTextCell(14, currentRow, item.H2MucDich ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                    row.AppendChild(MakeTextCell(15, currentRow, item.H2NguoiDat ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                    row.AppendChild(MakeTextCell(16, currentRow, item.H2Nhom ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                    row.AppendChild(MakeTextCell(17, currentRow, item.H2Md ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                    row.AppendChild(MakeTextCell(18, currentRow, item.H2PhanLoai ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                    row.AppendChild(MakeTextCell(19, currentRow, FormatVnTime(item.H2ThoiGianNhap), odd ? StyleCenterOdd : StyleCenterEven));
                    GrowWidth(colWidths, 13, item.H2ViTri, 12, 20);
                    GrowWidth(colWidths, 14, item.H2MucDich, 22, 38);
                    GrowWidth(colWidths, 15, item.H2NguoiDat, 18, 28);
                }

                sheetData.AppendChild(row);

                GrowWidth(colWidths, 2, item.MaVatTu, 14, 24);
                GrowWidth(colWidths, 3, item.TenVatTu, 26, 44);
                GrowWidth(colWidths, 4, item.DacDiemKyThuat, 22, 42);
                GrowWidth(colWidths, 5, item.DonVi, 9, 14);

                currentRow++;
            }

            uint lastDataRow = items.Count > 0 ? currentRow - 1 : firstDataRow;
            uint footerRowIdx = items.Count > 0 ? currentRow : firstDataRow;

            var footerRow = new Row { RowIndex = footerRowIdx, Height = 26, CustomHeight = true };
            string totalLabel = $"TỔNG CỘNG KHO {whCode} ({items.Count.ToString("N0", CultureInfo.InvariantCulture)} VẬT TƯ)";
            uint whFooterStyle = isH1 ? StyleFooterNumH1 : StyleFooterNumH2;

            for (int c = 1; c <= totalCols; c++)
            {
                if (c == 1)
                    footerRow.AppendChild(MakeTextCell(c, footerRowIdx, totalLabel, StyleFooterLabel));
                else if (c <= 5)
                    footerRow.AppendChild(MakeTextCell(c, footerRowIdx, string.Empty, StyleFooterLabel));
                else if (c == 6)
                    footerRow.AppendChild(items.Count > 0
                        ? MakeFormulaNumberCell(6, footerRowIdx, $"SUM(F{firstDataRow}:F{lastDataRow})", sumWh, whFooterStyle)
                        : MakeNumberCell(6, footerRowIdx, 0m, whFooterStyle));
                else if (c == 7)
                    footerRow.AppendChild(items.Count > 0
                        ? MakeFormulaNumberCell(7, footerRowIdx, $"SUM(G{firstDataRow}:G{lastDataRow})", sumTotal, StyleFooterNum)
                        : MakeNumberCell(7, footerRowIdx, 0m, StyleFooterNum));
                else if (c == 11)
                    footerRow.AppendChild(items.Count > 0
                        ? MakeFormulaNumberCell(11, footerRowIdx, $"SUM(K{firstDataRow}:K{lastDataRow})", sumOpen, StyleFooterNumOrder)
                        : MakeNumberCell(11, footerRowIdx, 0m, StyleFooterNumOrder));
                else
                    footerRow.AppendChild(MakeTextCell(c, footerRowIdx, string.Empty, StyleFooterEmpty));
            }
            sheetData.AppendChild(footerRow);

            var mergeCells = new MergeCells(
                new MergeCell { Reference = $"A1:{lastColLetter}1" },
                new MergeCell { Reference = $"A2:{lastColLetter}2" },
                new MergeCell { Reference = "A4:G4" },
                new MergeCell { Reference = "H4:L4" },
                new MergeCell { Reference = $"M4:{lastColLetter}4" },
                new MergeCell { Reference = $"A{footerRowIdx}:E{footerRowIdx}" });

            FinalizeSingleSheetWorkbook(wbPart, wsPart, sheetData, colWidths, totalCols, sheetName, lastDataRow, items.Count > 0, mergeCells);
        }

        return ms.ToArray();
    }

    public static byte[] BuildBelowMinWorkbook(
        IReadOnlyList<SparePartOverviewItemDto> items,
        string exportedBy,
        string? searchFilter,
        string? workshopFilter,
        DateTimeOffset exportedAtUtc,
        string warehouseScope = "ALL")
    {
        string scope = NormalizeWarehouseScope(warehouseScope);
        bool h2First = scope == "H2";
        using var ms = new MemoryStream();
        using (var doc = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook, true))
        {
            WorkbookPart wbPart = doc.AddWorkbookPart();
            wbPart.Workbook = new Workbook();

            WorkbookStylesPart stylesPart = wbPart.AddNewPart<WorkbookStylesPart>();
            stylesPart.Stylesheet = BuildStylesheet();
            stylesPart.Stylesheet.Save();

            WorksheetPart wsPart = wbPart.AddNewPart<WorksheetPart>();
            var sheetData = new SheetData();

            string sheetName = scope switch
            {
                "H1" => "DUOI MIN - KHO H1",
                "H2" => "DUOI MIN - KHO H2",
                _ => "VAT TU DUOI MIN"
            };
            const int totalCols = 14; // A..N
            DateTimeOffset vnTime = exportedAtUtc.ToOffset(VietnamUtcOffset);

            double[] colWidths =
            [
                0,
                7,   // A: STT
                18,  // B: Mã vật tư
                32,  // C: Tên vật tư
                28,  // D: Thông số kỹ thuật
                10,  // E: ĐVT
                16,  // F: Nhà SX
                20,  // G: Xưởng sử dụng
                13,  // H: Tồn kho H1 (hoặc H2 khi xuất H2)
                13,  // I: Tồn kho H2 (hoặc H1 khi xuất H2)
                14,  // J: Tổng tồn
                13,  // K: Định mức Min
                13,  // L: Định mức Max
                14,  // M: Chênh lệch Min
                16,  // N: SL gợi ý cần đặt
            ];

            string scopeTitle = scope switch
            {
                "H1" => "KHO H1 (HTMV1)",
                "H2" => "KHO H2 (HTMV2)",
                _ => "HTMV1 & HTMV2"
            };
            sheetData.AppendChild(BuildMergedBannerRow(
                1, totalCols,
                $"DANH SÁCH VẬT TƯ TỒN KHO DƯỚI ĐỊNH MỨC MIN — {scopeTitle}",
                StyleTitleBanner, 32));

            string filterDesc = string.IsNullOrWhiteSpace(workshopFilter)
                ? "Tất cả xưởng (BS..ES)"
                : $"Xưởng {workshopFilter.Trim().ToUpperInvariant()}";
            if (!string.IsNullOrWhiteSpace(searchFilter))
            {
                filterDesc += $" • Từ khóa: \"{searchFilter.Trim()}\"";
            }

            string scopeLabel = scope switch
            {
                "H1" => "Kho H1 (HTMV1)",
                "H2" => "Kho H2 (HTMV2)",
                _ => "Tổng H1 & H2"
            };
            string subtitle =
                $"Ngày xuất: {vnTime:dd/MM/yyyy HH:mm}   |   Người xuất: {exportedBy}   |   Phạm vi: {scopeLabel}   |   Tổng mã dưới Min: {items.Count.ToString("N0", CultureInfo.InvariantCulture)}   |   Bộ lọc: {filterDesc}";
            sheetData.AppendChild(BuildMergedBannerRow(2, totalCols, subtitle, StyleSubtitle, 21));

            sheetData.AppendChild(new Row { RowIndex = 3, Height = 8, CustomHeight = true });

            var groupRow = new Row { RowIndex = 4, Height = 25, CustomHeight = true };
            for (int c = 1; c <= totalCols; c++)
            {
                uint st = c <= 7 ? StyleGroupGeneral : c <= 10 ? (h2First ? StyleGroupH2 : StyleGroupH1) : StyleGroupStatus;
                string txt = c switch
                {
                    1 => "THÔNG TIN VẬT TƯ, THÔNG SỐ KỸ THUẬT & XƯỞNG SỬ DỤNG",
                    8 => h2First ? "TỒN KHO HIỆN TẠI (H2 → H1)" : "TỒN KHO HIỆN TẠI (H1 → H2)",
                    11 => "ĐỊNH MỨC MIN/MAX & ĐỀ XUẤT ĐẶT HÀNG",
                    _ => string.Empty
                };
                groupRow.AppendChild(MakeTextCell(c, 4, txt, st));
            }
            sheetData.AppendChild(groupRow);

            string[] headers =
            [
                "STT",
                "Mã vật tư",
                "Tên vật tư",
                "Thông số kỹ thuật",
                "ĐVT",
                "Nhà sản xuất",
                "Xưởng sử dụng",
                h2First ? "Tồn kho H2" : "Tồn kho H1",
                h2First ? "Tồn kho H1" : "Tồn kho H2",
                h2First ? "Tổng tồn\n(H2 + H1)" : "Tổng tồn\n(H1 + H2)",
                "Định mức\nMin",
                "Định mức\nMax",
                "Chênh lệch\nso với Min",
                "SL gợi ý\ncần đặt"
            ];
            var headerRow = new Row { RowIndex = 5, Height = 30, CustomHeight = true };
            for (int c = 1; c <= totalCols; c++)
            {
                uint st = c <= 7 ? StyleColHeaderGeneral
                    : c == 8 ? (h2First ? StyleColHeaderH2 : StyleColHeaderH1)
                    : c == 9 ? (h2First ? StyleColHeaderH1 : StyleColHeaderH2)
                    : c == 10 ? StyleColHeaderGeneral
                    : StyleColHeaderStatus;
                headerRow.AppendChild(MakeTextCell(c, 5, headers[c - 1], st));
            }
            sheetData.AppendChild(headerRow);

            decimal sumFirst = 0m, sumSecond = 0m, sumSuggested = 0m;
            uint firstDataRow = 6;
            uint currentRow = firstDataRow;

            for (int i = 0; i < items.Count; i++)
            {
                SparePartOverviewItemDto item = items[i];
                bool odd = (i % 2) == 1;
                decimal firstStock = h2First ? item.TonKhoH2 : item.TonKhoH1;
                decimal secondStock = h2First ? item.TonKhoH1 : item.TonKhoH2;
                sumFirst += firstStock;
                sumSecond += secondStock;
                sumSuggested += item.SuggestedOrderQty;

                int lines = Math.Max(1, Math.Max(EstimateLines(item.TenVatTu, 30), EstimateLines(item.DacDiemKyThuat, 26)));
                double rowHeight = Math.Max(22, Math.Min(56, lines * 15.5 + 6));
                var row = new Row { RowIndex = currentRow, Height = rowHeight, CustomHeight = true };

                row.AppendChild(MakeNumberCell(1, currentRow, item.Stt ?? (i + 1), odd ? StyleIntCenterOdd : StyleIntCenterEven));
                row.AppendChild(MakeTextCell(2, currentRow, item.MaVatTu, odd ? StyleCodeOdd : StyleCodeEven));
                row.AppendChild(MakeTextCell(3, currentRow, item.TenVatTu, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(4, currentRow, item.DacDiemKyThuat ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(5, currentRow, item.DonVi, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(6, currentRow, item.NhaSanXuat ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(7, currentRow, item.DanhSachXuong ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeNumberCell(
                    8, currentRow, firstStock,
                    h2First ? (odd ? StyleNumH2Odd : StyleNumH2Even) : (odd ? StyleNumH1Odd : StyleNumH1Even)));
                row.AppendChild(MakeNumberCell(
                    9, currentRow, secondStock,
                    h2First ? (odd ? StyleNumH1Odd : StyleNumH1Even) : (odd ? StyleNumH2Odd : StyleNumH2Even)));
                row.AppendChild(MakeFormulaNumberCell(
                    10, currentRow, $"H{currentRow}+I{currentRow}", item.TongTonKho,
                    odd ? StyleNumTotalOdd : StyleNumTotalEven));
                row.AppendChild(MakeNumberCell(11, currentRow, item.MinQty, odd ? StyleNumGeneralOdd : StyleNumGeneralEven));
                row.AppendChild(MakeNumberCell(12, currentRow, item.MaxQty, odd ? StyleNumGeneralOdd : StyleNumGeneralEven));
                row.AppendChild(MakeFormulaNumberCell(
                    13, currentRow, $"J{currentRow}-K{currentRow}", item.ChenhLechMin,
                    odd ? StyleNumDangerOdd : StyleNumDangerEven));
                row.AppendChild(MakeFormulaNumberCell(
                    14, currentRow, $"MAX(0,K{currentRow}-J{currentRow})", item.SuggestedOrderQty,
                    odd ? StyleNumSuccessOdd : StyleNumSuccessEven));

                sheetData.AppendChild(row);

                GrowWidth(colWidths, 2, item.MaVatTu, 14, 24);
                GrowWidth(colWidths, 3, item.TenVatTu, 26, 44);
                GrowWidth(colWidths, 4, item.DacDiemKyThuat, 22, 40);
                GrowWidth(colWidths, 6, item.NhaSanXuat, 13, 22);
                GrowWidth(colWidths, 7, item.DanhSachXuong, 16, 26);

                currentRow++;
            }

            uint lastDataRow = items.Count > 0 ? currentRow - 1 : firstDataRow;
            uint footerRowIdx = items.Count > 0 ? currentRow : firstDataRow;

            var footerRow = new Row { RowIndex = footerRowIdx, Height = 26, CustomHeight = true };
            string totalLabel = $"TỔNG CỘNG ({items.Count.ToString("N0", CultureInfo.InvariantCulture)} MÃ DƯỚI MIN)";
            uint firstFooterStyle = h2First ? StyleFooterNumH2 : StyleFooterNumH1;
            uint secondFooterStyle = h2First ? StyleFooterNumH1 : StyleFooterNumH2;
            for (int c = 1; c <= totalCols; c++)
            {
                if (c == 1)
                    footerRow.AppendChild(MakeTextCell(c, footerRowIdx, totalLabel, StyleFooterLabel));
                else if (c <= 7)
                    footerRow.AppendChild(MakeTextCell(c, footerRowIdx, string.Empty, StyleFooterLabel));
                else if (c == 8)
                    footerRow.AppendChild(items.Count > 0
                        ? MakeFormulaNumberCell(8, footerRowIdx, $"SUM(H{firstDataRow}:H{lastDataRow})", sumFirst, firstFooterStyle)
                        : MakeNumberCell(8, footerRowIdx, 0m, firstFooterStyle));
                else if (c == 9)
                    footerRow.AppendChild(items.Count > 0
                        ? MakeFormulaNumberCell(9, footerRowIdx, $"SUM(I{firstDataRow}:I{lastDataRow})", sumSecond, secondFooterStyle)
                        : MakeNumberCell(9, footerRowIdx, 0m, secondFooterStyle));
                else if (c == 10)
                    footerRow.AppendChild(items.Count > 0
                        ? MakeFormulaNumberCell(10, footerRowIdx, $"SUM(J{firstDataRow}:J{lastDataRow})", sumFirst + sumSecond, StyleFooterNum)
                        : MakeNumberCell(10, footerRowIdx, 0m, StyleFooterNum));
                else if (c == 14)
                    footerRow.AppendChild(items.Count > 0
                        ? MakeFormulaNumberCell(14, footerRowIdx, $"SUM(N{firstDataRow}:N{lastDataRow})", sumSuggested, StyleFooterNumSuccess)
                        : MakeNumberCell(14, footerRowIdx, 0m, StyleFooterNumSuccess));
                else
                    footerRow.AppendChild(MakeTextCell(c, footerRowIdx, string.Empty, StyleFooterEmpty));
            }
            sheetData.AppendChild(footerRow);

            var mergeCells = new MergeCells(
                new MergeCell { Reference = "A1:N1" },
                new MergeCell { Reference = "A2:N2" },
                new MergeCell { Reference = "A4:G4" },
                new MergeCell { Reference = "H4:J4" },
                new MergeCell { Reference = "K4:N4" },
                new MergeCell { Reference = $"A{footerRowIdx}:G{footerRowIdx}" });

            FinalizeSingleSheetWorkbook(wbPart, wsPart, sheetData, colWidths, totalCols, sheetName, lastDataRow, items.Count > 0, mergeCells);
        }

        return ms.ToArray();
    }

    public static byte[] BuildPendingMinMaxWorkbook(
        IReadOnlyList<PendingMinMaxMaterialDto> items,
        string exportedBy,
        string? searchFilter,
        string warehouseScope,
        DateTimeOffset exportedAtUtc)
    {
        string scope = NormalizeWarehouseScope(warehouseScope);
        bool h2First = scope == "H2";
        using var ms = new MemoryStream();
        using (var doc = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook, true))
        {
            WorkbookPart wbPart = doc.AddWorkbookPart();
            wbPart.Workbook = new Workbook();

            WorkbookStylesPart stylesPart = wbPart.AddNewPart<WorkbookStylesPart>();
            stylesPart.Stylesheet = BuildStylesheet();
            stylesPart.Stylesheet.Save();

            WorksheetPart wsPart = wbPart.AddNewPart<WorksheetPart>();
            var sheetData = new SheetData();

            string sheetName = scope switch
            {
                "H1" => "BO SUNG MIN MAX H1",
                "H2" => "BO SUNG MIN MAX H2",
                _ => "BO SUNG MIN MAX"
            };
            const int totalCols = 13; // A..M
            DateTimeOffset vnTime = exportedAtUtc.ToOffset(VietnamUtcOffset);

            double[] colWidths =
            [
                0,
                7,   // A: STT
                10,  // B: Kho
                18,  // C: Mã vật tư
                32,  // D: Tên vật tư
                30,  // E: Thông số kỹ thuật
                10,  // F: ĐVT
                16,  // G: Nhà SX
                18,  // H: Xưởng sử dụng
                13,  // I: Tồn H1 (hoặc H2 khi xuất H2)
                13,  // J: Tồn H2 (hoặc H1 khi xuất H2)
                15,  // K: Min cần bổ sung
                15,  // L: Max cần bổ sung
                22,  // M: Ghi chú
            ];

            string scopeTitle = scope switch
            {
                "H1" => "KHO H1 (HTMV1)",
                "H2" => "KHO H2 (HTMV2)",
                _ => "KHO H1 & H2"
            };
            sheetData.AppendChild(BuildMergedBannerRow(
                1, totalCols,
                $"DANH SÁCH VẬT TƯ CHỜ BỔ SUNG ĐỊNH MỨC MIN / MAX — {scopeTitle}",
                StyleTitleBanner, 32));

            string filterLabel = string.IsNullOrWhiteSpace(searchFilter)
                ? "Tất cả vật tư thiếu Min/Max (ô bỏ trống)"
                : $"Từ khóa: \"{searchFilter.Trim()}\"";
            string subtitle =
                $"Ngày xuất: {vnTime:dd/MM/yyyy HH:mm}   |   Người xuất: {exportedBy}   |   Phạm vi: {scopeTitle}   |   Tổng mã chờ bổ sung: {items.Count.ToString("N0", CultureInfo.InvariantCulture)}   |   Bộ lọc: {filterLabel}";
            sheetData.AppendChild(BuildMergedBannerRow(2, totalCols, subtitle, StyleSubtitle, 21));

            sheetData.AppendChild(new Row { RowIndex = 3, Height = 8, CustomHeight = true });

            var groupRow = new Row { RowIndex = 4, Height = 25, CustomHeight = true };
            for (int c = 1; c <= totalCols; c++)
            {
                uint st = c <= 8 ? StyleGroupGeneral : c <= 10 ? (h2First ? StyleGroupH2 : StyleGroupH1) : StyleGroupStatus;
                string txt = c switch
                {
                    1 => "THÔNG TIN VẬT TƯ & THÔNG SỐ KỸ THUẬT",
                    9 => h2First ? "TỒN KHO (H2 → H1)" : "TỒN KHO (H1 → H2)",
                    11 => "ĐỊNH MỨC MIN / MAX CẦN BỔ SUNG",
                    _ => string.Empty
                };
                groupRow.AppendChild(MakeTextCell(c, 4, txt, st));
            }
            sheetData.AppendChild(groupRow);

            string[] headers =
            [
                "STT",
                "Kho",
                "Mã vật tư",
                "Tên vật tư",
                "Thông số kỹ thuật",
                "ĐVT",
                "Nhà sản xuất",
                "Xưởng sử dụng",
                h2First ? "Tồn kho H2" : "Tồn kho H1",
                h2First ? "Tồn kho H1" : "Tồn kho H2",
                "Định mức Min\n(cần bổ sung)",
                "Định mức Max\n(cần bổ sung)",
                "Ghi chú"
            ];
            var headerRow = new Row { RowIndex = 5, Height = 30, CustomHeight = true };
            for (int c = 1; c <= totalCols; c++)
            {
                uint st = c <= 8 ? StyleColHeaderGeneral
                    : c == 9 ? (h2First ? StyleColHeaderH2 : StyleColHeaderH1)
                    : c == 10 ? (h2First ? StyleColHeaderH1 : StyleColHeaderH2)
                    : StyleColHeaderStatus;
                headerRow.AppendChild(MakeTextCell(c, 5, headers[c - 1], st));
            }
            sheetData.AppendChild(headerRow);

            decimal sumFirst = 0m, sumSecond = 0m;
            uint firstDataRow = 6;
            uint currentRow = firstDataRow;

            for (int i = 0; i < items.Count; i++)
            {
                PendingMinMaxMaterialDto item = items[i];
                bool odd = (i % 2) == 1;
                decimal firstStock = h2First ? item.TonKhoH2 : item.TonKhoH1;
                decimal secondStock = h2First ? item.TonKhoH1 : item.TonKhoH2;
                sumFirst += firstStock;
                sumSecond += secondStock;

                int lines = Math.Max(1, Math.Max(EstimateLines(item.TenVatTu, 30), EstimateLines(item.DacDiemKyThuat, 28)));
                double rowHeight = Math.Max(22, Math.Min(60, lines * 15.5 + 6));
                var row = new Row { RowIndex = currentRow, Height = rowHeight, CustomHeight = true };

                row.AppendChild(MakeNumberCell(1, currentRow, i + 1, odd ? StyleIntCenterOdd : StyleIntCenterEven));
                row.AppendChild(MakeTextCell(2, currentRow, $"Kho {item.PlantCode}", odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(3, currentRow, item.MaVatTu, odd ? StyleCodeOdd : StyleCodeEven));
                row.AppendChild(MakeTextCell(4, currentRow, item.TenVatTu, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(5, currentRow, item.DacDiemKyThuat ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(6, currentRow, item.DonVi, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(7, currentRow, item.NhaSanXuat ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(8, currentRow, item.XuongSuDung ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeNumberCell(
                    9, currentRow, firstStock,
                    h2First ? (odd ? StyleNumH2Odd : StyleNumH2Even) : (odd ? StyleNumH1Odd : StyleNumH1Even)));
                row.AppendChild(MakeNumberCell(
                    10, currentRow, secondStock,
                    h2First ? (odd ? StyleNumH1Odd : StyleNumH1Even) : (odd ? StyleNumH2Odd : StyleNumH2Even)));
                if (item.ExistingMinQty.HasValue)
                    row.AppendChild(MakeNumberCell(11, currentRow, item.ExistingMinQty.Value, odd ? StyleNumGeneralOdd : StyleNumGeneralEven));
                else
                    row.AppendChild(MakeTextCell(11, currentRow, string.Empty, StyleStatusBelowMin));

                if (item.ExistingMaxQty.HasValue)
                    row.AppendChild(MakeNumberCell(12, currentRow, item.ExistingMaxQty.Value, odd ? StyleNumGeneralOdd : StyleNumGeneralEven));
                else
                    row.AppendChild(MakeTextCell(12, currentRow, string.Empty, StyleStatusBelowMin));

                row.AppendChild(MakeTextCell(13, currentRow, item.Note ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));

                sheetData.AppendChild(row);
                GrowWidth(colWidths, 3, item.MaVatTu, 14, 24);
                GrowWidth(colWidths, 4, item.TenVatTu, 26, 44);
                GrowWidth(colWidths, 5, item.DacDiemKyThuat, 24, 44);
                currentRow++;
            }

            uint lastDataRow = items.Count > 0 ? currentRow - 1 : firstDataRow;
            uint footerRowIdx = items.Count > 0 ? currentRow : firstDataRow;
            var footerRow = new Row { RowIndex = footerRowIdx, Height = 26, CustomHeight = true };
            string totalLabel = $"TỔNG CỘNG ({items.Count.ToString("N0", CultureInfo.InvariantCulture)} MÃ CHỜ BỔ SUNG MIN/MAX)";
            uint firstFooterStyle = h2First ? StyleFooterNumH2 : StyleFooterNumH1;
            uint secondFooterStyle = h2First ? StyleFooterNumH1 : StyleFooterNumH2;

            for (int c = 1; c <= totalCols; c++)
            {
                if (c == 1)
                    footerRow.AppendChild(MakeTextCell(c, footerRowIdx, totalLabel, StyleFooterLabel));
                else if (c <= 8)
                    footerRow.AppendChild(MakeTextCell(c, footerRowIdx, string.Empty, StyleFooterLabel));
                else if (c == 9)
                    footerRow.AppendChild(items.Count > 0
                        ? MakeFormulaNumberCell(9, footerRowIdx, $"SUM(I{firstDataRow}:I{lastDataRow})", sumFirst, firstFooterStyle)
                        : MakeNumberCell(9, footerRowIdx, 0m, firstFooterStyle));
                else if (c == 10)
                    footerRow.AppendChild(items.Count > 0
                        ? MakeFormulaNumberCell(10, footerRowIdx, $"SUM(J{firstDataRow}:J{lastDataRow})", sumSecond, secondFooterStyle)
                        : MakeNumberCell(10, footerRowIdx, 0m, secondFooterStyle));
                else
                    footerRow.AppendChild(MakeTextCell(c, footerRowIdx, string.Empty, StyleFooterEmpty));
            }
            sheetData.AppendChild(footerRow);

            var mergeCells = new MergeCells(
                new MergeCell { Reference = "A1:M1" },
                new MergeCell { Reference = "A2:M2" },
                new MergeCell { Reference = "A4:H4" },
                new MergeCell { Reference = "I4:J4" },
                new MergeCell { Reference = "K4:M4" },
                new MergeCell { Reference = $"A{footerRowIdx}:H{footerRowIdx}" });

            FinalizeSingleSheetWorkbook(wbPart, wsPart, sheetData, colWidths, totalCols, sheetName, lastDataRow, items.Count > 0, mergeCells);
        }

        return ms.ToArray();
    }

    public static byte[] BuildDailyTasksWorkbook(
        IReadOnlyList<StaffDailyTaskDto> items,
        IReadOnlyList<StaffTaskPerfStatDto> staffStats,
        StaffDailyTaskSummaryDto summary,
        string exportedBy,
        string dateRangeLabel,
        string warehouseScope,
        DateTimeOffset exportedAtUtc)
    {
        string scope = NormalizeWarehouseScope(warehouseScope);
        DateTimeOffset vnTime = exportedAtUtc.ToOffset(VietnamUtcOffset);
        const string sheetName = "CONG VIEC NHAN SU";
        const int totalCols = 11; // A..K

        using var ms = new MemoryStream();
        using (var doc = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook, true))
        {
            WorkbookPart wbPart = doc.AddWorkbookPart();
            wbPart.Workbook = new Workbook();

            WorkbookStylesPart stylesPart = wbPart.AddNewPart<WorkbookStylesPart>();
            stylesPart.Stylesheet = BuildStylesheet();
            stylesPart.Stylesheet.Save();

            WorksheetPart wsPart = wbPart.AddNewPart<WorksheetPart>();
            var sheetData = new SheetData();
            var mergeCells = new MergeCells();

            double[] colWidths =
            [
                0,
                7,   // A: STT
                13,  // B: Ngày làm việc
                22,  // C: Nhân sự phụ trách
                34,  // D: Nội dung công việc
                28,  // E: Chi tiết thực hiện
                12,  // F: Phạm vi kho
                12,  // G: Phân xưởng
                18,  // H: Hạn hoàn thành
                18,  // I: Đánh giá tiến độ
                30,  // J: Kết quả thực hiện
                14,  // K: Trạng thái khóa
            ];

            string scopeTitle = scope switch
            {
                "H1" => "KHO H1 (HTMV1)",
                "H2" => "KHO H2 (HTMV2)",
                _ => "KHO H1 & H2"
            };
            sheetData.AppendChild(BuildMergedBannerRow(
                1, totalCols,
                $"BÁO CÁO QUẢN LÝ CÔNG VIỆC NHÂN SỰ KHO — {scopeTitle}",
                StyleTitleBanner, 32));
            mergeCells.AppendChild(new MergeCell { Reference = "A1:K1" });

            string subtitle =
                $"Ngày xuất: {vnTime:dd/MM/yyyy HH:mm}   |   Người xuất: {exportedBy}   |   Kỳ báo cáo: {dateRangeLabel}   |   Tổng: {summary.Total} việc (Đúng hạn: {summary.OnTimeCount} • Chậm: {summary.CompletedLateCount} • Đang làm: {summary.InProgressCount} • Quá hạn: {summary.OverdueCount})";
            sheetData.AppendChild(BuildMergedBannerRow(2, totalCols, subtitle, StyleSubtitle, 22));
            mergeCells.AppendChild(new MergeCell { Reference = "A2:K2" });

            sheetData.AppendChild(new Row { RowIndex = 3, Height = 8, CustomHeight = true });

            var groupRow = new Row { RowIndex = 4, Height = 25, CustomHeight = true };
            for (int c = 1; c <= totalCols; c++)
            {
                uint st = c <= 5 ? StyleGroupGeneral : c <= 8 ? StyleGroupH1 : StyleGroupStatus;
                string txt = c switch
                {
                    1 => "THÔNG TIN ĐẦU VIỆC & NHÂN SỰ PHỤ TRÁCH",
                    6 => "PHẠM VI KHO, XƯỞNG & DEADLINE",
                    9 => "TIẾN ĐỘ, KẾT QUẢ & CHỐT KHÓA",
                    _ => string.Empty
                };
                groupRow.AppendChild(MakeTextCell(c, 4, txt, st));
            }
            sheetData.AppendChild(groupRow);
            mergeCells.AppendChild(new MergeCell { Reference = "A4:E4" });
            mergeCells.AppendChild(new MergeCell { Reference = "F4:H4" });
            mergeCells.AppendChild(new MergeCell { Reference = "I4:K4" });

            string[] headers =
            [
                "STT",
                "Ngày\nlàm việc",
                "Nhân sự\nphụ trách",
                "Nội dung công việc",
                "Chi tiết thực hiện",
                "Phạm vi\nkho",
                "Phân\nxưởng",
                "Hạn hoàn thành",
                "Đánh giá tiến độ",
                "Kết quả thực hiện",
                "Trạng thái\nkhóa"
            ];
            var headerRow = new Row { RowIndex = 5, Height = 30, CustomHeight = true };
            for (int c = 1; c <= totalCols; c++)
            {
                uint st = c <= 5 ? StyleColHeaderGeneral : c <= 8 ? StyleColHeaderH1 : StyleColHeaderStatus;
                headerRow.AppendChild(MakeTextCell(c, 5, headers[c - 1], st));
            }
            sheetData.AppendChild(headerRow);

            uint firstDataRow = 6;
            uint currentRow = firstDataRow;

            for (int i = 0; i < items.Count; i++)
            {
                StaffDailyTaskDto t = items[i];
                bool odd = (i % 2) == 1;
                var (schedLabel, schedStyle) = t.ScheduleStatus switch
                {
                    "ON_TIME" => ("Hoàn thành đúng hạn", StyleStatusNormal),
                    "COMPLETED_LATE" => ("Hoàn thành chậm", StyleStatusBelowMin),
                    "OVERDUE" => ("Quá hạn chưa xong", StyleStatusOutOfStock),
                    _ => ("Đang thực hiện", StyleStatusOverMax)
                };

                string whLabel = t.WarehouseScope switch
                {
                    "H1" => "Kho H1",
                    "H2" => "Kho H2",
                    _ => "H1 & H2"
                };

                int lines = Math.Max(
                    1,
                    Math.Max(
                        Math.Max(EstimateLines(t.Title, 32), EstimateLines(t.Description, 26)),
                        EstimateLines(t.ResultNote, 28)));
                double rowHeight = Math.Max(22, Math.Min(64, lines * 15.5 + 6));
                var row = new Row { RowIndex = currentRow, Height = rowHeight, CustomHeight = true };

                row.AppendChild(MakeNumberCell(1, currentRow, i + 1, odd ? StyleIntCenterOdd : StyleIntCenterEven));
                row.AppendChild(MakeTextCell(2, currentRow, t.WorkDate, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(3, currentRow, $"{t.AssignedFullName} ({t.AssignedUsername})", odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(4, currentRow, t.Title, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(5, currentRow, t.Description ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(6, currentRow, whLabel, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(7, currentRow, t.WorkshopCode ?? "—", odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(8, currentRow, FormatVnTime(t.Deadline), odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(9, currentRow, schedLabel, schedStyle));
                row.AppendChild(MakeTextCell(10, currentRow, t.ResultNote ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(11, currentRow, t.IsLocked ? "Đã khóa chốt" : "Đang mở", odd ? StyleCenterOdd : StyleCenterEven));

                sheetData.AppendChild(row);
                currentRow++;
            }

            uint lastDataRow = items.Count > 0 ? currentRow - 1 : firstDataRow;

            uint footerRowIdx = items.Count > 0 ? currentRow : firstDataRow;
            var footerRow = new Row { RowIndex = footerRowIdx, Height = 26, CustomHeight = true };
            string footerText =
                $"TỔNG CỘNG: {summary.Total} ĐẦU VIỆC  |  Đúng hạn: {summary.OnTimeCount}  •  Hoàn thành chậm: {summary.CompletedLateCount}  •  Đang thực hiện: {summary.InProgressCount}  •  Quá hạn: {summary.OverdueCount}";
            for (int c = 1; c <= totalCols; c++)
            {
                footerRow.AppendChild(MakeTextCell(c, footerRowIdx, c == 1 ? footerText : string.Empty, StyleFooterLabel));
            }
            sheetData.AppendChild(footerRow);
            mergeCells.AppendChild(new MergeCell { Reference = $"A{footerRowIdx}:K{footerRowIdx}" });
            currentRow = footerRowIdx + 2;

            if (staffStats.Count > 0)
            {
                var stBanner = new Row { RowIndex = currentRow, Height = 24, CustomHeight = true };
                for (int c = 1; c <= 8; c++)
                {
                    stBanner.AppendChild(MakeTextCell(c, currentRow, c == 1 ? "BẢNG TỔNG HỢP TIẾN ĐỘ THEO TỪNG NHÂN SỰ" : string.Empty, StyleGroupH2));
                }
                sheetData.AppendChild(stBanner);
                mergeCells.AppendChild(new MergeCell { Reference = $"A{currentRow}:H{currentRow}" });
                currentRow++;

                string[] stHeaders = ["STT", "Tài khoản", "Họ tên nhân sự", "Tổng việc", "Đúng hạn", "Hoàn thành chậm", "Đang làm", "Quá hạn"];
                var stHeaderRow = new Row { RowIndex = currentRow, Height = 24, CustomHeight = true };
                for (int c = 1; c <= 8; c++)
                {
                    stHeaderRow.AppendChild(MakeTextCell(c, currentRow, stHeaders[c - 1], StyleColHeaderH2));
                }
                sheetData.AppendChild(stHeaderRow);
                currentRow++;

                for (int i = 0; i < staffStats.Count; i++)
                {
                    StaffTaskPerfStatDto s = staffStats[i];
                    bool odd = (i % 2) == 1;
                    var sr = new Row { RowIndex = currentRow, Height = 22, CustomHeight = true };
                    sr.AppendChild(MakeNumberCell(1, currentRow, i + 1, odd ? StyleIntCenterOdd : StyleIntCenterEven));
                    sr.AppendChild(MakeTextCell(2, currentRow, s.Username, odd ? StyleCodeOdd : StyleCodeEven));
                    sr.AppendChild(MakeTextCell(3, currentRow, s.FullName, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                    sr.AppendChild(MakeNumberCell(4, currentRow, s.Total, odd ? StyleNumTotalOdd : StyleNumTotalEven));
                    sr.AppendChild(MakeNumberCell(5, currentRow, s.OnTimeCount, odd ? StyleNumSuccessOdd : StyleNumSuccessEven));
                    sr.AppendChild(MakeNumberCell(6, currentRow, s.CompletedLateCount, odd ? StyleNumOrderOdd : StyleNumOrderEven));
                    sr.AppendChild(MakeNumberCell(7, currentRow, s.InProgressCount, odd ? StyleNumH1Odd : StyleNumH1Even));
                    sr.AppendChild(MakeNumberCell(8, currentRow, s.OverdueCount, odd ? StyleNumDangerOdd : StyleNumDangerEven));
                    sheetData.AppendChild(sr);
                    currentRow++;
                }
            }

            FinalizeSingleSheetWorkbook(wbPart, wsPart, sheetData, colWidths, totalCols, sheetName, lastDataRow, items.Count > 0, mergeCells);
        }

        return ms.ToArray();
    }

    public static byte[] BuildAuditLogsWorkbook(
        IReadOnlyList<AuditLogItemDto> items,
        string exportedBy,
        string filterDesc,
        DateTimeOffset exportedAtUtc)
    {
        DateTimeOffset vnTime = exportedAtUtc.ToOffset(VietnamUtcOffset);
        const string sheetName = "NHAT KY THAO TAC";
        const int totalCols = 8; // A..H

        using var ms = new MemoryStream();
        using (var doc = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook, true))
        {
            WorkbookPart wbPart = doc.AddWorkbookPart();
            wbPart.Workbook = new Workbook();

            WorkbookStylesPart stylesPart = wbPart.AddNewPart<WorkbookStylesPart>();
            stylesPart.Stylesheet = BuildStylesheet();
            stylesPart.Stylesheet.Save();

            WorksheetPart wsPart = wbPart.AddNewPart<WorksheetPart>();
            var sheetData = new SheetData();
            var mergeCells = new MergeCells();

            double[] colWidths =
            [
                0,
                7,   // A: STT
                18,  // B: Thời điểm
                18,  // C: Người thực hiện
                12,  // D: Phạm vi kho
                20,  // E: Đối tượng / Mã VT
                24,  // F: Hành động nghiệp vụ
                48,  // G: Chi tiết thay đổi (Trước -> Sau)
                26,  // H: Lý do / Ghi chú
            ];

            sheetData.AppendChild(BuildMergedBannerRow(
                1, totalCols,
                "NHẬT KÝ THAO TÁC HỆ THỐNG KHO VẬT TƯ — HTMV1 & HTMV2",
                StyleTitleBanner, 32));
            mergeCells.AppendChild(new MergeCell { Reference = "A1:H1" });

            string subtitle =
                $"Ngày xuất: {vnTime:dd/MM/yyyy HH:mm}   |   Người xuất: {exportedBy}   |   Tổng bản ghi: {items.Count.ToString("N0", CultureInfo.InvariantCulture)}   |   Bộ lọc: {filterDesc}";
            sheetData.AppendChild(BuildMergedBannerRow(2, totalCols, subtitle, StyleSubtitle, 21));
            mergeCells.AppendChild(new MergeCell { Reference = "A2:H2" });

            sheetData.AppendChild(new Row { RowIndex = 3, Height = 8, CustomHeight = true });
            sheetData.AppendChild(new Row { RowIndex = 4, Height = 4, CustomHeight = true });

            string[] headers =
            [
                "STT",
                "Thời điểm\n(GMT+7)",
                "Người thực hiện",
                "Phạm vi\nkho",
                "Đối tượng /\nMã vật tư",
                "Hành động nghiệp vụ",
                "Chi tiết thay đổi (Trước → Sau)",
                "Lý do / Ghi chú"
            ];
            var headerRow = new Row { RowIndex = 5, Height = 28, CustomHeight = true };
            for (int c = 1; c <= totalCols; c++)
            {
                headerRow.AppendChild(MakeTextCell(c, 5, headers[c - 1], c <= 5 ? StyleColHeaderGeneral : StyleColHeaderH1));
            }
            sheetData.AppendChild(headerRow);

            uint firstDataRow = 6;
            uint currentRow = firstDataRow;
            for (int i = 0; i < items.Count; i++)
            {
                AuditLogItemDto a = items[i];
                bool odd = (i % 2) == 1;
                string actionVi = FormatAuditActionVi(a.ActionCode);
                string tableVi = FormatAuditTableVi(a.EntityTable);
                string targetLabel = string.IsNullOrWhiteSpace(a.EntityId) ? tableVi : $"{tableVi}: {a.EntityId}";
                string whVi = a.PlantCode?.ToUpperInvariant() switch
                {
                    "H1" or "HTMV1" => "Kho H1",
                    "H2" or "HTMV2" => "Kho H2",
                    _ => "H1 & H2"
                };
                string diffSummary = BuildAuditDiffSummaryVi(a.BeforeDataJson, a.AfterDataJson);

                int lines = Math.Max(1, Math.Max(EstimateLines(diffSummary, 44), EstimateLines(a.Reason, 24)));
                double rowHeight = Math.Max(22, Math.Min(80, lines * 15.5 + 6));
                var row = new Row { RowIndex = currentRow, Height = rowHeight, CustomHeight = true };

                row.AppendChild(MakeNumberCell(1, currentRow, i + 1, odd ? StyleIntCenterOdd : StyleIntCenterEven));
                row.AppendChild(MakeTextCell(2, currentRow, FormatVnTime(a.CreatedAt), odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(3, currentRow, $"{a.ActorUsername} ({a.ActorRole})", odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(4, currentRow, whVi, odd ? StyleCenterOdd : StyleCenterEven));
                row.AppendChild(MakeTextCell(5, currentRow, targetLabel, odd ? StyleCodeOdd : StyleCodeEven));
                row.AppendChild(MakeTextCell(6, currentRow, actionVi, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(7, currentRow, diffSummary, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                row.AppendChild(MakeTextCell(8, currentRow, a.Reason ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));

                sheetData.AppendChild(row);
                currentRow++;
            }

            uint lastDataRow = items.Count > 0 ? currentRow - 1 : firstDataRow;
            FinalizeSingleSheetWorkbook(wbPart, wsPart, sheetData, colWidths, totalCols, sheetName, lastDataRow, items.Count > 0, mergeCells);
        }

        return ms.ToArray();
    }

    private static string FormatAuditActionVi(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant() switch
    {
        "ASSIGN_PENDING_CODE" => "Gắn mã vật tư mới",
        "RESOLVE_DUPLICATE_GROUP" => "Gộp / Đồng bộ mã trùng",
        "RESOLVE_PENDING_MINMAX" => "Bổ sung Min/Max & lưu kho",
        "CANCEL_PENDING_MINMAX" => "Hủy mục chờ Min/Max",
        "CREATE_MATERIAL" => "Thêm vật tư mới",
        "UPDATE_MATERIAL" => "Cập nhật thông tin vật tư",
        "UPDATE_WAREHOUSE_H1" => "Cập nhật tồn Kho H1",
        "UPDATE_WAREHOUSE_H2" => "Cập nhật tồn Kho H2",
        "UPDATE_MIN_MAX" => "Cập nhật định mức Min/Max",
        "UPDATE_WORKSHOP_USAGE" or "UPDATE_MATERIAL_WORKSHOPS" => "Cập nhật phân bổ xưởng",
        "IMPORT_EXCEL_EXECUTE" => "Nhập dữ liệu bảng kê kho",
        "CREATE_ORDER" => "Tạo đơn đặt hàng",
        "UPDATE_ORDER" => "Cập nhật đơn đặt hàng",
        "SCAN_BELOW_MIN_ORDERS" => "Quét vật tư dưới Min",
        "CREATE_DAILY_TASK" => "Ghi nhận công việc hàng ngày",
        "UPDATE_DAILY_TASK" => "Chỉnh sửa công việc hàng ngày",
        "DELETE_DAILY_TASK" => "Xóa công việc hàng ngày",
        "CANCEL_PENDING_CODE" => "Hủy mục chờ gắn mã",
        "RESET_CORE_DATA" => "Làm sạch dữ liệu kho",
        "CREATE_WORKSHOP" => "Thêm phân xưởng",
        "UPDATE_WORKSHOP" => "Cập nhật phân xưởng",
        _ => code ?? "—"
    };

    private static string FormatAuditTableVi(string? table) => (table ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "materials" => "Danh mục vật tư",
        "warehouse_h1_stock" => "Tồn Kho H1",
        "warehouse_h2_stock" => "Tồn Kho H2",
        "material_min_max" => "Định mức Min/Max",
        "material_workshop_usage" => "Phân bổ xưởng",
        "material_plant_profiles" => "Hồ sơ dự phòng H1/H2",
        "duplicate_material_queue" => "Đối soát mã trùng",
        "pending_code_materials" => "Vật tư chờ gắn mã",
        "pending_minmax_materials" => "Bổ sung Min / Max",
        "import_batches" => "Đợt nhập dữ liệu",
        "orders" => "Đơn đặt hàng",
        "staff_daily_tasks" => "Công việc hàng ngày",
        "workshops" => "Phân xưởng",
        "users" => "Tài khoản",
        "devices" => "Thiết bị",
        _ => table ?? "—"
    };

    private static readonly Dictionary<string, string> AuditFieldViMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ma_vat_tu"] = "Mã vật tư",
        ["assigned_ma_vat_tu"] = "Mã chính thức",
        ["target_ma_vat_tu"] = "Mã sau gộp",
        ["ten_vat_tu"] = "Tên vật tư",
        ["dac_diem_ky_thuat"] = "Thông số kỹ thuật",
        ["nha_san_xuat"] = "Nhà SX",
        ["don_vi"] = "ĐVT",
        ["min_qty"] = "Min",
        ["max_qty"] = "Max",
        ["ton_kho_h1"] = "Tồn H1",
        ["ton_kho_h2"] = "Tồn H2",
        ["vi_tri"] = "Vị trí",
        ["vi_tri_h1"] = "Vị trí H1",
        ["vi_tri_h2"] = "Vị trí H2",
        ["xuong_su_dung"] = "Xưởng sử dụng",
        ["kho_spare"] = "Phạm vi kho",
        ["trang_thai"] = "Trạng thái",
        ["status"] = "Trạng thái",
        ["ngay_lam_viec"] = "Ngày thực hiện",
        ["nhan_su"] = "Nhân sự",
        ["noi_dung"] = "Nội dung công việc",
        ["kho"] = "Phạm vi kho",
        ["phan_xuong"] = "Phân xưởng",
        ["han_hoan_thanh"] = "Hạn hoàn thành",
        ["ket_qua"] = "Kết quả",
        ["da_khoa"] = "Khóa chốt",
        ["ghi_chu"] = "Ghi chú",
        ["note"] = "Ghi chú",
        ["sl_can_dat"] = "SL đặt",
        ["tinh_trang_xu_ly"] = "Tình trạng đơn",
    };

    private static readonly HashSet<string> AuditHiddenKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "updated_by_user_id", "created_by_user_id", "actor_user_id", "assigned_user_id",
        "password_hash", "updated_at", "created_at", "last_order_id", "issue_type",
        "raw_ma_vat_tu", "pending_id", "queue_ids", "batch_id", "source_row_number",
        "conflict_type", "existing_ma_vat_tu", "resolution_status", "resolution_action",
        "resolved_count", "normalized_codes", "updated_codes", "task_id", "order_id",
        "user_id", "device_id"
    };

    private static string BuildAuditDiffSummaryVi(JsonElement? before, JsonElement? after)
    {
        var bMap = FlattenJsonObject(before);
        var aMap = FlattenJsonObject(after);
        var keys = new HashSet<string>(bMap.Keys, StringComparer.OrdinalIgnoreCase);
        keys.UnionWith(aMap.Keys);

        var lines = new List<string>();
        foreach (string key in keys)
        {
            if (AuditHiddenKeys.Contains(key)) continue;
            bMap.TryGetValue(key, out string? bVal);
            aMap.TryGetValue(key, out string? aVal);
            bVal ??= "(Trống)";
            aVal ??= "(Trống)";
            if (string.Equals(bVal, aVal, StringComparison.Ordinal)) continue;

            string label = AuditFieldViMap.TryGetValue(key, out string? vi) ? vi : key;
            lines.Add(before is null
                ? $"{label}: {aVal}"
                : after is null
                    ? $"{label}: {bVal} (Đã xóa)"
                    : $"{label}: {bVal} → {aVal}");
            if (lines.Count >= 8) break;
        }

        return lines.Count > 0 ? string.Join("\n", lines) : "Đã ghi nhận thao tác";
    }

    private static Dictionary<string, string> FlattenJsonObject(JsonElement? elem)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!elem.HasValue || elem.Value.ValueKind != JsonValueKind.Object) return map;

        foreach (JsonProperty prop in elem.Value.EnumerateObject())
        {
            string val = prop.Value.ValueKind switch
            {
                JsonValueKind.Null or JsonValueKind.Undefined => "(Trống)",
                JsonValueKind.True => "Có",
                JsonValueKind.False => "Không",
                JsonValueKind.String => string.IsNullOrWhiteSpace(prop.Value.GetString()) ? "(Trống)" : prop.Value.GetString()!.Trim(),
                JsonValueKind.Number => prop.Value.ToString(),
                _ => prop.Value.ToString()
            };
            map[prop.Name] = val;
        }
        return map;
    }

    /// <summary>
    /// Xuất file đơn đặt hàng theo đúng biểu mẫu chuẩn ME/QT.02-BM.18 (Mẫu đơn hàng H1 / Mẫu đơn hàng H2):
    /// - 26 cột (A..Z), Số YCMH tự động theo ngày xuất: MEYCMH{ddMMyy} - HTMV1 / HTMV2
    /// - Phân nhóm tự động thành 3 mục theo Mức độ ưu tiên (1 - 2 - 3)
    /// - Cột D (mục n) & Cột E (Yêu cầu) để trống theo yêu cầu
    /// - Cột N (Cần đặt) dùng công thức Excel thật =MAX(0, L{r}-(J{r}+I{r})) cho H1 hoặc =MAX(0, L{r}-(K{r}+I{r})) cho H2
    /// - 5 cột O..S (BD, SC, DP, CT, TH) mặc định để trống và cho phép chọn mục đích khi xuất
    /// - Kèm dòng tổng cộng và khối ký duyệt chân trang giống hệt mẫu gốc.
    /// </summary>
    public static byte[] BuildPurchaseOrderWorkbook(
        string plantCode,
        IReadOnlyList<PurchaseOrderExportRowDto> items,
        DateTimeOffset exportedAtUtc,
        string? selectedPurpose = null)
    {
        string plant = NormalizePlantCode(plantCode);
        bool isH1 = plant == "H1";
        string? normalizedPurpose = NormalizePurposeCategory(selectedPurpose);
        DateTimeOffset vnTime = exportedAtUtc.ToOffset(VietnamUtcOffset);
        string orderRequestNo = BuildOrderRequestNo(plant, exportedAtUtc);
        string sheetName = isH1 ? "File mẫu H1 - xuất đơn hàng" : "File mẫu H2 - xuất đơn hàng";
        const int totalCols = 26; // A..Z

        using var ms = new MemoryStream();
        using (var doc = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook, true))
        {
            WorkbookPart wbPart = doc.AddWorkbookPart();
            wbPart.Workbook = new Workbook();

            WorkbookStylesPart stylesPart = wbPart.AddNewPart<WorkbookStylesPart>();
            stylesPart.Stylesheet = BuildStylesheet();
            stylesPart.Stylesheet.Save();

            WorksheetPart wsPart = wbPart.AddNewPart<WorksheetPart>();
            var sheetData = new SheetData();
            var mergeCells = new MergeCells();

            double[] colWidths =
            [
                0,
                7,   // A: STT / No.
                18,  // B: Mã vật tư / Part No
                36,  // C: Tên vật tư / Part name
                9,   // D: mục n (tạm để trống)
                11,  // E: Yêu cầu / Requirements (tạm để trống)
                12,  // F: Thực tế trên chuyền / Actual
                11,  // G: Sử dụng năm 2025
                11,  // H: Sử dụng năm 2026
                11,  // I: Đang mua / On order
                12,  // J: Tồn kho H1
                12,  // K: Tồn kho H2
                11,  // L: Tồn min
                11,  // M: Tồn max
                12,  // N: Cần đặt
                7,   // O: BD
                7,   // P: SC
                7,   // Q: DP
                7,   // R: CT
                7,   // S: TH
                10,  // T: Đơn vị tính
                18,  // U: Người yêu cầu
                13,  // V: Bộ phận Yêu cầu
                16,  // W: Bộ phận Sử dụng
                10,  // X: Mức độ ưu tiên
                30,  // Y: Mục đích sử dụng
                22   // Z: Ghi chú
            ];

            // Rows 1..3: Official ME/QT.02-BM.18 Header Block
            string companyText =
                "CÔNG TY CỔ PHẦN SẢN XUẤT ÔTÔ HYUNDAI THÀNH CÔNG VIỆT NAM\nHYUNDAI THANHCONG VIETNAM AUTO MANUFACTURING CORPORATION";
            string titleText =
                $"DANH MỤC VẬT TƯ THEO YÊU CẦU CỦA PHÒNG CƠ ĐIỆN\nLIST OF REQUIRED MATERIALS BY THE ME DEPARTMENT\nNgày/ Date {vnTime:dd} tháng/month {vnTime:MM} năm/ year {vnTime:yyyy}\nSố YCMH/ Order request No.: {orderRequestNo}";

            for (uint rIdx = 1; rIdx <= 3; rIdx++)
            {
                var r = new Row { RowIndex = rIdx, Height = rIdx == 1 ? 26 : 22, CustomHeight = true };
                for (int c = 1; c <= totalCols; c++)
                {
                    if (c <= 3)
                    {
                        r.AppendChild(MakeTextCell(c, rIdx, rIdx == 1 && c == 1 ? companyText : string.Empty, StylePoHeaderTitle));
                    }
                    else if (c <= 24)
                    {
                        r.AppendChild(MakeTextCell(c, rIdx, rIdx == 1 && c == 4 ? titleText : string.Empty, StylePoHeaderTitle));
                    }
                    else
                    {
                        string metaTxt = (rIdx, c) switch
                        {
                            (1, 25) => "Mã số/ Code: ME/QT.02-BM.18",
                            (2, 25) => "Lần ban hành/ Version: 00",
                            (3, 25) => "Ngày ban hành/ Effective Date: 01/10/2026",
                            _ => string.Empty
                        };
                        r.AppendChild(MakeTextCell(c, rIdx, metaTxt, StylePoHeaderMeta));
                    }
                }
                sheetData.AppendChild(r);
            }

            // Row 4: Group Column Headers
            var row4 = new Row { RowIndex = 4, Height = 26, CustomHeight = true };
            for (int c = 1; c <= totalCols; c++)
            {
                string txt = c switch
                {
                    1 => "STT\nNo.",
                    2 => "Mã vật tư\nPart No",
                    3 => "Tên vật tư\nPart name",
                    4 => "mục n",
                    5 => "Số lượng / Q'ty",
                    15 => "SL chia theo mục đích",
                    20 => "Đơn vị tính\nUnit",
                    21 => "Người yêu cầu\nRequester",
                    22 => "Bộ phận / Department",
                    24 => "Mức độ ưu tiên\nPriority",
                    25 => "Mục đích sử dụng\nPurpose",
                    26 => "Ghi chú\nRemark",
                    _ => string.Empty
                };
                uint st = c is >= 5 and <= 14 ? (isH1 ? StyleGroupH1 : StyleGroupH2)
                        : c is >= 15 and <= 19 ? StyleGroupStatus
                        : StyleGroupGeneral;
                row4.AppendChild(MakeTextCell(c, 4, txt, st));
            }
            sheetData.AppendChild(row4);

            // Row 5: Sub-Column Headers
            var row5 = new Row { RowIndex = 5, Height = 34, CustomHeight = true };
            for (int c = 1; c <= totalCols; c++)
            {
                string txt = c switch
                {
                    5 => "Yêu cầu\nRequirements",
                    6 => "Thực tế trên chuyền\nActual",
                    7 => "Sử dụng năm 2025\nUsage in 2025",
                    8 => "Sử dụng năm 2026\nUsage in 2026",
                    9 => "Đang mua\nOn order",
                    10 => "Tồn kho H1\nH1 stock",
                    11 => "Tồn kho H2\nH2 stock",
                    12 => "Tồn min\nMinimum stock",
                    13 => "Tồn max\nMaximum stock",
                    14 => "Cần đặt\nTo be ordered",
                    15 => "BD",
                    16 => "SC",
                    17 => "DP",
                    18 => "CT",
                    19 => "TH",
                    22 => "Yêu cầu\nRequirements",
                    23 => "Sử dụng\nUsage",
                    _ => string.Empty
                };
                uint st = c is >= 5 and <= 14 ? (isH1 ? StyleColHeaderH1 : StyleColHeaderH2)
                        : c is >= 15 and <= 19 ? StyleColHeaderStatus
                        : StyleColHeaderGeneral;
                row5.AppendChild(MakeTextCell(c, 5, txt, st));
            }
            sheetData.AppendChild(row5);

            // Static header merges matching Mẫu đơn hàng H1 / H2
            string[] headerMerges =
            [
                "A1:C3", "D1:X3", "Y1:Z1", "Y2:Z2", "Y3:Z3",
                "A4:A5", "B4:B5", "C4:C5", "D4:D5", "E4:N4",
                "O4:S4", "T4:T5", "U4:U5", "V4:W4", "X4:X5", "Y4:Y5", "Z4:Z5"
            ];
            foreach (string m in headerMerges)
            {
                mergeCells.AppendChild(new MergeCell { Reference = m });
            }

            // Group items into Priority 1, 2, 3 sections (Rule #7)
            (short Priority, string Roman, string SectionTitle)[] sections =
            [
                (1, "I",   "MỤC 1 — VẬT TƯ MỨC ĐỘ ƯU TIÊN 1 (BẮT BUỘC MUA SPARE) / PRIORITY 1"),
                (2, "II",  "MỤC 2 — VẬT TƯ MỨC ĐỘ ƯU TIÊN 2 (MUA THEO TỶ LỆ %) / PRIORITY 2"),
                (3, "III", "MỤC 3 — VẬT TƯ MỨC ĐỘ ƯU TIÊN 3 (ƯU TIÊN THẤP / KHÁC) / PRIORITY 3")
            ];

            uint currentRow = 6;
            uint firstDataRow = 6;
            var dataRowIndices = new List<uint>();
            decimal totalCanDat = 0m, totalBd = 0m, totalSc = 0m, totalDp = 0m, totalCt = 0m, totalTh = 0m;

            foreach (var (prio, roman, sectionTitle) in sections)
            {
                List<PurchaseOrderExportRowDto> groupItems = items
                    .Where(it => (it.MucDoUuTien is >= 1 and <= 3 ? it.MucDoUuTien : (short)3) == prio)
                    .OrderBy(it => it.Stt ?? int.MaxValue)
                    .ThenBy(it => it.MaVatTu, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                // Section Header Row (always render Priority 1/2/3 section structure cleanly)
                var secRow = new Row { RowIndex = currentRow, Height = 24, CustomHeight = true };
                secRow.AppendChild(MakeTextCell(1, currentRow, roman, StylePoSectionNum));
                for (int c = 2; c <= totalCols; c++)
                {
                    secRow.AppendChild(MakeTextCell(c, currentRow, c == 2 ? $"{sectionTitle} ({groupItems.Count} mã)" : string.Empty, StylePoSectionTitle));
                }
                sheetData.AppendChild(secRow);
                mergeCells.AppendChild(new MergeCell { Reference = $"B{currentRow}:Z{currentRow}" });
                currentRow++;

                for (int idx = 0; idx < groupItems.Count; idx++)
                {
                    PurchaseOrderExportRowDto item = groupItems[idx];
                    bool odd = (idx % 2) == 1;
                    string? effectivePurpose = normalizedPurpose ?? NormalizePurposeCategory(item.PurposeCategory);

                    decimal plantStock = isH1 ? item.TonKhoH1 : item.TonKhoH2;
                    decimal canDat = Math.Max(0m, item.MinQty - (plantStock + item.DangMuaQty));
                    string canDatFormula = isH1
                        ? $"MAX(0,L{currentRow}-(J{currentRow}+I{currentRow}))"
                        : $"MAX(0,L{currentRow}-(K{currentRow}+I{currentRow}))";

                    totalCanDat += canDat;
                    if (effectivePurpose == "BD") totalBd += canDat;
                    else if (effectivePurpose == "SC") totalSc += canDat;
                    else if (effectivePurpose == "DP") totalDp += canDat;
                    else if (effectivePurpose == "CT") totalCt += canDat;
                    else if (effectivePurpose == "TH") totalTh += canDat;

                    string nameWithSpec = string.IsNullOrWhiteSpace(item.DacDiemKyThuat)
                        ? item.TenVatTu
                        : $"{item.TenVatTu}\nTSKT: {item.DacDiemKyThuat.Trim()}";
                    int maxWrap = Math.Max(EstimateLines(nameWithSpec, 34), EstimateLines(item.MucDichSuDung, 28));
                    double rowHeight = Math.Max(22, Math.Min(72, maxWrap * 15.5 + 6));
                    var row = new Row { RowIndex = currentRow, Height = rowHeight, CustomHeight = true };

                    row.AppendChild(MakeNumberCell(1, currentRow, idx + 1, odd ? StyleIntCenterOdd : StyleIntCenterEven));
                    row.AppendChild(MakeTextCell(2, currentRow, item.MaVatTu, odd ? StyleCodeOdd : StyleCodeEven));
                    row.AppendChild(MakeTextCell(3, currentRow, nameWithSpec, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                    // Col D (mục n) & Col E (Yêu cầu): intentionally left blank per user spec
                    row.AppendChild(MakeTextCell(4, currentRow, string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                    row.AppendChild(MakeTextCell(5, currentRow, string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                    row.AppendChild(MakeNumberCell(6, currentRow, item.SlThucTeChuyen, odd ? StyleNumGeneralOdd : StyleNumGeneralEven));
                    row.AppendChild(MakeNumberCell(7, currentRow, item.SuDung2025, odd ? StyleNumGeneralOdd : StyleNumGeneralEven));
                    row.AppendChild(MakeNumberCell(8, currentRow, item.SuDung2026, odd ? StyleNumGeneralOdd : StyleNumGeneralEven));
                    row.AppendChild(MakeNumberCell(
                        9, currentRow, item.DangMuaQty,
                        item.DangMuaQty > 0m ? (odd ? StyleNumOrderOdd : StyleNumOrderEven) : (odd ? StyleNumGeneralOdd : StyleNumGeneralEven)));
                    row.AppendChild(MakeNumberCell(10, currentRow, item.TonKhoH1, odd ? StyleNumH1Odd : StyleNumH1Even));
                    row.AppendChild(MakeNumberCell(11, currentRow, item.TonKhoH2, odd ? StyleNumH2Odd : StyleNumH2Even));
                    row.AppendChild(MakeNumberCell(12, currentRow, item.MinQty, odd ? StyleNumGeneralOdd : StyleNumGeneralEven));
                    row.AppendChild(MakeNumberCell(13, currentRow, item.MaxQty, odd ? StyleNumGeneralOdd : StyleNumGeneralEven));
                    row.AppendChild(MakeFormulaNumberCell(
                        14, currentRow, canDatFormula, canDat,
                        odd ? StyleNumDangerOdd : StyleNumDangerEven));

                    // Cols O..S (BD, SC, DP, CT, TH) — selectable, blank by default
                    string[] purposeCols = ["BD", "SC", "DP", "CT", "TH"];
                    for (int pIdx = 0; pIdx < purposeCols.Length; pIdx++)
                    {
                        int colIdx = 15 + pIdx;
                        if (effectivePurpose == purposeCols[pIdx])
                        {
                            row.AppendChild(MakeFormulaNumberCell(
                                colIdx, currentRow, $"N{currentRow}", canDat,
                                odd ? StyleNumSuccessOdd : StyleNumSuccessEven));
                        }
                        else
                        {
                            row.AppendChild(MakeTextCell(colIdx, currentRow, string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                        }
                    }

                    row.AppendChild(MakeTextCell(20, currentRow, item.DonVi, odd ? StyleCenterOdd : StyleCenterEven));
                    row.AppendChild(MakeTextCell(21, currentRow, item.NguoiYeuCau ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                    row.AppendChild(MakeTextCell(22, currentRow, item.BoPhanYeuCau ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                    row.AppendChild(MakeTextCell(23, currentRow, item.XuongSuDung ?? string.Empty, odd ? StyleCenterOdd : StyleCenterEven));
                    row.AppendChild(MakeNumberCell(24, currentRow, prio, odd ? StyleIntCenterOdd : StyleIntCenterEven));
                    row.AppendChild(MakeTextCell(25, currentRow, item.MucDichSuDung ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));
                    row.AppendChild(MakeTextCell(26, currentRow, item.GhiChu ?? string.Empty, odd ? StyleLeftWrapOdd : StyleLeftWrapEven));

                    sheetData.AppendChild(row);
                    dataRowIndices.Add(currentRow);

                    GrowWidth(colWidths, 2, item.MaVatTu, 14, 24);
                    GrowWidth(colWidths, 3, item.TenVatTu, 28, 46);
                    GrowWidth(colWidths, 21, item.NguoiYeuCau, 14, 24);
                    GrowWidth(colWidths, 23, item.XuongSuDung, 12, 22);
                    GrowWidth(colWidths, 25, item.MucDichSuDung, 24, 40);
                    GrowWidth(colWidths, 26, item.GhiChu, 18, 32);

                    currentRow++;
                }
            }

            uint lastDataRow = currentRow > firstDataRow ? currentRow - 1 : firstDataRow;

            // Summary Total Row
            uint summaryRowIdx = currentRow;
            var summaryRow = new Row { RowIndex = summaryRowIdx, Height = 26, CustomHeight = true };
            string sumLabel = $"TỔNG CỘNG ĐƠN HÀNG {(isH1 ? "HTMV1 (H1)" : "HTMV2 (H2)")} — {items.Count.ToString("N0", CultureInfo.InvariantCulture)} VẬT TƯ DƯỚI MIN";
            for (int c = 1; c <= totalCols; c++)
            {
                if (c == 1)
                    summaryRow.AppendChild(MakeTextCell(c, summaryRowIdx, sumLabel, StyleFooterLabel));
                else if (c <= 13)
                    summaryRow.AppendChild(MakeTextCell(c, summaryRowIdx, string.Empty, StyleFooterLabel));
                else if (c == 14)
                    summaryRow.AppendChild(dataRowIndices.Count > 0
                        ? MakeFormulaNumberCell(14, summaryRowIdx, $"SUM(N{firstDataRow}:N{lastDataRow})", totalCanDat, StyleFooterNumSuccess)
                        : MakeNumberCell(14, summaryRowIdx, 0m, StyleFooterNumSuccess));
                else if (c is >= 15 and <= 19)
                {
                    decimal pTotal = c switch { 15 => totalBd, 16 => totalSc, 17 => totalDp, 18 => totalCt, _ => totalTh };
                    string colLet = ColumnLetter(c);
                    summaryRow.AppendChild(pTotal > 0m && dataRowIndices.Count > 0
                        ? MakeFormulaNumberCell(c, summaryRowIdx, $"SUM({colLet}{firstDataRow}:{colLet}{lastDataRow})", pTotal, StyleFooterNum)
                        : MakeTextCell(c, summaryRowIdx, string.Empty, StyleFooterEmpty));
                }
                else
                    summaryRow.AppendChild(MakeTextCell(c, summaryRowIdx, string.Empty, StyleFooterEmpty));
            }
            sheetData.AppendChild(summaryRow);
            mergeCells.AppendChild(new MergeCell { Reference = $"A{summaryRowIdx}:M{summaryRowIdx}" });

            // Spacer + Official Footer Signature Block (matching Rows 57-59 of Mẫu đơn hàng H1 / H2)
            uint sigSpacerIdx = summaryRowIdx + 1;
            sheetData.AppendChild(new Row { RowIndex = sigSpacerIdx, Height = 12, CustomHeight = true });

            uint sigRow1 = sigSpacerIdx + 1;
            var rSig1 = new Row { RowIndex = sigRow1, Height = 22, CustomHeight = true };
            rSig1.AppendChild(MakeTextCell(1, sigRow1, "Xác nhận của bộ phận yêu cầu", StylePoSignHeader));
            rSig1.AppendChild(MakeTextCell(22, sigRow1, "Xác nhận của Phòng Tài chính kế toán", StylePoSignHeader));
            sheetData.AppendChild(rSig1);
            mergeCells.AppendChild(new MergeCell { Reference = $"A{sigRow1}:U{sigRow1}" });
            mergeCells.AppendChild(new MergeCell { Reference = $"V{sigRow1}:Z{sigRow1}" });

            uint sigRow2 = sigRow1 + 1;
            var rSig2 = new Row { RowIndex = sigRow2, Height = 20, CustomHeight = true };
            rSig2.AppendChild(MakeTextCell(1, sigRow2, "Người lập", StylePoSignHeader));
            rSig2.AppendChild(MakeTextCell(9, sigRow2, "Kiểm tra", StylePoSignHeader));
            rSig2.AppendChild(MakeTextCell(23, sigRow2, "Kiểm tra", StylePoSignHeader));
            sheetData.AppendChild(rSig2);
            mergeCells.AppendChild(new MergeCell { Reference = $"A{sigRow2}:F{sigRow2}" });
            mergeCells.AppendChild(new MergeCell { Reference = $"I{sigRow2}:U{sigRow2}" });
            mergeCells.AppendChild(new MergeCell { Reference = $"W{sigRow2}:Z{sigRow2}" });

            uint sigBlank1 = sigRow2 + 1;
            uint sigBlank2 = sigRow2 + 2;
            sheetData.AppendChild(new Row { RowIndex = sigBlank1, Height = 24, CustomHeight = true });
            sheetData.AppendChild(new Row { RowIndex = sigBlank2, Height = 24, CustomHeight = true });

            uint sigRow3 = sigBlank2 + 1;
            var rSig3 = new Row { RowIndex = sigRow3, Height = 22, CustomHeight = true };
            rSig3.AppendChild(MakeTextCell(1, sigRow3, "Vũ Thị Loan", StylePoSignName));
            rSig3.AppendChild(MakeTextCell(7, sigRow3, "Mai Văn Hùng", StylePoSignName));
            rSig3.AppendChild(MakeTextCell(22, sigRow3, "Tạ Thị Quế", StylePoSignName));
            sheetData.AppendChild(rSig3);
            mergeCells.AppendChild(new MergeCell { Reference = $"A{sigRow3}:F{sigRow3}" });
            mergeCells.AppendChild(new MergeCell { Reference = $"G{sigRow3}:U{sigRow3}" });
            mergeCells.AppendChild(new MergeCell { Reference = $"V{sigRow3}:Z{sigRow3}" });

            FinalizeSingleSheetWorkbook(wbPart, wsPart, sheetData, colWidths, totalCols, sheetName, lastDataRow, false, mergeCells);
        }

        return ms.ToArray();
    }

    // ==================== WORKSHEET FINALIZER (STRICT ISO/IEC 29500 ORDER) ====================

    private static void FinalizeSingleSheetWorkbook(
        WorkbookPart wbPart,
        WorksheetPart wsPart,
        SheetData sheetData,
        double[] colWidths,
        int totalCols,
        string sheetName,
        uint lastDataRow,
        bool hasDataRows,
        MergeCells mergeCells)
    {
        var worksheet = new Worksheet();

        worksheet.AppendChild(new SheetProperties(new PageSetupProperties { FitToPage = true }));
        worksheet.AppendChild(new SheetViews(
            new SheetView(
                new Pane
                {
                    HorizontalSplit = 2D,
                    VerticalSplit = 5D,
                    TopLeftCell = "C6",
                    ActivePane = PaneValues.BottomRight,
                    State = PaneStateValues.Frozen
                })
            {
                TabSelected = true,
                WorkbookViewId = 0U
            }));
        worksheet.AppendChild(new SheetFormatProperties { DefaultRowHeight = 20D });
        worksheet.AppendChild(BuildColumns(colWidths, totalCols));
        worksheet.AppendChild(sheetData);

        if (hasDataRows)
        {
            worksheet.AppendChild(new AutoFilter { Reference = $"A5:{ColumnLetter(totalCols)}{lastDataRow}" });
        }

        worksheet.AppendChild(mergeCells);

        worksheet.AppendChild(new PageMargins
        {
            Left = 0.35D,
            Right = 0.35D,
            Top = 0.5D,
            Bottom = 0.5D,
            Header = 0.25D,
            Footer = 0.25D
        });
        worksheet.AppendChild(new PageSetup
        {
            PaperSize = 9U, // A4
            Orientation = OrientationValues.Landscape,
            FitToWidth = 1U,
            FitToHeight = 0U
        });

        wsPart.Worksheet = worksheet;
        wsPart.Worksheet.Save();

        string relId = wbPart.GetIdOfPart(wsPart);
        var sheets = wbPart.Workbook.AppendChild(new Sheets());
        sheets.AppendChild(new Sheet { Id = relId, SheetId = 1U, Name = sheetName });

        wbPart.Workbook.AppendChild(new DefinedNames(
            new DefinedName
            {
                Name = "_xlnm.Print_Titles",
                LocalSheetId = 0U,
                Text = $"'{sheetName}'!$1:$5"
            }));

        wbPart.Workbook.Save();
    }

    // ==================== HELPERS ====================

    private static Row BuildMergedBannerRow(uint rowIndex, int totalCols, string text, uint styleIndex, double height)
    {
        var row = new Row { RowIndex = rowIndex, Height = height, CustomHeight = true };
        for (int c = 1; c <= totalCols; c++)
        {
            row.AppendChild(MakeTextCell(c, rowIndex, c == 1 ? text : string.Empty, styleIndex));
        }
        return row;
    }

    private static Columns BuildColumns(double[] widths, int totalCols)
    {
        var cols = new Columns();
        for (uint c = 1; c <= (uint)totalCols; c++)
        {
            cols.AppendChild(new Column
            {
                Min = c,
                Max = c,
                Width = widths[c],
                CustomWidth = true
            });
        }
        return cols;
    }

    private static Cell MakeTextCell(int colIndex, uint rowIndex, string value, uint styleIndex)
    {
        string sanitized = SanitizeXmlText(value);
        var text = new Text(sanitized);
        if (sanitized.Length > 0 && (char.IsWhiteSpace(sanitized[0]) || char.IsWhiteSpace(sanitized[^1]) || sanitized.Contains('\n')))
        {
            text.Space = SpaceProcessingModeValues.Preserve;
        }

        return new Cell
        {
            CellReference = $"{ColumnLetter(colIndex)}{rowIndex}",
            DataType = CellValues.InlineString,
            StyleIndex = styleIndex,
            InlineString = new InlineString(text)
        };
    }

    private static Cell MakeNumberCell(int colIndex, uint rowIndex, decimal value, uint styleIndex) =>
        new()
        {
            CellReference = $"{ColumnLetter(colIndex)}{rowIndex}",
            DataType = CellValues.Number,
            StyleIndex = styleIndex,
            CellValue = new CellValue(value.ToString("0.####", CultureInfo.InvariantCulture))
        };

    private static Cell MakeFormulaNumberCell(int colIndex, uint rowIndex, string formula, decimal cachedValue, uint styleIndex) =>
        new()
        {
            CellReference = $"{ColumnLetter(colIndex)}{rowIndex}",
            DataType = CellValues.Number,
            StyleIndex = styleIndex,
            CellFormula = new CellFormula(formula),
            CellValue = new CellValue(cachedValue.ToString("0.####", CultureInfo.InvariantCulture))
        };

    private static string ColumnLetter(int colIndex)
    {
        string name = string.Empty;
        int n = colIndex;
        while (n > 0)
        {
            int rem = (n - 1) % 26;
            name = (char)('A' + rem) + name;
            n = (n - 1) / 26;
        }
        return name;
    }

    private static string FormatVnTime(DateTimeOffset? value) =>
        value.HasValue ? value.Value.ToOffset(VietnamUtcOffset).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : string.Empty;

    private static void GrowWidth(double[] widths, int colIndex, string? text, double minWidth, double maxWidth)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        double est = Math.Min(maxWidth, Math.Max(minWidth, text.Length * 1.12 + 3.0));
        if (est > widths[colIndex]) widths[colIndex] = Math.Round(est, 1);
    }

    private static int EstimateLines(string? text, int charsPerLine)
    {
        if (string.IsNullOrEmpty(text)) return 1;
        string[] explicitLines = text.Split('\n');
        int total = 0;
        foreach (string line in explicitLines)
        {
            total += Math.Max(1, (int)Math.Ceiling(line.Length / (double)charsPerLine));
        }
        return total;
    }

    private static string SanitizeXmlText(string? input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        var sb = new System.Text.StringBuilder(input.Length);
        foreach (char ch in input)
        {
            if (ch == '\t' || ch == '\n' || ch == '\r' || (ch >= 0x20 && ch <= 0xD7FF) || (ch >= 0xE000 && ch <= 0xFFFD))
            {
                sb.Append(ch);
            }
        }
        return sb.ToString();
    }

    // ==================== STYLESHEET (ISO/IEC 29500 VALID) ====================

    private static Stylesheet BuildStylesheet()
    {
        var numFmts = new NumberingFormats(
            new NumberingFormat { NumberFormatId = 164U, FormatCode = "#,##0.####" },
            new NumberingFormat { NumberFormatId = 165U, FormatCode = "#,##0" }
        );
        numFmts.Count = 2U;

        // Fonts:
        // 0: Default Calibri 10.5pt #0F172A
        // 1: Title Banner Calibri 15pt Bold White
        // 2: Subtitle Calibri 10pt Italic #1E3A5F
        // 3: Group Header Calibri 11pt Bold White
        // 4: Col Header Calibri 10.5pt Bold #0F172A
        // 5: Code/Total Bold Calibri 10.5pt Bold #0F172A
        // 6: H1 Blue Bold Calibri 10.5pt Bold #1D4ED8
        // 7: H2 Teal Bold Calibri 10.5pt Bold #0F766E
        // 8: Danger Red Bold Calibri 10.5pt Bold #B91C1C
        // 9: Success Green Bold Calibri 10.5pt Bold #047857
        // 10: Footer Bold Calibri 11pt Bold #0F172A
        // 11: Amber Bold Calibri 10.5pt Bold #B45309
        // 12: Purple Bold Calibri 10.5pt Bold #6D28D9
        var fonts = new Fonts(
            MakeFont(10.5, false, false, "0F172A"), // 0
            MakeFont(15.0, true, false, "FFFFFF"),  // 1
            MakeFont(10.0, false, true, "1E3A5F"),  // 2
            MakeFont(11.0, true, false, "FFFFFF"),  // 3
            MakeFont(10.5, true, false, "0F172A"),  // 4
            MakeFont(10.5, true, false, "0F172A"),  // 5
            MakeFont(10.5, true, false, "1D4ED8"),  // 6
            MakeFont(10.5, true, false, "0F766E"),  // 7
            MakeFont(10.5, true, false, "B91C1C"),  // 8
            MakeFont(10.5, true, false, "047857"),  // 9
            MakeFont(11.0, true, false, "0F172A"),  // 10
            MakeFont(10.5, true, false, "B45309"),  // 11
            MakeFont(10.5, true, false, "6D28D9")   // 12
        );
        fonts.Count = (uint)fonts.ChildElements.Count;

        // Fills (0 & 1 mandatory):
        // 0: None | 1: Gray125
        // 2: Title Navy #0F2942 | 3: Subtitle #EAF1FB
        // 4: Group General #1E3A5F | 5: Group H1 #1D4ED8 | 6: Group H2 #0F766E
        // 7: Col General #D9E2EC | 8: Col H1 #DBEAFE | 9: Col H2 #CCFBF1
        // 10: Even #FFFFFF | 11: Odd #F8FAFC | 12: Footer #E2E8F0
        // 13: Status Red #FEE2E2 | 14: Status Amber #FEF3C7 | 15: Status Green #DCFCE7 | 16: Status Purple #EDE9FE
        // 17: Group Status #92400E | 18: Col Status #FDE68A
        var fills = new Fills(
            new Fill(new PatternFill { PatternType = PatternValues.None }),     // 0
            new Fill(new PatternFill { PatternType = PatternValues.Gray125 }),  // 1
            MakeSolidFill("0F2942"), // 2
            MakeSolidFill("EAF1FB"), // 3
            MakeSolidFill("1E3A5F"), // 4
            MakeSolidFill("1D4ED8"), // 5
            MakeSolidFill("0F766E"), // 6
            MakeSolidFill("D9E2EC"), // 7
            MakeSolidFill("DBEAFE"), // 8
            MakeSolidFill("CCFBF1"), // 9
            MakeSolidFill("FFFFFF"), // 10
            MakeSolidFill("F8FAFC"), // 11
            MakeSolidFill("E2E8F0"), // 12
            MakeSolidFill("FEE2E2"), // 13
            MakeSolidFill("FEF3C7"), // 14
            MakeSolidFill("DCFCE7"), // 15
            MakeSolidFill("EDE9FE"), // 16
            MakeSolidFill("92400E"), // 17
            MakeSolidFill("FEF3C7")  // 18
        );
        fills.Count = (uint)fills.ChildElements.Count;

        var borders = new Borders(
            new Border(new LeftBorder(), new RightBorder(), new TopBorder(), new BottomBorder(), new DiagonalBorder()), // 0
            MakeFullBorder(BorderStyleValues.Thin, "CBD5E1"),                                                           // 1
            MakeFullBorder(BorderStyleValues.Thin, "E2E8F0"),                                                           // 2
            new Border(
                new LeftBorder(new Color { Rgb = "FF94A3B8" }) { Style = BorderStyleValues.Thin },
                new RightBorder(new Color { Rgb = "FF94A3B8" }) { Style = BorderStyleValues.Thin },
                new TopBorder(new Color { Rgb = "FF94A3B8" }) { Style = BorderStyleValues.Thin },
                new BottomBorder(new Color { Rgb = "FF0F2942" }) { Style = BorderStyleValues.Medium },
                new DiagonalBorder()),                                                                                  // 3
            new Border(
                new LeftBorder(new Color { Rgb = "FF94A3B8" }) { Style = BorderStyleValues.Thin },
                new RightBorder(new Color { Rgb = "FF94A3B8" }) { Style = BorderStyleValues.Thin },
                new TopBorder(new Color { Rgb = "FF0F2942" }) { Style = BorderStyleValues.Medium },
                new BottomBorder(new Color { Rgb = "FF0F2942" }) { Style = BorderStyleValues.Double },
                new DiagonalBorder())                                                                                   // 4
        );
        borders.Count = (uint)borders.ChildElements.Count;

        var cellStyleXfs = new CellStyleFormats(
            new CellFormat { NumberFormatId = 0U, FontId = 0U, FillId = 0U, BorderId = 0U }
        );
        cellStyleXfs.Count = 1U;

        // CellFormats (indices 0..43 must match constants above!)
        var cellXfs = new CellFormats(
            MakeXf(0, 0, 0, 0, HorizontalAlignmentValues.Left, false),       // 0: Default
            MakeXf(0, 1, 2, 0, HorizontalAlignmentValues.Center, false),     // 1: StyleTitleBanner
            MakeXf(0, 2, 3, 0, HorizontalAlignmentValues.Center, false),     // 2: StyleSubtitle
            MakeXf(0, 3, 4, 2, HorizontalAlignmentValues.Center, false),     // 3: StyleGroupGeneral
            MakeXf(0, 3, 5, 2, HorizontalAlignmentValues.Center, false),     // 4: StyleGroupH1
            MakeXf(0, 3, 6, 2, HorizontalAlignmentValues.Center, false),     // 5: StyleGroupH2
            MakeXf(0, 4, 7, 3, HorizontalAlignmentValues.Center, true),      // 6: StyleColHeaderGeneral
            MakeXf(0, 4, 8, 3, HorizontalAlignmentValues.Center, true),      // 7: StyleColHeaderH1
            MakeXf(0, 4, 9, 3, HorizontalAlignmentValues.Center, true),      // 8: StyleColHeaderH2

            // Even rows (Fill 10)
            MakeXf(0, 0, 10, 1, HorizontalAlignmentValues.Center, true),     // 9: StyleCenterEven
            MakeXf(0, 0, 10, 1, HorizontalAlignmentValues.Left, true),       // 10: StyleLeftWrapEven
            MakeXf(0, 5, 10, 1, HorizontalAlignmentValues.Left, false),      // 11: StyleCodeEven
            MakeXf(164, 0, 10, 1, HorizontalAlignmentValues.Right, false),   // 12: StyleNumGeneralEven
            MakeXf(164, 6, 10, 1, HorizontalAlignmentValues.Right, false),   // 13: StyleNumH1Even
            MakeXf(164, 7, 10, 1, HorizontalAlignmentValues.Right, false),   // 14: StyleNumH2Even
            MakeXf(164, 5, 10, 1, HorizontalAlignmentValues.Right, false),   // 15: StyleNumTotalEven
            MakeXf(164, 8, 10, 1, HorizontalAlignmentValues.Right, false),   // 16: StyleNumDangerEven
            MakeXf(164, 9, 10, 1, HorizontalAlignmentValues.Right, false),   // 17: StyleNumSuccessEven
            MakeXf(165, 0, 10, 1, HorizontalAlignmentValues.Center, false),  // 18: StyleIntCenterEven

            // Odd rows (Fill 11)
            MakeXf(0, 0, 11, 1, HorizontalAlignmentValues.Center, true),     // 19: StyleCenterOdd
            MakeXf(0, 0, 11, 1, HorizontalAlignmentValues.Left, true),       // 20: StyleLeftWrapOdd
            MakeXf(0, 5, 11, 1, HorizontalAlignmentValues.Left, false),      // 21: StyleCodeOdd
            MakeXf(164, 0, 11, 1, HorizontalAlignmentValues.Right, false),   // 22: StyleNumGeneralOdd
            MakeXf(164, 6, 11, 1, HorizontalAlignmentValues.Right, false),   // 23: StyleNumH1Odd
            MakeXf(164, 7, 11, 1, HorizontalAlignmentValues.Right, false),   // 24: StyleNumH2Odd
            MakeXf(164, 5, 11, 1, HorizontalAlignmentValues.Right, false),   // 25: StyleNumTotalOdd
            MakeXf(164, 8, 11, 1, HorizontalAlignmentValues.Right, false),   // 26: StyleNumDangerOdd
            MakeXf(164, 9, 11, 1, HorizontalAlignmentValues.Right, false),   // 27: StyleNumSuccessOdd
            MakeXf(165, 0, 11, 1, HorizontalAlignmentValues.Center, false),  // 28: StyleIntCenterOdd

            // Footer summary row (Fill 12, Border 4)
            MakeXf(0, 10, 12, 4, HorizontalAlignmentValues.Center, false),   // 29: StyleFooterLabel
            MakeXf(164, 10, 12, 4, HorizontalAlignmentValues.Right, false),  // 30: StyleFooterNum
            MakeXf(164, 6, 12, 4, HorizontalAlignmentValues.Right, false),   // 31: StyleFooterNumH1
            MakeXf(164, 7, 12, 4, HorizontalAlignmentValues.Right, false),   // 32: StyleFooterNumH2
            MakeXf(0, 10, 12, 4, HorizontalAlignmentValues.Center, false),   // 33: StyleFooterEmpty
            MakeXf(164, 9, 12, 4, HorizontalAlignmentValues.Right, false),   // 34: StyleFooterNumSuccess

            // Stock status badge styles (35..38) + Status group/col header (39..40) + Order qty styles (41..43)
            MakeXf(0, 8, 13, 1, HorizontalAlignmentValues.Center, false),    // 35: StyleStatusOutOfStock
            MakeXf(0, 11, 14, 1, HorizontalAlignmentValues.Center, false),   // 36: StyleStatusBelowMin
            MakeXf(0, 9, 15, 1, HorizontalAlignmentValues.Center, false),    // 37: StyleStatusNormal
            MakeXf(0, 12, 16, 1, HorizontalAlignmentValues.Center, false),   // 38: StyleStatusOverMax
            MakeXf(0, 3, 17, 2, HorizontalAlignmentValues.Center, false),    // 39: StyleGroupStatus
            MakeXf(0, 4, 18, 3, HorizontalAlignmentValues.Center, true),     // 40: StyleColHeaderStatus
            MakeXf(164, 11, 10, 1, HorizontalAlignmentValues.Right, false),  // 41: StyleNumOrderEven
            MakeXf(164, 11, 11, 1, HorizontalAlignmentValues.Right, false),  // 42: StyleNumOrderOdd
            MakeXf(164, 11, 12, 4, HorizontalAlignmentValues.Right, false),  // 43: StyleFooterNumOrder

            // Purchase Order (ME/QT.02-BM.18) styles (44..49)
            MakeXf(0, 10, 3, 1, HorizontalAlignmentValues.Center, true),     // 44: StylePoHeaderTitle
            MakeXf(0, 0, 11, 1, HorizontalAlignmentValues.Left, true),       // 45: StylePoHeaderMeta
            MakeXf(0, 4, 8, 1, HorizontalAlignmentValues.Center, false),     // 46: StylePoSectionNum
            MakeXf(0, 4, 8, 1, HorizontalAlignmentValues.Left, true),        // 47: StylePoSectionTitle
            MakeXf(0, 4, 0, 0, HorizontalAlignmentValues.Center, false),     // 48: StylePoSignHeader
            MakeXf(0, 2, 0, 0, HorizontalAlignmentValues.Center, false)      // 49: StylePoSignName
        );
        cellXfs.Count = (uint)cellXfs.ChildElements.Count;

        return new Stylesheet(numFmts, fonts, fills, borders, cellStyleXfs, cellXfs);
    }

    private static string ToArgb(string rgbHex) =>
        rgbHex.Length == 6 ? $"FF{rgbHex}" : rgbHex;

    private static Font MakeFont(double size, bool bold, bool italic, string rgbHex)
    {
        var font = new Font();
        if (bold) font.AppendChild(new Bold());
        if (italic) font.AppendChild(new Italic());
        font.AppendChild(new FontSize { Val = size });
        font.AppendChild(new Color { Rgb = ToArgb(rgbHex) });
        font.AppendChild(new FontName { Val = "Calibri" });
        return font;
    }

    private static Fill MakeSolidFill(string rgbHex) =>
        new(new PatternFill(new ForegroundColor { Rgb = ToArgb(rgbHex) }) { PatternType = PatternValues.Solid });

    private static Border MakeFullBorder(BorderStyleValues style, string rgbHex)
    {
        string argb = ToArgb(rgbHex);
        return new Border(
            new LeftBorder(new Color { Rgb = argb }) { Style = style },
            new RightBorder(new Color { Rgb = argb }) { Style = style },
            new TopBorder(new Color { Rgb = argb }) { Style = style },
            new BottomBorder(new Color { Rgb = argb }) { Style = style },
            new DiagonalBorder());
    }

    private static CellFormat MakeXf(
        uint numFmtId,
        uint fontId,
        uint fillId,
        uint borderId,
        HorizontalAlignmentValues hAlign,
        bool wrapText)
    {
        return new CellFormat
        {
            NumberFormatId = numFmtId,
            FontId = fontId,
            FillId = fillId,
            BorderId = borderId,
            FormatId = 0U,
            ApplyNumberFormat = numFmtId > 0U,
            ApplyFont = true,
            ApplyFill = fillId > 0U,
            ApplyBorder = borderId > 0U,
            ApplyAlignment = true,
            Alignment = new Alignment
            {
                Horizontal = hAlign,
                Vertical = VerticalAlignmentValues.Center,
                WrapText = wrapText
            }
        };
    }
}
