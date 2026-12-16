using System.Net;
using System.Net.Http.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Oficina.Api.Contracts;
using Oficina.Domain.Users;

namespace Oficina.Api.Tests;

[Collection(ApiCollection.Name)]
public class LiveApiTests(OficinaApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<(HubConnection Connection, Channel<string[]> Heard)> Listen(string role)
    {
        using var client = await factory.ClientAs(role);
        var token = client.DefaultRequestHeaders.Authorization!.Parameter;
        var heard = Channel.CreateUnbounded<string[]>();
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, $"api/live?access_token={token}"), options =>
            {
                options.Transports = HttpTransportType.WebSockets;
                options.SkipNegotiation = true;
                options.WebSocketFactory = async (context, ct) =>
                    await factory.Server.CreateWebSocketClient().ConnectAsync(context.Uri, ct);
            })
            .Build();
        connection.On<string[]>("changed", areas => heard.Writer.TryWrite(areas));
        await connection.StartAsync(Ct);
        return (connection, heard);
    }

    private static async Task Hears(Channel<string[]> heard, string area)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        while (!(await heard.Reader.ReadAsync(timeout.Token)).Contains(area)) { }
    }

    [Fact]
    public async Task Strangers_cannot_listen()
    {
        using var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsync("/api/live/negotiate?negotiateVersion=1", null, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task The_mechanic_hears_when_the_desk_registers_a_customer()
    {
        var (connection, heard) = await Listen(Roles.Mecanico);
        await using var _ = connection;
        using var desk = await factory.ClientAs(Roles.Atendente);

        await desk.CreateCustomer("Cliente Ao Vivo");

        await Hears(heard, "customers");
    }

    [Fact]
    public async Task A_booking_is_announced_once_its_transaction_commits()
    {
        var (connection, heard) = await Listen(Roles.Atendente);
        await using var _ = connection;
        using var desk = await factory.ClientAs(Roles.Atendente);
        var vehicle = await desk.CreateVehicle((await desk.CreateCustomer()).Id);
        var day = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(56);
        while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            day = day.AddDays(1);

        var booking = await desk.PostAsJsonAsync("/api/appointments",
            new CreateAppointmentRequest(vehicle.Id, day, new TimeOnly(16, 0), "Revisão"), Ct);

        Assert.Equal(HttpStatusCode.Created, booking.StatusCode);
        await Hears(heard, "appointments");
    }
}
