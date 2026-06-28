using JardimBotanico.Application.Auth;
using JardimBotanico.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace JardimBotanico.Infrastructure.Persistence;

public sealed class EfRefreshTokenRepository : IRefreshTokenRepository
{
    private readonly JardimDbContext _dbContext;

    public EfRefreshTokenRepository(JardimDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(RefreshToken token, CancellationToken cancellationToken) =>
        await _dbContext.RefreshTokens.AddAsync(token, cancellationToken);

    public async Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
}
