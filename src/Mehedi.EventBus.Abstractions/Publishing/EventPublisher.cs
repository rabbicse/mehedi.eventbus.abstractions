using System.Diagnostics;

namespace Mehedi.EventBus;

/// <summary>The default <see cref="IEventPublisher"/>: names and serializes the event, adds the trace context, sends it.</summary>
public sealed class EventPublisher(IEventProducer producer, EventMessageFactory messageFactory) : IEventPublisher
{
    public Task PublishAsync<TEvent>(string topic, string key, TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IntegrationEvent =>
        producer.PublishAsync(messageFactory.Create(topic, key, @event, Activity.Current), cancellationToken);
}
