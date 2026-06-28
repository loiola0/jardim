using JardimBotanico.Application.Bookings;
using JardimBotanico.Application.Auth;
using JardimBotanico.Application.Common;
using JardimBotanico.Application.Audit;
using JardimBotanico.Infrastructure.Audit;
using JardimBotanico.Infrastructure.Persistence;
using JardimBotanico.Infrastructure.Security;
using JardimBotanico.Application.Notifications;
using JardimBotanico.Infrastructure.Notifications;
using JardimBotanico.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JardimBotanico.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? "Host=localhost;Port=5432;Database=jardim_taua;Username=jardim;Password=jardim";

        services.AddDbContext<JardimDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsAssembly(typeof(JardimDbContext).Assembly.FullName)));

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<JardimDbContext>());
        services.AddScoped<IBookingRepository, EfBookingRepository>();
        services.AddScoped<IUserRepository, EfUserRepository>();
        services.AddScoped<IRefreshTokenRepository, EfRefreshTokenRepository>();
        services.AddScoped<IAuditLogRepository, EfAuditLogRepository>();
        services.AddScoped<IAuditLogger, DatabaseAuditLogger>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IProtocolGenerator, ProtocolGenerator>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.Configure<JwtOptions>(configuration.GetSection("Jwt").Bind);
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.Configure<SmtpEmailOptions>(configuration.GetSection("Notifications:Smtp").Bind);
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        return services;
    }
}
