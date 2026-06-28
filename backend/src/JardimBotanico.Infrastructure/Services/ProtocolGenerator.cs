using System.Security.Cryptography;
using JardimBotanico.Application.Bookings;

namespace JardimBotanico.Infrastructure.Services;

public sealed class ProtocolGenerator : IProtocolGenerator
{
    public string Generate(DateOnly visitDate)
    {
        var suffix = RandomNumberGenerator.GetInt32(1000, 9999);
        return $"JZT-{visitDate:ddMM}-{suffix}";
    }
}
