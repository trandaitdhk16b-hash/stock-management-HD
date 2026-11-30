using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;
using WmsDemo.Core.Domain;

namespace WmsDemo.Api.Auth;

public sealed class JwtTokenService
{
    public const string DefaultLocalSecret = "WMS_DEMO_PHASE1_LOCAL_JWT_SECRET_KEY_2026_DO_NOT_USE_PROD";
    public const string Issuer = "WmsDemo.Api";
    public const string Audience = "WmsDemo.Clients";
    public const int ExpiresInSeconds = 28800; // 8 hours

    private readonly SymmetricSecurityKey _signingKey;

    public JwtTokenService(IConfiguration configuration)
    {
        string? rawSecret = Environment.GetEnvironmentVariable("WMS_DEMO_JWT_SECRET")
            ?? configuration["Jwt:Secret"];
        string secret = !string.IsNullOrWhiteSpace(rawSecret) && rawSecret.Length >= 32
            ? rawSecret
            : DefaultLocalSecret;

        _signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
    }

    public SymmetricSecurityKey SigningKey => _signingKey;

    public string IssueToken(UserSummaryDto user, string nodeId)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new("username", user.Username),
            new("full_name", user.FullName),
            new("role", user.Role),
            new(ClaimTypes.Role, user.Role),
            new("plant_scope", user.HomePlantCode),
            new("permissions", JsonSerializer.Serialize(user.Permissions)),
            new("node_id", nodeId)
        };

        var creds = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddSeconds(ExpiresInSeconds),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
