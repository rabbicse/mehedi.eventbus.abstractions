using System.Text.Json.Serialization;

namespace Mehedi.EventBus;

/// <summary>
/// The base of every integration event: a fact one service tells the others about, after it happened.
/// </summary>
/// <remarks>
/// Give each event type a stable wire name with <see cref="EventNameAttribute"/>, for example
/// <c>[EventName("orders.order-placed.v1")]</c>. The name travels in the <c>event-name</c> header, so a consumer can
/// read events from a service it shares no code with, and renaming a class breaks no one.
/// </remarks>
public abstract record IntegrationEvent
{
    /// <summary>
    /// Initializes a new event with a time-ordered <see cref="EventId"/> and the current UTC <see cref="OccurredOnUtc"/>,
    /// both taken from the same instant.
    /// </summary>
    protected IntegrationEvent()
    {
        var now = DateTimeOffset.UtcNow;
#if NET9_0_OR_GREATER
        EventId = Guid.CreateVersion7(now);
#else
        EventId = UuidV7.Create(now);
#endif
        OccurredOnUtc = now.UtcDateTime;
    }

    /// <summary>Identifies this occurrence. Consumers use it to ignore a redelivered message.</summary>
    /// <remarks>
    /// A UUID version 7: it sorts by creation time, which keeps the indexes of outbox and inbox tables compact.
    /// </remarks>
    [JsonInclude]
    public Guid EventId { get; init; }

    /// <summary>When the fact happened, in UTC.</summary>
    [JsonInclude]
    public DateTime OccurredOnUtc { get; init; }
}
