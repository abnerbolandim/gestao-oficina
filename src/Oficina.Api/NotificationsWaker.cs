namespace Oficina.Api;

public sealed class NotificationsWaker(
    IHttpClientFactory httpClients,
    IConfiguration configuration,
    TimeProvider time,
    ILogger<NotificationsWaker> logger) : BackgroundService
{
    public const string WakeUrlKey = "Notifications:WakeUrl";
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (configuration[WakeUrlKey] is not { Length: > 0 } url)
            return;

        var client = httpClients.CreateClient(nameof(NotificationsWaker));
        using var timer = new PeriodicTimer(Interval, time);
        do
        {
            try
            {
                using var response = await client.GetAsync(url, stoppingToken);
                logger.LogInformation("Notifications service answered {StatusCode}", (int)response.StatusCode);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Could not reach the notifications service: {Message}", exception.Message);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
