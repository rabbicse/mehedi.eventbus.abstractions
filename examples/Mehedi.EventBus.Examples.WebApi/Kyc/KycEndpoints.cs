namespace Mehedi.EventBus.Examples.WebApi.Kyc;

/// <summary>The producing side: registers a customer and publishes <see cref="CustomerCreatedEvent"/>.</summary>
internal static class KycEndpoints
{
    public sealed record RegisterCustomer(string FirstName, string LastName, string Email);

    public static IEndpointRouteBuilder MapKyc(this IEndpointRouteBuilder app)
    {
        app.MapPost("/kyc/customers", async (RegisterCustomer request, IEventProducer producer, CancellationToken cancellationToken) =>
        {
            // In a real service, save the customer and the event in one transaction with IIntegrationEventOutbox.
            var customerId = Guid.CreateVersion7();
            var published = await producer.PublishAsync(
                new CustomerCreatedEvent(customerId, request.FirstName, request.LastName, request.Email),
                cancellationToken);

            return published
                ? Results.Accepted($"/ordering/customers/{customerId}", new { customerId })
                : Results.Problem("The event could not be published.");
        });

        return app;
    }
}
