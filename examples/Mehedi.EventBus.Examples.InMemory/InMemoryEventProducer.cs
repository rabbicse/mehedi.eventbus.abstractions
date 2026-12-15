using System.Threading.Channels;

namespace Mehedi.EventBus.Examples.InMemory;

/// <summary>Publishes integration events to an in-process channel.</summary>
internal sealed class InMemoryEventProducer(Channel<OutgoingMessage> channel) : IEventProducer
{
    public async Task PublishAsync(OutgoingMessage message, CancellationToken cancellationToken = default) =>
        await channel.Writer.WriteAsync(message, cancellationToken).ConfigureAwait(false);
}
