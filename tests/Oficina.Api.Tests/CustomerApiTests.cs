using System.Net;
using System.Net.Http.Json;
using Oficina.Api.Contracts;
using Oficina.Domain.Users;

namespace Oficina.Api.Tests;

[Collection(ApiCollection.Name)]
public class CustomerApiTests(OficinaApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Creates_reads_updates_and_deletes_a_customer()
    {
        using var client = await factory.ClientAs(Roles.Atendente);
        var created = await client.CreateCustomer("Joana Lima");

        var found = await client.GetFromJsonAsync<CustomerResponse>($"/api/customers/{created.Id}", Json.Options, Ct);
        Assert.Equal("Joana Lima", found!.Name);

        var update = await client.PutAsJsonAsync($"/api/customers/{created.Id}",
            new UpdateCustomerRequest("Joana M. Lima", "(19) 3333-4444", "Joana@Email.com"), Ct);
        var updated = await update.Read<CustomerResponse>();
        Assert.Equal("1933334444", updated.Phone);
        Assert.Equal("joana@email.com", updated.Email);

        var delete = await client.DeleteAsync($"/api/customers/{created.Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var gone = await client.GetAsync($"/api/customers/{created.Id}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [Fact]
    public async Task Invalid_cpf_returns_400_with_the_reason()
    {
        using var client = await factory.ClientAs(Roles.Atendente);

        var response = await client.PostAsJsonAsync("/api/customers",
            new CreateCustomerRequest("Maria", "123.456.789-00", "19998765432", null), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("CPF inválido.", (await response.Problem()).Title);
    }

    [Fact]
    public async Task Same_cpf_twice_returns_409()
    {
        using var client = await factory.ClientAs(Roles.Atendente);
        var cpf = TestData.Cpf();
        await client.PostAsJsonAsync("/api/customers", new CreateCustomerRequest("Primeiro", cpf, "19998765432", null), Ct);

        var response = await client.PostAsJsonAsync("/api/customers", new CreateCustomerRequest("Segundo", cpf, "19998765432", null), Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Já existe um cliente com este CPF.", (await response.Problem()).Title);
    }

    [Fact]
    public async Task Search_finds_by_name_and_pages_the_result()
    {
        using var client = await factory.ClientAs(Roles.Atendente);
        var tag = Guid.NewGuid().ToString("N")[..8];
        for (var i = 0; i < 3; i++)
            await client.CreateCustomer($"Busca {tag} {i}");

        var page = await client.GetFromJsonAsync<PagedResult<CustomerResponse>>(
            $"/api/customers?search={tag}&pageSize=2", Json.Options, Ct);

        Assert.Equal(3, page!.Total);
        Assert.Equal(2, page.Items.Count);
    }

    [Fact]
    public async Task Customer_with_a_vehicle_cannot_be_deleted()
    {
        using var client = await factory.ClientAs(Roles.Atendente);
        var customer = await client.CreateCustomer();
        await client.CreateVehicle(customer.Id);

        var response = await client.DeleteAsync($"/api/customers/{customer.Id}", Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
