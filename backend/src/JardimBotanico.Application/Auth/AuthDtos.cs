using JardimBotanico.Domain.Users;

namespace JardimBotanico.Application.Auth;

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record LogoutRequest(string RefreshToken);

public sealed record AuthenticatedUserDto(
    Guid Id,
    string Email,
    string DisplayName,
    string Role,
    bool MustChangePassword);

public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAtUtc,
    DateTime RefreshTokenExpiresAtUtc,
    AuthenticatedUserDto User);

public static class UserDtoMapper
{
    public static AuthenticatedUserDto ToAuthenticatedDto(this User user) =>
        new(
            user.Id,
            user.Email,
            user.DisplayName,
            user.Role.ToString(),
            user.MustChangePassword);
}
