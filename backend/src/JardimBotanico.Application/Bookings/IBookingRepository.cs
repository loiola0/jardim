using JardimBotanico.Domain.Bookings;

namespace JardimBotanico.Application.Bookings;

public interface IBookingRepository
{
    Task AddAsync(Booking booking, CancellationToken cancellationToken);
    Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Booking?> GetByProtocolAsync(string protocol, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<Booking>> ListAsync(BookingQuery query, CancellationToken cancellationToken);
    Task<int> CountAsync(BookingQuery query, CancellationToken cancellationToken);
    Task<int> CountPeopleForSlotAsync(
        VisitType visitType,
        DateOnly visitDate,
        TimeOnly startTime,
        CancellationToken cancellationToken);
    Task<IReadOnlyCollection<Booking>> ListPeriodAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken);
}
