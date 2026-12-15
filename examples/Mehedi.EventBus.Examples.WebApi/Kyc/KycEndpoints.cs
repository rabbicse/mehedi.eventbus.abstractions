namespace Mehedi.EventBus.Examples.WebApi.Kyc;

/// <summary>The producing side: registers a customer and publishes <see cref="CustomerCreatedEvent"/>.</summary>
internal static class KycEndpoints
{
    public sealed record RegisterCustomer(string FirstName, string LastName, string Email);

    public static IEndpointRouteBuilder MapKyc(this IEndpointRouteBuilder app)
    {
        app.MapPost("/kyc/customers", async (RegisterCustomer request, IEventPublisher publisher, CancellationToken cancellationToken) =>
        {
            // In a real service, save the customer and the event in one transaction with IIntegrationEventOutbox.
            var customerId = Guid.CreateVersion7();
            await publisher.PublishAsync("kyc.customers", customerId.ToString("D"),
                new CustomerCreatedEvent(customerId, request.FirstName, request.LastName, request.Email),
                cancellationToken);
            return Results.Accepted($"/ordering/customers/{customerId}", new { customerId });
        });

        return app;
    }
}
