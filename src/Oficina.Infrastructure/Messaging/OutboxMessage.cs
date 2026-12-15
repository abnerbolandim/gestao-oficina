using System.Diagnostics;
using System.Text.Json;

namespace Oficina.Infrastructure.Messaging;

public class OutboxMessage
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private OutboxMessage() { }

    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public string Type { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public DateTime OccurredAt { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }
    public string? TraceParent { get; private set; }

    public static OutboxMessage Create<T>(string type, T payload, DateTime occurredAt) => new()
    {
        Type = type,
        Payload = JsonSerializer.Serialize(payload, JsonOptions),
        OccurredAt = occurredAt,
        TraceParent = Activity.Current is { IdFormat: ActivityIdFormat.W3C } current ? current.Id : null
    };

    public void MarkPublished(DateTime publishedAt)
    {
        PublishedAt = publishedAt;
        Attempts++;
        LastError = null;
    }

    public void MarkFailed(string error)
    {
        Attempts++;
        LastError = error.Length > 500 ? error[..500] : error;
    }
}
