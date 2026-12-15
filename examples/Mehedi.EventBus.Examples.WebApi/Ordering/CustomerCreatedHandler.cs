using Mehedi.EventBus.Examples.WebApi.Kyc;

namespace Mehedi.EventBus.Examples.WebApi.Ordering;

/// <summary>Keeps the ordering service's customer list in step with the KYC service.</summary>
public sealed class CustomerCreatedHandler(KnownCustomers customers) : IIntegrationEventHandler<CustomerCreatedEvent>
{
    public Task HandleAsync(CustomerCreatedEvent @event, ConsumeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(@event);

        // Delivery is at least once: the upsert makes the handler idempotent.
        customers.Upsert(new KnownCustomers.KnownCustomer(
            @event.CustomerId, $"{@event.FirstName} {@event.LastName}", @event.OccurredOnUtc));
        return Task.CompletedTask;
    }
}
