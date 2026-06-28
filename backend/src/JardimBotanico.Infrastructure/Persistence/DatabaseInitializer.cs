using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using JardimBotanico.Application.Auth;

namespace JardimBotanico.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task InitializeDatabaseAsync(this IHost host, CancellationToken cancellationToken = default)
    {
        using var scope = host.Services.CreateScope();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<JardimDbContext>>();
        var dbContext = scope.ServiceProvider.GetRequiredService<JardimDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var applyMigrations = configuration.GetValue("Database:ApplyMigrationsOnStartup", true);

        if (applyMigrations)
        {
            logger.LogInformation("Applying database migrations...");
            await dbContext.Database.MigrateAsync(cancellationToken);
        }

        logger.LogInformation("Seeding database when necessary...");
        await DatabaseSeeder.SeedAsync(dbContext, passwordHasher, configuration, cancellationToken);
    }
}
