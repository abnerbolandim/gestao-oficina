using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oficina.Api.Contracts;
using Oficina.Domain.ServiceOrders;
using Oficina.Domain.Users;
using Oficina.Infrastructure.Persistence;

namespace Oficina.Api.Tests;

[Collection(ApiCollection.Name)]
public class ServiceOrderApiTests(OficinaApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<(HttpClient Desk, HttpClient Mechanic, VehicleResponse Vehicle, PartResponse Part)> Arrange(int stock)
    {
        var desk = await factory.ClientAs(Roles.Atendente);
        var mechanic = await factory.ClientAs(Roles.Mecanico);
        var customer = await desk.CreateCustomer("Carlos Pereira");
        var vehicle = await desk.CreateVehicle(customer.Id);
        var part = await desk.CreatePart(42.90m, stock);
        return (desk, mechanic, vehicle, part);
    }

    private static async Task<ServiceOrderResponse> Open(HttpClient desk, Guid vehicleId)
    {
        var response = await desk.PostAsJsonAsync("/api/service-orders", new OpenServiceOrderRequest(vehicleId, "Revisão completa"), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Read<ServiceOrderResponse>();
    }

    private static async Task<int> Stock(HttpClient client, Guid partId) =>
        (await client.GetFromJsonAsync<PartResponse>($"/api/parts/{partId}", Json.Options, Ct))!.Stock;

    [Fact]
    public async Task The_order_keeps_a_trail_of_who_did_what()
    {
        var (desk, mechanic, vehicle, part) = await Arrange(stock: 5);
        var order = await Open(desk, vehicle.Id);

        await mechanic.PostAsync($"/api/service-orders/{order.Id}/start", null, Ct);
        await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/services", new AddServiceRequest("Revisão", 150m), Ct);
        await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/parts", new AddPartRequest(part.Id, 2), Ct);
        var refused = await desk.PostAsync($"/api/service-orders/{order.Id}/start", null, Ct);
        await mechanic.PostAsync($"/api/service-orders/{order.Id}/complete", null, Ct);

        var trail = await desk.GetFromJsonAsync<List<AuditEntryResponse>>($"/api/service-orders/{order.Id}/activity", Json.Options, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal(
            [
                ("Ana Atendente", "Abriu a OS"),
                ("Marcos Mecânico", "Começou o serviço"),
                ("Marcos Mecânico", $"Lançou o serviço \"Revisão\" (R$ 150,00)"),
                ("Marcos Mecânico", $"Usou 2× {part.Name}"),
                ("Marcos Mecânico", $"Concluiu a OS (R$ 235,80)")
            ],
            trail!.Select(e => (e.UserName, e.Description)));
        Assert.All(trail!, e => Assert.True(e.At > DateTime.UtcNow.AddMinutes(-5)));
    }

    [Fact]
    public async Task A_change_that_fails_leaves_no_trace()
    {
        var (desk, mechanic, vehicle, _) = await Arrange(stock: 5);
        var order = await Open(desk, vehicle.Id);

        var early = await mechanic.PostAsync($"/api/service-orders/{order.Id}/complete", null, Ct);
        var trail = await desk.GetFromJsonAsync<List<AuditEntryResponse>>($"/api/service-orders/{order.Id}/activity", Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, early.StatusCode);
        Assert.Equal(["Abriu a OS"], trail!.Select(e => e.Description));
    }

    [Fact]
    public async Task Order_goes_from_open_to_done_using_stock()
    {
        var (desk, mechanic, vehicle, part) = await Arrange(stock: 5);
        var order = await Open(desk, vehicle.Id);

        await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/services", new AddServiceRequest("Revisão", 150m), Ct);
        await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/parts", new AddPartRequest(part.Id, 2), Ct);
        await mechanic.PostAsync($"/api/service-orders/{order.Id}/start", null, Ct);
        var complete = await mechanic.PostAsync($"/api/service-orders/{order.Id}/complete", null, Ct);

        var done = await complete.Read<ServiceOrderResponse>();
        Assert.Equal(ServiceOrderStatus.Done, done.Status);
        Assert.Equal(235.80m, done.Total);
        Assert.Equal(3, await Stock(desk, part.Id));

        var list = await desk.GetFromJsonAsync<PagedResult<ServiceOrderSummary>>(
            $"/api/service-orders?search={vehicle.Plate}&status=Done", Json.Options, Ct);
        var summary = Assert.Single(list!.Items);
        Assert.Equal("Carlos Pereira", summary.CustomerName);
        Assert.Equal(235.80m, summary.Total);
    }

    [Fact]
    public async Task Cancelling_puts_parts_back_on_the_shelf()
    {
        var (desk, mechanic, vehicle, part) = await Arrange(stock: 5);
        var order = await Open(desk, vehicle.Id);
        await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/parts", new AddPartRequest(part.Id, 4), Ct);
        Assert.Equal(1, await Stock(desk, part.Id));

        var cancel = await desk.PostAsync($"/api/service-orders/{order.Id}/cancel", null, Ct);

        Assert.Equal(ServiceOrderStatus.Cancelled, (await cancel.Read<ServiceOrderResponse>()).Status);
        Assert.Equal(5, await Stock(desk, part.Id));
    }

    [Fact]
    public async Task Front_desk_cannot_start_the_work()
    {
        var (desk, _, vehicle, _) = await Arrange(stock: 1);
        var order = await Open(desk, vehicle.Id);

        var response = await desk.PostAsync($"/api/service-orders/{order.Id}/start", null, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Not_enough_stock_returns_400()
    {
        var (desk, mechanic, vehicle, part) = await Arrange(stock: 1);
        var order = await Open(desk, vehicle.Id);

        var response = await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/parts", new AddPartRequest(part.Id, 2), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Estoque insuficiente de Óleo 5W30 1L: restam 1.", (await response.Problem()).Title);
    }

    [Fact]
    public async Task Two_orders_racing_for_the_last_parts_never_oversell()
    {
        var (desk, mechanic, vehicle, part) = await Arrange(stock: 3);
        var orders = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Open(desk, vehicle.Id)));

        var responses = await Task.WhenAll(orders.Select(order =>
            mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/parts", new AddPartRequest(part.Id, 3), Ct)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.OK),
            r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.Conflict }));
        Assert.Equal(0, await Stock(desk, part.Id));
    }

    private async Task<(OficinaDbContext Db, ServiceOrder Order)> OpenInAnotherTab(Guid orderId)
    {
        var db = factory.Services.CreateScope().ServiceProvider.GetRequiredService<OficinaDbContext>();
        var order = await db.ServiceOrders
            .Include(o => o.Services)
            .Include(o => o.Parts)
            .FirstAsync(o => o.Id == orderId, Ct);
        return (db, order);
    }

    [Fact]
    public async Task Cancelling_an_order_someone_just_completed_is_refused()
    {
        var (desk, mechanic, vehicle, _) = await Arrange(stock: 5);
        var order = await Open(desk, vehicle.Id);
        await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/services", new AddServiceRequest("Revisão", 150m), Ct);
        await mechanic.PostAsync($"/api/service-orders/{order.Id}/start", null, Ct);
        var (db, stale) = await OpenInAnotherTab(order.Id);

        var complete = await mechanic.PostAsync($"/api/service-orders/{order.Id}/complete", null, Ct);
        stale.Cancel([]);

        Assert.Equal(HttpStatusCode.OK, complete.StatusCode);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task Completing_an_order_that_got_a_new_item_meanwhile_is_refused()
    {
        var (desk, mechanic, vehicle, _) = await Arrange(stock: 5);
        var order = await Open(desk, vehicle.Id);
        await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/services", new AddServiceRequest("Revisão", 150m), Ct);
        await mechanic.PostAsync($"/api/service-orders/{order.Id}/start", null, Ct);
        var (db, stale) = await OpenInAnotherTab(order.Id);

        var added = await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/services", new AddServiceRequest("Alinhamento", 80m), Ct);
        stale.Complete();

        Assert.Equal(HttpStatusCode.OK, added.StatusCode);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task Completing_the_same_order_at_once_succeeds_only_once()
    {
        var (desk, mechanic, vehicle, _) = await Arrange(stock: 5);
        var order = await Open(desk, vehicle.Id);
        await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/services", new AddServiceRequest("Revisão", 150m), Ct);
        await mechanic.PostAsync($"/api/service-orders/{order.Id}/start", null, Ct);

        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ =>
            mechanic.PostAsync($"/api/service-orders/{order.Id}/complete", null, Ct)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.OK),
            r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.Conflict }));
    }
}
