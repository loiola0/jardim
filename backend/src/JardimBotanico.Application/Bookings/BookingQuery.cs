using JardimBotanico.Domain.Bookings;

namespace JardimBotanico.Application.Bookings;

public sealed record BookingQuery(
    string? Search,
    BookingStatus? Status,
    DateOnly? From,
    DateOnly? To,
    int Page = 1,
    int PageSize = 50);
