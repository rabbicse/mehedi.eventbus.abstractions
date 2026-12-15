using Microsoft.Extensions.DependencyInjection;

namespace Mehedi.EventBus.Abstractions.Tests;

public class MessageDispatcherTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static ServiceProvider Build(Action<EventBusBuilder> configure)
    {
        var services = new ServiceCollection().AddLogging().AddSingleton<Journal>();
        services.AddEventBus(configure);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    private static IncomingMessage MessageFor(IntegrationEvent @event, string name, IServiceProvider provider) =>
        new("orders", "key", provider.GetRequiredService<IEventSerializer>().Serialize(@event, @event.GetType()),
            new Dictionary<string, string> { [EventHeaders.EventName] = name });

    [Fact]
    public async Task Every_handler_of_the_event_runs()
    {
        using var provider = Build(bus => bus
            .AddHandler<OrderPlaced, FirstOrderPlacedHandler>()
            .AddHandler<OrderPlaced, SecondOrderPlacedHandler>());
        var placed = new OrderPlaced(Guid.NewGuid(), 1);

        var outcome = await provider.GetRequiredService<IMessageDispatcher>()
            .DispatchAsync(MessageFor(placed, "tests.order-placed.v1", provider), "billing", _ct);

        outcome.Should().Be(DispatchOutcome.Handled);
        provider.GetRequiredService<Journal>().Entries.Should().Equal($"first:{placed.OrderId}", "second:tests.order-placed.v1");
    }

    [Fact]
    public async Task Filters_wrap_the_handlers_and_the_first_added_is_outermost()
    {
        using var provider = Build(bus => bus
            .AddConsumeFilter<OuterFilter>()
            .AddConsumeFilter<InnerFilter>()
            .AddHandler<OrderPlaced, SecondOrderPlacedHandler>());

        await provider.GetRequiredService<IMessageDispatcher>()
            .DispatchAsync(MessageFor(new OrderPlaced(Guid.NewGuid(), 1), "tests.order-placed.v1", provider), "billing", _ct);

        provider.GetRequiredService<Journal>().Entries.Should().Equal(
            "outer:before", "inner:before", "second:tests.order-placed.v1", "inner:after", "outer:after");
    }

    [Fact]
    public async Task An_event_name_this_service_does_not_know_is_skipped()
    {
        using var provider = Build(bus => bus.AddHandler<OrderPlaced, FirstOrderPlacedHandler>());

        var outcome = await provider.GetRequiredService<IMessageDispatcher>().DispatchAsync(
            new IncomingMessage("orders", "key", new byte[] { 1, 2 }, new Dictionary<string, string> { [EventHeaders.EventName] = "other.thing.v1" }),
            "billing", _ct);

        outcome.Should().Be(DispatchOutcome.UnknownEvent);
    }

    [Fact]
    public async Task A_message_without_an_event_name_is_skipped()
    {
        using var provider = Build(_ => { });

        var outcome = await provider.GetRequiredService<IMessageDispatcher>()
            .DispatchAsync(new IncomingMessage("orders", "", ReadOnlyMemory<byte>.Empty, new Dictionary<string, string>()), "billing", _ct);

        outcome.Should().Be(DispatchOutcome.UnknownEvent);
    }

    [Fact]
    public async Task A_known_event_without_handlers_is_skipped()
    {
        using var provider = Build(bus => bus.AddEvent<OrderCancelled>());

        var outcome = await provider.GetRequiredService<IMessageDispatcher>()
            .DispatchAsync(MessageFor(new OrderCancelled(Guid.NewGuid(), "x"), "tests.order-cancelled.v1", provider), "billing", _ct);

        outcome.Should().Be(DispatchOutcome.NoHandlers);
    }

    [Fact]
    public async Task A_failing_handler_fails_the_dispatch_so_the_transport_can_retry()
    {
        using var provider = Build(bus => bus.AddHandler<OrderCancelled, FailingOrderCancelledHandler>());

        var dispatch = () => provider.GetRequiredService<IMessageDispatcher>()
            .DispatchAsync(MessageFor(new OrderCancelled(Guid.NewGuid(), "x"), "tests.order-cancelled.v1", provider), "billing", _ct);

        await dispatch.Should().ThrowAsync<InvalidOperationException>().WithMessage("boom");
    }

    [Fact]
    public async Task Handlers_see_the_message_details_and_their_own_scope()
    {
        ConsumeContext? seen = null;
        ScopedThing? resolvedInScope = null;
        var services = new ServiceCollection().AddLogging().AddScoped<ScopedThing>();
        services.AddEventBus(bus => bus.AddHandler<OrderPlaced, CapturingHandler>());
        services.AddSingleton<Action<ConsumeContext>>(context =>
        {
            seen = context;
            resolvedInScope = context.Services.GetRequiredService<ScopedThing>();
        });
        using var provider = services.BuildServiceProvider();
        var placed = new OrderPlaced(Guid.NewGuid(), 3);

        await provider.GetRequiredService<IMessageDispatcher>()
            .DispatchAsync(MessageFor(placed, "tests.order-placed.v1", provider), "billing", _ct);

        seen.Should().NotBeNull();
        seen!.ConsumerName.Should().Be("billing");
        seen.EventId.Should().Be(placed.EventId);
        seen.Message.Topic.Should().Be("orders");
        resolvedInScope.Should().NotBeNull();
    }

    [Fact]
    public void Handlers_and_their_events_can_be_registered_from_an_assembly()
    {
        var services = new ServiceCollection();

        var bus = services.AddEventBus(b => b.AddHandlersFromAssembly(typeof(MessageDispatcherTests).Assembly));

        bus.Registry.Names.Should().Contain(["tests.order-placed.v1", "tests.order-cancelled.v1"]);
        services.Count(d => d.ServiceType == typeof(IIntegrationEventHandler<OrderPlaced>)).Should().Be(3);
    }

    [Fact]
    public void Adding_the_event_bus_twice_keeps_one_registry()
    {
        var services = new ServiceCollection();

        services.AddEventBus(b => b.AddEvent<OrderPlaced>());
        var second = services.AddEventBus(b => b.AddEvent<OrderCancelled>());

        second.Registry.Names.Should().HaveCount(2);
        services.Count(d => d.ServiceType == typeof(EventTypeRegistry)).Should().Be(1);
    }

    public sealed class ScopedThing;

    public sealed class CapturingHandler(Action<ConsumeContext> capture) : IIntegrationEventHandler<OrderPlaced>
    {
        public Task HandleAsync(OrderPlaced @event, ConsumeContext context, CancellationToken cancellationToken)
        {
            capture(context);
            return Task.CompletedTask;
        }
    }
}

public class PublisherRegistrationTests
{
    [Fact]
    public void Publishing_without_a_transport_explains_what_is_missing()
    {
        var services = new ServiceCollection().AddLogging();
        services.AddEventBus();
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });

        FluentActions.Invoking(() => provider.GetRequiredService<IEventPublisher>())
            .Should().Throw<InvalidOperationException>().WithMessage("*AddKafka*");
    }
}
