using JardimBotanico.Application.Common;
using JardimBotanico.Application.Dashboard;
using JardimBotanico.Application.Audit;
using JardimBotanico.Application.Notifications;
using JardimBotanico.Domain.Bookings;
using JardimBotanico.Domain.Common;
using JardimBotanico.Domain.Visitors;
using System.Net;

namespace JardimBotanico.Application.Bookings;

public sealed class BookingService
{
    private static readonly string[] MonthNames = ["Jan", "Fev", "Mar", "Abr", "Mai", "Jun", "Jul", "Ago", "Set", "Out", "Nov", "Dez"];

    private readonly IBookingRepository _bookings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProtocolGenerator _protocolGenerator;
    private readonly IDateTimeProvider _clock;
    private readonly IAuditLogger _auditLogger;
    private readonly IEmailSender _emailSender;

    public BookingService(
        IBookingRepository bookings,
        IUnitOfWork unitOfWork,
        IProtocolGenerator protocolGenerator,
        IDateTimeProvider clock,
        IAuditLogger auditLogger,
        IEmailSender emailSender)
    {
        _bookings = bookings;
        _unitOfWork = unitOfWork;
        _protocolGenerator = protocolGenerator;
        _clock = clock;
        _auditLogger = auditLogger;
        _emailSender = emailSender;
    }

    public IReadOnlyCollection<VisitTypeDto> GetVisitTypes() =>
        VisitTypes.All.Select(item => item.ToDto()).ToArray();

    public async Task<AvailabilityDto> GetAvailabilityAsync(
        string visitTypeSlug,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var definition = VisitTypes.FromSlug(visitTypeSlug);
        var slots = new List<AvailabilitySlotDto>();

        foreach (var startTime in definition.AllowedStartTimes)
        {
            var booked = await _bookings.CountPeopleForSlotAsync(
                definition.Type,
                date,
                startTime,
                cancellationToken);

            var available = Math.Max(0, definition.Capacity - booked);
            slots.Add(new AvailabilitySlotDto(
                startTime.ToString("HH:mm"),
                definition.Capacity,
                booked,
                available,
                available > 0));
        }

        return new AvailabilityDto(definition.Slug, date, slots);
    }

    public async Task<BookingDto> CreateAsync(
        CreateBookingRequest request,
        string? requesterIpAddress,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new DomainException("Dados do agendamento não foram enviados.");
        }

        var definition = VisitTypes.FromSlug(request.VisitType);
        if (!DateOnly.TryParseExact(request.VisitDate, "yyyy-MM-dd", out var visitDate))
        {
            throw new DomainException("Data da visita inválida. Use o formato yyyy-MM-dd.");
        }

        if (!TimeOnly.TryParse(request.StartTime, out var startTime))
        {
            throw new DomainException("Horário da visita inválido. Use o formato HH:mm.");
        }

        var contact = VisitorContact.Create(
            request.VisitorName,
            request.VisitorEmail,
            request.VisitorPhone,
            request.VisitorCity);

        var bookedPeople = await _bookings.CountPeopleForSlotAsync(
            definition.Type,
            visitDate,
            startTime,
            cancellationToken);

        var protocol = await GenerateUniqueProtocolAsync(visitDate, cancellationToken);
        var booking = Booking.Schedule(
            protocol,
            contact,
            definition.Type,
            visitDate,
            startTime,
            request.People,
            bookedPeople,
            _clock.UtcNow,
            requesterIpAddress,
            request.Notes,
            request.SchoolResponsibleName);

        await _bookings.AddAsync(booking, cancellationToken);
        await _auditLogger.RecordAsync(
            booking.Status == BookingStatus.PendingApproval
                ? "booking.school_requested"
                : "booking.created",
            "Booking",
            booking.Protocol,
            new
            {
                booking.Protocol,
                VisitType = definition.Slug,
                VisitDate = visitDate,
                StartTime = startTime.ToString("HH:mm"),
                request.People,
                Contact = request.VisitorName,
                RequiresApproval = booking.ApprovalStatus == BookingApprovalStatus.Pending,
                RequesterIpAddress = booking.RequesterIpAddress
            },
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await SendSchoolApprovalEmailAsync(booking, cancellationToken);

        return booking.ToDto();
    }

    public async Task<BookingDto?> GetByProtocolAsync(
        string protocol,
        CancellationToken cancellationToken)
    {
        protocol = NormalizeProtocol(protocol);
        var booking = await _bookings.GetByProtocolAsync(protocol, cancellationToken);
        return booking?.ToDto();
    }

    public async Task<PagedResult<BookingDto>> ListAsync(
        BookingQuery query,
        CancellationToken cancellationToken)
    {
        if (!InputGuard.IsValidSearch(query.Search))
        {
            throw new DomainException("Busca possui conteúdo inválido ou muito longo.");
        }

        var items = await _bookings.ListAsync(query, cancellationToken);
        var total = await _bookings.CountAsync(query, cancellationToken);

        return new PagedResult<BookingDto>(
            items.Select(item => item.ToDto()).ToArray(),
            total,
            Math.Max(1, query.Page),
            Math.Clamp(query.PageSize, 1, 200));
    }

    public async Task<BookingDto> ChangeStatusAsync(
        string protocol,
        string status,
        CancellationToken cancellationToken)
    {
        protocol = NormalizeProtocol(protocol);
        var booking = await _bookings.GetByProtocolAsync(protocol, cancellationToken)
            ?? throw new DomainException("Agendamento não encontrado.");

        var parsedStatus = BookingDtoMapper.ParseStatus(status);
        var previousStatus = booking.Status;

        switch (parsedStatus)
        {
            case BookingStatus.Completed:
                booking.MarkCompleted(_clock.UtcNow);
                break;
            case BookingStatus.Cancelled:
                booking.Cancel(_clock.UtcNow);
                break;
            case BookingStatus.NoShow:
                booking.MarkNoShow(_clock.UtcNow);
                break;
            case BookingStatus.PendingApproval:
            case BookingStatus.Rejected:
                throw new DomainException("Use o fluxo de liberação escolar para este status.");
            case BookingStatus.Confirmed:
                throw new DomainException("Use reagendamento ou confirmação manual para voltar ao status confirmado.");
            default:
                throw new DomainException("Status inválido.");
        }

        await _auditLogger.RecordAsync(
            parsedStatus switch
            {
                BookingStatus.Completed => "booking.completed",
                BookingStatus.Cancelled => "booking.cancelled",
                BookingStatus.NoShow => "booking.no_show",
                _ => "booking.status_changed"
            },
            "Booking",
            booking.Protocol,
            new
            {
                booking.Protocol,
                PreviousStatus = BookingDtoMapper.ToPortuguese(previousStatus),
                Status = BookingDtoMapper.ToPortuguese(booking.Status)
            },
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return booking.ToDto();
    }

    public async Task<BookingDto> ApproveSchoolVisitAsync(
        string protocol,
        Guid approverUserId,
        CancellationToken cancellationToken)
    {
        protocol = NormalizeProtocol(protocol);
        var booking = await _bookings.GetByProtocolAsync(protocol, cancellationToken)
            ?? throw new DomainException("Agendamento não encontrado.");

        booking.Approve(approverUserId, _clock.UtcNow);

        await _auditLogger.RecordAsync(
            "booking.school_approved",
            "Booking",
            booking.Protocol,
            new
            {
                booking.Protocol,
                School = booking.Contact.Name,
                booking.StudentsCount,
                ApprovedBy = approverUserId
            },
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return booking.ToDto();
    }

    public async Task<BookingDto> RejectSchoolVisitAsync(
        string protocol,
        Guid rejectedByUserId,
        string reason,
        CancellationToken cancellationToken)
    {
        protocol = NormalizeProtocol(protocol);
        var booking = await _bookings.GetByProtocolAsync(protocol, cancellationToken)
            ?? throw new DomainException("Agendamento não encontrado.");

        booking.Reject(rejectedByUserId, reason, _clock.UtcNow);

        await _auditLogger.RecordAsync(
            "booking.school_rejected",
            "Booking",
            booking.Protocol,
            new
            {
                booking.Protocol,
                School = booking.Contact.Name,
                booking.StudentsCount,
                Reason = reason
            },
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return booking.ToDto();
    }

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var firstMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(-5);
        var end = new DateOnly(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
        var periodBookings = await _bookings.ListPeriodAsync(firstMonth, end, cancellationToken);
        var currentMonthBookings = periodBookings
            .Where(item => item.VisitDate.Year == today.Year && item.VisitDate.Month == today.Month)
            .ToArray();

        var activeCurrentMonth = currentMonthBookings
            .Where(item => item.Status is BookingStatus.Confirmed or BookingStatus.Completed)
            .ToArray();
        var pendingSchoolApprovals = currentMonthBookings
            .Where(item => item.Status == BookingStatus.PendingApproval)
            .ToArray();

        var monthly = Enumerable.Range(0, 6)
            .Select(offset => firstMonth.AddMonths(offset))
            .Select(month =>
            {
                var items = periodBookings
                    .Where(item => item.VisitDate.Year == month.Year && item.VisitDate.Month == month.Month)
                    .Where(item => item.Status is BookingStatus.Confirmed or BookingStatus.Completed)
                    .ToArray();

                return new MonthlyMetricDto(
                    MonthNames[month.Month - 1],
                    items.Sum(item => item.People),
                    items.Length);
            })
            .ToArray();

        var audience = BuildAudience(activeCurrentMonth);
        var timeSlots = activeCurrentMonth
            .GroupBy(item => item.StartTime)
            .OrderBy(group => group.Key)
            .Select(group => new TimeSlotMetricDto(group.Key.ToString("HH\\h"), group.Sum(item => item.People)))
            .DefaultIfEmpty(new TimeSlotMetricDto("08h", 0))
            .ToArray();

        var busiestSlot = timeSlots.OrderByDescending(item => item.Visits).First();
        var insight = busiestSlot.Visits > 0
            ? new DashboardInsightDto(
                "Insight da semana",
                $"O horário {busiestSlot.Time} concentra {busiestSlot.Visits} visitante(s) no mês. Vale avaliar reforço de equipe ou nova turma próxima.",
                "Planejar atividade")
            : new DashboardInsightDto(
                "Insight da semana",
                "Ainda há poucos agendamentos neste mês. Uma campanha nas escolas pode ajudar a movimentar a agenda.",
                "Criar campanha");

        var schoolDecisions = currentMonthBookings
            .Where(item => item.VisitType == VisitType.Escolar)
            .Where(item => item.ApprovalStatus is BookingApprovalStatus.Approved or BookingApprovalStatus.Rejected)
            .ToArray();
        var approvedSchools = schoolDecisions.Count(item => item.ApprovalStatus == BookingApprovalStatus.Approved);
        var schoolApprovalRate = schoolDecisions.Length == 0
            ? 0m
            : Math.Round(approvedSchools * 100m / schoolDecisions.Length, 1);

        var totalReservedPeople = currentMonthBookings
            .Where(item => item.CountsAgainstCapacity)
            .Sum(item => item.People);
        var capacityUtilization = Math.Round(Math.Min(100m, totalReservedPeople * 100m / 1200m), 1);

        var pendingSchoolVisits = pendingSchoolApprovals
            .OrderBy(item => item.VisitDate)
            .ThenBy(item => item.StartTime)
            .Take(8)
            .Select(item => new PendingSchoolVisitDto(
                item.Protocol,
                item.Contact.Name,
                item.SchoolResponsibleName,
                item.Contact.Email,
                item.Contact.Phone,
                item.VisitDate,
                item.VisitDate.ToString("dd/MM/yyyy"),
                item.StartTime.ToString("HH:mm"),
                item.StudentsCount ?? item.People,
                item.CreatedAtUtc))
            .ToArray();

        var alerts = BuildOperationalAlerts(pendingSchoolApprovals, capacityUtilization);

        return new DashboardDto(
            new DashboardTotalsDto(
                activeCurrentMonth.Sum(item => item.People),
                activeCurrentMonth.Length,
                activeCurrentMonth.Where(item => item.VisitType == VisitType.Escolar).Sum(item => item.People),
                4.8m,
                pendingSchoolApprovals.Length,
                currentMonthBookings.Count(item => item.Status == BookingStatus.Completed),
                currentMonthBookings.Count(item => item.Status is BookingStatus.Cancelled or BookingStatus.Rejected),
                schoolApprovalRate,
                capacityUtilization),
            monthly,
            audience,
            timeSlots,
            insight,
            pendingSchoolVisits,
            alerts);
    }

    private async Task SendSchoolApprovalEmailAsync(
        Booking booking,
        CancellationToken cancellationToken)
    {
        var subject = $"Visita escolar liberada - protocolo {booking.Protocol}";
        var date = booking.VisitDate.ToString("dd/MM/yyyy");
        var time = booking.StartTime.ToString("HH:mm");
        var school = WebUtility.HtmlEncode(booking.Contact.Name);
        var responsible = WebUtility.HtmlEncode(booking.SchoolResponsibleName ?? "responsável");
        var protocol = WebUtility.HtmlEncode(booking.Protocol);

        var textBody = $"""
            Olá, {booking.SchoolResponsibleName ?? "responsável"}!

            A visita escolar da instituição {booking.Contact.Name} foi liberada.

            Protocolo: {booking.Protocol}
            Data: {date}
            Horário: {time}
            Quantidade de alunos: {booking.StudentsCount ?? booking.People}

            Apresente o protocolo na chegada ao Jardim Zoobotânico da Caatinga.
            """;

        var htmlBody = $"""
            <p>Olá, {responsible}!</p>
            <p>A visita escolar da instituição <strong>{school}</strong> foi liberada.</p>
            <ul>
              <li><strong>Protocolo:</strong> {protocol}</li>
              <li><strong>Data:</strong> {date}</li>
              <li><strong>Horário:</strong> {time}</li>
              <li><strong>Quantidade de alunos:</strong> {booking.StudentsCount ?? booking.People}</li>
            </ul>
            <p>Apresente o protocolo na chegada ao Jardim Zoobotânico da Caatinga.</p>
            """;

        try
        {
            var result = await _emailSender.SendAsync(
                new EmailMessage(booking.Contact.Email, subject, htmlBody, textBody),
                cancellationToken);

            await _auditLogger.RecordAsync(
                result.Sent ? "notification.email_sent" : "notification.email_skipped",
                "Booking",
                booking.Protocol,
                new
                {
                    booking.Protocol,
                    To = booking.Contact.Email,
                    Subject = subject,
                    result.ProviderMessage
                },
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await _auditLogger.RecordAsync(
                "notification.email_failed",
                "Booking",
                booking.Protocol,
                new
                {
                    booking.Protocol,
                    To = booking.Contact.Email,
                    Subject = subject,
                    Error = exception.Message
                },
                cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static string NormalizeProtocol(string protocol)
    {
        var normalized = InputGuard.RequiredText(protocol, "Protocolo", 8, 24)
            .ToUpperInvariant();

        if (normalized.Any(character => !char.IsLetterOrDigit(character) && character != '-'))
        {
            throw new DomainException("Protocolo inválido.");
        }

        return normalized;
    }

    private async Task<string> GenerateUniqueProtocolAsync(
        DateOnly visitDate,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 8; attempt++)
        {
            var protocol = _protocolGenerator.Generate(visitDate);
            if (await _bookings.GetByProtocolAsync(protocol, cancellationToken) is null)
            {
                return protocol;
            }
        }

        throw new DomainException("Não foi possível gerar um protocolo único. Tente novamente.");
    }

    private static IReadOnlyCollection<AudienceMetricDto> BuildAudience(IReadOnlyCollection<Booking> bookings)
    {
        var totalPeople = bookings.Sum(item => item.People);
        if (totalPeople == 0)
        {
            return
            [
                new("Famílias", 0, "#0c9965"),
                new("Escolas", 0, "#f05b4f"),
                new("Turistas", 0, "#f2b642"),
                new("Outros", 0, "#87b9ad")
            ];
        }

        var schools = bookings.Where(item => item.VisitType == VisitType.Escolar).Sum(item => item.People);
        var guided = bookings.Where(item => item.VisitType == VisitType.TrilhaGuiada).Sum(item => item.People);
        var birding = bookings.Where(item => item.VisitType == VisitType.ObservacaoAves).Sum(item => item.People);
        var free = bookings.Where(item => item.VisitType == VisitType.Livre).Sum(item => item.People);

        return
        [
            new("Famílias", Percentage(free, totalPeople), "#0c9965"),
            new("Escolas", Percentage(schools, totalPeople), "#f05b4f"),
            new("Turistas", Percentage(guided, totalPeople), "#f2b642"),
            new("Outros", Percentage(birding, totalPeople), "#87b9ad")
        ];
    }

    private static int Percentage(int value, int total) =>
        total == 0 ? 0 : (int)Math.Round(value * 100m / total);

    private static IReadOnlyCollection<OperationalAlertDto> BuildOperationalAlerts(
        IReadOnlyCollection<Booking> pendingSchoolApprovals,
        decimal capacityUtilization)
    {
        var alerts = new List<OperationalAlertDto>();

        if (pendingSchoolApprovals.Count > 0)
        {
            alerts.Add(new OperationalAlertDto(
                "warning",
                "Escolas aguardando liberação",
                $"{pendingSchoolApprovals.Count} solicitação(ões) escolar(es) precisam de análise do administrativo."));
        }

        if (capacityUtilization >= 80)
        {
            alerts.Add(new OperationalAlertDto(
                "critical",
                "Capacidade alta no mês",
                $"A ocupação estimada chegou a {capacityUtilization}% da capacidade planejada."));
        }

        if (alerts.Count == 0)
        {
            alerts.Add(new OperationalAlertDto(
                "success",
                "Operação estável",
                "Nenhuma pendência crítica para a equipe administrativa agora."));
        }

        return alerts;
    }
}
