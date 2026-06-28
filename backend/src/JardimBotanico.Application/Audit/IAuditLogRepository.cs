using JardimBotanico.Domain.Audit;

namespace JardimBotanico.Application.Audit;

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<AuditLog>> ListAsync(AuditLogQuery query, CancellationToken cancellationToken);
    Task<int> CountAsync(AuditLogQuery query, CancellationToken cancellationToken);
}
