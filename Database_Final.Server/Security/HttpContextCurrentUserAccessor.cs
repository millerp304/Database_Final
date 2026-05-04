using Database_Final.Server.Configuration;
using Database_Final.Server.Infrastructure;
using Microsoft.Extensions.Options;

namespace Database_Final.Server.Security;

public sealed class HttpContextCurrentUserAccessor(
    IHttpContextAccessor httpContextAccessor,
    IOptions<DevAuthSettings> devAuthSettingsOptions) : ICurrentUserAccessor
{
    private readonly DevAuthSettings _devAuthSettings = devAuthSettingsOptions.Value;

    public CurrentUser GetRequiredCurrentUser()
    {
        var headers = httpContextAccessor.HttpContext?.Request?.Headers;
        if (headers is not null)
        {
            var userIdRaw = headers["X-User-Id"].ToString();
            var businessIdRaw = headers["X-Business-Id"].ToString();
            var email = headers["X-User-Email"].ToString();

            if (int.TryParse(userIdRaw, out var userId) && int.TryParse(businessIdRaw, out var businessId) &&
                !string.IsNullOrWhiteSpace(email))
            {
                return new CurrentUser(userId, businessId, email);
            }
        }

        if (_devAuthSettings.AllowHeaderFallback &&
            _devAuthSettings.DefaultUserId > 0 &&
            _devAuthSettings.DefaultBusinessId > 0 &&
            !string.IsNullOrWhiteSpace(_devAuthSettings.DefaultEmail))
        {
            return new CurrentUser(
                _devAuthSettings.DefaultUserId,
                _devAuthSettings.DefaultBusinessId,
                _devAuthSettings.DefaultEmail);
        }

        throw new ApiException(
            StatusCodes.Status401Unauthorized,
            "SESSION_CONTEXT_REQUIRED",
            "Missing user context. Provide X-User-Id, X-Business-Id, and X-User-Email headers.");
    }
}
