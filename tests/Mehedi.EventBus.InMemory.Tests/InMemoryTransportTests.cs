using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Mehedi.EventBus.InMemory.Tests;

public sealed class InMemoryTransportTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    // The publisher's contract...
    [EventName("tests.customer-created.v1")]
    public sealed record CustomerCreated(Guid CustomerId, string Name, string Email) : IntegrationEvent;

    // ...and a consumer's own copy in another "service", with fewer fields. They share only the wire name.
    public static class Consumer
    {
        [EventName("tests.customer-created.v1")]
        public sealed record CustomerCreated(Guid CustomerId, string Name) : IntegrationEvent;
    }

    [EventName("tests.nobody-listens.v1")]
    public sealed record NobodyListens : IntegrationEvent;

    /// <summary>Collects what handlers and filters saw, so tests can await it.</summary>
    public sealed class Received
    {
        private readonly Channel<string> _items = Channel.CreateUnbounded<string>();

        public void Add(string item) => _items.Writer.TryWrite(item);

        public async Task<string> NextAsync()
        {
            using var cts = new CancellationTokenSource(Timeout);
            return await _items.Reader.ReadAsync(cts.Token);
        }

        public bool IsEmpty => _items.Reader.Count == 0;
    }

    public sealed class ConsumerHandler(Received received) : IIntegrationEventHandler<Consumer.CustomerCreated>
    {
        public Task HandleAsync(Consumer.CustomerCreated @event, ConsumeContext context, CancellationToken cancellationToken)
        {
            received.Add($"consumer:{@event.Name}:{context.EventId}:{context.EventName}:{context.Message.Headers[EventHeaders.EventId]}");
            return Task.CompletedTask;
        }
    }

    public sealed class FailingHandler : IIntegrationEventHandler<NobodyListens>
    {
        public Task HandleAsync(NobodyListens @event, ConsumeContext context, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Handler failure for the test.");
    }

    public sealed class RecordingFilter(Received received) : IConsumeFilter
    {
        public async Task InvokeAsync(ConsumeContext context, ConsumeDelegate next, CancellationToken cancellationToken)
        {
            received.Add($"filter:{context.EventName}");
            await next(context, cancellationToken);
        }
    }

    private static async Task<IHost> StartAsync(Action<EventBusBuilder> configure, Action<InMemoryTransportOptions>? transport = null)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddSingleton<Received>();
        var bus = builder.Services.AddEventBus(configure);
        bus.AddInMemory(transport);

        var host = builder.Build();
        await host.StartAsync();
        return host;
    }

    private static Task PublishAsync(IHost host, IntegrationEvent @event) =>
        host.Services.GetRequiredService<IEventPublisher>().PublishAsync("customers", "key", @event);

    [Fact]
    public async Task A_handler_receives_the_event_through_its_own_contract_type()
    {
        using var host = await StartAsync(bus => bus.AddHandler<Consumer.CustomerCreated, ConsumerHandler>());
        var published = new CustomerCreated(Guid.NewGuid(), "Ada", "ada@example.com");

        var item = await PublishFromAnotherServiceAsync(host, published);

        item.Should().Be($"consumer:Ada:{published.EventId}:tests.customer-created.v1:{published.EventId}");
        await host.StopAsync();
    }

    /// <summary>
    /// A registry maps each name to one type, so the publishing "service" gets its own registry with its own
    /// contract, and hands the message to this host's transport, as a broker would. Returns the next item received.
    /// </summary>
    private static async Task<string> PublishFromAnotherServiceAsync(IHost consumerHost, CustomerCreated @event)
    {
        var publisherServices = new ServiceCollection();
        publisherServices.AddLogging();
        publisherServices.AddEventBus(bus => bus.AddEvent<CustomerCreated>());
        publisherServices.AddSingleton(consumerHost.Services.GetRequiredService<IEventProducer>());
        await using var publisher = publisherServices.BuildServiceProvider();

        await publisher.GetRequiredService<IEventPublisher>().PublishAsync("customers", @event.CustomerId.ToString(), @event);
        return await consumerHost.Services.GetRequiredService<Received>().NextAsync();
    }

    [Fact]
    public async Task Consume_filters_run_before_the_handlers()
    {
        using var host = await StartAsync(bus => bus
            .AddConsumeFilter<RecordingFilter>()
            .AddHandler<Consumer.CustomerCreated, ConsumerHandler>());
        var received = host.Services.GetRequiredService<Received>();

        var first = await PublishFromAnotherServiceAsync(host, new CustomerCreated(Guid.NewGuid(), "Ada", "ada@example.com"));

        first.Should().Be("filter:tests.customer-created.v1");
        (await received.NextAsync()).Should().StartWith("consumer:Ada:");
        await host.StopAsync();
    }

    [Fact]
    public async Task A_failing_handler_does_not_stop_the_pump()
    {
        using var host = await StartAsync(bus => bus
            .AddHandler<NobodyListens, FailingHandler>()
            .AddHandler<Consumer.CustomerCreated, ConsumerHandler>());

        await PublishAsync(host, new NobodyListens());
        var item = await PublishFromAnotherServiceAsync(host, new CustomerCreated(Guid.NewGuid(), "Grace", "grace@example.com"));

        item.Should().StartWith("consumer:Grace:");
        await host.StopAsync();
    }

    [Fact]
    public async Task Events_without_handlers_are_skipped()
    {
        using var host = await StartAsync(bus => bus
            .AddEvent<NobodyListens>()
            .AddHandler<Consumer.CustomerCreated, ConsumerHandler>());
        var received = host.Services.GetRequiredService<Received>();

        await PublishAsync(host, new NobodyListens());
        var item = await PublishFromAnotherServiceAsync(host, new CustomerCreated(Guid.NewGuid(), "Ada", "ada@example.com"));

        item.Should().StartWith("consumer:Ada:");
        received.IsEmpty.Should().BeTrue();
        await host.StopAsync();
    }

    [Fact]
    public async Task A_bounded_transport_delivers_every_event_in_order()
    {
        using var host = await StartAsync(bus => bus.AddHandler<Consumer.CustomerCreated, ConsumerHandler>(), o => o.Capacity = 1);

        for (var i = 0; i < 20; i++)
        {
            var item = await PublishFromAnotherServiceAsync(host, new CustomerCreated(Guid.NewGuid(), $"n{i}", "x@example.com"));
            item.Should().StartWith($"consumer:n{i}:");
        }

        await host.StopAsync();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_capacity_below_one_is_rejected(int capacity)
    {
        var bus = new ServiceCollection().AddEventBus();

        var act = () => bus.AddInMemory(o => o.Capacity = capacity);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void The_incoming_message_carries_the_standard_headers()
    {
        var eventId = Guid.CreateVersion7();
        var occurred = new DateTime(2026, 12, 16, 8, 30, 0, DateTimeKind.Utc);
        var outgoing = new OutgoingMessage("orders", "k1", "orders.order-placed.v1", eventId, occurred, new byte[] { 1 })
        {
            Headers = new Dictionary<string, string> { [EventHeaders.TraceParent] = "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01" },
        };

        var incoming = InMemoryMessagePump.ToIncoming(outgoing, 7);

        incoming.EventName.Should().Be("orders.order-placed.v1");
        incoming.Headers[EventHeaders.EventId].Should().Be(eventId.ToString());
        incoming.Headers[EventHeaders.OccurredOn].Should().Be("2026-12-16T08:30:00.0000000Z");
        incoming.Headers[EventHeaders.TraceParent].Should().StartWith("00-0af7");
        incoming.Position.Should().Be("7");
        incoming.Key.Should().Be("k1");
    }
}
