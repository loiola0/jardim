using System.Text;
using System.Security.Claims;
using JardimBotanico.Api.Contracts;
using JardimBotanico.Api.Extensions;
using JardimBotanico.Api.Security;
using JardimBotanico.Application;
using JardimBotanico.Application.Auth;
using JardimBotanico.Application.Audit;
using JardimBotanico.Application.Bookings;
using JardimBotanico.Domain.Bookings;
using JardimBotanico.Domain.Users;
using JardimBotanico.Infrastructure;
using JardimBotanico.Infrastructure.Persistence;
using JardimBotanico.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JsonOptions>(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    options.SerializerOptions.PropertyNameCaseInsensitive = true;
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserContextAccessor, HttpCurrentUserContextAccessor>();
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = JwtTokenService.BuildValidationParameters(builder.Configuration);
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy =>
        policy.RequireRole(UserRole.MasterAdmin.ToString(), UserRole.VisitApprover.ToString()));

    options.AddPolicy("MasterOnly", policy =>
        policy.RequireRole(UserRole.MasterAdmin.ToString()));

    options.AddPolicy("VisitApproval", policy =>
        policy.RequireRole(UserRole.MasterAdmin.ToString(), UserRole.VisitApprover.ToString()));
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Jardim Zoobotânico da Caatinga - API",
        Version = "v1",
        Description = "API de agendamentos, métricas e gestão do Jardim Zoobotânico de Tauá."
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Informe: Bearer {seu_token_jwt}"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("frontend", policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:5173", "http://127.0.0.1:5173", "http://localhost:8080"];

        policy
            .WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

app.UseApiExceptionHandling();
app.UseForwardedHeaders();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors("frontend");
app.UseAuthentication();
app.UseAuthorization();

await app.InitializeDatabaseAsync();

app.MapGet("/", () => Results.Redirect("/swagger"))
    .ExcludeFromDescription();

app.MapGet("/healthz", () => Results.Ok(new
{
    status = "ok",
    service = "jardim-botanico-api",
    timestamp = DateTime.UtcNow
}))
    .WithTags("Operação")
    .WithSummary("Verifica se a API está respondendo.");

var api = app.MapGroup("/api");

var auth = api.MapGroup("/auth")
    .WithTags("Autenticação");

auth.MapPost("/login", async (
    LoginRequest request,
    AuthService authService,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var response = await authService.LoginAsync(
        request,
        httpContext.Connection.RemoteIpAddress?.ToString(),
        cancellationToken);

    return Results.Ok(response);
})
    .AllowAnonymous()
    .WithSummary("Autentica administrador e retorna JWT + refresh token.");

auth.MapPost("/refresh", async (
    RefreshTokenRequest request,
    AuthService authService,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var response = await authService.RefreshAsync(
        request,
        httpContext.Connection.RemoteIpAddress?.ToString(),
        cancellationToken);

    return Results.Ok(response);
})
    .AllowAnonymous()
    .WithSummary("Renova a sessão usando refresh token.");

auth.MapPost("/logout", async (
    LogoutRequest request,
    AuthService authService,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    await authService.LogoutAsync(
        request,
        httpContext.Connection.RemoteIpAddress?.ToString(),
        cancellationToken);

    return Results.NoContent();
})
    .RequireAuthorization("Admin")
    .WithSummary("Revoga o refresh token informado.");

auth.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new
{
    id = user.GetRequiredUserId(),
    email = user.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value,
    displayName = user.Identity?.Name,
    role = user.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
}))
    .RequireAuthorization("Admin")
    .WithSummary("Retorna o usuário autenticado.");

api.MapGet("/visit-types", (BookingService service) => Results.Ok(service.GetVisitTypes()))
    .WithTags("Portal público")
    .WithSummary("Lista os tipos de visita disponíveis.");

api.MapGet("/availability", async (
    string visitType,
    DateOnly date,
    BookingService service,
    CancellationToken cancellationToken) =>
{
    var availability = await service.GetAvailabilityAsync(visitType, date, cancellationToken);
    return Results.Ok(availability);
})
    .WithTags("Portal público")
    .WithSummary("Consulta vagas por data, tipo de visita e horário.");

api.MapPost("/bookings", async (
    CreateBookingRequest request,
    BookingService service,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var booking = await service.CreateAsync(
        request,
        httpContext.Connection.RemoteIpAddress?.ToString(),
        cancellationToken);

    return Results.Created($"/api/bookings/{booking.Protocol}", booking);
})
    .WithTags("Portal público")
    .WithSummary("Cria um agendamento público.");

api.MapGet("/bookings/{protocol}", async (
    string protocol,
    BookingService service,
    CancellationToken cancellationToken) =>
{
    var booking = await service.GetByProtocolAsync(protocol, cancellationToken);
    return booking is null ? Results.NotFound() : Results.Ok(booking);
})
    .WithTags("Portal público")
    .WithSummary("Consulta um agendamento pelo protocolo.");

var admin = api.MapGroup("/admin")
    .WithTags("Gestão")
    .RequireAuthorization("Admin");

admin.MapGet("/dashboard", async (
    BookingService service,
    CancellationToken cancellationToken) =>
{
    var dashboard = await service.GetDashboardAsync(cancellationToken);
    return Results.Ok(dashboard);
})
    .WithSummary("Retorna métricas executivas para gestores.");

admin.MapGet("/bookings", async (
    [AsParameters] BookingListParameters parameters,
    BookingService service,
    CancellationToken cancellationToken) =>
{
    var query = ToBookingQuery(parameters);
    var bookings = await service.ListAsync(query, cancellationToken);
    return Results.Ok(bookings);
})
    .WithSummary("Lista agendamentos com busca, filtros e paginação.");

admin.MapGet("/bookings/export.csv", async (
    [AsParameters] BookingListParameters parameters,
    BookingService service,
    CancellationToken cancellationToken) =>
{
    var query = ToBookingQuery(new BookingListParameters
    {
        Search = parameters.Search,
        Status = parameters.Status,
        From = parameters.From,
        To = parameters.To,
        Page = 1,
        PageSize = 5000
    });
    var bookings = await service.ListAsync(query, cancellationToken);
    var csv = BuildCsv(bookings.Items);
    return Results.File(
        Encoding.UTF8.GetBytes(csv),
        "text/csv; charset=utf-8",
        "agendamentos-jardim-taua.csv");
})
    .WithSummary("Exporta agendamentos em CSV.");

admin.MapPatch("/bookings/{protocol}/status", async (
    string protocol,
    UpdateBookingStatusRequest request,
    BookingService service,
    CancellationToken cancellationToken) =>
{
    var booking = await service.ChangeStatusAsync(protocol, request.Status, cancellationToken);
    return Results.Ok(booking);
})
    .WithSummary("Atualiza status do agendamento por protocolo.");

admin.MapPost("/bookings/{protocol}/approve", async (
    string protocol,
    ClaimsPrincipal user,
    BookingService service,
    CancellationToken cancellationToken) =>
{
    var booking = await service.ApproveSchoolVisitAsync(
        protocol,
        user.GetRequiredUserId(),
        cancellationToken);

    return Results.Ok(booking);
})
    .RequireAuthorization("VisitApproval")
    .WithSummary("Libera uma solicitação escolar pendente.");

admin.MapPost("/bookings/{protocol}/reject", async (
    string protocol,
    RejectSchoolVisitRequest request,
    ClaimsPrincipal user,
    BookingService service,
    CancellationToken cancellationToken) =>
{
    var booking = await service.RejectSchoolVisitAsync(
        protocol,
        user.GetRequiredUserId(),
        request.Reason,
        cancellationToken);

    return Results.Ok(booking);
})
    .RequireAuthorization("VisitApproval")
    .WithSummary("Recusa uma solicitação escolar pendente.");

admin.MapGet("/audit-logs", async (
    string? search,
    string? action,
    int page,
    int pageSize,
    AuditLogService auditLogService,
    CancellationToken cancellationToken) =>
{
    var logs = await auditLogService.ListAsync(
        new AuditLogQuery(search, action, page <= 0 ? 1 : page, pageSize <= 0 ? 30 : pageSize),
        cancellationToken);

    return Results.Ok(logs);
})
    .WithSummary("Lista logs de auditoria do sistema.");

app.Run();

static BookingQuery ToBookingQuery(BookingListParameters parameters)
{
    BookingStatus? status = null;
    if (!string.IsNullOrWhiteSpace(parameters.Status) && !parameters.Status.Equals("todos", StringComparison.OrdinalIgnoreCase))
    {
        status = BookingDtoMapper.ParseStatus(parameters.Status);
    }

    return new BookingQuery(
        parameters.Search,
        status,
        parameters.From,
        parameters.To,
        parameters.Page,
        parameters.PageSize);
}

static string BuildCsv(IReadOnlyCollection<BookingDto> bookings)
{
    static string Escape(string? value) => $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";

    var rows = new List<string>
    {
        "Protocolo,Visitante,Email,Telefone,Cidade,Tipo,Data,Horario,Pessoas,Status,IpSolicitante"
    };

    rows.AddRange(bookings.Select(item => string.Join(
        ",",
        item.Protocol,
        Escape(item.Name),
        Escape(item.Email),
        Escape(item.Phone),
        Escape(item.City),
        Escape(item.Type),
        item.Date,
        item.Time,
        item.People,
        Escape(item.Status),
        Escape(item.RequesterIpAddress))));

    return string.Join(Environment.NewLine, rows);
}
