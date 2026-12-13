using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Oficina.Api.Errors;
using Oficina.Infrastructure;
using Oficina.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddDbContextCheck<OficinaDbContext>("database");

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference("/docs");

    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<OficinaDbContext>().Database.MigrateAsync();
}

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program;
