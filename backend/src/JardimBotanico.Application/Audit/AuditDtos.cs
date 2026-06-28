namespace JardimBotanico.Application.Audit;

public sealed record AuditLogDto(
    Guid Id,
    string Action,
    string? ActorEmail,
    string? ActorRole,
    string EntityType,
    string? EntityId,
    string? MetadataJson,
    string? IpAddress,
    DateTime CreatedAtUtc);

public sealed record AuditLogQuery(
    string? Search,
    string? Action,
    int Page = 1,
    int PageSize = 30);
