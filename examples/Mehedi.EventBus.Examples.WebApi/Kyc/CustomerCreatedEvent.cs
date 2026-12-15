namespace Mehedi.EventBus.Examples.WebApi.Kyc;

/// <summary>
/// The KYC service's contract. It travels under its wire name, not its .NET type: a consumer in another
/// service declares its own record with the same <see cref="EventNameAttribute"/> and only the fields it needs.
/// (This example runs every "service" in one process, which has one registry, so they share this record.)
/// </summary>
[EventName("kyc.customer-created.v1")]
public sealed record CustomerCreatedEvent(Guid CustomerId, string FirstName, string LastName, string Email) : IntegrationEvent;
