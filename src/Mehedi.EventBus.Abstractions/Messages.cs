namespace Mehedi.EventBus;

/// <summary>A serialized event on its way to the broker.</summary>
/// <param name="Topic">Where it goes.</param>
/// <param name="Key">
/// The partition key. Messages with the same key keep their order, so use the id of the entity the event is about.
/// </param>
/// <param name="EventName">The event's wire name.</param>
/// <param name="EventId">The event's id.</param>
/// <param name="OccurredOnUtc">When the event happened.</param>
/// <param name="Payload">The serialized event.</param>
public sealed record OutgoingMessage(
    string Topic,
    string Key,
    string EventName,
    Guid EventId,
    DateTime OccurredOnUtc,
    ReadOnlyMemory<byte> Payload)
{
    /// <summary>Extra headers, such as the W3C trace context. The transport adds the standard event headers.</summary>
    public IReadOnlyDictionary<string, string> Headers { get; init; } = EmptyHeaders.Instance;
}

/// <summary>A message as the broker delivered it, before it is deserialized.</summary>
/// <param name="Topic">Where it came from.</param>
/// <param name="Key">Its partition key, or an empty string.</param>
/// <param name="Payload">The serialized event.</param>
/// <param name="Headers">Its headers (when a header repeats, the last value wins).</param>
public sealed record IncomingMessage(
    string Topic,
    string Key,
    ReadOnlyMemory<byte> Payload,
    IReadOnlyDictionary<string, string> Headers)
{
    /// <summary>Where the broker keeps the message, for logs and dead letters, such as <c>orders[2]@1045</c>.</summary>
    public string? Position { get; init; }

    /// <summary>The <c>event-name</c> header, if present.</summary>
    public string? EventName => Headers.TryGetValue(EventHeaders.EventName, out var name) ? name : null;
}

internal static class EmptyHeaders
{
    public static readonly IReadOnlyDictionary<string, string> Instance = new Dictionary<string, string>();
}
