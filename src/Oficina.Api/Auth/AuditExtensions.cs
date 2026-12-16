using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Oficina.Domain.Audit;

namespace Oficina.Api.Auth;

public static class AuditExtensions
{
    public static AuditEntry Audit(this ClaimsPrincipal user, Guid subjectId, string description) => new(
        subjectId,
        Guid.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)!),
        user.Identity!.Name!,
        description,
        DateTime.UtcNow);
}
