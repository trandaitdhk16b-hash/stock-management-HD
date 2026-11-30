using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WmsDemo.Api.Controllers;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Data;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Tests;

public class ControllerValidationTests
{
    private static readonly IDbConnectionFactory DummyFactory =
        new NpgsqlConnectionFactory("Host=127.0.0.1;Port=5432;Database=wms_demo_db");

    private static ControllerContext BuildContext(string role, string plantScope, string username = "test_user")
    {
        var identity = new ClaimsIdentity(
        [
            new Claim("sub", Guid.NewGuid().ToString()),
            new Claim("username", username),
            new Claim("full_name", "Test User"),
            new Claim("role", role),
            new Claim("plant_scope", plantScope)
        ], "TestAuth");

        return new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
    }

    [Fact]
    public async Task WarehousesController_Htmv2AndEngineerUpdatingH1_Returns403ErrForbiddenWarehouseH1()
    {
        var managerH2Ctrl = new WarehousesController(new SparePartsRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Manager, "HTMV2", "manager_h2")
        };

        IActionResult r1 = await managerH2Ctrl.UpdateWarehouseH1(
            "01-01-2634",
            new UpdateWarehouseH1Request(TonKhoH1: 10m, Reason: "Test"),
            CancellationToken.None);

        var obj1 = Assert.IsType<ObjectResult>(r1);
        Assert.Equal(StatusCodes.Status403Forbidden, obj1.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenWarehouseH1, Assert.IsType<ApiErrorResponse>(obj1.Value).ErrorCode);

        var engCtrl = new WarehousesController(new SparePartsRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Engineer, "ALL", "engineer_demo")
        };

        IActionResult r2 = await engCtrl.UpdateWarehouseH1(
            "01-01-2634",
            new UpdateWarehouseH1Request(TonKhoH1: 10m, ViTri: "K1-A01", PhanLoai: "DP"),
            CancellationToken.None);

        var obj2 = Assert.IsType<ObjectResult>(r2);
        Assert.Equal(StatusCodes.Status403Forbidden, obj2.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenWarehouseH1, Assert.IsType<ApiErrorResponse>(obj2.Value).ErrorCode);
    }

    [Fact]
    public async Task WarehousesController_Htmv1AndEngineerUpdatingH2_Returns403ErrForbiddenWarehouseH2()
    {
        var managerH1Ctrl = new WarehousesController(new SparePartsRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Manager, "HTMV1", "manager_h1")
        };

        IActionResult r1 = await managerH1Ctrl.UpdateWarehouseH2(
            "01-01-2634",
            new UpdateWarehouseH2Request(TonKhoH2: 10m, Reason: "Test"),
            CancellationToken.None);

        var obj1 = Assert.IsType<ObjectResult>(r1);
        Assert.Equal(StatusCodes.Status403Forbidden, obj1.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenWarehouseH2, Assert.IsType<ApiErrorResponse>(obj1.Value).ErrorCode);

        var engCtrl = new WarehousesController(new SparePartsRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Engineer, "ALL", "engineer_demo")
        };

        IActionResult r2 = await engCtrl.UpdateWarehouseH2(
            "01-01-2634",
            new UpdateWarehouseH2Request(TonKhoH2: 10m, ViTri: "K2-A01", Md: "CTLM", PhanLoai: "DP"),
            CancellationToken.None);

        var obj2 = Assert.IsType<ObjectResult>(r2);
        Assert.Equal(StatusCodes.Status403Forbidden, obj2.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenWarehouseH2, Assert.IsType<ApiErrorResponse>(obj2.Value).ErrorCode);
    }

    [Fact]
    public async Task WarehousesController_NegativeStockOrEmptyBody_Returns400()
    {
        var controller = new WarehousesController(new SparePartsRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Admin, "ALL", "admin_demo")
        };

        IActionResult r1 = await controller.UpdateWarehouseH1("01-01-2634", new UpdateWarehouseH1Request(TonKhoH1: -1m), CancellationToken.None);
        var bad1 = Assert.IsType<BadRequestObjectResult>(r1);
        Assert.Equal(ErrorCodes.ErrNegativeStockForbidden, Assert.IsType<ApiErrorResponse>(bad1.Value).ErrorCode);

        IActionResult r2 = await controller.UpdateWarehouseH2("01-01-2634", new UpdateWarehouseH2Request(TonKhoH2: -0.5m), CancellationToken.None);
        var bad2 = Assert.IsType<BadRequestObjectResult>(r2);
        Assert.Equal(ErrorCodes.ErrNegativeStockForbidden, Assert.IsType<ApiErrorResponse>(bad2.Value).ErrorCode);

        IActionResult r3 = await controller.UpdateWarehouseH1("01-01-2634", new UpdateWarehouseH1Request(), CancellationToken.None);
        var bad3 = Assert.IsType<BadRequestObjectResult>(r3);
        Assert.Equal(ErrorCodes.ErrValidation, Assert.IsType<ApiErrorResponse>(bad3.Value).ErrorCode);
    }

    [Fact]
    public async Task MaterialsController_ActualExceedsAllocated_Returns400ErrActualExceedsAllocated()
    {
        var controller = new MaterialsController(new SparePartsRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Manager, "HTMV1", "manager_h1")
        };

        var req = new UpdateMaterialWorkshopsRequest([new WorkshopUsageInput("BS", 5m, 6m)]);
        IActionResult result = await controller.UpdateMaterialWorkshops("01-01-2634", req, CancellationToken.None);

        var bad = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(ErrorCodes.ErrActualExceedsAllocated, Assert.IsType<ApiErrorResponse>(bad.Value).ErrorCode);
    }

    [Fact]
    public async Task MaterialsController_MinMaxInvalid_Returns400ErrValidation()
    {
        var controller = new MaterialsController(new SparePartsRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Admin, "ALL", "admin_demo")
        };

        IActionResult result = await controller.UpdateMinMax("01-01-2634", new UpdateMinMaxRequest(10m, 8m), CancellationToken.None);

        var bad = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(ErrorCodes.ErrValidation, Assert.IsType<ApiErrorResponse>(bad.Value).ErrorCode);
    }

    [Fact]
    public async Task MaterialsController_StaffAndEngineerCreateMaterial_Returns403ErrForbiddenRole()
    {
        var staffCtrl = new MaterialsController(new SparePartsRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Staff, "HTMV2", "staff_h2")
        };

        var req = new CreateMaterialRequest("NEW-01", null, "Test", null, null, "Chiếc", null, 1m, 5m, 0m, 0m, null);
        IActionResult r1 = await staffCtrl.CreateMaterial(req, CancellationToken.None);

        var obj1 = Assert.IsType<ObjectResult>(r1);
        Assert.Equal(StatusCodes.Status403Forbidden, obj1.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenRole, Assert.IsType<ApiErrorResponse>(obj1.Value).ErrorCode);

        var engCtrl = new MaterialsController(new SparePartsRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Engineer, "ALL", "engineer_demo")
        };

        IActionResult r2 = await engCtrl.CreateMaterial(req, CancellationToken.None);
        var obj2 = Assert.IsType<ObjectResult>(r2);
        Assert.Equal(StatusCodes.Status403Forbidden, obj2.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenRole, Assert.IsType<ApiErrorResponse>(obj2.Value).ErrorCode);
    }

    [Fact]
    public async Task AdminController_ResetCoreData_EnforcesAdminRoleAndConfirmCodeAndReason()
    {
        var managerCtrl = new AdminController(new AdminRepository(DummyFactory), DummyFactory)
        {
            ControllerContext = BuildContext(Roles.Manager, "HTMV1", "manager_h1")
        };

        IActionResult r403 = await managerCtrl.ResetCoreData(
            new ResetCoreDataRequest("RESET_DATA", "Testing reset"),
            CancellationToken.None);
        var obj403 = Assert.IsType<ObjectResult>(r403);
        Assert.Equal(StatusCodes.Status403Forbidden, obj403.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenAdminOnly, Assert.IsType<ApiErrorResponse>(obj403.Value).ErrorCode);

        var adminCtrl = new AdminController(new AdminRepository(DummyFactory), DummyFactory)
        {
            ControllerContext = BuildContext(Roles.Admin, "ALL", "admin_demo")
        };

        IActionResult rBadConfirm = await adminCtrl.ResetCoreData(
            new ResetCoreDataRequest("WRONG_CODE", "Testing reset"),
            CancellationToken.None);
        var bad1 = Assert.IsType<BadRequestObjectResult>(rBadConfirm);
        Assert.Equal(ErrorCodes.ErrValidation, Assert.IsType<ApiErrorResponse>(bad1.Value).ErrorCode);

        IActionResult rEmptyReason = await adminCtrl.ResetCoreData(
            new ResetCoreDataRequest("RESET_DATA", "   "),
            CancellationToken.None);
        var bad2 = Assert.IsType<BadRequestObjectResult>(rEmptyReason);
        Assert.Equal(ErrorCodes.ErrValidation, Assert.IsType<ApiErrorResponse>(bad2.Value).ErrorCode);
    }

    [Fact]
    public async Task DuplicatesController_ResolveDuplicateGroup_ValidatesRoleQueueIdsActionAndAssignNewCode()
    {
        var staffCtrl = new DuplicatesController(new DuplicateStagingRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Staff, "HTMV2", "staff_h2")
        };

        IActionResult r403 = await staffCtrl.ResolveDuplicateGroup(
            new ResolveDuplicateGroupRequest([1], DuplicateResolutionActions.MERGE_SUM, null, "Gộp", null),
            CancellationToken.None);
        var obj403 = Assert.IsType<ObjectResult>(r403);
        Assert.Equal(StatusCodes.Status403Forbidden, obj403.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenRole, Assert.IsType<ApiErrorResponse>(obj403.Value).ErrorCode);

        var managerCtrl = new DuplicatesController(new DuplicateStagingRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Manager, "HTMV1", "manager_h1")
        };

        // Empty queue_ids -> 400
        IActionResult rEmptyIds = await managerCtrl.ResolveDuplicateGroup(
            new ResolveDuplicateGroupRequest([], DuplicateResolutionActions.MERGE_SUM, null, "Gộp", null),
            CancellationToken.None);
        Assert.Equal(ErrorCodes.ErrValidation, Assert.IsType<ApiErrorResponse>(Assert.IsType<BadRequestObjectResult>(rEmptyIds).Value).ErrorCode);

        // Invalid resolution_action -> 400
        IActionResult rBadAction = await managerCtrl.ResolveDuplicateGroup(
            new ResolveDuplicateGroupRequest([1], "INVALID_ACTION", null, "Test", null),
            CancellationToken.None);
        Assert.Equal(ErrorCodes.ErrValidation, Assert.IsType<ApiErrorResponse>(Assert.IsType<BadRequestObjectResult>(rBadAction).Value).ErrorCode);

        // ASSIGN_NEW_CODE without target_ma_vat_tu -> 400
        IActionResult rMissingTarget = await managerCtrl.ResolveDuplicateGroup(
            new ResolveDuplicateGroupRequest([1], DuplicateResolutionActions.ASSIGN_NEW_CODE, "  ", "Tách mã", null),
            CancellationToken.None);
        Assert.Equal(ErrorCodes.ErrValidation, Assert.IsType<ApiErrorResponse>(Assert.IsType<BadRequestObjectResult>(rMissingTarget).Value).ErrorCode);

        // ASSIGN_NEW_CODE with placeholder target_ma_vat_tu -> 400
        IActionResult rPlaceholderTarget = await managerCtrl.ResolveDuplicateGroup(
            new ResolveDuplicateGroupRequest([1], DuplicateResolutionActions.ASSIGN_NEW_CODE, "Mã mới T11", "Tách mã", null),
            CancellationToken.None);
        Assert.Equal(ErrorCodes.ErrValidation, Assert.IsType<ApiErrorResponse>(Assert.IsType<BadRequestObjectResult>(rPlaceholderTarget).Value).ErrorCode);
    }

    [Fact]
    public async Task PendingCodesController_AssignAndCancel_ValidatesRoleAndCodeQuality()
    {
        var engCtrl = new PendingCodesController(new PendingCodeRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Engineer, "ALL", "engineer_demo")
        };

        // ENGINEER cannot assign pending codes -> 403
        IActionResult r403Eng = await engCtrl.AssignPendingCode(
            1, new AssignPendingCodeRequest("01-99-0001", "Test"), CancellationToken.None);
        var objEng = Assert.IsType<ObjectResult>(r403Eng);
        Assert.Equal(StatusCodes.Status403Forbidden, objEng.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenRole, Assert.IsType<ApiErrorResponse>(objEng.Value).ErrorCode);

        // STAFF is allowed to call assign, but placeholder/empty/ambiguous codes return 400 ERR_VALIDATION
        var staffCtrl = new PendingCodesController(new PendingCodeRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Staff, "HTMV2", "staff_h2")
        };

        IActionResult rEmpty = await staffCtrl.AssignPendingCode(
            1, new AssignPendingCodeRequest("   ", null), CancellationToken.None);
        Assert.Equal(ErrorCodes.ErrValidation, Assert.IsType<ApiErrorResponse>(Assert.IsType<BadRequestObjectResult>(rEmpty).Value).ErrorCode);

        IActionResult rPlaceholder = await staffCtrl.AssignPendingCode(
            1, new AssignPendingCodeRequest("Mã mới T12", null), CancellationToken.None);
        Assert.Equal(ErrorCodes.ErrValidation, Assert.IsType<ApiErrorResponse>(Assert.IsType<BadRequestObjectResult>(rPlaceholder).Value).ErrorCode);

        IActionResult rAmbiguous = await staffCtrl.AssignPendingCode(
            1, new AssignPendingCodeRequest("01-01-123 hay 01-01-124", null), CancellationToken.None);
        Assert.Equal(ErrorCodes.ErrValidation, Assert.IsType<ApiErrorResponse>(Assert.IsType<BadRequestObjectResult>(rAmbiguous).Value).ErrorCode);

        // STAFF cannot cancel pending code -> 403
        IActionResult r403Cancel = await staffCtrl.CancelPendingCode(
            1, new CancelPendingCodeRequest("Dòng rác"), CancellationToken.None);
        var objCancel = Assert.IsType<ObjectResult>(r403Cancel);
        Assert.Equal(StatusCodes.Status403Forbidden, objCancel.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenRole, Assert.IsType<ApiErrorResponse>(objCancel.Value).ErrorCode);
    }

    private static IFormFile BuildTestExcelFormFile(
        string fileName,
        string sheetName,
        IReadOnlyDictionary<int, IReadOnlyList<(int ColIndex, object Value)>> rows)
    {
        var ms = new MemoryStream();
        using (SpreadsheetDocument doc = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook, true))
        {
            WorkbookPart wbPart = doc.AddWorkbookPart();
            wbPart.Workbook = new Workbook();

            WorksheetPart wsPart = wbPart.AddNewPart<WorksheetPart>();
            var sheetData = new SheetData();

            foreach (var (rowNum, cells) in rows.OrderBy(kv => kv.Key))
            {
                var row = new Row { RowIndex = (uint)rowNum };
                foreach (var (colIndex, val) in cells.OrderBy(c => c.ColIndex))
                {
                    string cellRef = $"{SmartExcelHeaderTracker.ColumnIndexToLetters(colIndex)}{rowNum}";
                    var cell = new Cell { CellReference = cellRef };
                    switch (val)
                    {
                        case int i:
                            cell.CellValue = new CellValue(i.ToString(CultureInfo.InvariantCulture));
                            break;
                        case decimal d:
                            cell.CellValue = new CellValue(d.ToString(CultureInfo.InvariantCulture));
                            break;
                        case double dbl:
                            cell.CellValue = new CellValue(dbl.ToString(CultureInfo.InvariantCulture));
                            break;
                        default:
                            cell.DataType = CellValues.InlineString;
                            cell.InlineString = new InlineString(new Text(val?.ToString() ?? string.Empty));
                            break;
                    }
                    row.Append(cell);
                }
                sheetData.Append(row);
            }

            wsPart.Worksheet = new Worksheet(sheetData);
            wsPart.Worksheet.Save();

            Sheets sheets = wbPart.Workbook.AppendChild(new Sheets());
            sheets.Append(new Sheet
            {
                Id = wbPart.GetIdOfPart(wsPart),
                SheetId = 1,
                Name = sheetName
            });
            wbPart.Workbook.Save();
        }

        byte[] bytes = ms.ToArray();
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName);
    }

    private static IFormFile BuildValidSparePartsExcelFile(string fileName = "valid_spare.xlsx")
        => BuildTestExcelFormFile(
            fileName,
            "Spare_H2",
            new Dictionary<int, IReadOnlyList<(int, object)>>
            {
                [1] = [(1, "Mã vật tư"), (2, "Tên vật tư"), (3, "Đơn vị"), (4, "Tồn kho H1"), (5, "Tồn kho H2")],
                [2] = [(1, "VT-001"), (2, "Cảm biến tiệm cận"), (3, "Cái"), (4, 10m), (5, 5m)],
                [3] = [(1, "VT-DUP"), (2, "Bạc đạn 6204"), (3, "Cái"), (4, 2m), (5, 1m)],
                [4] = [(1, "VT-DUP"), (2, "Bạc đạn 6204"), (3, "Cái"), (4, 3m), (5, 0m)],
                [5] = [(1, "Mã mới T12"), (2, "Bu lông lục giác M8"), (3, "Bộ"), (4, 15m), (5, 0m)]
            });

    private static IFormFile BuildUnrecognizedHeadersExcelFile(string fileName = "unknown_headers.xlsx")
        => BuildTestExcelFormFile(
            fileName,
            "Sheet1",
            new Dictionary<int, IReadOnlyList<(int, object)>>
            {
                [1] = [(1, "Cột XYZ 1"), (2, "Cột ABC 2"), (3, "Ghi chú linh tinh")],
                [2] = [(1, "Dữ liệu 1"), (2, "Dữ liệu 2"), (3, "Dữ liệu 3")]
            });

    [Fact]
    public async Task ImportsController_ExecuteResetBeforeImport_EnforcesAdminOnly()
    {
        var managerCtrl = new ImportsController(new ImportPipelineRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Manager, "HTMV1", "manager_h1")
        };

        IActionResult r403 = await managerCtrl.ExecuteImport(
            file: null,
            sourceType: ImportSourceTypes.SPARE_PARTS,
            columnMappingJson: null,
            resetBeforeImport: true,
            ct: CancellationToken.None);
        var obj403 = Assert.IsType<ObjectResult>(r403);
        Assert.Equal(StatusCodes.Status403Forbidden, obj403.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenAdminOnly, Assert.IsType<ApiErrorResponse>(obj403.Value).ErrorCode);

        IActionResult rSim403 = await managerCtrl.SimulateImport(
            file: null,
            sourceType: ImportSourceTypes.SPARE_PARTS,
            columnMappingJson: null,
            resetBeforeImport: true,
            ct: CancellationToken.None);
        var objSim403 = Assert.IsType<ObjectResult>(rSim403);
        Assert.Equal(StatusCodes.Status403Forbidden, objSim403.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenAdminOnly, Assert.IsType<ApiErrorResponse>(objSim403.Value).ErrorCode);
    }

    [Fact]
    public async Task ImportsController_ExecuteImport_WithoutApprovalOrPreviewToken_Returns400ErrImportApprovalRequired()
    {
        var adminCtrl = new ImportsController(new ImportPipelineRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Admin, "ALL", "admin_demo")
        };

        // First get a real preview token via SimulateImport (resetBeforeImport=true is read-only, 0 DB needed)
        IActionResult simResult = await adminCtrl.SimulateImport(
            file: BuildValidSparePartsExcelFile(),
            sourceType: ImportSourceTypes.SPARE_PARTS,
            columnMappingJson: null,
            resetBeforeImport: true,
            ct: CancellationToken.None);
        var simOk = Assert.IsType<OkObjectResult>(simResult);
        var simDto = Assert.IsType<ImportSimulationResponse>(simOk.Value);
        Assert.False(string.IsNullOrWhiteSpace(simDto.PreviewToken));

        // 1. userApproved = false (even with valid previewToken) -> 400 ERR_IMPORT_APPROVAL_REQUIRED
        IActionResult rNoApproval = await adminCtrl.ExecuteImport(
            file: BuildValidSparePartsExcelFile(),
            sourceType: ImportSourceTypes.SPARE_PARTS,
            columnMappingJson: null,
            resetBeforeImport: false,
            previewToken: simDto.PreviewToken,
            userApproved: false,
            ct: CancellationToken.None);
        var badNoApproval = Assert.IsType<BadRequestObjectResult>(rNoApproval);
        Assert.Equal(ErrorCodes.ErrImportApprovalRequired, Assert.IsType<ApiErrorResponse>(badNoApproval.Value).ErrorCode);

        // 2. userApproved = true, missing previewToken -> 400 ERR_IMPORT_APPROVAL_REQUIRED
        IActionResult rMissingToken = await adminCtrl.ExecuteImport(
            file: BuildValidSparePartsExcelFile(),
            sourceType: ImportSourceTypes.SPARE_PARTS,
            columnMappingJson: null,
            resetBeforeImport: false,
            previewToken: null,
            userApproved: true,
            ct: CancellationToken.None);
        var badMissingToken = Assert.IsType<BadRequestObjectResult>(rMissingToken);
        Assert.Equal(ErrorCodes.ErrImportApprovalRequired, Assert.IsType<ApiErrorResponse>(badMissingToken.Value).ErrorCode);
    }

    [Fact]
    public async Task ImportsController_ExecuteImport_WithMismatchedPreviewToken_Returns400ErrImportApprovalRequired()
    {
        var adminCtrl = new ImportsController(new ImportPipelineRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Admin, "ALL", "admin_demo")
        };

        IActionResult rWrongToken = await adminCtrl.ExecuteImport(
            file: BuildValidSparePartsExcelFile(),
            sourceType: ImportSourceTypes.SPARE_PARTS,
            columnMappingJson: null,
            resetBeforeImport: false,
            previewToken: "WRONG-TOKEN-NOT-MATCHING-FILE",
            userApproved: true,
            ct: CancellationToken.None);

        var bad = Assert.IsType<BadRequestObjectResult>(rWrongToken);
        Assert.Equal(ErrorCodes.ErrImportApprovalRequired, Assert.IsType<ApiErrorResponse>(bad.Value).ErrorCode);
    }

    [Fact]
    public async Task ImportsController_SimulateAndExecute_WithUnrecognizedHeaders_Returns422ErrTrackingIncomplete()
    {
        var adminCtrl = new ImportsController(new ImportPipelineRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Admin, "ALL", "admin_demo")
        };

        // 1. SimulateImport with missing required ma_vat_tu -> 422 ERR_TRACKING_INCOMPLETE
        IActionResult simResult = await adminCtrl.SimulateImport(
            file: BuildUnrecognizedHeadersExcelFile(),
            sourceType: ImportSourceTypes.SPARE_PARTS,
            columnMappingJson: null,
            resetBeforeImport: false,
            ct: CancellationToken.None);

        var sim422 = Assert.IsType<UnprocessableEntityObjectResult>(simResult);
        Assert.Equal(StatusCodes.Status422UnprocessableEntity, sim422.StatusCode);
        JsonElement simJson = JsonSerializer.SerializeToElement(sim422.Value);
        Assert.Equal(ErrorCodes.ErrTrackingIncomplete, simJson.GetProperty("error_code").GetString());
        Assert.True(simJson.GetProperty("missing_required_fields").GetArrayLength() > 0);
        Assert.True(simJson.GetProperty("all_excel_columns").GetArrayLength() > 0);

        // 2. ExecuteImport with missing required ma_vat_tu -> 422 ERR_TRACKING_INCOMPLETE (Gate 1 blocks before Gate 2 / DB)
        IActionResult execResult = await adminCtrl.ExecuteImport(
            file: BuildUnrecognizedHeadersExcelFile(),
            sourceType: ImportSourceTypes.SPARE_PARTS,
            columnMappingJson: null,
            resetBeforeImport: false,
            previewToken: "ANY-TOKEN",
            userApproved: true,
            ct: CancellationToken.None);

        var exec422 = Assert.IsType<UnprocessableEntityObjectResult>(execResult);
        Assert.Equal(StatusCodes.Status422UnprocessableEntity, exec422.StatusCode);
        JsonElement execJson = JsonSerializer.SerializeToElement(exec422.Value);
        Assert.Equal(ErrorCodes.ErrTrackingIncomplete, execJson.GetProperty("error_code").GetString());
        Assert.True(execJson.GetProperty("missing_required_fields").GetArrayLength() > 0);
        Assert.True(execJson.GetProperty("all_excel_columns").GetArrayLength() > 0);
    }

    [Fact]
    public async Task ImportsController_SimulateImport_WithResetBeforeImport_ReturnsAccurateReadOnlyClassification()
    {
        var adminCtrl = new ImportsController(new ImportPipelineRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Admin, "ALL", "admin_demo")
        };

        IActionResult result = await adminCtrl.SimulateImport(
            file: BuildValidSparePartsExcelFile(),
            sourceType: ImportSourceTypes.SPARE_PARTS,
            columnMappingJson: null,
            resetBeforeImport: true,
            ct: CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var sim = Assert.IsType<ImportSimulationResponse>(ok.Value);

        Assert.True(sim.CanApprove);
        Assert.False(string.IsNullOrWhiteSpace(sim.PreviewToken));
        Assert.Equal(4, sim.TotalRows);
        Assert.Equal(1, sim.CleanNewCount);
        Assert.Equal(0, sim.AutoUpdateCount);
        Assert.Equal(2, sim.DuplicateInFileCount);
        Assert.Equal(0, sim.ConflictWithDbCount);
        Assert.Equal(1, sim.PendingCodeCount);

        var cleanRow = Assert.Single(sim.SampleCleanNew);
        Assert.Equal("CLEAN_NEW", cleanRow.Category);
        Assert.Equal("VT-001", cleanRow.NormalizedMaVatTu);

        Assert.Equal(2, sim.SampleDuplicates.Count);
        Assert.All(sim.SampleDuplicates, d => Assert.Equal(DuplicateConflictTypes.DUPLICATE_IN_FILE, d.Category));

        var pendingRow = Assert.Single(sim.SamplePendingCodes);
        Assert.Equal(PendingCodeIssueTypes.PLACEHOLDER_CODE, pendingRow.Category);
        Assert.Contains("Mã mới", pendingRow.DetailNote ?? string.Empty);
    }

    [Fact]
    public async Task OrdersController_CreateOrder_ValidatesBelowMinNgayCanAndPriorityAndWarehouse()
    {
        var managerCtrl = new OrdersController(new OrderRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Manager, "HTMV1", "manager_h1")
        };

        // BELOW_MIN + ngay_can -> 400 ERR_NGAY_CAN_ONLY_ENGINEER
        IActionResult rNgayCan = await managerCtrl.CreateOrder(
            new CreateOrderRequest("01-01-2634", "H1", OrderTypes.BelowMin, 2m, 2, "Test", null, "2026-12-10", "BS"),
            CancellationToken.None);
        var badNgayCan = Assert.IsType<BadRequestObjectResult>(rNgayCan);
        Assert.Equal(ErrorCodes.ErrNgayCanOnlyEngineer, Assert.IsType<ApiErrorResponse>(badNgayCan.Value).ErrorCode);

        // Invalid muc_do_uu_tien (4) -> 400 ERR_VALIDATION
        IActionResult rPriority = await managerCtrl.CreateOrder(
            new CreateOrderRequest("01-01-2634", "H1", OrderTypes.EngineerRequest, 2m, 4, "Test", null, "2026-12-10", "BS"),
            CancellationToken.None);
        var badPriority = Assert.IsType<BadRequestObjectResult>(rPriority);
        Assert.Equal(ErrorCodes.ErrValidation, Assert.IsType<ApiErrorResponse>(badPriority.Value).ErrorCode);

        // Invalid kho_yeu_cau -> 400 ERR_VALIDATION
        IActionResult rKho = await managerCtrl.CreateOrder(
            new CreateOrderRequest("01-01-2634", "H9", OrderTypes.BelowMin, 2m),
            CancellationToken.None);
        var badKho = Assert.IsType<BadRequestObjectResult>(rKho);
        Assert.Equal(ErrorCodes.ErrValidation, Assert.IsType<ApiErrorResponse>(badKho.Value).ErrorCode);
    }

    [Fact]
    public async Task OrdersController_ScanBelowMinAndUpdateOrder_EnforcesRbacAndStatusValidation()
    {
        var staffCtrl = new OrdersController(new OrderRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Staff, "HTMV2", "staff_h2")
        };

        // STAFF cannot run scan-below-min -> 403 ERR_FORBIDDEN_ROLE
        IActionResult r403Scan = await staffCtrl.ScanBelowMin(new ScanBelowMinRequest("H2", 2), CancellationToken.None);
        var objScan = Assert.IsType<ObjectResult>(r403Scan);
        Assert.Equal(StatusCodes.Status403Forbidden, objScan.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenRole, Assert.IsType<ApiErrorResponse>(objScan.Value).ErrorCode);

        // STAFF HTMV2 cannot update kho_yeu_cau to H1 -> 403 ERR_FORBIDDEN
        IActionResult r403StaffKho = await staffCtrl.UpdateOrder(
            1,
            new UpdateOrderRequest(KhoYeuCau: "H1"),
            CancellationToken.None);
        var objStaffKho = Assert.IsType<ObjectResult>(r403StaffKho);
        Assert.Equal(StatusCodes.Status403Forbidden, objStaffKho.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbidden, Assert.IsType<ApiErrorResponse>(objStaffKho.Value).ErrorCode);

        // ENGINEER cannot self-transition order to DA_NHAN_HANG -> 403 ERR_FORBIDDEN
        var engCtrl = new OrdersController(new OrderRepository(DummyFactory))
        {
            ControllerContext = BuildContext(Roles.Engineer, "ALL", "engineer_demo")
        };

        IActionResult r403Eng = await engCtrl.UpdateOrder(
            1,
            new UpdateOrderRequest(TinhTrangXuLy: OrderStatuses.DaNhanHang),
            CancellationToken.None);
        var objEng = Assert.IsType<ObjectResult>(r403Eng);
        Assert.Equal(StatusCodes.Status403Forbidden, objEng.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbidden, Assert.IsType<ApiErrorResponse>(objEng.Value).ErrorCode);

        // Invalid legacy status COMPLETED -> 400 ERR_VALIDATION
        IActionResult r400Status = await engCtrl.UpdateOrder(
            1,
            new UpdateOrderRequest(TinhTrangXuLy: "COMPLETED"),
            CancellationToken.None);
        var badStatus = Assert.IsType<BadRequestObjectResult>(r400Status);
        Assert.Equal(ErrorCodes.ErrValidation, Assert.IsType<ApiErrorResponse>(badStatus.Value).ErrorCode);
    }
}
