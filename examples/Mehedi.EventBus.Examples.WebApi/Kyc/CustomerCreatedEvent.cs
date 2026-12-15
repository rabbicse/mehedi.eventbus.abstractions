namespace Mehedi.EventBus.Examples.WebApi.Kyc;

/// <summary>
/// The producer's contract. It is published under its wire name, not its .NET type, so the consumer
/// can keep its own copy (see <c>Ordering.CustomerCreatedEvent</c>).
/// </summary>
[EventName("kyc.customer-created.v1")]
public sealed record CustomerCreatedEvent(Guid CustomerId, string FirstName, string LastName, string Email) : IntegrationEvent;
