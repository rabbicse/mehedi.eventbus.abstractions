using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Mehedi.EventBus.Examples.InMemory;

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

    /// <summary>
    /// Subscribes <typeparamref name="THandler"/> to the wire name of <typeparamref name="TEvent"/>.
    /// Several handlers can consume the same event; each runs in its own DI scope.
    /// </summary>
    public InMemoryEventBusBuilder AddHandler<TEvent, THandler>()
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>
    {
        _services.TryAddScoped<THandler>();
        _registry.Add<TEvent, THandler>();
        return this;
    }
}
