using JardimBotanico.Application.Audit;
using JardimBotanico.Application.Common;
using JardimBotanico.Domain.Common;
using JardimBotanico.Domain.Security;

namespace JardimBotanico.Application.Auth;

public sealed class AuthService
{
    private readonly IUserRepository _users;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditLogger _auditLogger;

    public AuthService(
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IDateTimeProvider clock,
        IUnitOfWork unitOfWork,
        IAuditLogger auditLogger)
    {
        _users = users;
        _refreshTokens = refreshTokens;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _auditLogger = auditLogger;
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var user = await _users.GetByEmailAsync(request.Email, cancellationToken);
        if (user is null || !user.IsActive || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            await _auditLogger.RecordAsync(
                "auth.login_failed",
                "User",
                request.Email,
                new { request.Email, Reason = "invalid_credentials" },
                cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            throw new DomainException("E-mail ou senha inválidos.");
        }

        var response = await CreateSessionAsync(user, ipAddress, cancellationToken);
        user.RecordLogin(_clock.UtcNow);

        await _auditLogger.RecordAsync(
            "auth.login_success",
            "User",
            user.Id.ToString(),
            new { user.Email, user.Role },
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return response;
    }

    public async Task<AuthResponse> RefreshAsync(
        RefreshTokenRequest request,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var hash = _tokenService.HashRefreshToken(request.RefreshToken);
        var storedToken = await _refreshTokens.GetByHashAsync(hash, cancellationToken)
            ?? throw new DomainException("Sessão inválida. Faça login novamente.");

        if (!storedToken.IsActive(_clock.UtcNow))
        {
            throw new DomainException("Sessão expirada. Faça login novamente.");
        }

        var user = await _users.GetByIdAsync(storedToken.UserId, cancellationToken)
            ?? throw new DomainException("Usuário não encontrado.");

        if (!user.IsActive)
        {
            throw new DomainException("Usuário desativado.");
        }

        var newRefresh = _tokenService.CreateRefreshToken();
        storedToken.Revoke(_clock.UtcNow, ipAddress, newRefresh.TokenHash);

        var refreshToken = RefreshToken.Create(
            user.Id,
            newRefresh.TokenHash,
            _clock.UtcNow,
            newRefresh.ExpiresAtUtc,
            ipAddress);

        await _refreshTokens.AddAsync(refreshToken, cancellationToken);

        var accessToken = _tokenService.CreateAccessToken(user);
        await _auditLogger.RecordAsync(
            "auth.refresh",
            "User",
            user.Id.ToString(),
            new { user.Email },
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            accessToken.Token,
            newRefresh.RawToken,
            accessToken.ExpiresAtUtc,
            newRefresh.ExpiresAtUtc,
            user.ToAuthenticatedDto());
    }

    public async Task LogoutAsync(
        LogoutRequest request,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var hash = _tokenService.HashRefreshToken(request.RefreshToken);
        var storedToken = await _refreshTokens.GetByHashAsync(hash, cancellationToken);
        if (storedToken is null)
        {
            return;
        }

        storedToken.Revoke(_clock.UtcNow, ipAddress);
        await _auditLogger.RecordAsync(
            "auth.logout",
            "User",
            storedToken.UserId.ToString(),
            null,
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<AuthResponse> CreateSessionAsync(
        Domain.Users.User user,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var accessToken = _tokenService.CreateAccessToken(user);
        var refresh = _tokenService.CreateRefreshToken();
        var refreshToken = RefreshToken.Create(
            user.Id,
            refresh.TokenHash,
            _clock.UtcNow,
            refresh.ExpiresAtUtc,
            ipAddress);

        await _refreshTokens.AddAsync(refreshToken, cancellationToken);

        return new AuthResponse(
            accessToken.Token,
            refresh.RawToken,
            accessToken.ExpiresAtUtc,
            refresh.ExpiresAtUtc,
            user.ToAuthenticatedDto());
    }
}
