using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IIntegrationStore, IntegrationStore>();

var app = builder.Build();
app.UseHttpsRedirection();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "Dynamics 365 Integration Hub",
    timestamp = DateTimeOffset.UtcNow
}));

app.MapPost("/api/v1/events", async (
    IntegrationEvent integrationEvent,
    IIntegrationStore store,
    HttpContext context) =>
{
    if (string.IsNullOrWhiteSpace(integrationEvent.MessageId) ||
        string.IsNullOrWhiteSpace(integrationEvent.CorrelationId) ||
        string.IsNullOrWhiteSpace(integrationEvent.PayloadVersion))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["message"] = ["messageId, correlationId, and payloadVersion are required"]
        });
    }

    if (!store.TryAccept(integrationEvent.MessageId))
    {
        return Results.Ok(new
        {
            duplicate = true,
            integrationEvent.MessageId,
            integrationEvent.CorrelationId,
            status = "already_processed"
        });
    }

    var envelope = await store.ProcessAsync(integrationEvent, context.RequestAborted);
    return Results.Accepted($"/api/v1/messages/{envelope.MessageId}", new
    {
        duplicate = false,
        envelope.MessageId,
        envelope.CorrelationId,
        status = "accepted"
    });
});

app.MapGet("/api/v1/messages/{messageId}", (
    string messageId,
    IIntegrationStore store) =>
{
    return store.TryGet(messageId, out var eventRecord)
        ? Results.Ok(eventRecord)
        : Results.NotFound();
});

app.Run();

public sealed record IntegrationEvent(
    [property: Required] string MessageId,
    [property: Required] string CorrelationId,
    [property: Required] string SourceSystem,
    [property: Required] string EntityType,
    [property: Required] string EventType,
    [property: Required] string PayloadVersion,
    DateTimeOffset OccurredAt,
    JsonElement Data);

public sealed record ProcessedEvent(
    string MessageId,
    string CorrelationId,
    string Status,
    DateTimeOffset AcceptedAt);

public interface IIntegrationStore
{
    bool TryAccept(string messageId);
    Task<ProcessedEvent> ProcessAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken);
    bool TryGet(string messageId, out ProcessedEvent? eventRecord);
}

public sealed class IntegrationStore : IIntegrationStore
{
    private readonly ConcurrentDictionary<string, byte> _accepted = new();
    private readonly ConcurrentDictionary<string, ProcessedEvent> _processed = new();

    public bool TryAccept(string messageId) => _accepted.TryAdd(messageId, 0);

    public Task<ProcessedEvent> ProcessAsync(
        IntegrationEvent integrationEvent,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var record = new ProcessedEvent(
            integrationEvent.MessageId,
            integrationEvent.CorrelationId,
            "accepted",
            DateTimeOffset.UtcNow);

        _processed[integrationEvent.MessageId] = record;
        return Task.FromResult(record);
    }

    public bool TryGet(string messageId, out ProcessedEvent? eventRecord)
    {
        if (_processed.TryGetValue(messageId, out var record))
        {
            eventRecord = record;
            return true;
        }

        eventRecord = null;
        return false;
    }
}
