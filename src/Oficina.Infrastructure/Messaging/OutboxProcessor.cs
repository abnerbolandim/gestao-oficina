using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Oficina.Infrastructure.Persistence;

namespace Oficina.Infrastructure.Messaging;

public partial class OutboxProcessor(
    IServiceScopeFactory scopes,
    IEventPublisher publisher,
    TimeProvider clock,
    ILogger<OutboxProcessor> logger) : BackgroundService
{
    public const string ActivitySourceName = "Oficina.Outbox";
    private static readonly ActivitySource Source = new(ActivitySourceName);
    private const int BatchSize = 20;
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, clock);
        do
        {
            try
            {
                while (await ProcessBatchAsync(stoppingToken) == BatchSize) { }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                LogBatchFailed(e);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task<int> ProcessBatchAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OficinaDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var messages = await db.OutboxMessages
            .FromSql($"SELECT * FROM outbox_messages WHERE published_at IS NULL ORDER BY occurred_at LIMIT {BatchSize} FOR UPDATE SKIP LOCKED")
            .ToListAsync(ct);

        var published = 0;
        foreach (var message in messages)
        {
            ActivityContext.TryParse(message.TraceParent, null, out var origin);
            using var activity = Source.StartActivity($"publish {message.Type}", ActivityKind.Producer, origin);
            activity?.SetTag("messaging.system", "rabbitmq");
            activity?.SetTag("messaging.message.id", message.Id.ToString());
            try
            {
                await publisher.PublishAsync(message, ct);
                message.MarkPublished(clock.GetUtcNow().UtcDateTime);
                published++;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                activity?.SetStatus(ActivityStatusCode.Error, e.Message);
                message.MarkFailed(e.Message);
                LogPublishFailed(e, message.Id, message.Type);
                break;
            }
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return published;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox batch failed")]
    private partial void LogBatchFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not publish outbox message {MessageId} ({Type})")]
    private partial void LogPublishFailed(Exception exception, Guid messageId, string type);
}
