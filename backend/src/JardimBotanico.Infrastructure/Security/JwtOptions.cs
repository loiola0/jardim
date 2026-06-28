namespace JardimBotanico.Infrastructure.Security;

public sealed class JwtOptions
{
    public string Issuer { get; init; } = "jardim-taua";
    public string Audience { get; init; } = "jardim-taua-admin";
    public string Secret { get; init; } = string.Empty;
    public int AccessTokenMinutes { get; init; } = 30;
    public int RefreshTokenDays { get; init; } = 7;
}
