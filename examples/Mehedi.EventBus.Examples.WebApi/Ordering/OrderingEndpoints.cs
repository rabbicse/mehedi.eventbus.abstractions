namespace Mehedi.EventBus.Examples.WebApi.Ordering;

/// <summary>The consuming side: shows what the ordering service learned from events.</summary>
internal static class OrderingEndpoints
{
    public static IEndpointRouteBuilder MapOrdering(this IEndpointRouteBuilder app)
    {
        app.MapGet("/ordering/customers", (KnownCustomers customers) => customers.All());
        app.MapGet("/ordering/customers/{customerId:guid}", (Guid customerId, KnownCustomers customers) =>
            customers.Find(customerId) is { } customer ? Results.Ok(customer) : Results.NotFound());

        return app;
    }
}
