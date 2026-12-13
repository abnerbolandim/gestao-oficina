using System.Net.Http.Json;
using Oficina.Api.Contracts;
using Oficina.Domain.Users;

namespace Oficina.Api.Tests;

[Collection(ApiCollection.Name)]
public class VehicleApiTests(OficinaApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Vehicles_come_with_the_owner_name()
    {
        using var client = await factory.ClientAs(Roles.Atendente);
        var owner = await client.CreateCustomer("Rita Carvalho");

        var created = await client.CreateVehicle(owner.Id);
        Assert.Equal("Rita Carvalho", created.CustomerName);

        var found = await client.GetFromJsonAsync<VehicleResponse>($"/api/vehicles/{created.Id}", Json.Options, Ct);
        Assert.Equal("Rita Carvalho", found!.CustomerName);
    }

    [Fact]
    public async Task Search_finds_vehicles_by_the_owner_name()
    {
        using var client = await factory.ClientAs(Roles.Atendente);
        var name = $"Dono {Guid.NewGuid():N}"[..14];
        var owner = await client.CreateCustomer(name);
        var vehicle = await client.CreateVehicle(owner.Id);

        var page = await client.GetFromJsonAsync<PagedResult<VehicleResponse>>(
            $"/api/vehicles?search={Uri.EscapeDataString(name)}", Json.Options, Ct);

        var item = Assert.Single(page!.Items);
        Assert.Equal(vehicle.Id, item.Id);
        Assert.Equal(name, item.CustomerName);
    }
}
