using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Mehedi.EventBus;

/// <summary>Configures the event bus: events, handlers, consume filters, serializer. Transport packages add their own methods.</summary>
public sealed class EventBusBuilder
{
    internal EventBusBuilder(IServiceCollection services, EventTypeRegistry registry)
    {
        Services = services;
        Registry = registry;
    }

    public IServiceCollection Services { get; }

    /// <summary>The wire names this service knows.</summary>
    public EventTypeRegistry Registry { get; }

    /// <summary>Registers an event this service publishes or consumes.</summary>
    public EventBusBuilder AddEvent<TEvent>(string? name = null) where TEvent : IntegrationEvent
    {
        Registry.Add<TEvent>(name);
        return this;
    }

    /// <summary>Registers every concrete integration event with an <see cref="EventNameAttribute"/> in <paramref name="assembly"/>.</summary>
    public EventBusBuilder AddEventsFromAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        foreach (var type in assembly.GetTypes().Where(IsNamedEvent))
        {
            Registry.Add(type);
        }

        return this;
    }

    /// <summary>Registers <typeparamref name="THandler"/> (scoped) for <typeparamref name="TEvent"/>, and the event itself.</summary>
    public EventBusBuilder AddHandler<TEvent, THandler>()
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>
    {
        Registry.Add<TEvent>();
        Services.TryAddEnumerable(ServiceDescriptor.Scoped<IIntegrationEventHandler<TEvent>, THandler>());
        return this;
    }

    /// <summary>Registers every handler in <paramref name="assembly"/>, and the events they handle.</summary>
    public EventBusBuilder AddHandlersFromAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        foreach (var type in assembly.GetTypes().Where(t => t is { IsAbstract: false, IsInterface: false, IsGenericTypeDefinition: false }))
        {
            foreach (var contract in type.GetInterfaces()
                         .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IIntegrationEventHandler<>)))
            {
                Registry.Add(contract.GetGenericArguments()[0]);
                Services.TryAddEnumerable(ServiceDescriptor.Scoped(contract, type));
            }
        }

        return this;
    }

    /// <summary>Adds a consume filter (scoped). The first one added runs outermost.</summary>
    public EventBusBuilder AddConsumeFilter<TFilter>() where TFilter : class, IConsumeFilter
    {
        Services.TryAddEnumerable(ServiceDescriptor.Scoped<IConsumeFilter, TFilter>());
        return this;
    }

    /// <summary>Replaces the JSON serializer.</summary>
    public EventBusBuilder UseSerializer<TSerializer>() where TSerializer : class, IEventSerializer
    {
        Services.Replace(ServiceDescriptor.Singleton<IEventSerializer, TSerializer>());
        return this;
    }

    private static bool IsNamedEvent(Type type) =>
        type is { IsAbstract: false, IsGenericTypeDefinition: false }
        && typeof(IntegrationEvent).IsAssignableFrom(type)
        && type.GetCustomAttribute<EventNameAttribute>() is not null;
}
