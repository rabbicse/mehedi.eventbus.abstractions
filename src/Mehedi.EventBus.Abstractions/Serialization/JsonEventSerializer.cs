using System.Text.Json;

namespace Mehedi.EventBus;

/// <summary>
/// UTF-8 JSON with the web defaults (camelCase properties, case-insensitive reading), so services written in other
/// languages can read the events too.
/// </summary>
public sealed class JsonEventSerializer : IEventSerializer
{
    /// <summary>The options used when none are given.</summary>
    public static JsonSerializerOptions DefaultOptions { get; } = new(JsonSerializerDefaults.Web);

    private readonly JsonSerializerOptions _options;

    public JsonEventSerializer() : this(DefaultOptions)
    {
    }

    public JsonEventSerializer(JsonSerializerOptions options) => _options = options ?? throw new ArgumentNullException(nameof(options));

    public byte[] Serialize(IntegrationEvent @event, Type eventType) =>
        JsonSerializer.SerializeToUtf8Bytes(@event, eventType, _options);

    public IntegrationEvent Deserialize(ReadOnlyMemory<byte> payload, Type eventType) =>
        JsonSerializer.Deserialize(payload.Span, eventType, _options) as IntegrationEvent
        ?? throw new JsonException($"The payload is not a {eventType}.");
}
