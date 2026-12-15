using System.Text.Json;
using System.Threading.Channels;

namespace Mehedi.EventBus.Examples.InMemory;

/// <summary>Publishes integration events to an in-process channel.</summary>
internal sealed class InMemoryEventProducer(Channel<Envelope> channel) : IEventProducer
{
    public async Task<bool> PublishAsync(IntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        // Serialize the runtime type, so the payload carries the derived event's properties.
        var payload = JsonSerializer.Serialize(@event, @event.GetType());
        await channel.Writer.WriteAsync(new Envelope(@event.EventName, @event.GetPartitionKey(), payload), cancellationToken)
            .ConfigureAwait(false);
        return true;
    }
}
