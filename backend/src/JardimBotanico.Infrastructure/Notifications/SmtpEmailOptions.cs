namespace JardimBotanico.Infrastructure.Notifications;

public sealed class SmtpEmailOptions
{
    public string? Host { get; init; }
    public int Port { get; init; } = 587;
    public bool EnableSsl { get; init; } = true;
    public string? Username { get; init; }
    public string? Password { get; init; }
    public string FromEmail { get; init; } = "nao-responda@jardimtaua.local";
    public string FromName { get; init; } = "Jardim Zoobotânico da Caatinga";
}
