namespace Mehedi.EventBus.Examples.InMemory;

/// <summary>
/// What travels over the "broker": the wire name and the JSON payload. A Kafka transport would put
/// the name in a header, <see cref="IntegrationEvent.GetPartitionKey"/> in the message key, and the payload in the value.
/// </summary>
internal sealed record Envelope(string EventName, Guid PartitionKey, string Payload);
