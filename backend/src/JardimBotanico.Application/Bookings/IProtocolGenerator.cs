namespace JardimBotanico.Application.Bookings;

public interface IProtocolGenerator
{
    string Generate(DateOnly visitDate);
}
