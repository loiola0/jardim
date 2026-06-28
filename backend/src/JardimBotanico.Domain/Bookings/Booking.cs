using JardimBotanico.Domain.Common;
using JardimBotanico.Domain.Visitors;

namespace JardimBotanico.Domain.Bookings;

public sealed class Booking : Entity
{
    private Booking()
    {
    }

    private Booking(
        Guid id,
        string protocol,
        VisitorContact contact,
        VisitType visitType,
        DateOnly visitDate,
        TimeOnly startTime,
        int people,
        string? notes,
        DateTime createdAtUtc,
        string? requesterIpAddress,
        string? schoolResponsibleName,
        int? studentsCount)
        : base(id)
    {
        Protocol = protocol;
        Contact = contact;
        VisitType = visitType;
        VisitDate = visitDate;
        StartTime = startTime;
        People = people;
        Notes = notes;
        RequesterIpAddress = requesterIpAddress;
        SchoolResponsibleName = schoolResponsibleName;
        StudentsCount = studentsCount;
        ApprovalStatus = visitType == VisitType.Escolar
            ? BookingApprovalStatus.Pending
            : BookingApprovalStatus.NotRequired;
        Status = visitType == VisitType.Escolar
            ? BookingStatus.PendingApproval
            : BookingStatus.Confirmed;
        CreatedAtUtc = createdAtUtc;
    }

    public string Protocol { get; private set; } = string.Empty;
    public VisitorContact Contact { get; private set; } = null!;
    public VisitType VisitType { get; private set; }
    public DateOnly VisitDate { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public int People { get; private set; }
    public BookingStatus Status { get; private set; }
    public BookingApprovalStatus ApprovalStatus { get; private set; }
    public string? Notes { get; private set; }
    public string? RequesterIpAddress { get; private set; }
    public string? SchoolResponsibleName { get; private set; }
    public int? StudentsCount { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public DateTime? CheckedInAtUtc { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTime? RejectedAtUtc { get; private set; }
    public Guid? RejectedByUserId { get; private set; }
    public string? RejectionReason { get; private set; }

    public bool CountsAgainstCapacity =>
        Status is BookingStatus.PendingApproval or BookingStatus.Confirmed or BookingStatus.Completed;

    public static Booking Schedule(
        string protocol,
        VisitorContact contact,
        VisitType visitType,
        DateOnly visitDate,
        TimeOnly startTime,
        int people,
        int alreadyBookedPeople,
        DateTime createdAtUtc,
        string? requesterIpAddress = null,
        string? notes = null,
        string? schoolResponsibleName = null)
    {
        protocol = protocol.Trim().ToUpperInvariant();
        var definition = VisitTypes.Get(visitType);
        var today = DateOnly.FromDateTime(createdAtUtc);

        if (protocol.Length is < 8 or > 24)
        {
            throw new DomainException("Protocolo inválido.");
        }

        if (visitDate < today)
        {
            throw new DomainException("A data da visita não pode estar no passado.");
        }

        if (!definition.AllowedStartTimes.Contains(startTime))
        {
            throw new DomainException("Horário indisponível para este tipo de visita.");
        }

        InputGuard.PositiveInt(people, "Quantidade de visitantes", 1, definition.Capacity);

        if (people > definition.Capacity)
        {
            throw new DomainException($"Este tipo de visita aceita até {definition.Capacity} pessoas por horário.");
        }

        if (alreadyBookedPeople + people > definition.Capacity)
        {
            var remaining = Math.Max(0, definition.Capacity - alreadyBookedPeople);
            throw new DomainException($"Restam {remaining} vaga(s) para este horário.");
        }

        notes = InputGuard.OptionalText(notes, "Observações", 500);
        schoolResponsibleName = InputGuard.OptionalText(schoolResponsibleName, "Responsável pela escola", 160);
        requesterIpAddress = InputGuard.OptionalIpAddress(requesterIpAddress);

        if (visitType == VisitType.Escolar && string.IsNullOrWhiteSpace(schoolResponsibleName))
        {
            throw new DomainException("Informe o nome do responsável pela escola.");
        }

        return new Booking(
            Guid.NewGuid(),
            protocol,
            contact,
            visitType,
            visitDate,
            startTime,
            people,
            notes,
            createdAtUtc,
            requesterIpAddress,
            schoolResponsibleName,
            visitType == VisitType.Escolar ? people : null);
    }

    public void MarkCompleted(DateTime utcNow)
    {
        EnsureCanChangeStatus();
        if (Status == BookingStatus.PendingApproval)
        {
            throw new DomainException("A visita escolar precisa ser liberada antes do check-in.");
        }

        Status = BookingStatus.Completed;
        CheckedInAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    public void Cancel(DateTime utcNow)
    {
        EnsureCanChangeStatus();
        Status = BookingStatus.Cancelled;
        CancelledAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    public void MarkNoShow(DateTime utcNow)
    {
        EnsureCanChangeStatus();
        if (Status == BookingStatus.PendingApproval)
        {
            throw new DomainException("A visita escolar precisa ser liberada ou recusada.");
        }

        Status = BookingStatus.NoShow;
        UpdatedAtUtc = utcNow;
    }

    public void Approve(Guid approvedByUserId, DateTime utcNow)
    {
        if (VisitType != VisitType.Escolar)
        {
            throw new DomainException("Este agendamento não precisa de liberação.");
        }

        if (ApprovalStatus != BookingApprovalStatus.Pending || Status != BookingStatus.PendingApproval)
        {
            throw new DomainException("Este agendamento escolar não está pendente de liberação.");
        }

        ApprovalStatus = BookingApprovalStatus.Approved;
        Status = BookingStatus.Confirmed;
        ApprovedAtUtc = utcNow;
        ApprovedByUserId = approvedByUserId;
        UpdatedAtUtc = utcNow;
    }

    public void Reject(Guid rejectedByUserId, string reason, DateTime utcNow)
    {
        if (VisitType != VisitType.Escolar)
        {
            throw new DomainException("Este agendamento não precisa de liberação.");
        }

        if (ApprovalStatus != BookingApprovalStatus.Pending || Status != BookingStatus.PendingApproval)
        {
            throw new DomainException("Este agendamento escolar não está pendente de liberação.");
        }

        reason = InputGuard.RequiredText(reason, "Motivo da recusa", 5, 500);

        ApprovalStatus = BookingApprovalStatus.Rejected;
        Status = BookingStatus.Rejected;
        RejectedAtUtc = utcNow;
        RejectedByUserId = rejectedByUserId;
        RejectionReason = reason;
        UpdatedAtUtc = utcNow;
    }

    public void Reschedule(
        DateOnly visitDate,
        TimeOnly startTime,
        int alreadyBookedPeople,
        DateTime utcNow)
    {
        EnsureCanChangeStatus();
        var definition = VisitTypes.Get(VisitType);
        var today = DateOnly.FromDateTime(utcNow);

        if (visitDate < today)
        {
            throw new DomainException("A nova data da visita não pode estar no passado.");
        }

        if (!definition.AllowedStartTimes.Contains(startTime))
        {
            throw new DomainException("Horário indisponível para este tipo de visita.");
        }

        if (alreadyBookedPeople + People > definition.Capacity)
        {
            throw new DomainException("Não há vagas suficientes para reagendar neste horário.");
        }

        VisitDate = visitDate;
        StartTime = startTime;
        UpdatedAtUtc = utcNow;
    }

    private void EnsureCanChangeStatus()
    {
        if (Status is BookingStatus.Completed or BookingStatus.Cancelled or BookingStatus.NoShow or BookingStatus.Rejected)
        {
            throw new DomainException("Este agendamento não pode mais ser alterado.");
        }
    }
}
