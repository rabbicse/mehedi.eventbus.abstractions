namespace Mehedi.EventBus.Examples.WebApi.Kyc;

/// <summary>
/// The producer's contract. It is published under its wire name, not its .NET type, so the consumer
/// can keep its own copy (see <c>Ordering.CustomerCreatedEvent</c>).
/// </summary>
[IntegrationEventName("kyc.customer-created.v1")]
public sealed record CustomerCreatedEvent(Guid CustomerId, string FirstName, string LastName, string Email) : IntegrationEvent
{
    /// <summary>All events of one customer go to the same partition, so they arrive in order.</summary>
    public override Guid GetPartitionKey() => CustomerId;
}
