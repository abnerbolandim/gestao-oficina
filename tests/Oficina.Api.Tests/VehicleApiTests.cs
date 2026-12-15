using System.Net.Http.Json;
using Oficina.Api.Contracts;
using Oficina.Domain.ServiceOrders;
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

    [Fact]
    public async Task History_lists_every_order_and_counts_only_finished_ones()
    {
        using var desk = await factory.ClientAs(Roles.Atendente);
        using var mechanic = await factory.ClientAs(Roles.Mecanico);
        var owner = await desk.CreateCustomer("Bruno Teixeira");
        var vehicle = await desk.CreateVehicle(owner.Id);
        var part = await desk.CreatePart(50m, 10);

        var oilChange = await Open(desk, vehicle.Id, "Troca de óleo");
        await mechanic.PostAsync($"/api/service-orders/{oilChange.Id}/start", null, Ct);
        await mechanic.PostAsJsonAsync($"/api/service-orders/{oilChange.Id}/services", new AddServiceRequest("Mão de obra", 90m), Ct);
        await mechanic.PostAsJsonAsync($"/api/service-orders/{oilChange.Id}/parts", new AddPartRequest(part.Id, 2), Ct);
        (await mechanic.PostAsync($"/api/service-orders/{oilChange.Id}/complete", null, Ct)).EnsureSuccessStatusCode();

        var cancelled = await Open(desk, vehicle.Id, "Barulho no motor");
        (await desk.PostAsync($"/api/service-orders/{cancelled.Id}/cancel", null, Ct)).EnsureSuccessStatusCode();

        var open = await Open(desk, vehicle.Id, "Ar-condicionado fraco");

        var history = await mechanic.GetFromJsonAsync<VehicleHistoryResponse>($"/api/vehicles/{vehicle.Id}/history", Json.Options, Ct);

        Assert.Equal(vehicle.Plate, history!.Vehicle.Plate);
        Assert.Equal("Bruno Teixeira", history.Vehicle.CustomerName);
        Assert.Equal(1, history.Visits);
        Assert.Equal(190m, history.TotalSpent);
        Assert.NotNull(history.LastVisit);
        Assert.Equal([open.Id, cancelled.Id, oilChange.Id], history.Orders.Select(o => o.Id));
        var done = history.Orders[2];
        Assert.Equal(ServiceOrderStatus.Done, done.Status);
        Assert.Equal("Mão de obra", Assert.Single(done.Services).Description);
        Assert.Equal(2, Assert.Single(done.Parts).Quantity);
    }

    [Fact]
    public async Task History_of_a_car_that_never_came_in_is_empty()
    {
        using var client = await factory.ClientAs(Roles.Atendente);
        var vehicle = await client.CreateVehicle((await client.CreateCustomer()).Id);

        var history = await client.GetFromJsonAsync<VehicleHistoryResponse>($"/api/vehicles/{vehicle.Id}/history", Json.Options, Ct);

        Assert.Equal(0, history!.Visits);
        Assert.Equal(0m, history.TotalSpent);
        Assert.Null(history.LastVisit);
        Assert.Empty(history.Orders);
    }

    [Fact]
    public async Task History_of_an_unknown_car_is_not_found()
    {
        using var client = await factory.ClientAs(Roles.Atendente);

        var response = await client.GetAsync($"/api/vehicles/{Guid.NewGuid()}/history", Ct);

        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<ServiceOrderResponse> Open(HttpClient client, Guid vehicleId, string complaint)
    {
        var response = await client.PostAsJsonAsync("/api/service-orders", new OpenServiceOrderRequest(vehicleId, complaint), Ct);
        response.EnsureSuccessStatusCode();
        return await response.Read<ServiceOrderResponse>();
    }
}
