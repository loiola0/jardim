using System.Text.Json;
using JardimBotanico.Application.Audit;
using JardimBotanico.Application.Auth;
using JardimBotanico.Application.Common;
using JardimBotanico.Domain.Audit;

namespace JardimBotanico.Infrastructure.Audit;

public sealed class DatabaseAuditLogger : IAuditLogger
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUserContextAccessor _currentUser;
    private readonly IDateTimeProvider _clock;

    public DatabaseAuditLogger(
        IAuditLogRepository auditLogs,
        ICurrentUserContextAccessor currentUser,
        IDateTimeProvider clock)
    {
        _auditLogs = auditLogs;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task RecordAsync(
        string action,
        string entityType,
        string? entityId,
        object? metadata,
        CancellationToken cancellationToken)
    {
        var current = _currentUser.Current;
        var metadataJson = metadata is null ? null : JsonSerializer.Serialize(metadata, JsonOptions);

        var auditLog = AuditLog.Create(
            action,
            current.UserId,
            current.Email,
            current.Role,
            entityType,
            entityId,
            metadataJson,
            current.IpAddress,
            current.UserAgent,
            _clock.UtcNow);

        await _auditLogs.AddAsync(auditLog, cancellationToken);
    }
}
