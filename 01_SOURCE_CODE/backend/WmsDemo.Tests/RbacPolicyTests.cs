using WmsDemo.Core.Domain;

namespace WmsDemo.Tests;

public class RbacPolicyTests
{
    [Theory]
    [InlineData("ADMIN", true)]
    [InlineData("MANAGER", false)]
    [InlineData("STAFF", false)]
    [InlineData("ENGINEER", false)]
    public void IsAdmin_EnforcesStrictAdminOnlyBoundary(string role, bool expected)
    {
        Assert.Equal(expected, RbacPolicy.IsAdmin(role));
    }

    [Theory]
    [InlineData("ADMIN", true)]
    [InlineData("MANAGER", true)]
    [InlineData("STAFF", false)]
    [InlineData("ENGINEER", false)]
    public void IsAdminOrManager_EnforcesRoleBoundary(string role, bool expected)
    {
        Assert.Equal(expected, RbacPolicy.IsAdminOrManager(role));
    }

    [Theory]
    [InlineData("ENGINEER", true)]
    [InlineData("engineer", true)]
    [InlineData("ADMIN", false)]
    [InlineData("MANAGER", false)]
    [InlineData("STAFF", false)]
    public void IsEngineer_IdentifiesEngineerRole(string role, bool expected)
    {
        Assert.Equal(expected, RbacPolicy.IsEngineer(role));
    }

    [Theory]
    [InlineData("ADMIN", "ALL", true)]
    [InlineData("MANAGER", "HTMV1", true)]
    [InlineData("STAFF", "HTMV1", true)]
    [InlineData("MANAGER", "HTMV2", false)]
    [InlineData("STAFF", "HTMV2", false)]
    [InlineData("ENGINEER", "HTMV1", false)]
    [InlineData("ENGINEER", "HTMV2", false)]
    [InlineData("ENGINEER", "ALL", false)]
    public void CanEditWarehouseH1_EnforcesH1IsolationAndBlocksEngineer(string role, string homePlant, bool expected)
    {
        Assert.Equal(expected, RbacPolicy.CanEditWarehouseH1(role, homePlant));
    }

    [Theory]
    [InlineData("ADMIN", "ALL", true)]
    [InlineData("MANAGER", "HTMV2", true)]
    [InlineData("STAFF", "HTMV2", true)]
    [InlineData("MANAGER", "HTMV1", false)]
    [InlineData("STAFF", "HTMV1", false)]
    [InlineData("ENGINEER", "HTMV1", false)]
    [InlineData("ENGINEER", "HTMV2", false)]
    [InlineData("ENGINEER", "ALL", false)]
    public void CanEditWarehouseH2_EnforcesH2IsolationAndBlocksEngineer(string role, string homePlant, bool expected)
    {
        Assert.Equal(expected, RbacPolicy.CanEditWarehouseH2(role, homePlant));
    }

    [Theory]
    [InlineData("ADMIN", "ALL", "H1", true)]
    [InlineData("ADMIN", "ALL", "H2", true)]
    [InlineData("MANAGER", "HTMV1", "H1", true)]
    [InlineData("MANAGER", "HTMV1", "H2", true)]
    [InlineData("MANAGER", "HTMV2", "H1", true)]
    [InlineData("STAFF", "HTMV1", "H1", true)]
    [InlineData("STAFF", "HTMV1", "H2", false)]
    [InlineData("STAFF", "HTMV2", "H2", true)]
    [InlineData("STAFF", "HTMV2", "H1", false)]
    [InlineData("ENGINEER", "ALL", "H1", false)]
    [InlineData("ENGINEER", "HTMV1", "H1", false)]
    [InlineData("ENGINEER", "HTMV2", "H2", false)]
    public void CanProcessOrderForWarehouse_EnforcesWarehouseOrderIsolation(
        string role,
        string homePlant,
        string khoYeuCau,
        bool expected)
    {
        Assert.Equal(expected, RbacPolicy.CanProcessOrderForWarehouse(role, homePlant, khoYeuCau));
    }
}
