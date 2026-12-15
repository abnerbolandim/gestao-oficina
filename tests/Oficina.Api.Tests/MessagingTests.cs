using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Oficina.Api.Contracts;
using Oficina.Api.Events;
using Oficina.Domain.Users;
using RabbitMQ.Client;

namespace Oficina.Api.Tests;

[Collection(ApiCollection.Name)]
public class MessagingTests(OficinaApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Completing_an_order_publishes_an_event_with_everything_the_receipt_needs()
    {
        var connectionFactory = new ConnectionFactory { Uri = new Uri(factory.BrokerUri) };
        await using var connection = await connectionFactory.CreateConnectionAsync(Ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: Ct);
        await channel.ExchangeDeclareAsync("oficina.events", ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: Ct);
        var queue = (await channel.QueueDeclareAsync(cancellationToken: Ct)).QueueName;
        await channel.QueueBindAsync(queue, "oficina.events", ServiceOrderCompleted.Type, cancellationToken: Ct);

        var desk = await factory.ClientAs(Roles.Atendente);
        var mechanic = await factory.ClientAs(Roles.Mecanico);
        var customer = await desk.CreateCustomer("Paula Andrade");
        var vehicle = await desk.CreateVehicle(customer.Id);
        var part = await desk.CreatePart(42.90m, 5);
        var opened = await desk.PostAsJsonAsync("/api/service-orders", new OpenServiceOrderRequest(vehicle.Id, "Troca de óleo"), Ct);
        var order = await opened.Read<ServiceOrderResponse>();
        await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/services", new AddServiceRequest("Mão de obra", 80m), Ct);
        await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/parts", new AddPartRequest(part.Id, 4), Ct);
        await mechanic.PostAsync($"/api/service-orders/{order.Id}/start", null, Ct);
        await mechanic.PostAsync($"/api/service-orders/{order.Id}/complete", null, Ct);

        var (message, body) = await WaitFor(channel, queue, order.Id);

        Assert.Equal("application/json", message.BasicProperties.ContentType);
        Assert.True(message.BasicProperties.Persistent);
        Assert.False(string.IsNullOrEmpty(message.BasicProperties.MessageId));
        Assert.Equal(order.Number, body.Number);
        Assert.Equal("Paula Andrade", body.Customer.Name);
        Assert.Equal(vehicle.Plate, body.Vehicle.Plate);
        Assert.Equal(251.60m, body.Total);
        var line = Assert.Single(body.Parts);
        Assert.Equal(4, line.Quantity);
        Assert.Equal(171.60m, line.Subtotal);
    }

    [Fact]
    public async Task The_event_carries_the_trace_of_the_request_that_completed_the_order()
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name is "Microsoft.AspNetCore" or "Oficina.Outbox",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(listener);

        var connectionFactory = new ConnectionFactory { Uri = new Uri(factory.BrokerUri) };
        await using var connection = await connectionFactory.CreateConnectionAsync(Ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: Ct);
        await channel.ExchangeDeclareAsync("oficina.events", ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: Ct);
        var queue = (await channel.QueueDeclareAsync(cancellationToken: Ct)).QueueName;
        await channel.QueueBindAsync(queue, "oficina.events", ServiceOrderCompleted.Type, cancellationToken: Ct);

        var desk = await factory.ClientAs(Roles.Atendente);
        var mechanic = await factory.ClientAs(Roles.Mecanico);
        var customer = await desk.CreateCustomer("Tiago Mendes");
        var vehicle = await desk.CreateVehicle(customer.Id);
        var opened = await desk.PostAsJsonAsync("/api/service-orders", new OpenServiceOrderRequest(vehicle.Id, "Barulho na suspensão"), Ct);
        var order = await opened.Read<ServiceOrderResponse>();
        await mechanic.PostAsJsonAsync($"/api/service-orders/{order.Id}/services", new AddServiceRequest("Troca de bucha", 120m), Ct);
        await mechanic.PostAsync($"/api/service-orders/{order.Id}/start", null, Ct);

        var traceId = ActivityTraceId.CreateRandom();
        using var complete = new HttpRequestMessage(HttpMethod.Post, $"/api/service-orders/{order.Id}/complete");
        complete.Headers.Add("traceparent", $"00-{traceId}-{ActivitySpanId.CreateRandom()}-01");
        (await mechanic.SendAsync(complete, Ct)).EnsureSuccessStatusCode();

        var (message, _) = await WaitFor(channel, queue, order.Id);

        var header = message.BasicProperties.Headers?["traceparent"];
        var traceParent = Assert.IsType<byte[]>(header);
        Assert.StartsWith($"00-{traceId}-", Encoding.UTF8.GetString(traceParent));
    }

    private static async Task<(BasicGetResult Message, ServiceOrderCompleted Body)> WaitFor(IChannel channel, string queue, Guid orderId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            var message = await channel.BasicGetAsync(queue, autoAck: true, Ct);
            if (message is null)
            {
                await Task.Delay(200, Ct);
                continue;
            }

            var body = JsonSerializer.Deserialize<ServiceOrderCompleted>(Encoding.UTF8.GetString(message.Body.Span), Json.Options)!;
            if (body.OrderId == orderId)
                return (message, body);
        }

        throw new TimeoutException("The completed event never arrived.");
    }
}
