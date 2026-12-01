using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Tests;

public sealed class ApprovalWorkflowTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("ALL", null)]
    [InlineData("H1", "H1")]
    [InlineData("h1", "H1")]
    [InlineData("HTMV1", "H1")]
    [InlineData("H2", "H2")]
    [InlineData("HTMV2", "H2")]
    public void WarehouseScopeFilter_Normalize_MapsExpectedPlant(string? input, string? expected)
    {
        Assert.Equal(expected, WarehouseScopeFilter.Normalize(input));
    }

    [Fact]
    public void WarehouseScopeFilter_BuildPredicates_ReturnStrictPlantConditions()
    {
        Assert.Null(WarehouseScopeFilter.BuildMaterialScopeSql("ALL"));
        string? h1Sql = WarehouseScopeFilter.BuildMaterialScopeSql("H1");
        string? h2Sql = WarehouseScopeFilter.BuildMaterialScopeSql("H2");

        Assert.NotNull(h1Sql);
        Assert.Contains("plant_code = 'H1'", h1Sql);
        Assert.Contains("h1.ton_kho_h1", h1Sql);
        Assert.DoesNotContain("h2.ton_kho_h2", h1Sql);

        Assert.NotNull(h2Sql);
        Assert.Contains("plant_code = 'H2'", h2Sql);
        Assert.Contains("h2.ton_kho_h2", h2Sql);
        Assert.DoesNotContain("h1.ton_kho_h1", h2Sql);
    }

    [Fact]
    public void DailyTasks_ComputeScheduleStatus_ClassifiesAllFourStatesAccurately()
    {
        var now = new DateTimeOffset(2026, 12, 1, 15, 0, 0, TimeSpan.FromHours(7));
        var deadline = new DateTimeOffset(2026, 12, 1, 17, 0, 0, TimeSpan.FromHours(7));
        var pastDeadline = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.FromHours(7));

        Assert.Equal("IN_PROGRESS", DailyTasksRepository.ComputeScheduleStatus("IN_PROGRESS", deadline, null, now));
        Assert.Equal("OVERDUE", DailyTasksRepository.ComputeScheduleStatus("IN_PROGRESS", pastDeadline, null, now));
        Assert.Equal("ON_TIME", DailyTasksRepository.ComputeScheduleStatus("COMPLETED", deadline, now, now));
        Assert.Equal("COMPLETED_LATE", DailyTasksRepository.ComputeScheduleStatus("COMPLETED", pastDeadline, now, now));
    }
    [Theory]
    [InlineData("SPARE_H1", "any.xlsx", "H1")]
    [InlineData("SPARE_H2", "any.xlsx", "H2")]
    [InlineData("SPARE_PARTS", "Spare H1.xlsx", "H1")]
    [InlineData("SPARE_PARTS", "Spare H2.xlsx", "H2")]
    [InlineData("THE_KHO_TONG", "6.THẺ KHO TỔNG H1+H2 THÁNG 11.2026 (2).xlsx", "BOTH")]
    public void InferTargetPlantFromBatch_ResolvesExpectedPlant(string sourceType, string fileName, string expected)
    {
        string? actual = ImportPipelineRepository.InferTargetPlantFromBatch(sourceType, fileName);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ApplyMaterialOverride_PreservesBaseFieldsAndAppliesAdminEdits()
    {
        string rawJson = """
            {
              "ten_vat_tu": "Van điện từ SMC",
              "dac_diem_ky_thuat": "24VDC",
              "don_vi": "Chiếc",
              "nha_san_xuat": "SMC",
              "ton_kho_h1": 2,
              "ton_kho_h2": 0,
              "min_qty": 1,
              "max_qty": 5,
              "tt_es": 3
            }
            """;

        PayloadMaterialData basePayload = ImportPipelineRepository.ParsePayload(rawJson);
        Assert.Equal("Van điện từ SMC", basePayload.TenVatTu);
        Assert.True(basePayload.WorkshopUsages.ContainsKey("ES"));

        var ov = new MaterialUpsertOverrideDto(
            DacDiemKyThuat: "SY5120-5LZD-01 24VDC Ren 1/8",
            MinQty: 4m,
            MaxQty: 2m, // intentionally < Min to verify auto-clamp
            TonKhoH2: 10m,
            TargetPlant: "H2",
            NguoiDat: "Nguyễn Văn A",
            MucDich: "Dự phòng dây chuyền hàn H2",
            ViTri: "Kệ B2-04",
            XuongSuDung: "BS, ES");

        PayloadMaterialData merged = ImportPipelineRepository.ApplyMaterialOverride(basePayload, ov, "H2");

        Assert.Equal("Van điện từ SMC", merged.TenVatTu); // untouched preserved
        Assert.Equal("SY5120-5LZD-01 24VDC Ren 1/8", merged.DacDiemKyThuat);
        Assert.Equal(4m, merged.MinQty);
        Assert.Equal(4m, merged.MaxQty); // clamped >= Min
        Assert.Equal(2m, merged.TonKhoH1); // untouched H1 preserved
        Assert.Equal(10m, merged.TonKhoH2); // updated H2
        Assert.Equal("Kệ B2-04", merged.H2ViTri);
        Assert.Equal("Nguyễn Văn A", merged.H2NguoiDat);
        Assert.Equal("Dự phòng dây chuyền hàn H2", merged.H2MucDich);
        Assert.True(merged.WorkshopUsages.ContainsKey("BS"));
        Assert.True(merged.WorkshopUsages.ContainsKey("ES"));
    }

    [Fact]
    public void ApplyMaterialOverride_NullOverride_ReturnsBasePayloadUnchanged()
    {
        PayloadMaterialData basePayload = ImportPipelineRepository.ParsePayload("""
            {"ten_vat_tu":"Cảm biến quang","don_vi":"Cái","ton_kho_h1":7,"min_qty":2,"max_qty":6}
            """);

        PayloadMaterialData result = ImportPipelineRepository.ApplyMaterialOverride(basePayload, null, "H1");
        Assert.Equal("Cảm biến quang", result.TenVatTu);
        Assert.Equal(7m, result.TonKhoH1);
        Assert.Equal(2m, result.MinQty);
        Assert.Equal(6m, result.MaxQty);
    }
}
