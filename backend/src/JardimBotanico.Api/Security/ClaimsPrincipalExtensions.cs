using System.Security.Claims;
using JardimBotanico.Domain.Common;

namespace JardimBotanico.Api.Security;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetRequiredUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new DomainException("Usuário autenticado inválido.");
    }
}
