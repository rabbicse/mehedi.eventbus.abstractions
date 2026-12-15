using System.Threading.Channels;
using Mehedi.EventBus.Examples.InMemory;

#pragma warning disable IDE0130 // Extension methods live in the DI namespace so they show up without an extra using.
namespace Microsoft.Extensions.DependencyInjection;
#pragma warning restore IDE0130

/// <summary>Registers the in-memory event bus.</summary>
public static class InMemoryEventBusServiceCollectionExtensions
{
    /// <summary>
    /// Adds an in-process <see cref="Mehedi.EventBus.IEventProducer"/> and a hosted dispatcher.
    /// Register consumers with <see cref="InMemoryEventBusBuilder.AddHandler{TEvent, THandler}"/>.
    /// </summary>
    public static InMemoryEventBusBuilder AddInMemoryEventBus(this IServiceCollection services)
    {
        var registry = new HandlerRegistry();

        services.AddSingleton(Channel.CreateUnbounded<Envelope>(new UnboundedChannelOptions { SingleReader = true }));
        services.AddSingleton(registry);
        services.AddSingleton<Mehedi.EventBus.IEventProducer, InMemoryEventProducer>();
        services.AddHostedService<InMemoryEventDispatcher>();

        return new InMemoryEventBusBuilder(services, registry);
    }
}
