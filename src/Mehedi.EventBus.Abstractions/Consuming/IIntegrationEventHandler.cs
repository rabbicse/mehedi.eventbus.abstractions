namespace Mehedi.EventBus;

/// <summary>Handles one type of integration event. Several handlers may handle the same event; each is resolved from a fresh scope per message.</summary>
/// <remarks>
/// Delivery is at least once, so a handler can see the same event twice. Make it idempotent, or add the inbox filter
/// from Mehedi.EventBus.Outbox, which records each handled event id in the same transaction as the handler's changes.
/// </remarks>
public interface IIntegrationEventHandler<in TEvent> where TEvent : IntegrationEvent
{
    Task HandleAsync(TEvent @event, ConsumeContext context, CancellationToken cancellationToken);
}
