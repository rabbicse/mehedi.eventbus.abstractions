using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Mehedi.EventBus.InMemory.Tests;

public sealed class InMemoryEventBusTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    // The publisher's contract...
    [IntegrationEventName("tests.customer-created.v1")]
    public sealed record CustomerCreated(Guid CustomerId, string Name, string Email) : IntegrationEvent;

    // ...and a consumer's own copy, with fewer fields. They share only the wire name.
    [IntegrationEventName("tests.customer-created.v1")]
    public sealed record CustomerCreatedCopy(Guid CustomerId, string Name) : IntegrationEvent;

    [IntegrationEventName("tests.nobody-listens.v1")]
    public sealed record NobodyListens : IntegrationEvent;

    /// <summary>Collects what handlers saw, so tests can await it.</summary>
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

    /// <summary>A scoped dependency, to check that each handler call gets its own scope.</summary>
    public sealed class ScopeMarker
    {
        public Guid Value { get; } = Guid.NewGuid();
    }

    public sealed class CopyHandler(Received received, ScopeMarker scope) : IIntegrationEventHandler<CustomerCreatedCopy>
    {
        public Task HandleAsync(CustomerCreatedCopy @event, CancellationToken cancellationToken)
        {
            received.Add($"copy:{@event.Name}:{@event.Id}:{scope.Value}");
            return Task.CompletedTask;
        }
    }

    public sealed class OriginalHandler(Received received) : IIntegrationEventHandler<CustomerCreated>
    {
        public Task HandleAsync(CustomerCreated @event, CancellationToken cancellationToken)
        {
            received.Add($"original:{@event.Email}");
            return Task.CompletedTask;
        }
    }

    public sealed class FailingHandler : IIntegrationEventHandler<CustomerCreated>
    {
        public Task HandleAsync(CustomerCreated @event, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Handler failure for the test.");
    }

    private static async Task<IHost> StartAsync(Action<InMemoryEventBusBuilder> handlers, Action<InMemoryEventBusOptions>? configure = null)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddSingleton<Received>();
        builder.Services.AddScoped<ScopeMarker>();
        handlers(builder.Services.AddInMemoryEventBus(configure));

        var host = builder.Build();
        await host.StartAsync();
        return host;
    }

    private static Task<bool> PublishAsync(IHost host, IntegrationEvent @event) =>
        host.Services.GetRequiredService<IEventProducer>().PublishAsync(@event);

    [Fact]
    public async Task A_handler_receives_the_event_through_its_own_contract_type()
    {
        using var host = await StartAsync(bus => bus.AddHandler<CustomerCreatedCopy, CopyHandler>());
        var published = new CustomerCreated(Guid.NewGuid(), "Ada", "ada@example.com");

        await PublishAsync(host, published);

        var item = await host.Services.GetRequiredService<Received>().NextAsync();
        Assert.StartsWith($"copy:Ada:{published.Id}:", item, StringComparison.Ordinal);
        await host.StopAsync();
    }

    [Fact]
    public async Task Every_handler_of_an_event_runs_in_its_own_scope()
    {
        using var host = await StartAsync(bus => bus
            .AddHandler<CustomerCreatedCopy, CopyHandler>()
            .AddHandler<CustomerCreated, OriginalHandler>());
        var received = host.Services.GetRequiredService<Received>();

        await PublishAsync(host, new CustomerCreated(Guid.NewGuid(), "Ada", "ada@example.com"));
        await PublishAsync(host, new CustomerCreated(Guid.NewGuid(), "Grace", "grace@example.com"));

        var items = new[] { await received.NextAsync(), await received.NextAsync(), await received.NextAsync(), await received.NextAsync() };
        Assert.Equal(["original:ada@example.com", "original:grace@example.com"], items.Where(i => i.StartsWith("original:", StringComparison.Ordinal)));
        var scopes = items.Where(i => i.StartsWith("copy:", StringComparison.Ordinal)).Select(i => i.Split(':')[3]).ToList();
        Assert.Equal(2, scopes.Distinct().Count());
        await host.StopAsync();
    }

    [Fact]
    public async Task A_failing_handler_does_not_stop_other_handlers_or_later_events()
    {
        using var host = await StartAsync(bus => bus
            .AddHandler<CustomerCreated, FailingHandler>()
            .AddHandler<CustomerCreated, OriginalHandler>());
        var received = host.Services.GetRequiredService<Received>();

        await PublishAsync(host, new CustomerCreated(Guid.NewGuid(), "Ada", "ada@example.com"));
        await PublishAsync(host, new CustomerCreated(Guid.NewGuid(), "Grace", "grace@example.com"));

        Assert.Equal("original:ada@example.com", await received.NextAsync());
        Assert.Equal("original:grace@example.com", await received.NextAsync());
        await host.StopAsync();
    }

    [Fact]
    public async Task An_event_without_handlers_is_skipped()
    {
        using var host = await StartAsync(bus => bus.AddHandler<CustomerCreated, OriginalHandler>());
        var received = host.Services.GetRequiredService<Received>();

        await PublishAsync(host, new NobodyListens());
        await PublishAsync(host, new CustomerCreated(Guid.NewGuid(), "Ada", "ada@example.com"));

        Assert.Equal("original:ada@example.com", await received.NextAsync());
        Assert.True(received.IsEmpty);
        await host.StopAsync();
    }

    [Fact]
    public async Task A_bounded_bus_delivers_all_events()
    {
        using var host = await StartAsync(bus => bus.AddHandler<CustomerCreated, OriginalHandler>(), o => o.Capacity = 1);
        var received = host.Services.GetRequiredService<Received>();

        for (var i = 0; i < 20; i++)
        {
            await PublishAsync(host, new CustomerCreated(Guid.NewGuid(), "N", $"{i}@example.com"));
        }

        for (var i = 0; i < 20; i++)
        {
            Assert.Equal($"original:{i}@example.com", await received.NextAsync());
        }

        await host.StopAsync();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_capacity_below_one_is_rejected(int capacity)
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentOutOfRangeException>(() => services.AddInMemoryEventBus(o => o.Capacity = capacity));
    }
}
