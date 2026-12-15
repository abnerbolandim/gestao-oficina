using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Oficina.Api.Tests;

[Collection(ApiCollection.Name)]
public class WakeUpTests(OficinaApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_panel_can_wake_the_api_without_logging_in()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health/live", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task The_api_wakes_the_notifications_service_when_it_starts()
    {
        var handler = new RecordingHandler();
        var waker = Waker(handler, "https://notifications.test/actuator/health");

        await waker.StartAsync(Ct);
        var called = await handler.FirstCall.Task.WaitAsync(TimeSpan.FromSeconds(10), Ct);
        await waker.StopAsync(Ct);

        Assert.Equal("https://notifications.test/actuator/health", called.ToString());
    }

    [Fact]
    public async Task Nothing_is_called_when_no_address_is_set()
    {
        var handler = new RecordingHandler();
        var waker = Waker(handler, null);

        await waker.StartAsync(Ct);
        await waker.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(10), Ct);
        await waker.StopAsync(Ct);

        Assert.False(handler.FirstCall.Task.IsCompleted);
    }

    private static NotificationsWaker Waker(RecordingHandler handler, string? url)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [NotificationsWaker.WakeUrlKey] = url })
            .Build();
        return new NotificationsWaker(new SingleClientFactory(handler), configuration, TimeProvider.System, NullLogger<NotificationsWaker>.Instance);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public TaskCompletionSource<Uri> FirstCall { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            FirstCall.TrySetResult(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private sealed class SingleClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }
}
