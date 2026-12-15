namespace Mehedi.EventBus;

/// <summary>
/// The 2.x outbox port: collects integration events to be stored with the business data, in the same
/// transaction, and published afterwards.
/// </summary>
/// <remarks>
/// Obsolete in 3.x. Publishing in 3.x needs a topic and a key, which <see cref="Add"/> can't carry, so nothing
/// can relay what it stores. Use <c>IOutbox.Add(topic, key, @event)</c> from <c>Mehedi.EventBus.Outbox</c> instead.
/// This interface will be removed in 4.0.
/// </remarks>
[Obsolete("Use IOutbox.Add(topic, key, @event) from Mehedi.EventBus.Outbox. IIntegrationEventOutbox can't carry the topic and key that 3.x publishing needs, and will be removed in 4.0.")]
public interface IIntegrationEventOutbox
{
    /// <summary>Adds an event to the outbox. It is written by the next save of the current unit of work.</summary>
    void Add(IntegrationEvent integrationEvent);
}
