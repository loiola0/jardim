using System.Text.RegularExpressions;

namespace JardimBotanico.Domain.Common;

public static partial class InputGuard
{
    private static readonly string[] DangerousFragments =
    [
        "--",
        "/*",
        "*/",
        "@@",
        "char(",
        "nchar(",
        "varchar(",
        "nvarchar(",
        "alter table",
        "create table",
        "delete from",
        "drop table",
        "exec ",
        "execute ",
        "insert into",
        "merge into",
        "select ",
        "union select",
        "update ",
        "<script",
        "</script",
        "javascript:"
    ];

    public static string RequiredText(
        string? value,
        string fieldName,
        int minLength,
        int maxLength)
    {
        var normalized = OptionalText(value, fieldName, maxLength);

        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length < minLength)
        {
            throw new DomainException($"{fieldName} precisa ter pelo menos {minLength} caracteres.");
        }

        return normalized;
    }

    public static string? OptionalText(
        string? value,
        string fieldName,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = CollapseWhitespace(value.Trim());

        if (normalized.Length > maxLength)
        {
            throw new DomainException($"{fieldName} aceita no mÃ¡ximo {maxLength} caracteres.");
        }

        if (HasControlCharacters(normalized) || HasDangerousFragment(normalized))
        {
            throw new DomainException($"{fieldName} possui conteÃºdo invÃ¡lido ou potencialmente inseguro.");
        }

        return normalized;
    }

    public static string? OptionalIpAddress(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim();
        return normalized.Length > 80 ? normalized[..80] : normalized;
    }

    public static int PositiveInt(
        int value,
        string fieldName,
        int min,
        int max)
    {
        if (value < min || value > max)
        {
            throw new DomainException($"{fieldName} deve estar entre {min} e {max}.");
        }

        return value;
    }

    public static bool IsValidSearch(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        var normalized = value.Trim();
        return normalized.Length <= 80
            && !HasControlCharacters(normalized)
            && !HasDangerousFragment(normalized);
    }

    private static string CollapseWhitespace(string value) =>
        WhitespaceRegex().Replace(value, " ");

    private static bool HasControlCharacters(string value) =>
        value.Any(character => char.IsControl(character) && character is not '\n' and not '\r' and not '\t');

    private static bool HasDangerousFragment(string value)
    {
        var normalized = value.ToLowerInvariant();
        return DangerousFragments.Any(fragment => normalized.Contains(fragment, StringComparison.Ordinal));
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
