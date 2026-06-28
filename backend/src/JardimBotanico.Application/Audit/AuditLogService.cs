using JardimBotanico.Application.Common;

namespace JardimBotanico.Application.Audit;

public sealed class AuditLogService
{
    private readonly IAuditLogRepository _auditLogs;

    public AuditLogService(IAuditLogRepository auditLogs)
    {
        _auditLogs = auditLogs;
    }

    public async Task<PagedResult<AuditLogDto>> ListAsync(
        AuditLogQuery query,
        CancellationToken cancellationToken)
    {
        var items = await _auditLogs.ListAsync(query, cancellationToken);
        var total = await _auditLogs.CountAsync(query, cancellationToken);

        return new PagedResult<AuditLogDto>(
            items.Select(item => new AuditLogDto(
                item.Id,
                item.Action,
                item.ActorEmail,
                item.ActorRole,
                item.EntityType,
                item.EntityId,
                item.MetadataJson,
                item.IpAddress,
                item.CreatedAtUtc)).ToArray(),
            total,
            Math.Max(1, query.Page),
            Math.Clamp(query.PageSize, 1, 100));
    }
}
