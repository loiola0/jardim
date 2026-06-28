namespace JardimBotanico.Application.Dashboard;

public sealed record DashboardTotalsDto(
    int VisitorsThisMonth,
    int ScheduledVisitsThisMonth,
    int StudentsServedThisMonth,
    decimal AverageSatisfaction,
    int PendingSchoolApprovals,
    int CompletedVisitsThisMonth,
    int CancelledVisitsThisMonth,
    decimal SchoolApprovalRate,
    decimal CapacityUtilizationRate);

public sealed record MonthlyMetricDto(
    string Month,
    int Visitors,
    int Bookings);

public sealed record AudienceMetricDto(
    string Name,
    int Value,
    string Color);

public sealed record TimeSlotMetricDto(
    string Time,
    int Visits);

public sealed record DashboardInsightDto(
    string Title,
    string Description,
    string ActionLabel);

public sealed record PendingSchoolVisitDto(
    string Protocol,
    string SchoolName,
    string? ResponsibleName,
    string Email,
    string WhatsApp,
    DateOnly VisitDate,
    string Date,
    string Time,
    int Students,
    DateTime CreatedAtUtc);

public sealed record OperationalAlertDto(
    string Severity,
    string Title,
    string Description);

public sealed record DashboardDto(
    DashboardTotalsDto Totals,
    IReadOnlyCollection<MonthlyMetricDto> MonthlyVisits,
    IReadOnlyCollection<AudienceMetricDto> Audience,
    IReadOnlyCollection<TimeSlotMetricDto> TimeSlots,
    DashboardInsightDto Insight,
    IReadOnlyCollection<PendingSchoolVisitDto> PendingSchoolVisits,
    IReadOnlyCollection<OperationalAlertDto> Alerts);
