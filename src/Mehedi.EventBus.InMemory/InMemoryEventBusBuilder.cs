using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Mehedi.EventBus.InMemory;

/// <summary>Registers the handlers that consume events from the in-memory bus.</summary>
public sealed class InMemoryEventBusBuilder
{
    private readonly IServiceCollection _services;
    private readonly HandlerRegistry _registry;

    internal InMemoryEventBusBuilder(IServiceCollection services, HandlerRegistry registry)
    {
        _services = services;
        _registry = registry;
    }

    /// <summary>Gets the service collection, for extension methods that register more services.</summary>
    public IServiceCollection Services => _services;

    /// <summary>
    /// Subscribes <typeparamref name="THandler"/> to the wire name of <typeparamref name="TEvent"/>.
    /// Several handlers can consume the same event; each runs in its own DI scope.
    /// </summary>
    /// <typeparam name="TEvent">The handler's own contract type; matched to published events by wire name.</typeparam>
    /// <typeparam name="THandler">The handler, registered as a scoped service.</typeparam>
    /// <returns>This builder, to chain more handlers.</returns>
    public InMemoryEventBusBuilder AddHandler<TEvent, THandler>()
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>
    {
        _services.TryAddScoped<THandler>();
        _registry.Add<TEvent, THandler>();
        return this;
    }
}
