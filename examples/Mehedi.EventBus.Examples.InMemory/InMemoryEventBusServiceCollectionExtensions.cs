using System.Threading.Channels;
using Mehedi.EventBus;
using Mehedi.EventBus.Examples.InMemory;

#pragma warning disable IDE0130 // Extension methods live in the DI namespace so they show up without an extra using.
namespace Microsoft.Extensions.DependencyInjection;
#pragma warning restore IDE0130

/// <summary>Registers the in-memory event bus.</summary>
public static class InMemoryEventBusServiceCollectionExtensions
{
    /// <summary>
    /// Adds an in-process <see cref="Mehedi.EventBus.IEventProducer"/> and a hosted dispatcher.
    /// Register consumers with <see cref="EventBusBuilder.AddHandler{TEvent, THandler}"/>.
    /// </summary>
    public static EventBusBuilder AddInMemoryEventBus(this IServiceCollection services)
    {
        services.AddSingleton(Channel.CreateUnbounded<OutgoingMessage>(
            new UnboundedChannelOptions { SingleReader = true }));
        services.AddSingleton<Mehedi.EventBus.IEventProducer, InMemoryEventProducer>();
        services.AddHostedService<InMemoryEventDispatcher>();

        return services.AddEventBus();
    }
}
