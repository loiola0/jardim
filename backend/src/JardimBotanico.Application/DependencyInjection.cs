using JardimBotanico.Application.Bookings;
using JardimBotanico.Application.Auth;
using JardimBotanico.Application.Audit;
using Microsoft.Extensions.DependencyInjection;

namespace JardimBotanico.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<BookingService>();
        services.AddScoped<AuthService>();
        services.AddScoped<AuditLogService>();
        return services;
    }
}
