using System.Text.Json;
using Microsoft.Extensions.Options;
using Oficina.Infrastructure.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Oficina.Infrastructure.Live;

public sealed class LiveChangesBus(IOptions<RabbitMqOptions> options) : IAsyncDisposable
{
    public const string Exchange = "oficina.live";

    private readonly RabbitMqOptions _options = options.Value;
    private readonly SemaphoreSlim _connecting = new(1, 1);
    private readonly SemaphoreSlim _publishing = new(1, 1);
    private IConnection? _connection;
    private IChannel? _publisher;

    public async Task PublishAsync(string[] areas, CancellationToken ct)
    {
        await _publishing.WaitAsync(ct);
        try
        {
            if (_publisher is not { IsOpen: true })
                _publisher = await OpenChannelAsync(ct);

            await _publisher.BasicPublishAsync(Exchange, string.Empty, JsonSerializer.SerializeToUtf8Bytes(areas), ct);
        }
        finally
        {
            _publishing.Release();
        }
    }

    public async Task SubscribeAsync(Func<string[], Task> onChange, CancellationToken ct)
    {
        var channel = await OpenChannelAsync(ct);
        var queue = await channel.QueueDeclareAsync(string.Empty, durable: false, exclusive: true, autoDelete: true, cancellationToken: ct);
        await channel.QueueBindAsync(queue.QueueName, Exchange, string.Empty, cancellationToken: ct);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            if (Read(delivery.Body) is { Length: > 0 } areas)
                await onChange(areas);
        };
        await channel.BasicConsumeAsync(queue.QueueName, autoAck: true, consumer, ct);
    }

    private static string[]? Read(ReadOnlyMemory<byte> body)
    {
        try
        {
            return JsonSerializer.Deserialize<string[]>(body.Span)?.Where(LiveAreas.All.Contains).Distinct().ToArray();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task<IChannel> OpenChannelAsync(CancellationToken ct)
    {
        var connection = await ConnectionAsync(ct);
        var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Fanout, durable: false, autoDelete: false, cancellationToken: ct);
        return channel;
    }

    private async Task<IConnection> ConnectionAsync(CancellationToken ct)
    {
        await _connecting.WaitAsync(ct);
        try
        {
            return _connection ??= await _options.CreateConnectionFactory("oficina-api-live").CreateConnectionAsync(ct);
        }
        finally
        {
            _connecting.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_publisher is not null)
            await _publisher.DisposeAsync();
        if (_connection is not null)
            await _connection.DisposeAsync();
        _connecting.Dispose();
        _publishing.Dispose();
    }
}
