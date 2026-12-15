using System.Threading.Channels;
using Mehedi.EventBus.InMemory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Mehedi.EventBus;

/// <summary>Adds the in-memory transport to an event bus.</summary>
public static class InMemoryEventBusBuilderExtensions
{
    /// <summary>
    /// Uses an in-process queue as the transport: <see cref="IEventPublisher"/> publishes to it, and a hosted
    /// service dispatches each message to the registered handlers, through the consume filters.
    /// </summary>
    /// <param name="bus">The event bus builder from <c>AddEventBus</c>.</param>
    /// <param name="configure">Optional configuration, for example a bounded <see cref="InMemoryTransportOptions.Capacity"/>.</param>
    /// <returns>The builder, to chain more registrations.</returns>
    /// <remarks>
    /// Every message reaches this process's handlers, whatever its topic. Messages are not durable: those not yet
    /// handled are lost when the process stops. Use a broker transport when events must survive a restart or reach
    /// other processes.
    /// </remarks>
    public static EventBusBuilder AddInMemory(this EventBusBuilder bus, Action<InMemoryTransportOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(bus);

        var options = new InMemoryTransportOptions();
        configure?.Invoke(options);
        if (options.Capacity is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(configure), options.Capacity, "Capacity must be positive.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(options.ConsumerName, nameof(configure));

        var channel = options.Capacity is { } capacity
            ? Channel.CreateBounded<OutgoingMessage>(new BoundedChannelOptions(capacity) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait })
            : Channel.CreateUnbounded<OutgoingMessage>(new UnboundedChannelOptions { SingleReader = true });

        bus.Services.AddSingleton(options);
        bus.Services.AddSingleton(channel);
        bus.Services.Replace(ServiceDescriptor.Singleton<IEventProducer, InMemoryEventProducer>());
        bus.Services.AddHostedService<InMemoryMessagePump>();
        return bus;
    }
}
