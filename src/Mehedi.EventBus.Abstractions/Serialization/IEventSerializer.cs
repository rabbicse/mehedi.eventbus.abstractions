namespace Mehedi.EventBus;

/// <summary>Converts events to and from message payloads.</summary>
public interface IEventSerializer
{
    byte[] Serialize(IntegrationEvent @event, Type eventType);

    IntegrationEvent Deserialize(ReadOnlyMemory<byte> payload, Type eventType);
}
