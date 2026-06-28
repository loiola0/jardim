using JardimBotanico.Domain.Bookings;

namespace JardimBotanico.Application.Bookings;

public sealed record VisitTypeDto(
    string Id,
    string Title,
    string Description,
    string Duration,
    int Capacity,
    IReadOnlyCollection<string> Slots,
    string Icon,
    string Color);

public sealed class CreateBookingRequest
{
    public string VisitType { get; init; } = string.Empty;
    public string VisitDate { get; init; } = string.Empty;
    public string StartTime { get; init; } = string.Empty;
    public int People { get; init; }
    public string VisitorName { get; init; } = string.Empty;
    public string VisitorEmail { get; init; } = string.Empty;
    public string VisitorPhone { get; init; } = string.Empty;
    public string? VisitorCity { get; init; }
    public string? SchoolResponsibleName { get; init; }
    public string? Notes { get; init; }
}

public sealed record BookingDto(
    Guid InternalId,
    string Id,
    string Protocol,
    string Name,
    string Email,
    string Phone,
    string? City,
    string Type,
    string TypeId,
    DateOnly VisitDate,
    string Date,
    TimeOnly StartTime,
    string Time,
    int People,
    string Status,
    string StatusId,
    string ApprovalStatus,
    string ApprovalStatusId,
    string? SchoolResponsibleName,
    int? StudentsCount,
    string? RequesterIpAddress,
    DateTime? ApprovedAtUtc,
    DateTime? RejectedAtUtc,
    string? RejectionReason,
    DateTime CreatedAtUtc);

public sealed record AvailabilitySlotDto(
    string Time,
    int Capacity,
    int Booked,
    int Available,
    bool IsAvailable);

public sealed record AvailabilityDto(
    string VisitType,
    DateOnly Date,
    IReadOnlyCollection<AvailabilitySlotDto> Slots);

public sealed record UpdateBookingStatusRequest(string Status);

public sealed record RejectSchoolVisitRequest(string Reason);

public static class BookingDtoMapper
{
    public static VisitTypeDto ToDto(this VisitTypeDefinition definition) =>
        new(
            definition.Slug,
            definition.Title,
            definition.Description,
            definition.Duration,
            definition.Capacity,
            definition.AllowedStartTimes.Select(FormatTime).ToArray(),
            definition.Icon,
            definition.Color);

    public static BookingDto ToDto(this Booking booking)
    {
        var definition = VisitTypes.Get(booking.VisitType);

        return new BookingDto(
            booking.Id,
            booking.Protocol,
            booking.Protocol,
            booking.Contact.Name,
            booking.Contact.Email,
            booking.Contact.Phone,
            booking.Contact.City,
            definition.Title,
            definition.Slug,
            booking.VisitDate,
            booking.VisitDate.ToString("dd/MM/yyyy"),
            booking.StartTime,
            FormatTime(booking.StartTime),
            booking.People,
            ToPortuguese(booking.Status),
            ToSlug(booking.Status),
            ToPortuguese(booking.ApprovalStatus),
            ToSlug(booking.ApprovalStatus),
            booking.SchoolResponsibleName,
            booking.StudentsCount,
            booking.RequesterIpAddress,
            booking.ApprovedAtUtc,
            booking.RejectedAtUtc,
            booking.RejectionReason,
            booking.CreatedAtUtc);
    }

    public static string ToPortuguese(BookingStatus status) => status switch
    {
        BookingStatus.PendingApproval => "Aguardando liberação",
        BookingStatus.Confirmed => "Confirmado",
        BookingStatus.Completed => "Realizado",
        BookingStatus.Cancelled => "Cancelado",
        BookingStatus.NoShow => "Não compareceu",
        BookingStatus.Rejected => "Recusado",
        _ => status.ToString()
    };

    public static string ToPortuguese(BookingApprovalStatus status) => status switch
    {
        BookingApprovalStatus.NotRequired => "Não exige liberação",
        BookingApprovalStatus.Pending => "Aguardando liberação",
        BookingApprovalStatus.Approved => "Liberado",
        BookingApprovalStatus.Rejected => "Recusado",
        _ => status.ToString()
    };

    public static BookingStatus ParseStatus(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "pending" or "pendingapproval" or "pending-approval" or "aguardando" or "aguardando liberação" or "aguardando liberacao" => BookingStatus.PendingApproval,
            "confirmed" or "confirmado" => BookingStatus.Confirmed,
            "completed" or "realizado" or "realizada" => BookingStatus.Completed,
            "cancelled" or "canceled" or "cancelado" or "cancelada" => BookingStatus.Cancelled,
            "noshow" or "no-show" or "não compareceu" or "nao compareceu" => BookingStatus.NoShow,
            "rejected" or "recusado" or "recusada" => BookingStatus.Rejected,
            _ => throw new ArgumentException("Status inválido.", nameof(value))
        };

    private static string ToSlug(BookingStatus status) => status switch
    {
        BookingStatus.PendingApproval => "pending-approval",
        BookingStatus.Confirmed => "confirmed",
        BookingStatus.Completed => "completed",
        BookingStatus.Cancelled => "cancelled",
        BookingStatus.NoShow => "no-show",
        BookingStatus.Rejected => "rejected",
        _ => status.ToString().ToLowerInvariant()
    };

    private static string ToSlug(BookingApprovalStatus status) => status switch
    {
        BookingApprovalStatus.NotRequired => "not-required",
        BookingApprovalStatus.Pending => "pending",
        BookingApprovalStatus.Approved => "approved",
        BookingApprovalStatus.Rejected => "rejected",
        _ => status.ToString().ToLowerInvariant()
    };

    private static string FormatTime(TimeOnly time) => time.ToString("HH:mm");
}
