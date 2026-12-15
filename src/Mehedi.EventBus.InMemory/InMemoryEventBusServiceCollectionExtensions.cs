using System.Threading.Channels;
using Mehedi.EventBus;
using Mehedi.EventBus.InMemory;

#pragma warning disable IDE0130 // Extension methods live in the DI namespace so they show up without an extra using.
namespace Microsoft.Extensions.DependencyInjection;
#pragma warning restore IDE0130

/// <summary>Registers the in-memory event bus.</summary>
public static class InMemoryEventBusServiceCollectionExtensions
{
    /// <summary>
    /// Adds an in-process <see cref="IEventProducer"/> and a hosted service that delivers published events
    /// to the handlers registered with <see cref="InMemoryEventBusBuilder.AddHandler{TEvent, THandler}"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional configuration, for example a bounded <see cref="InMemoryEventBusOptions.Capacity"/>.</param>
    /// <returns>A builder to register handlers.</returns>
    /// <remarks>
    /// Events live only in memory: events not yet handled are lost when the process stops. Use a broker
    /// transport when events must survive a restart or reach other processes.
    /// </remarks>
    public static InMemoryEventBusBuilder AddInMemoryEventBus(
        this IServiceCollection services,
        Action<InMemoryEventBusOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new InMemoryEventBusOptions();
        configure?.Invoke(options);
        if (options.Capacity is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(configure), options.Capacity, "Capacity must be positive.");
        }

        var channel = options.Capacity is { } capacity
            ? Channel.CreateBounded<Envelope>(new BoundedChannelOptions(capacity) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait })
            : Channel.CreateUnbounded<Envelope>(new UnboundedChannelOptions { SingleReader = true });

        var registry = new HandlerRegistry();

        services.AddSingleton(channel);
        services.AddSingleton(registry);
        services.AddSingleton<IEventProducer, InMemoryEventProducer>();
        services.AddHostedService<InMemoryEventDispatcher>();

        return new InMemoryEventBusBuilder(services, registry);
    }
}
