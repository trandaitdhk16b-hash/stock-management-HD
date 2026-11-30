using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WmsDemo.Api.Controllers;
using WmsDemo.Core.Domain;
using WmsDemo.Infrastructure.Data;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Tests;

public class AdminValidationTests
{
    private static AdminController CreateAdminControllerWithCaller(string role, string plantScope)
    {
        var repo = new AdminRepository(new NpgsqlConnectionFactory("Host=127.0.0.1;Port=5432;Database=wms_demo_db"));
        var controller = new AdminController(repo);
        var identity = new ClaimsIdentity(
        [
            new Claim("sub", Guid.NewGuid().ToString()),
            new Claim("username", "caller_test"),
            new Claim("role", role),
            new Claim("plant_scope", plantScope)
        ], "TestAuth");

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
        return controller;
    }

    [Fact]
    public void RolesAll_SupportsAll4RolesIncludingEngineer()
    {
        Assert.Contains(Roles.Admin, Roles.All);
        Assert.Contains(Roles.Manager, Roles.All);
        Assert.Contains(Roles.Staff, Roles.All);
        Assert.Contains(Roles.Engineer, Roles.All);
        Assert.Equal(4, Roles.All.Count);
    }

    [Theory]
    [InlineData("", "Nguyen Van A", "Secret@123", "STAFF", "HTMV2")]
    [InlineData("user_ok", "", "Secret@123", "STAFF", "HTMV2")]
    [InlineData("user_ok", "   ", "Secret@123", "STAFF", "HTMV2")]
    [InlineData("user_ok", "Nguyen Van A", "", "STAFF", "HTMV2")]
    [InlineData("user_ok", "Nguyen Van A", "Secret@123", "SUPERUSER", "HTMV2")]
    [InlineData("user_ok", "Nguyen Van A", "Secret@123", "ENGINEER", "HTMV9")]
    public async Task CreateUser_InvalidPayload_Returns400ErrValidation(
        string username,
        string fullName,
        string password,
        string role,
        string homePlantCode)
    {
        var controller = CreateAdminControllerWithCaller(Roles.Admin, "ALL");
        var req = new CreateUserRequest(username, password, fullName, role, homePlantCode, null);

        IActionResult result = await controller.CreateUser(req, CancellationToken.None);

        var badReq = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, badReq.StatusCode);
        var payload = Assert.IsType<ApiErrorResponse>(badReq.Value);
        Assert.Equal(ErrorCodes.ErrValidation, payload.ErrorCode);
    }

    [Fact]
    public async Task EngineerCaller_CannotAccessAdminEndpoints_Returns403ErrForbiddenAdminOnly()
    {
        var controller = CreateAdminControllerWithCaller(Roles.Engineer, "ALL");

        IActionResult getResult = await controller.GetUsers(CancellationToken.None);
        var obj = Assert.IsType<ObjectResult>(getResult);
        Assert.Equal(StatusCodes.Status403Forbidden, obj.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenAdminOnly, Assert.IsType<ApiErrorResponse>(obj.Value).ErrorCode);

        IActionResult patchResult = await controller.UpdateUser(
            Guid.NewGuid(),
            new UpdateUserRequest("Test", Roles.Engineer, "ALL", null, true),
            CancellationToken.None);
        var patchObj = Assert.IsType<ObjectResult>(patchResult);
        Assert.Equal(StatusCodes.Status403Forbidden, patchObj.StatusCode);
        Assert.Equal(ErrorCodes.ErrForbiddenAdminOnly, Assert.IsType<ApiErrorResponse>(patchObj.Value).ErrorCode);
    }
}
