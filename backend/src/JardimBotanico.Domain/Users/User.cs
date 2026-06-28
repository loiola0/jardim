using JardimBotanico.Domain.Common;

namespace JardimBotanico.Domain.Users;

public sealed class User : Entity
{
    private User()
    {
    }

    private User(
        Guid id,
        string email,
        string displayName,
        UserRole role,
        string passwordHash,
        DateTime createdAtUtc,
        bool mustChangePassword)
        : base(id)
    {
        Email = email;
        NormalizedEmail = NormalizeEmail(email);
        DisplayName = displayName;
        Role = role;
        PasswordHash = passwordHash;
        Status = UserStatus.Active;
        CreatedAtUtc = createdAtUtc;
        MustChangePassword = mustChangePassword;
    }

    public string Email { get; private set; } = string.Empty;
    public string NormalizedEmail { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public string PasswordHash { get; private set; } = string.Empty;
    public UserStatus Status { get; private set; }
    public bool MustChangePassword { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public DateTime? LastLoginAtUtc { get; private set; }

    public bool IsActive => Status == UserStatus.Active;

    public static User Create(
        string email,
        string displayName,
        UserRole role,
        string passwordHash,
        DateTime createdAtUtc,
        bool mustChangePassword = true)
    {
        email = email.Trim();
        displayName = displayName.Trim();

        if (!email.Contains('@') || email.Length < 6)
        {
            throw new DomainException("Informe um e-mail válido para o usuário.");
        }

        if (displayName.Length < 3)
        {
            throw new DomainException("Informe o nome do usuário.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Hash de senha inválido.");
        }

        return new User(
            Guid.NewGuid(),
            email,
            displayName,
            role,
            passwordHash,
            createdAtUtc,
            mustChangePassword);
    }

    public void RecordLogin(DateTime utcNow)
    {
        LastLoginAtUtc = utcNow;
    }

    public void ChangePassword(string passwordHash, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Hash de senha inválido.");
        }

        PasswordHash = passwordHash;
        MustChangePassword = false;
        UpdatedAtUtc = utcNow;
    }

    public void Disable(DateTime utcNow)
    {
        Status = UserStatus.Disabled;
        UpdatedAtUtc = utcNow;
    }

    public static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();
}
