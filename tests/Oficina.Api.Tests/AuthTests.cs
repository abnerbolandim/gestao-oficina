using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Oficina.Api.Contracts;
using Oficina.Domain.Users;

namespace Oficina.Api.Tests;

[Collection(ApiCollection.Name)]
public class AuthTests(OficinaApiFactory factory)
{
    [Fact]
    public async Task Health_is_public()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Requests_without_a_token_are_refused()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/customers", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_gets_a_clear_message()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("atendente@oficina.dev", "senha-errada"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("E-mail ou senha incorretos.", (await response.Problem()).Title);
    }

    [Fact]
    public async Task Unknown_email_takes_the_same_path_as_a_wrong_password()
    {
        var counter = new CountingHasher();
        using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<IPasswordHasher<User>>(counter)));
        using var client = app.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("ninguem@oficina.dev", "qualquer"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("E-mail ou senha incorretos.", (await response.Problem()).Title);
        Assert.Equal(1, counter.Verifications);
    }

    private sealed class CountingHasher : IPasswordHasher<User>
    {
        private readonly PasswordHasher<User> inner = new();
        public int Verifications { get; private set; }

        public string HashPassword(User user, string password) => inner.HashPassword(user, password);

        public PasswordVerificationResult VerifyHashedPassword(User user, string hashedPassword, string providedPassword)
        {
            Verifications++;
            return inner.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
    }

    [Fact]
    public async Task Token_tells_who_is_logged_in()
    {
        using var client = await factory.ClientAs(Roles.Mecanico);

        var me = await client.GetFromJsonAsync<MeResponse>("/api/auth/me", Json.Options, TestContext.Current.CancellationToken);

        Assert.Equal("mecanico@oficina.dev", me!.Email);
        Assert.Equal(Roles.Mecanico, me.Role);
    }

    [Fact]
    public async Task Mechanic_cannot_register_customers()
    {
        using var client = await factory.ClientAs(Roles.Mecanico);

        var response = await client.PostAsJsonAsync("/api/customers",
            new CreateCustomerRequest("Maria", TestData.Cpf(), "19998765432", null), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
