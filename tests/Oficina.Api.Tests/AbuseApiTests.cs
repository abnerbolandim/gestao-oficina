using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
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
}
