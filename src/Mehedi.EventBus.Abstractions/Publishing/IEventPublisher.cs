namespace Mehedi.EventBus;

/// <summary>
/// Publishes typed events straight to the broker. Use it when losing an event in a crash is acceptable. To publish
/// exactly when a database change commits, stage the event in a transactional outbox (Mehedi.EventBus.Outbox) instead.
/// </summary>
public interface IEventPublisher
{
    /// <summary>Serializes <paramref name="event"/> and sends it to <paramref name="topic"/> with partition key <paramref name="key"/>.</summary>
    Task PublishAsync<TEvent>(string topic, string key, TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IntegrationEvent;
}
