namespace JardimBotanico.Application.Audit;

public interface IAuditLogger
{
    Task RecordAsync(
        string action,
        string entityType,
        string? entityId,
        object? metadata,
        CancellationToken cancellationToken);
}
