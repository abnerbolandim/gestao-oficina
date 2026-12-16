using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Oficina.Infrastructure.Live;

public sealed partial class LiveChangesPublisher(
    LiveChangeQueue queue,
    LiveChangesBus bus,
    ILogger<LiveChangesPublisher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var areas in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await bus.PublishAsync(areas, stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                LogPublishFailed(e, string.Join(',', areas));
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not announce live changes to {Areas}")]
    private partial void LogPublishFailed(Exception exception, string areas);
}
