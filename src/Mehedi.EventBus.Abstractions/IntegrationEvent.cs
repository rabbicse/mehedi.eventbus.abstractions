using System.Text.Json.Serialization;

namespace Mehedi.EventBus;

/// <summary>
/// Represents an integration event: a fact that one service publishes for other services to react to.
/// Derive a record from it for every event contract.
/// Based on https://github.com/dotnet/eShop/blob/main/src/EventBus/Events/IntegrationEvent.cs
/// </summary>
public record IntegrationEvent
{
    /// <summary>
    /// Initializes a new event with a time-ordered <see cref="Id"/> and the current UTC <see cref="CreationDate"/>.
    /// </summary>
    public IntegrationEvent()
    {
        var now = DateTimeOffset.UtcNow;
        Id = Guid.CreateVersion7(now);
        CreationDate = now.UtcDateTime;
    }

    /// <summary>
    /// Gets the unique identifier of the integration event.
    /// </summary>
    /// <remarks>
    /// A UUID version 7: it sorts by creation time, which keeps database indexes of outbox and inbox tables
    /// compact. Consumers use it to detect duplicate deliveries.
    /// </remarks>
    [JsonInclude]
    public Guid Id { get; init; }

    /// <summary>
    /// Gets the creation date of the integration event, in UTC.
    /// </summary>
    [JsonInclude]
    public DateTime CreationDate { get; init; }

    /// <summary>
    /// Gets the stable name of this event on the wire, for example <c>"kyc.customer-created.v1"</c>.
    /// </summary>
    /// <remarks>
    /// Producers and consumers agree on this name, not on a .NET type, so a consumer can map it to its own
    /// contract class in a different assembly. The name comes from <see cref="IntegrationEventNameAttribute"/>
    /// when present, otherwise from the class name. It is not part of the JSON payload.
    /// </remarks>
    [JsonIgnore]
    public string EventName => IntegrationEventName.Of(GetType());

    /// <summary>
    /// Returns the key that decides the event's partition. Events with the same key are delivered in order.
    /// Defaults to <see cref="Id"/> (no ordering); override it to return the aggregate id and keep an
    /// aggregate's events in order.
    /// </summary>
    /// <remarks>A method rather than a property, so overriding it can never add it to the JSON payload.</remarks>
    public virtual Guid GetPartitionKey() => Id;
}
