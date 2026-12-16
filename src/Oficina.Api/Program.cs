using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Oficina.Api;
using Oficina.Api.Auth;
using Oficina.Api.Errors;
using Oficina.Api.Live;
using Oficina.Domain.Users;
using Oficina.Infrastructure;
using Oficina.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddOficinaTelemetry();
builder.AddOficinaSecurityHeaders();
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.Limits.MaxRequestBodySize = 64 * 1024;
    kestrel.Limits.MaxConcurrentUpgradedConnections = 500;
});

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExceptionHandler>();
builder.Services.AddOficinaAuth(builder.Configuration);
builder.Services.AddOficinaLive();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Components ??= new OpenApiComponents();
    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    };
    document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];
    return Task.CompletedTask;
}));
builder.Services.AddHealthChecks().AddDbContextCheck<OficinaDbContext>("database");
builder.Services.AddHttpClient(nameof(NotificationsWaker), client => client.Timeout = TimeSpan.FromMinutes(3));
builder.Services.AddHostedService<NotificationsWaker>();

var app = builder.Build();

app.UseOficinaSecurityHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference("/docs", options => options.AddPreferredSecuritySchemes("Bearer")).AllowAnonymous();
}

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<OficinaDbContext>();
    await db.Database.OpenConnectionAsync();
    await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_lock(7240913)");
    try
    {
        await db.Database.MigrateAsync();

        if (app.Configuration["Seed:Password"] is { Length: > 0 } seedPassword)
            await DevelopmentSeeder.SeedUsersAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>(), seedPassword);

        if (app.Configuration.GetValue<bool>("Seed:ResetDemoData"))
            await DemoDataSeeder.ResetAsync(db);
        else if (app.Configuration.GetValue<bool>("Seed:DemoData"))
            await DemoDataSeeder.SeedAsync(db);
    }
    finally
    {
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_unlock(7240913)");
        await db.Database.CloseConnectionAsync();
    }
}

app.MapControllers();
app.MapOficinaLive();
app.MapHealthChecks("/health").AllowAnonymous();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/api/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();

app.Run();

public partial class Program;
