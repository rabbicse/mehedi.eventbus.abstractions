namespace Mehedi.EventBus.Examples.WebApi.Kyc;

/// <summary>The producing side: registers a customer and publishes <see cref="CustomerCreatedEvent"/>.</summary>
internal static class KycEndpoints
{
    public const string Topic = "kyc.customers";

    public sealed record RegisterCustomer(string FirstName, string LastName, string Email);

    public static IEndpointRouteBuilder MapKyc(this IEndpointRouteBuilder app)
    {
        app.MapPost("/kyc/customers", async (RegisterCustomer request, IEventPublisher publisher, CancellationToken cancellationToken) =>
        {
            // In a real service, save the customer and the event in one transaction (transactional outbox).
            var customerId = Guid.CreateVersion7();

            // The key keeps all events of one customer in order on a partitioned broker.
            await publisher.PublishAsync(
                Topic,
                customerId.ToString(),
                new CustomerCreatedEvent(customerId, request.FirstName, request.LastName, request.Email),
                cancellationToken);

            return Results.Accepted($"/ordering/customers/{customerId}", new { customerId });
        });

        return app;
    }
}
