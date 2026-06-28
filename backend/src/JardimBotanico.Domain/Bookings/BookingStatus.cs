namespace JardimBotanico.Domain.Bookings;

public enum BookingStatus
{
    PendingApproval = 0,
    Confirmed = 1,
    Completed = 2,
    Cancelled = 3,
    NoShow = 4,
    Rejected = 5
}
