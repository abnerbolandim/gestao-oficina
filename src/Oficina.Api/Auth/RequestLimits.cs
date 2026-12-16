using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Oficina.Api.Auth;

public class RequestLimits
{
    public const string Section = "RequestLimits";

    public int PerClientPerMinute { get; init; } = 300;
    public int PerAccountPerMinute { get; init; } = 1200;
    public int LoginsPerClientPerMinute { get; init; } = 5;
    public int LoginsPerMinute { get; init; } = 60;

    public void Apply(RateLimiterOptions options, string loginPolicy)
    {
        options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
            PartitionedRateLimiter.Create<HttpContext, string>(context =>
                Bucket(Counted(context) ? $"{Account(context)}|{ClientAddress(context)}" : null, PerClientPerMinute)),
            PartitionedRateLimiter.Create<HttpContext, string>(context =>
                Bucket(Counted(context) ? Account(context) : null, PerAccountPerMinute)),
            PartitionedRateLimiter.Create<HttpContext, string>(context =>
                Bucket(IsLogin(context) ? "logins" : null, LoginsPerMinute)));

        options.AddPolicy(loginPolicy, context => Bucket(ClientAddress(context), LoginsPerClientPerMinute));

        options.OnRejected = async (rejected, ct) =>
        {
            var context = rejected.HttpContext;
            context.Response.Headers.RetryAfter = "60";
            await context.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Muitas requisições em pouco tempo. Espere um minuto e tente de novo."
                }
            });
        };
    }

    private static RateLimitPartition<string> Bucket(string? key, int perMinute) =>
        key is null
            ? RateLimitPartition.GetNoLimiter(string.Empty)
            : RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = perMinute,
                Window = TimeSpan.FromMinutes(1)
            });

    private static bool Counted(HttpContext context) =>
        context.Request.Path.StartsWithSegments("/api")
        && !context.Request.Path.StartsWithSegments("/api/health")
        && !context.Request.Path.StartsWithSegments("/api/auth/login");

    private static bool IsLogin(HttpContext context) =>
        context.Request.Path.StartsWithSegments("/api/auth/login");

    private static string Account(HttpContext context) =>
        context.User.FindFirst("sub")?.Value ?? "anonymous";

    private static string ClientAddress(HttpContext context)
    {
        var forwarded = context.Request.Headers["X-Forwarded-For"].ToString();
        var first = forwarded.Split(',', 2)[0].Trim();
        return first.Length > 0 ? first : context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}
