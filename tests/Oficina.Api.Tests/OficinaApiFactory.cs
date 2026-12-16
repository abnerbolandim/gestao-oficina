using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oficina.Api.Contracts;
using Oficina.Domain.Users;
using Oficina.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace Oficina.Api.Tests;

public class OficinaApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Password = "Teste@123";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly RabbitMqContainer _broker = new RabbitMqBuilder("rabbitmq:4-alpine")
        .WithUsername("oficina")
        .WithPassword("oficina")
        .Build();
    private readonly ConcurrentDictionary<string, Task<string>> _tokens = new();

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_database.StartAsync(), _broker.StartAsync());

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OficinaDbContext>();
        await db.Database.MigrateAsync();
        await DevelopmentSeeder.SeedUsersAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>(), Password);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
        await _broker.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Oficina", _database.GetConnectionString());
        builder.UseSetting("RabbitMq:Host", _broker.Hostname);
        builder.UseSetting("RabbitMq:Port", _broker.GetMappedPublicPort(5672).ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("RabbitMq:Username", "oficina");
        builder.UseSetting("RabbitMq:Password", "oficina");
        builder.UseSetting("Jwt:Key", "test-signing-key-0123456789-0123456789");
        builder.UseSetting("RequestLimits:PerClientPerMinute", "100000");
        builder.UseSetting("RequestLimits:PerAccountPerMinute", "100000");
    }

    public string BrokerUri => _broker.GetConnectionString();

    public string DatabaseConnectionString => _database.GetConnectionString();

    public async Task<HttpClient> ClientAs(string role)
    {
        var token = await _tokens.GetOrAdd(role, Login);
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<string> Login(string role)
    {
        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest($"{role}@oficina.dev", Password));
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(Json.Options);
        return login!.Token;
    }
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<OficinaApiFactory>
{
    public const string Name = "api";
}
