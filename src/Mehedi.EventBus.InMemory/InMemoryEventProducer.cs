using System.Threading.Channels;

namespace Mehedi.EventBus.InMemory;

/// <summary>Queues outgoing messages for <see cref="InMemoryMessagePump"/>.</summary>
internal sealed class InMemoryEventProducer(Channel<OutgoingMessage> channel) : IEventProducer
{
    public Task PublishAsync(OutgoingMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        return channel.Writer.WriteAsync(message, cancellationToken).AsTask();
    }
}
