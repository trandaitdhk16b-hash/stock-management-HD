using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WmsDemo.Api.Auth;
using WmsDemo.Core.Domain;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(
    AuthRepository authRepo,
    JwtTokenService jwtService) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
        {
            return BadRequest(new ApiErrorResponse(ErrorCodes.ErrValidation, "Username và password không được để trống."));
        }

        AuthUserRecord? user = await authRepo.GetByUsernameAsync(req.Username, ct);
        if (user is null || !user.IsActive)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Tài khoản không tồn tại hoặc đã bị khóa."));
        }

        bool passwordValid = BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash);
        if (!passwordValid)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Sai mật khẩu đăng nhập."));
        }

        string? remoteIp = HttpContext.Connection.RemoteIpAddress?.ToString();
        string deviceStatus = await authRepo.ResolveAndTouchDeviceAsync(req.DeviceFingerprint, remoteIp, ct);
        if (!string.Equals(deviceStatus, "APPROVED", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new ApiErrorResponse(
                    ErrorCodes.ErrDeviceNotApproved,
                    $"Thiết bị đang ở trạng thái '{deviceStatus}', cần ADMIN phê duyệt (DEC-12)."));
        }

        string nodeId = string.IsNullOrWhiteSpace(req.NodeId)
            ? user.HomePlantCode switch
            {
                "HTMV1" => "LOCAL_HTMV1",
                "HTMV2" => "LOCAL_HTMV2",
                _ => "CENTRAL_HTMV2"
            }
            : req.NodeId.Trim().ToUpperInvariant();

        var summary = new UserSummaryDto(
            user.UserId,
            user.Username,
            user.FullName,
            user.Role,
            user.HomePlantCode,
            user.Permissions,
            user.IsActive,
            user.CreatedAt);

        string token = jwtService.IssueToken(summary, nodeId);
        return Ok(new LoginResponse(token, JwtTokenService.ExpiresInSeconds, summary, deviceStatus, nodeId));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetMe(CancellationToken ct)
    {
        CallerIdentity? caller = User.ToCallerIdentity();
        if (caller is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Token không hợp lệ."));
        }

        UserSummaryDto? user = await authRepo.GetUserSummaryByIdAsync(caller.UserId, ct);
        if (user is null)
        {
            return Unauthorized(new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Tài khoản không còn tồn tại."));
        }

        return Ok(new
        {
            user,
            device_status = "APPROVED",
            node_id = caller.NodeId
        });
    }
}
