namespace Mehedi.EventBus;

/// <summary>Sends serialized messages to the broker. A transport package such as Mehedi.EventBus.Kafka implements it.</summary>
public interface IEventProducer
{
    /// <summary>Sends <paramref name="message"/> and completes once the broker has accepted it.</summary>
    /// <exception cref="EventBusException">The broker did not accept the message.</exception>
    Task PublishAsync(OutgoingMessage message, CancellationToken cancellationToken = default);
}
