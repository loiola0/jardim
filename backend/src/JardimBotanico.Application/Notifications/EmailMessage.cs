namespace JardimBotanico.Application.Notifications;

public sealed record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string? TextBody = null);

public sealed record EmailSendResult(
    bool Sent,
    string ProviderMessage);
