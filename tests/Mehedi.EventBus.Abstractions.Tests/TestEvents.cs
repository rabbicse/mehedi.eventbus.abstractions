namespace Mehedi.EventBus.Abstractions.Tests;

[EventName("tests.order-placed.v1")]
public sealed record OrderPlaced(Guid OrderId, decimal Total) : IntegrationEvent;

[EventName("tests.order-cancelled.v1")]
public sealed record OrderCancelled(Guid OrderId, string Reason) : IntegrationEvent;

public sealed record Unnamed : IntegrationEvent;

/// <summary>Records what ran, in order, across handlers and filters.</summary>
public sealed class Journal
{
    public List<string> Entries { get; } = [];
}

public sealed class FirstOrderPlacedHandler(Journal journal) : IIntegrationEventHandler<OrderPlaced>
{
    public Task HandleAsync(OrderPlaced @event, ConsumeContext context, CancellationToken cancellationToken)
    {
        journal.Entries.Add($"first:{@event.OrderId}");
        return Task.CompletedTask;
    }
}

public sealed class SecondOrderPlacedHandler(Journal journal) : IIntegrationEventHandler<OrderPlaced>
{
    public Task HandleAsync(OrderPlaced @event, ConsumeContext context, CancellationToken cancellationToken)
    {
        journal.Entries.Add($"second:{context.EventName}");
        return Task.CompletedTask;
    }
}

public sealed class FailingOrderCancelledHandler : IIntegrationEventHandler<OrderCancelled>
{
    public Task HandleAsync(OrderCancelled @event, ConsumeContext context, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("boom");
}

public sealed class OuterFilter(Journal journal) : IConsumeFilter
{
    public async Task InvokeAsync(ConsumeContext context, ConsumeDelegate next, CancellationToken cancellationToken)
    {
        journal.Entries.Add("outer:before");
        await next(context, cancellationToken);
        journal.Entries.Add("outer:after");
    }
}

public sealed class InnerFilter(Journal journal) : IConsumeFilter
{
    public async Task InvokeAsync(ConsumeContext context, ConsumeDelegate next, CancellationToken cancellationToken)
    {
        journal.Entries.Add("inner:before");
        await next(context, cancellationToken);
        journal.Entries.Add("inner:after");
    }
}
