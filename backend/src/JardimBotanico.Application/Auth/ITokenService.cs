using JardimBotanico.Domain.Users;

namespace JardimBotanico.Application.Auth;

public sealed record CreatedJwt(string Token, DateTime ExpiresAtUtc);

public sealed record CreatedRefreshToken(string RawToken, string TokenHash, DateTime ExpiresAtUtc);

public interface ITokenService
{
    CreatedJwt CreateAccessToken(User user);
    CreatedRefreshToken CreateRefreshToken();
    string HashRefreshToken(string rawToken);
}
