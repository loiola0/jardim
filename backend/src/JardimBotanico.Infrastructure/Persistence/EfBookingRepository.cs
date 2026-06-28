using JardimBotanico.Application.Bookings;
using JardimBotanico.Domain.Bookings;
using Microsoft.EntityFrameworkCore;

namespace JardimBotanico.Infrastructure.Persistence;

public sealed class EfBookingRepository : IBookingRepository
{
    private readonly JardimDbContext _dbContext;

    public EfBookingRepository(JardimDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Booking booking, CancellationToken cancellationToken) =>
        await _dbContext.Bookings.AddAsync(booking, cancellationToken);

    public async Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await _dbContext.Bookings.FirstOrDefaultAsync(booking => booking.Id == id, cancellationToken);

    public async Task<Booking?> GetByProtocolAsync(string protocol, CancellationToken cancellationToken)
    {
        var normalized = protocol.Trim().ToUpperInvariant();
        return await _dbContext.Bookings
            .FirstOrDefaultAsync(booking => booking.Protocol == normalized, cancellationToken);
    }

    public async Task<IReadOnlyCollection<Booking>> ListAsync(
        BookingQuery query,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);

        return await ApplyQuery(query)
            .OrderByDescending(booking => booking.VisitDate)
            .ThenByDescending(booking => booking.StartTime)
            .ThenByDescending(booking => booking.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<int> CountAsync(BookingQuery query, CancellationToken cancellationToken) =>
        await ApplyQuery(query).CountAsync(cancellationToken);

    public async Task<int> CountPeopleForSlotAsync(
        VisitType visitType,
        DateOnly visitDate,
        TimeOnly startTime,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Bookings
            .Where(booking => booking.VisitType == visitType)
            .Where(booking => booking.VisitDate == visitDate)
            .Where(booking => booking.StartTime == startTime)
            .Where(booking =>
                booking.Status == BookingStatus.PendingApproval
                || booking.Status == BookingStatus.Confirmed
                || booking.Status == BookingStatus.Completed)
            .SumAsync(booking => booking.People, cancellationToken);
    }

    public async Task<IReadOnlyCollection<Booking>> ListPeriodAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Bookings
            .Where(booking => booking.VisitDate >= from && booking.VisitDate <= to)
            .OrderBy(booking => booking.VisitDate)
            .ThenBy(booking => booking.StartTime)
            .ToArrayAsync(cancellationToken);
    }

    private IQueryable<Booking> ApplyQuery(BookingQuery query)
    {
        var source = _dbContext.Bookings.AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            source = source.Where(booking =>
                EF.Functions.ILike(booking.Protocol, pattern)
                || EF.Functions.ILike(booking.Contact.Name, pattern)
                || EF.Functions.ILike(booking.Contact.Email, pattern));
        }

        if (query.Status is not null)
        {
            source = source.Where(booking => booking.Status == query.Status);
        }

        if (query.From is not null)
        {
            source = source.Where(booking => booking.VisitDate >= query.From.Value);
        }

        if (query.To is not null)
        {
            source = source.Where(booking => booking.VisitDate <= query.To.Value);
        }

        return source;
    }
}
