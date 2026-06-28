namespace JardimBotanico.Application.Auth;

public sealed record CurrentUserContext(
    Guid? UserId,
    string? Email,
    string? Role,
    string? IpAddress,
    string? UserAgent)
{
    public static CurrentUserContext Anonymous(string? ipAddress, string? userAgent) =>
        new(null, null, null, ipAddress, userAgent);
}

public interface ICurrentUserContextAccessor
{
    CurrentUserContext Current { get; }
}
