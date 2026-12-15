using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Oficina.Api.Auth;
using Oficina.Api.Contracts;
using Oficina.Domain.Users;
using Oficina.Infrastructure.Persistence;

namespace Oficina.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(OficinaDbContext db, IPasswordHasher<User> hasher, TokenService tokens) : ControllerBase
{
    private static readonly User Nobody = new("Ninguém", "ninguem@oficina.invalid", Roles.Atendente);
    private static string? nobodyHash;

    [AllowAnonymous]
    [EnableRateLimiting(AuthExtensions.LoginLimit)]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        var hash = user?.PasswordHash ?? (nobodyHash ??= hasher.HashPassword(Nobody, Guid.NewGuid().ToString()));
        var result = hasher.VerifyHashedPassword(user ?? Nobody, hash, request.Password ?? string.Empty);

        if (user is null || result == PasswordVerificationResult.Failed)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "E-mail ou senha incorretos.");

        var (token, expiresAt) = tokens.Create(user);
        return new LoginResponse(token, expiresAt, user.Name, user.Role);
    }

    [HttpGet("me")]
    public ActionResult<MeResponse> Me() => new MeResponse(
        Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!),
        User.Identity!.Name!,
        User.FindFirstValue(JwtRegisteredClaimNames.Email)!,
        User.FindFirstValue("role")!);
}
