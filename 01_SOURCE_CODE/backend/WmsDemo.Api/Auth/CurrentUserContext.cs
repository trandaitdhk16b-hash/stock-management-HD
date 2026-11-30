using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;

namespace WmsDemo.Api.Auth;

public sealed record CallerIdentity(
    Guid UserId,
    string Username,
    string FullName,
    string Role,
    string PlantScope,
    IReadOnlyList<string> Permissions,
    string NodeId);

public static class ClaimsPrincipalExtensions
{
    public static CallerIdentity? ToCallerIdentity(this ClaimsPrincipal principal)
    {
        string? sub = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(sub, out Guid userId))
        {
            return null;
        }

        string username = principal.FindFirstValue("username") ?? string.Empty;
        string fullName = principal.FindFirstValue("full_name") ?? username;
        string role = principal.FindFirstValue("role")
            ?? principal.FindFirstValue(ClaimTypes.Role)
            ?? string.Empty;
        string plantScope = principal.FindFirstValue("plant_scope") ?? string.Empty;
        string nodeId = principal.FindFirstValue("node_id") ?? "CENTRAL_HTMV2";

        string? permsRaw = principal.FindFirstValue("permissions");
        IReadOnlyList<string> perms = string.IsNullOrWhiteSpace(permsRaw)
            ? []
            : JsonSerializer.Deserialize<List<string>>(permsRaw) ?? [];

        return new CallerIdentity(userId, username, fullName, role, plantScope, perms, nodeId);
    }
}
