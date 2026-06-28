using JardimBotanico.Domain.Bookings;
using JardimBotanico.Domain.Visitors;
using JardimBotanico.Domain.Users;
using JardimBotanico.Application.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace JardimBotanico.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        JardimDbContext dbContext,
        IPasswordHasher passwordHasher,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        await SeedUsersAsync(dbContext, passwordHasher, configuration, cancellationToken);

        if (await dbContext.Bookings.AnyAsync(cancellationToken))
        {
            return;
        }

        var createdAt = new DateTime(2026, 6, 20, 12, 0, 0, DateTimeKind.Utc);
        var bookings = new List<Booking>
        {
            Booking.Schedule(
                "JZT-2506-1842",
                VisitorContact.Create("E.E. Liceu de Tauá", "liceu@escola.ce.gov.br", "(88) 99900-1001", "Tauá"),
                VisitType.Escolar,
                new DateOnly(2026, 6, 25),
                new TimeOnly(9, 30),
                32,
                0,
                createdAt,
                null,
                notes: "Turma do ensino fundamental",
                schoolResponsibleName: "Prof. Ana Paula"),
            Booking.Schedule(
                "JZT-2506-0921",
                VisitorContact.Create("Mariana Oliveira", "mariana@email.com", "(88) 99900-1002", "Tauá"),
                VisitType.TrilhaGuiada,
                new DateOnly(2026, 6, 25),
                new TimeOnly(14, 0),
                4,
                0,
                createdAt),
            Booking.Schedule(
                "JZT-2406-7340",
                VisitorContact.Create("Projeto Viver Melhor", "projeto@email.com", "(88) 99900-1003", "Tauá"),
                VisitType.Livre,
                new DateOnly(2026, 6, 24),
                new TimeOnly(8, 0),
                18,
                0,
                createdAt),
            Booking.Schedule(
                "JZT-2406-6193",
                VisitorContact.Create("Carlos Henrique", "carlos@email.com", "(88) 99900-1004", "Parambu"),
                VisitType.ObservacaoAves,
                new DateOnly(2026, 6, 24),
                new TimeOnly(6, 30),
                2,
                0,
                createdAt),
            Booking.Schedule(
                "JZT-2306-4008",
                VisitorContact.Create("Centro Educacional Sementes", "sementes@escola.ce.gov.br", "(88) 99900-1005", "Tauá"),
                VisitType.Escolar,
                new DateOnly(2026, 6, 23),
                new TimeOnly(14, 0),
                28,
                0,
                createdAt,
                null,
                "Solicitação cancelada pela escola",
                "Coordenação pedagógica")
        };

        bookings[2].MarkCompleted(new DateTime(2026, 6, 24, 11, 0, 0, DateTimeKind.Utc));
        bookings[3].MarkCompleted(new DateTime(2026, 6, 24, 8, 0, 0, DateTimeKind.Utc));
        bookings[4].Cancel(new DateTime(2026, 6, 22, 17, 0, 0, DateTimeKind.Utc));

        await dbContext.Bookings.AddRangeAsync(bookings, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedUsersAsync(
        JardimDbContext dbContext,
        IPasswordHasher passwordHasher,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var createdAt = DateTime.UtcNow;
        await CreateUserIfMissingAsync(
            dbContext,
            passwordHasher,
            configuration["SeedUsers:MasterEmail"] ?? "master@jardimtaua.local",
            configuration["SeedUsers:MasterPassword"] ?? "Master@Taua2026!",
            configuration["SeedUsers:MasterName"] ?? "Administrador Master",
            UserRole.MasterAdmin,
            createdAt,
            cancellationToken);

        await CreateUserIfMissingAsync(
            dbContext,
            passwordHasher,
            configuration["SeedUsers:ApproverEmail"] ?? "visitas@jardimtaua.local",
            configuration["SeedUsers:ApproverPassword"] ?? "Visitas@Taua2026!",
            configuration["SeedUsers:ApproverName"] ?? "Admin de Visitas",
            UserRole.VisitApprover,
            createdAt,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task CreateUserIfMissingAsync(
        JardimDbContext dbContext,
        IPasswordHasher passwordHasher,
        string email,
        string password,
        string displayName,
        UserRole role,
        DateTime createdAt,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = User.NormalizeEmail(email);
        if (await dbContext.Users.AnyAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken))
        {
            return;
        }

        var user = User.Create(
            email,
            displayName,
            role,
            passwordHasher.Hash(password),
            createdAt,
            mustChangePassword: true);

        await dbContext.Users.AddAsync(user, cancellationToken);
    }
}
