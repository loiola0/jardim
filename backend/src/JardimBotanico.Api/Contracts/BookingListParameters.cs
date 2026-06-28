namespace JardimBotanico.Api.Contracts;

public sealed class BookingListParameters
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}
