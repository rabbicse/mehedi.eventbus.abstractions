using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Mehedi.EventBus;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the broker-agnostic parts of the event bus: the event registry, JSON serialization, <see cref="IEventPublisher"/>
    /// and the <see cref="IMessageDispatcher"/>. Add a transport too, such as <c>AddKafka</c> from Mehedi.EventBus.Kafka.
    /// Safe to call more than once; every call configures the same registry.
    /// </summary>
    public static EventBusBuilder AddEventBus(this IServiceCollection services, Action<EventBusBuilder>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var registry = services.FirstOrDefault(d => d.ServiceType == typeof(EventTypeRegistry))?.ImplementationInstance as EventTypeRegistry;
        if (registry is null)
        {
            registry = new EventTypeRegistry();
            services.AddSingleton(registry);
        }

        services.TryAddSingleton<IEventSerializer>(_ => new JsonEventSerializer());
        services.TryAddSingleton<EventMessageFactory>();
        // A factory, so a service that only consumes still passes ValidateOnBuild without a producer registered.
        services.TryAddSingleton<IEventPublisher>(sp => new EventPublisher(
            sp.GetService<IEventProducer>() ?? throw new InvalidOperationException(
                "No transport is registered to publish with. Add one, such as AddKafka() from Mehedi.EventBus.Kafka."),
            sp.GetRequiredService<EventMessageFactory>()));
        services.TryAddSingleton<IMessageDispatcher, MessageDispatcher>();

        var builder = new EventBusBuilder(services, registry);
        configure?.Invoke(builder);
        return builder;
    }
}
