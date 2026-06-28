using System.Security.Claims;
using JardimBotanico.Application.Auth;

namespace JardimBotanico.Api.Security;

public sealed class HttpCurrentUserContextAccessor : ICurrentUserContextAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpCurrentUserContextAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public CurrentUserContext Current
    {
        get
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext is null)
            {
                return CurrentUserContext.Anonymous(null, null);
            }

            var userIdClaim = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userId = Guid.TryParse(userIdClaim, out var parsedUserId)
                ? parsedUserId
                : (Guid?)null;

            var email = httpContext.User.FindFirstValue(ClaimTypes.Email);
            var role = httpContext.User.FindFirstValue(ClaimTypes.Role);
            var ip = httpContext.Connection.RemoteIpAddress?.ToString();
            var userAgent = httpContext.Request.Headers.UserAgent.ToString();

            return new CurrentUserContext(userId, email, role, ip, userAgent);
        }
    }
}
