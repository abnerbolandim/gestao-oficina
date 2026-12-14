using System.Net.Http.Json;
using Oficina.Api.Contracts;
using Oficina.Api.Controllers;
using Oficina.Domain.ServiceOrders;
using Oficina.Domain.Users;

namespace Oficina.Api.Tests;

[Collection(ApiCollection.Name)]
public class DashboardApiTests(OficinaApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Completing_an_order_shows_up_in_this_month_and_this_week()
    {
        var desk = await factory.ClientAs(Roles.Atendente);
        var mechanic = await factory.ClientAs(Roles.Mecanico);
        var before = await mechanic.GetFromJsonAsync<DashboardResponse>("/api/dashboard", Json.Options, Ct);

        var customer = await desk.CreateCustomer();
        var vehicle = await desk.CreateVehicle(customer.Id);
        var part = await desk.CreatePart(42.90m, 5);
        var opened = await desk.PostAsJsonAsync("/api/service-orders", new OpenServiceOrderRequest(vehicle.Id, "Revisão"), Ct);
        var order = await opened.Read<ServiceOrderResponse>();
        await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/services", new AddServiceRequest("Revisão geral", 120m), Ct);
        await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/parts", new AddPartRequest(part.Id, 4), Ct);

        await mechanic.PostAsync($"/api/service-orders/{order.Id}/start", null, Ct);
        await mechanic.PostAsync($"/api/service-orders/{order.Id}/complete", null, Ct);
        var after = await mechanic.GetFromJsonAsync<DashboardResponse>("/api/dashboard", Json.Options, Ct);

        Assert.Equal(DashboardController.WeekCount, after!.Weeks.Count);
        Assert.Equal(before!.RevenueThisMonth + 291.60m, after.RevenueThisMonth);
        Assert.Equal(before.DoneThisMonth + 1, after.DoneThisMonth);
        Assert.Equal(before.Weeks[^1].Revenue + 291.60m, after.Weeks[^1].Revenue);
        Assert.Equal(before.Weeks[^1].Orders + 1, after.Weeks[^1].Orders);
        Assert.DoesNotContain(after.Waiting, o => o.Id == order.Id);
        Assert.All(after.Waiting, o => Assert.True(o.Status is ServiceOrderStatus.Open or ServiceOrderStatus.InProgress));
    }

    [Fact]
    public async Task Dashboard_needs_a_signed_in_user()
    {
        using var anonymous = factory.CreateClient();
        var response = await anonymous.GetAsync("/api/dashboard", Ct);
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
