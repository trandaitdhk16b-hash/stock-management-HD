using System.Text.Json;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;

namespace WmsDemo.Tests;

public class SparePartsRulesTests
{
    [Theory]
    [InlineData(10.0, 10.0, true, null)]
    [InlineData(10.5, 4.25, true, null)]
    [InlineData(0.0, 0.0, true, null)]
    [InlineData(5.0, 5.0001, false, ErrorCodes.ErrActualExceedsAllocated)]
    [InlineData(2.0, 3.0, false, ErrorCodes.ErrActualExceedsAllocated)]
    [InlineData(-1.0, 0.0, false, ErrorCodes.ErrValidation)]
    [InlineData(5.0, -0.5, false, ErrorCodes.ErrValidation)]
    public void ValidateWorkshopUsage_EnforcesActualLteAllocated(
        decimal allocated,
        decimal actual,
        bool expectedValid,
        string? expectedError)
    {
        var result = SparePartsRuleEngine.ValidateWorkshopUsage(allocated, actual);
        Assert.Equal(expectedValid, result.IsValid);
        Assert.Equal(expectedError, result.ErrorCode);
    }

    [Theory]
    [InlineData(0.0, 0.0, true, null)]
    [InlineData(5.5, 5.5, true, null)]
    [InlineData(12.5, 25.0, true, null)]
    [InlineData(10.0, 9.9999, false, ErrorCodes.ErrValidation)]
    [InlineData(-1.0, 5.0, false, ErrorCodes.ErrValidation)]
    [InlineData(2.0, -1.0, false, ErrorCodes.ErrValidation)]
    public void ValidateMinMax_EnforcesMaxGteMinAndNonNegative(
        decimal minQty,
        decimal maxQty,
        bool expectedValid,
        string? expectedError)
    {
        var result = SparePartsRuleEngine.ValidateMinMax(minQty, maxQty);
        Assert.Equal(expectedValid, result.IsValid);
        Assert.Equal(expectedError, result.ErrorCode);
    }

    [Theory]
    [InlineData(0.0, true, null)]
    [InlineData(2.5, true, null)]
    [InlineData(1.25, true, null)]
    [InlineData(-0.0001, false, ErrorCodes.ErrNegativeStockForbidden)]
    [InlineData(-5.0, false, ErrorCodes.ErrNegativeStockForbidden)]
    public void ValidateWarehouseStock_RejectsNegativeStock(
        decimal stockQty,
        bool expectedValid,
        string? expectedError)
    {
        var result = SparePartsRuleEngine.ValidateWarehouseStock(stockQty);
        Assert.Equal(expectedValid, result.IsValid);
        Assert.Equal(expectedError, result.ErrorCode);
    }

    [Theory]
    [InlineData("BELOW_MIN", true, null)]
    [InlineData("ENGINEER_REQUEST", true, null)]
    [InlineData("engineer_request", true, null)]
    [InlineData("MANUAL", false, ErrorCodes.ErrValidation)]
    [InlineData("", false, ErrorCodes.ErrValidation)]
    public void ValidateOrderType_AcceptsOnlyBelowMinOrEngineerRequest(
        string orderType,
        bool expectedValid,
        string? expectedError)
    {
        var result = SparePartsRuleEngine.ValidateOrderType(orderType);
        Assert.Equal(expectedValid, result.IsValid);
        Assert.Equal(expectedError, result.ErrorCode);
    }

    [Theory]
    [InlineData(1, true, null)]
    [InlineData(2, true, null)]
    [InlineData(3, true, null)]
    [InlineData(0, false, ErrorCodes.ErrValidation)]
    [InlineData(4, false, ErrorCodes.ErrValidation)]
    [InlineData(-1, false, ErrorCodes.ErrValidation)]
    public void ValidateOrderPriority_AcceptsOnly1To3(
        short priority,
        bool expectedValid,
        string? expectedError)
    {
        var result = SparePartsRuleEngine.ValidateOrderPriority(priority);
        Assert.Equal(expectedValid, result.IsValid);
        Assert.Equal(expectedError, result.ErrorCode);
    }

    [Theory]
    [InlineData("DA_LEN_DON", true, null)]
    [InlineData("DA_TIEP_NHAN", true, null)]
    [InlineData("DA_DAT_HANG", true, null)]
    [InlineData("CHO_GIAO_HANG", true, null)]
    [InlineData("DA_NHAN_HANG", true, null)]
    [InlineData("HUY", true, null)]
    [InlineData("ALERTED", false, ErrorCodes.ErrValidation)]
    [InlineData("DRAFT", false, ErrorCodes.ErrValidation)]
    [InlineData("ORDERED", false, ErrorCodes.ErrValidation)]
    [InlineData("COMPLETED", false, ErrorCodes.ErrValidation)]
    [InlineData("CANCELLED", false, ErrorCodes.ErrValidation)]
    public void ValidateOrderStatus_AcceptsOnly6StandardStatuses(
        string status,
        bool expectedValid,
        string? expectedError)
    {
        var result = SparePartsRuleEngine.ValidateOrderStatus(status);
        Assert.Equal(expectedValid, result.IsValid);
        Assert.Equal(expectedError, result.ErrorCode);
    }

    [Fact]
    public void ValidateNgayCanForOrderType_BlocksNgayCanOnBelowMinAndAllowsOnEngineerRequest()
    {
        var d = new DateOnly(2026, 12, 15);

        var r1 = SparePartsRuleEngine.ValidateNgayCanForOrderType(OrderTypes.BelowMin, d);
        Assert.False(r1.IsValid);
        Assert.Equal(ErrorCodes.ErrNgayCanOnlyEngineer, r1.ErrorCode);

        var r2 = SparePartsRuleEngine.ValidateNgayCanForOrderType(OrderTypes.BelowMin, null);
        Assert.True(r2.IsValid);

        var r3 = SparePartsRuleEngine.ValidateNgayCanForOrderType(OrderTypes.EngineerRequest, d);
        Assert.True(r3.IsValid);

        var r4 = SparePartsRuleEngine.ValidateNgayCanForOrderType(OrderTypes.EngineerRequest, null);
        Assert.True(r4.IsValid);
    }

    [Theory]
    [InlineData("2026-12-01", true, true)]
    [InlineData("", true, false)]
    [InlineData(null, true, false)]
    [InlineData("01/12/2026", false, false)]
    [InlineData("not-a-date", false, false)]
    public void TryParseNgayCan_ValidatesIsoDateFormat(string? raw, bool expectedValid, bool expectedHasDate)
    {
        var result = SparePartsRuleEngine.TryParseNgayCan(raw, out DateOnly? parsed);
        Assert.Equal(expectedValid, result.IsValid);
        Assert.Equal(expectedHasDate, parsed.HasValue);
    }

    [Theory]
    [InlineData(4.25, 5.75, 12.5, 10.0, -2.5, true, 2.5)]
    [InlineData(1.25, 2.5, 5.0, 3.75, -1.25, true, 1.25)]
    [InlineData(6.0, 8.0, 10.0, 14.0, 4.0, false, 0.0)]
    [InlineData(5.0, 5.0, 10.0, 10.0, 0.0, false, 0.0)]
    [InlineData(0.0, 0.0, 3.5, 0.0, -3.5, true, 3.5)]
    public void ComputeOrderMetrics_ComputesExactNumeric18_4Shortfall(
        decimal h1,
        decimal h2,
        decimal minQty,
        decimal expectedTotal,
        decimal expectedDiff,
        bool expectedBelowMin,
        decimal expectedSuggestedOrder)
    {
        Assert.Equal(expectedTotal, SparePartsRuleEngine.ComputeTotalStock(h1, h2));
        Assert.Equal(expectedDiff, SparePartsRuleEngine.ComputeMinDiff(h1, h2, minQty));
        Assert.Equal(expectedBelowMin, SparePartsRuleEngine.IsBelowMin(h1, h2, minQty));
        Assert.Equal(expectedSuggestedOrder, SparePartsRuleEngine.ComputeSuggestedOrderQty(h1, h2, minQty));
    }

    [Theory]
    [InlineData("RESOLVED", "Đã gộp mã vào 01-01-3252", true, null)]
    [InlineData("REJECTED", "Dòng rác thừa khoảng trắng", true, null)]
    [InlineData("RESOLVED", "", false, ErrorCodes.ErrValidation)]
    [InlineData("RESOLVED", "   ", false, ErrorCodes.ErrValidation)]
    [InlineData("PENDING_REVIEW", "Note", false, ErrorCodes.ErrValidation)]
    public void ValidateDuplicateResolve_RequiresValidStatusAndAdminNote(
        string status,
        string adminNote,
        bool expectedValid,
        string? expectedError)
    {
        var result = SparePartsRuleEngine.ValidateDuplicateResolve(status, adminNote);
        Assert.Equal(expectedValid, result.IsValid);
        Assert.Equal(expectedError, result.ErrorCode);
    }

    [Fact]
    public void SnakeCaseJsonSerialization_MatchesApiContractExactFieldNames()
    {
        var opts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
        var now = DateTimeOffset.UtcNow;

        var overview = new SparePartOverviewItemDto(
            1, "01-01-2634", "Rơ le", "MY2N", "Omron", "Tủ điện", "Chiếc",
            12m, 8m, 10m, 0m, 6m, 4, "BS, PS, ASS, ME",
            10m, 6m, 8m, 0m, 4m, 28m,
            15m, 30m, 4m, 6m, 10m, -5m, true, 5m);

        using (var doc = JsonDocument.Parse(JsonSerializer.Serialize(overview, opts)))
        {
            var root = doc.RootElement;
            Assert.True(root.TryGetProperty("ma_vat_tu", out _));
            Assert.True(root.TryGetProperty("ton_kho_h1", out _));
            Assert.True(root.TryGetProperty("ton_kho_h2", out _));
            Assert.True(root.TryGetProperty("tong_ton_kho", out _));
            Assert.True(root.TryGetProperty("chenh_lech_min", out _));
            Assert.True(root.TryGetProperty("is_below_min", out _));
            Assert.True(root.TryGetProperty("suggested_order_qty", out _));
            Assert.True(root.TryGetProperty("thiet_bi_bs", out _));
            Assert.True(root.TryGetProperty("thiet_bi_ass", out _));
            Assert.True(root.TryGetProperty("thiet_bi_qc", out _));
            Assert.True(root.TryGetProperty("thuc_te_ass", out _));
            Assert.True(root.TryGetProperty("thuc_te_qc", out _));
            Assert.True(root.TryGetProperty("thuc_te_me", out _));
            Assert.True(root.TryGetProperty("tong_sl_thuc_te", out _));
        }

        var summary = new DashboardSummaryDto(20, 5, 100m, 200m, 300m, 8, 4, 3, 2, 1, 4, []);
        using (var sumDoc = JsonDocument.Parse(JsonSerializer.Serialize(summary, opts)))
        {
            var root = sumDoc.RootElement;
            Assert.True(root.TryGetProperty("total_stock_h1", out _));
            Assert.True(root.TryGetProperty("total_stock_h2", out _));
            Assert.True(root.TryGetProperty("total_stock_all", out _));
            Assert.True(root.TryGetProperty("open_orders_count", out _));
            Assert.True(root.TryGetProperty("below_min_orders_count", out _));
            Assert.True(root.TryGetProperty("engineer_orders_count", out _));
            Assert.True(root.TryGetProperty("received_orders_count", out _));
        }

        var theKho = new TheKhoTongItemDto(
            1, "01-01-2634", "Rơ le", "Chiếc", 4m, 6m,
            "K1-A01", "Dự phòng", "Manager H1", "BS", "DP", now,
            "K2-A01", "Dự phòng H2", "Manager H2", "ASS", "CTLM", "DP", now);
        using (var tkDoc = JsonDocument.Parse(JsonSerializer.Serialize(theKho, opts)))
        {
            var root = tkDoc.RootElement;
            string[] expectedProps =
            [
                "stt", "ma_vat_tu", "ten_vat_tu", "don_vi", "ton_kho_h1", "ton_kho_h2",
                "h1_vi_tri", "h1_muc_dich", "h1_nguoi_dat", "h1_nhom", "h1_phan_loai", "h1_thoi_gian_nhap",
                "h2_vi_tri", "h2_muc_dich", "h2_nguoi_dat", "h2_nhom", "h2_md", "h2_phan_loai", "h2_thoi_gian_nhap"
            ];
            foreach (string prop in expectedProps)
            {
                Assert.True(root.TryGetProperty(prop, out _), $"Missing JSON property '{prop}' on TheKhoTongItemDto");
            }
        }

        var order = new OrderDto(
            1, OrderTypes.EngineerRequest, "01-01-2634", "Rơ le", "Chiếc", "H1",
            10m, 15m, 5m, 1, "Thay gấp", "Cần giao kèm đế", "2026-12-05",
            Guid.NewGuid(), "Kỹ sư Demo", "Body Shop", OrderStatuses.DaLenDon, null, now, now);
        using (var ordDoc = JsonDocument.Parse(JsonSerializer.Serialize(order, opts)))
        {
            var root = ordDoc.RootElement;
            string[] expectedProps =
            [
                "order_id", "order_type", "ma_vat_tu", "ten_vat_tu", "don_vi", "kho_yeu_cau",
                "current_stock_snapshot", "min_qty_snapshot", "sl_can_dat", "muc_do_uu_tien",
                "muc_dich_su_dung", "thong_tin_can_sua", "ngay_can", "nguoi_dat_user_id",
                "nguoi_dat", "xuong_yeu_cau", "tinh_trang_xu_ly", "ngay_nhan", "created_at", "updated_at"
            ];
            foreach (string prop in expectedProps)
            {
                Assert.True(root.TryGetProperty(prop, out _), $"Missing JSON property '{prop}' on OrderDto");
            }
        }

        var whResp = new WarehouseStockUpdateResponse(
            "01-01-2634", 4m, 6m, 10m, 15m, -5m, true, 5m,
            "K2-A01", "DP", "CTLM", "Dự phòng", "Manager H2", "BS", now, "manager_h2", now);
        using (var whDoc = JsonDocument.Parse(JsonSerializer.Serialize(whResp, opts)))
        {
            var root = whDoc.RootElement;
            string[] expectedProps =
            [
                "ma_vat_tu", "ton_kho_h1", "ton_kho_h2", "tong_ton_kho", "min_qty",
                "chenh_lech_min", "is_below_min", "suggested_order_qty",
                "vi_tri", "phan_loai", "md", "muc_dich", "nguoi_dat", "nhom", "thoi_gian_nhap",
                "updated_by", "updated_at"
            ];
            foreach (string prop in expectedProps)
            {
                Assert.True(root.TryGetProperty(prop, out _), $"Missing JSON property '{prop}' on WarehouseStockUpdateResponse");
            }
        }
    }
}
