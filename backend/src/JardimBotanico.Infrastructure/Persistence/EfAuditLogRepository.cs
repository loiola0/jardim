using JardimBotanico.Application.Audit;
using JardimBotanico.Domain.Audit;
using Microsoft.EntityFrameworkCore;

namespace JardimBotanico.Infrastructure.Persistence;

public sealed class EfAuditLogRepository : IAuditLogRepository
{
    private readonly JardimDbContext _dbContext;

    public EfAuditLogRepository(JardimDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken) =>
        await _dbContext.AuditLogs.AddAsync(auditLog, cancellationToken);

    public async Task<IReadOnlyCollection<AuditLog>> ListAsync(
        AuditLogQuery query,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        return await ApplyQuery(query)
            .OrderByDescending(log => log.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<int> CountAsync(AuditLogQuery query, CancellationToken cancellationToken) =>
        await ApplyQuery(query).CountAsync(cancellationToken);

    private IQueryable<AuditLog> ApplyQuery(AuditLogQuery query)
    {
        var source = _dbContext.AuditLogs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            source = source.Where(log => log.Action == query.Action);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            source = source.Where(log =>
                EF.Functions.ILike(log.Action, pattern)
                || EF.Functions.ILike(log.EntityType, pattern)
                || (log.EntityId != null && EF.Functions.ILike(log.EntityId, pattern))
                || (log.ActorEmail != null && EF.Functions.ILike(log.ActorEmail, pattern)));
        }

        return source;
    }
}
