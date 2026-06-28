namespace JardimBotanico.Api.Extensions;

public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var startedAt = DateTime.UtcNow;
        var path = context.Request.Path.Value;
        var method = context.Request.Method;
        var traceId = context.TraceIdentifier;

        _logger.LogInformation(
            "HTTP request started {TraceId} {Method} {Path} from {IpAddress}",
            traceId,
            method,
            path,
            context.Connection.RemoteIpAddress);

        try
        {
            await _next(context);
        }
        finally
        {
            var elapsedMs = (DateTime.UtcNow - startedAt).TotalMilliseconds;
            _logger.LogInformation(
                "HTTP request finished {TraceId} {Method} {Path} {StatusCode} in {ElapsedMs}ms",
                traceId,
                method,
                path,
                context.Response.StatusCode,
                Math.Round(elapsedMs, 2));
        }
    }
}
