using JardimBotanico.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace JardimBotanico.Api.Extensions;

public static class ErrorHandlingExtensions
{
    public static IApplicationBuilder UseApiExceptionHandling(this IApplicationBuilder app)
    {
        app.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
                var (status, title) = exception switch
                {
                    DomainException => (StatusCodes.Status400BadRequest, "Regra de negócio violada."),
                    ArgumentException => (StatusCodes.Status400BadRequest, "Requisição inválida."),
                    BadHttpRequestException => (StatusCodes.Status400BadRequest, "Requisição inválida."),
                    _ => (StatusCodes.Status500InternalServerError, "Erro interno.")
                };

                context.Response.StatusCode = status;

                await Results.Problem(
                    title: title,
                    detail: exception?.Message,
                    statusCode: status,
                    instance: context.Request.Path)
                    .ExecuteAsync(context);
            });
        });

        return app;
    }
}
