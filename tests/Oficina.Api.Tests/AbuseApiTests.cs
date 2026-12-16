using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Oficina.Api.Contracts;
using Oficina.Domain.Users;

namespace Oficina.Api.Tests;

[Collection(ApiCollection.Name)]
public class AbuseApiTests(OficinaApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_giant_restock_gets_a_clear_message_and_leaves_the_stock_alone()
    {
        using var desk = await factory.ClientAs(Roles.Atendente);
        var part = await desk.CreatePart(10m, stock: 7);

        var response = await desk.PostAsJsonAsync($"/api/parts/{part.Id}/restock", new RestockRequest(int.MaxValue), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Quantidade pode ser no máximo 10.000.", (await response.Problem()).Title);
        var stored = await desk.GetFromJsonAsync<PartResponse>($"/api/parts/{part.Id}", Json.Options, Ct);
        Assert.Equal(7, stored!.Stock);
    }

    [Theory]
    [InlineData("/api/customers?page=2147483647")]
    [InlineData("/api/vehicles?page=2147483647")]
    [InlineData("/api/parts?page=2147483647")]
    [InlineData("/api/service-orders?page=2147483647")]
    public async Task An_absurd_page_number_returns_an_empty_page(string url)
    {
        using var desk = await factory.ClientAs(Roles.Atendente);

        var response = await desk.GetAsync(url, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/customers?search=%00")]
    [InlineData("/api/vehicles?search=%00")]
    [InlineData("/api/parts?search=%00")]
    [InlineData("/api/service-orders?search=%00")]
    public async Task An_invisible_null_character_in_a_search_is_ignored(string url)
    {
        using var desk = await factory.ClientAs(Roles.Atendente);

        var response = await desk.GetAsync(url, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task An_invisible_null_character_in_a_name_gets_a_clear_message()
    {
        using var desk = await factory.ClientAs(Roles.Atendente);

        var response = await desk.PostAsJsonAsync("/api/customers",
            new CreateCustomerRequest("Ana\u0000Souza", TestData.Cpf(), "19998765432", null), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Nome tem caracteres inválidos.", (await response.Problem()).Title);
    }

    [Fact]
    public async Task An_invisible_null_character_in_the_login_is_not_a_server_error()
    {
        using var app = factory.WithWebHostBuilder(_ => { });
        using var client = app.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("ana\u0000@oficina.dev", "x"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/appointments?from=9999-12-31")]
    [InlineData("/api/appointments?from=1500-01-01")]
    [InlineData("/api/appointments/slots?date=9999-12-31")]
    public async Task A_date_far_outside_the_calendar_gets_a_clear_message(string url)
    {
        using var desk = await factory.ClientAs(Roles.Atendente);

        var response = await desk.GetAsync(url, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Escolha uma data entre 2000 e 2100.", (await response.Problem()).Title);
    }

    [Fact]
    public async Task A_booking_in_the_year_9999_is_refused()
    {
        using var desk = await factory.ClientAs(Roles.Atendente);
        var customer = await desk.CreateCustomer();
        var vehicle = await desk.CreateVehicle(customer.Id);

        var response = await desk.PostAsJsonAsync("/api/appointments",
            new CreateAppointmentRequest(vehicle.Id, new DateOnly(9999, 12, 30), new TimeOnly(8, 0), "Revisão"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Dá para agendar no máximo 90 dias à frente.", (await response.Problem()).Title);
    }

    [Fact]
    public async Task Wildcards_in_a_search_are_taken_literally()
    {
        using var desk = await factory.ClientAs(Roles.Atendente);
        await desk.CreateCustomer("Bruna Teixeira");

        var everything = await desk.GetFromJsonAsync<PagedResult<CustomerResponse>>("/api/customers?search=%25", Json.Options, Ct);
        var oneLetter = await desk.GetFromJsonAsync<PagedResult<CustomerResponse>>("/api/customers?search=Br_na", Json.Options, Ct);

        Assert.Equal(0, everything!.Total);
        Assert.Equal(0, oneLetter!.Total);
    }

    [Fact]
    public async Task Too_many_requests_in_a_minute_are_turned_away()
    {
        using var strict = factory.WithWebHostBuilder(builder => builder.UseSetting("RequestLimits:PerClientPerMinute", "3"));
        using var desk = strict.CreateClient();
        var token = (await factory.ClientAs(Roles.Atendente)).DefaultRequestHeaders.Authorization!.Parameter;
        desk.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.OK, (await desk.GetAsync("/api/customers", Ct)).StatusCode);
        var blocked = await desk.GetAsync("/api/customers", Ct);

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.Equal("Muitas requisições em pouco tempo. Espere um minuto e tente de novo.", (await blocked.Problem()).Title);
        Assert.Equal(HttpStatusCode.OK, (await desk.GetAsync("/api/health/live", Ct)).StatusCode);
    }

    [Fact]
    public async Task Wrong_passwords_from_one_visitor_do_not_lock_out_the_others()
    {
        using var app = factory.WithWebHostBuilder(_ => { });
        using var attacker = Visitor(app, "203.0.113.10");
        using var recruiter = Visitor(app, "198.51.100.20");

        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await WrongLogin(attacker)).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await WrongLogin(attacker)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await WrongLogin(recruiter)).StatusCode);
    }

    [Fact]
    public async Task Logins_have_a_ceiling_for_everyone_together()
    {
        using var app = factory.WithWebHostBuilder(builder => builder.UseSetting("RequestLimits:LoginsPerMinute", "3"));

        for (var i = 0; i < 3; i++)
        {
            using var visitor = Visitor(app, $"192.0.2.{i + 1}");
            Assert.Equal(HttpStatusCode.Unauthorized, (await WrongLogin(visitor)).StatusCode);
        }

        using var another = Visitor(app, "192.0.2.99");
        Assert.Equal(HttpStatusCode.TooManyRequests, (await WrongLogin(another)).StatusCode);
    }

    private static HttpClient Visitor(WebApplicationFactory<Program> app, string address)
    {
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Forwarded-For", address);
        return client;
    }

    private static Task<HttpResponseMessage> WrongLogin(HttpClient client) =>
        client.PostAsJsonAsync("/api/auth/login", new LoginRequest("atendente@oficina.dev", "senha-errada"), Ct);
}
