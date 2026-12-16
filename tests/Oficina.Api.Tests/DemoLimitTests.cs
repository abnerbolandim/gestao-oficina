using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Oficina.Api.Contracts;
using Oficina.Domain.Users;

namespace Oficina.Api.Tests;

[Collection(ApiCollection.Name)]
public class DemoLimitTests(OficinaApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_full_demo_refuses_new_records_but_still_lets_people_edit()
    {
        using var desk = await factory.ClientAs(Roles.Atendente);
        var stored = await desk.GetFromJsonAsync<PagedResult<CustomerResponse>>("/api/customers?pageSize=1", Json.Options, Ct);
        var limit = stored!.Total + 1;
        using var demo = factory.WithWebHostBuilder(builder => builder.UseSetting("Demo:MaxRecords", limit.ToString()));
        using var client = demo.CreateClient();
        client.DefaultRequestHeaders.Authorization = desk.DefaultRequestHeaders.Authorization;

        var last = await client.PostAsJsonAsync("/api/customers", new CreateCustomerRequest("Último Cliente", TestData.Cpf(), "19999990000", null), Ct);
        var refused = await client.PostAsJsonAsync("/api/customers", new CreateCustomerRequest("Cliente Demais", TestData.Cpf(), "19999990001", null), Ct);
        var created = await last.Read<CustomerResponse>();
        var edited = await client.PutAsJsonAsync($"/api/customers/{created.Id}", new UpdateCustomerRequest("Último Cliente Editado", "19999990002", null), Ct);

        Assert.Equal(HttpStatusCode.Created, last.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(
            $"A demonstração chegou ao limite de {limit.ToString("N0", CultureInfo.GetCultureInfo("pt-BR"))} clientes. Ela volta ao normal sozinha quando o servidor reinicia.",
            (await refused.Problem()).Title);
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
    }
}
