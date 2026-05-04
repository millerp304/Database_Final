using Database_Final.Server.Security;
using Microsoft.AspNetCore.Mvc;

namespace Database_Final.Server.Features.Auth;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService, ICurrentUserAccessor currentUserAccessor) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.LoginAsync(request, cancellationToken);
        if (response is null)
        {
            return Unauthorized(new { error = new { code = "INVALID_CREDENTIALS", message = "Invalid email or password." } });
        }

        return Ok(response);
    }

    [HttpPost("register")]
    public async Task<ActionResult<LoginResponse>> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.RegisterAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpGet("me")]
    public async Task<ActionResult<AuthUserProfile>> Me(CancellationToken cancellationToken)
    {
        var currentUser = currentUserAccessor.GetRequiredCurrentUser();
        var response = await authService.GetCurrentUserAsync(currentUser.UserId, cancellationToken);
        return Ok(response);
    }
}
