using Microsoft.AspNetCore.SignalR;
using Oficina.Infrastructure.Live;

namespace Oficina.Api.Live;

public sealed partial class LiveListener(
    LiveChangesBus bus,
    IHubContext<LiveHub> hub,
    ILogger<LiveListener> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await bus.SubscribeAsync(areas => hub.Clients.All.SendAsync(LiveHub.Changed, areas, stoppingToken), stoppingToken);
                return;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                LogSubscribeFailed(e);
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not listen for live changes, retrying")]
    private partial void LogSubscribeFailed(Exception exception);
}
