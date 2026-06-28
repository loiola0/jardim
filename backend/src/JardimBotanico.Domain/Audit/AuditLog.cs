using JardimBotanico.Domain.Common;

namespace JardimBotanico.Domain.Audit;

public sealed class AuditLog : Entity
{
    private AuditLog()
    {
    }

    private AuditLog(
        Guid id,
        string action,
        Guid? actorUserId,
        string? actorEmail,
        string? actorRole,
        string entityType,
        string? entityId,
        string? metadataJson,
        string? ipAddress,
        string? userAgent,
        DateTime createdAtUtc)
        : base(id)
    {
        Action = action;
        ActorUserId = actorUserId;
        ActorEmail = actorEmail;
        ActorRole = actorRole;
        EntityType = entityType;
        EntityId = entityId;
        MetadataJson = metadataJson;
        IpAddress = ipAddress;
        UserAgent = userAgent;
        CreatedAtUtc = createdAtUtc;
    }

    public string Action { get; private set; } = string.Empty;
    public Guid? ActorUserId { get; private set; }
    public string? ActorEmail { get; private set; }
    public string? ActorRole { get; private set; }
    public string EntityType { get; private set; } = string.Empty;
    public string? EntityId { get; private set; }
    public string? MetadataJson { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public static AuditLog Create(
        string action,
        Guid? actorUserId,
        string? actorEmail,
        string? actorRole,
        string entityType,
        string? entityId,
        string? metadataJson,
        string? ipAddress,
        string? userAgent,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            throw new DomainException("Ação de auditoria inválida.");
        }

        if (string.IsNullOrWhiteSpace(entityType))
        {
            throw new DomainException("Entidade de auditoria inválida.");
        }

        return new AuditLog(
            Guid.NewGuid(),
            action.Trim(),
            actorUserId,
            actorEmail,
            actorRole,
            entityType.Trim(),
            entityId,
            metadataJson,
            ipAddress,
            userAgent,
            createdAtUtc);
    }
}
