namespace Mehedi.EventBus.Examples.WebApi.Ordering;

/// <summary>
/// The consumer's own copy of the contract: same wire name, only the fields it needs.
/// Unknown JSON properties (here <c>Email</c>) are ignored.
/// </summary>
[IntegrationEventName("kyc.customer-created.v1")]
public sealed record CustomerCreatedEvent(Guid CustomerId, string FirstName, string LastName) : IntegrationEvent;
