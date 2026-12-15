using System.Diagnostics;
using Mehedi.EventBus.Diagnostics;

namespace Mehedi.EventBus;

/// <summary>Turns a typed event into an <see cref="OutgoingMessage"/>. Shared by direct publishing and the outbox.</summary>
public sealed class EventMessageFactory(EventTypeRegistry registry, IEventSerializer serializer)
{
    /// <summary>Creates the message for <paramref name="event"/>, carrying <paramref name="activity"/>'s W3C trace context.</summary>
    public OutgoingMessage Create(string topic, string key, IntegrationEvent @event, Activity? activity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(topic);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(@event);

        var type = @event.GetType();
        return new OutgoingMessage(
            topic, key, registry.GetName(type), @event.EventId, @event.OccurredOnUtc, serializer.Serialize(@event, type))
        {
            Headers = TraceContext.ToHeaders(activity),
        };
    }
}
