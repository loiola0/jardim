using JardimBotanico.Domain.Common;

namespace JardimBotanico.Domain.Bookings;

public sealed record VisitTypeDefinition(
    VisitType Type,
    string Slug,
    string Title,
    string Description,
    string Duration,
    int Capacity,
    IReadOnlyCollection<TimeOnly> AllowedStartTimes,
    string Icon,
    string Color);

public static class VisitTypes
{
    public static readonly IReadOnlyCollection<VisitTypeDefinition> All =
    [
        new(
            VisitType.Livre,
            "livre",
            "Visita livre",
            "Explore os espaços no seu ritmo.",
            "Até 2h",
            40,
            [new(8, 0), new(9, 30), new(14, 0), new(15, 30)],
            "🌿",
            "#dff5d8"),
        new(
            VisitType.TrilhaGuiada,
            "guiada",
            "Trilha guiada",
            "Conheça a Caatinga com um educador.",
            "1h30",
            20,
            [new(8, 0), new(10, 0), new(14, 0), new(16, 0)],
            "🥾",
            "#fff0c8"),
        new(
            VisitType.Escolar,
            "escolar",
            "Visita escolar",
            "Roteiro educativo para turmas e projetos.",
            "2h",
            35,
            [new(8, 0), new(9, 30), new(14, 0)],
            "🎒",
            "#dceef8"),
        new(
            VisitType.ObservacaoAves,
            "aves",
            "Observação de aves",
            "Experiência guiada ao amanhecer.",
            "1h",
            12,
            [new(6, 30), new(16, 30)],
            "🦜",
            "#f9ded2")
    ];

    public static VisitTypeDefinition Get(VisitType type) =>
        All.FirstOrDefault(item => item.Type == type)
        ?? throw new DomainException("Tipo de visita não configurado.");

    public static VisitTypeDefinition FromSlug(string slug) =>
        All.FirstOrDefault(item => item.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase))
        ?? throw new DomainException("Tipo de visita inválido.");

    public static VisitTypeDefinition FromTitle(string title) =>
        All.FirstOrDefault(item => item.Title.Equals(title, StringComparison.OrdinalIgnoreCase))
        ?? throw new DomainException("Tipo de visita inválido.");
}
