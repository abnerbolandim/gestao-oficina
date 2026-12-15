using System.Net;
using System.Net.Http.Json;
using Oficina.Api.Contracts;
using Oficina.Domain.Appointments;
using Oficina.Domain.ServiceOrders;
using Oficina.Domain.Users;

namespace Oficina.Api.Tests;

[Collection(ApiCollection.Name)]
public class AppointmentApiTests(OficinaApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Books_a_car_and_shows_it_on_the_agenda_with_the_owner()
    {
        using var desk = await factory.ClientAs(Roles.Atendente);
        var owner = await desk.CreateCustomer("Helena Prado");
        var vehicle = await desk.CreateVehicle(owner.Id);
        var day = Weekday(21);

        var booked = await Book(desk, vehicle.Id, day, new TimeOnly(10, 0), "Revisão dos 40 mil km");

        Assert.Equal(AppointmentStatus.Scheduled, booked.Status);
        Assert.Equal(ShopHours.ToUtc(day, new TimeOnly(10, 0)), booked.StartsAt);

        var agenda = await desk.GetFromJsonAsync<List<AppointmentResponse>>($"/api/appointments?from={day:yyyy-MM-dd}&days=1", Json.Options, Ct);
        var item = Assert.Single(agenda!, a => a.Id == booked.Id);
        Assert.Equal(vehicle.Plate, item.Plate);
        Assert.Equal("Helena Prado", item.CustomerName);
        Assert.Equal("19998765432", item.CustomerPhone);
        Assert.Equal("Revisão dos 40 mil km", item.Reason);
    }

    [Fact]
    public async Task A_time_slot_takes_two_cars_at_most()
    {
        using var desk = await factory.ClientAs(Roles.Atendente);
        var day = Weekday(28);
        var time = new TimeOnly(14, 30);
        await Book(desk, await NewCar(desk), day, time, "Troca de óleo");
        await Book(desk, await NewCar(desk), day, time, "Alinhamento");

        var third = await desk.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest(await NewCar(desk), day, time, "Freio"), Ct);

        Assert.Equal(HttpStatusCode.Conflict, third.StatusCode);
        Assert.Equal("Esse horário já está lotado. Escolha outro.", (await third.Problem()).Title);

        var slots = await desk.GetFromJsonAsync<List<SlotResponse>>($"/api/appointments/slots?date={day:yyyy-MM-dd}", Json.Options, Ct);
        var full = Assert.Single(slots!, s => s.Time == time);
        Assert.Equal(2, full.Booked);
        Assert.False(full.Available);
        Assert.True(Assert.Single(slots!, s => s.Time == new TimeOnly(15, 0)).Available);
    }

    [Fact]
    public async Task Cancelling_frees_the_slot_again()
    {
        using var desk = await factory.ClientAs(Roles.Atendente);
        var day = Weekday(35);
        var time = new TimeOnly(9, 0);
        var first = await Book(desk, await NewCar(desk), day, time, "Troca de óleo");
        await Book(desk, await NewCar(desk), day, time, "Revisão");

        var cancelled = await desk.PostAsync($"/api/appointments/{first.Id}/cancel", null, Ct);
        Assert.Equal(AppointmentStatus.Cancelled, (await cancelled.Read<AppointmentResponse>()).Status);

        await Book(desk, await NewCar(desk), day, time, "Ar-condicionado");
    }

    [Fact]
    public async Task When_the_car_arrives_the_appointment_becomes_a_service_order()
    {
        using var desk = await factory.ClientAs(Roles.Atendente);
        var vehicleId = await NewCar(desk);
        var booked = await Book(desk, vehicleId, Weekday(42), new TimeOnly(11, 0), "Barulho na suspensão");

        var response = await desk.PostAsync($"/api/appointments/{booked.Id}/open-order", null, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Read<ServiceOrderResponse>();
        Assert.Equal(vehicleId, order.VehicleId);
        Assert.Equal("Barulho na suspensão", order.Complaint);
        Assert.Equal(ServiceOrderStatus.Open, order.Status);
        Assert.True(order.Number > 0);

        var after = await desk.GetFromJsonAsync<AppointmentResponse>($"/api/appointments/{booked.Id}", Json.Options, Ct);
        Assert.Equal(AppointmentStatus.Arrived, after!.Status);
        Assert.Equal(order.Id, after.ServiceOrderId);

        var again = await desk.PostAsync($"/api/appointments/{booked.Id}/open-order", null, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task Sundays_are_refused()
    {
        using var desk = await factory.ClientAs(Roles.Atendente);
        var sunday = Weekday(14);
        while (sunday.DayOfWeek != DayOfWeek.Sunday)
            sunday = sunday.AddDays(1);

        var response = await desk.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest(await NewCar(desk), sunday, new TimeOnly(10, 0), "Revisão"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("A oficina não abre aos domingos.", (await response.Problem()).Title);
    }

    [Fact]
    public async Task The_mechanic_sees_the_agenda_but_cannot_book()
    {
        using var desk = await factory.ClientAs(Roles.Atendente);
        using var mechanic = await factory.ClientAs(Roles.Mecanico);
        var vehicleId = await NewCar(desk);

        var booking = await mechanic.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest(vehicleId, Weekday(49), new TimeOnly(10, 0), "Revisão"), Ct);
        var agenda = await mechanic.GetAsync("/api/appointments", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, booking.StatusCode);
        Assert.Equal(HttpStatusCode.OK, agenda.StatusCode);
    }

    private static DateOnly Weekday(int daysAhead)
    {
        var day = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(daysAhead);
        while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            day = day.AddDays(1);
        return day;
    }

    private static async Task<Guid> NewCar(HttpClient client) =>
        (await client.CreateVehicle((await client.CreateCustomer()).Id)).Id;

    private static async Task<AppointmentResponse> Book(HttpClient client, Guid vehicleId, DateOnly day, TimeOnly time, string reason)
    {
        var response = await client.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest(vehicleId, day, time, reason), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Read<AppointmentResponse>();
    }
}
