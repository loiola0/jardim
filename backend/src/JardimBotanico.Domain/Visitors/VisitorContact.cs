using System.Net.Mail;
using JardimBotanico.Domain.Common;

namespace JardimBotanico.Domain.Visitors;

public sealed class VisitorContact
{
    private VisitorContact()
    {
    }

    private VisitorContact(string name, string email, string phone, string? city)
    {
        Name = name;
        Email = email;
        Phone = phone;
        City = city;
    }

    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string? City { get; private set; }

    public static VisitorContact Create(string name, string email, string phone, string? city)
    {
        name = InputGuard.RequiredText(name, "Nome", 3, 160);
        email = InputGuard.RequiredText(email, "E-mail", 6, 180).ToLowerInvariant();
        phone = InputGuard.RequiredText(phone, "Telefone/WhatsApp", 10, 40);
        city = InputGuard.OptionalText(city, "Cidade", 120);

        if (!IsValidEmail(email))
        {
            throw new DomainException("Informe um e-mail válido para confirmação.");
        }

        var phoneDigits = OnlyDigits(phone);
        if (phoneDigits.Length is < 10 or > 13)
        {
            throw new DomainException("Informe um telefone/WhatsApp válido com DDD.");
        }

        if (phoneDigits.Length > 11 && !phoneDigits.StartsWith("55", StringComparison.Ordinal))
        {
            throw new DomainException("Telefone internacional precisa começar com o código do país. Ex.: +55.");
        }

        return new VisitorContact(name, email, phone, city);
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var address = new MailAddress(email);
            return address.Address.Equals(email, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static string OnlyDigits(string value) => new(value.Where(char.IsDigit).ToArray());
}
