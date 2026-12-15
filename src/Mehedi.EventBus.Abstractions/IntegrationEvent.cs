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
    /// <summary>Identifies this occurrence. Consumers use it to ignore a redelivered message.</summary>
    [JsonInclude]
    public Guid EventId { get; init; } = Guid.NewGuid();

    /// <summary>When the fact happened, in UTC.</summary>
    [JsonInclude]
    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
}
