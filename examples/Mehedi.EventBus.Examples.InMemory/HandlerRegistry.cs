using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

namespace Mehedi.EventBus.Examples.InMemory;

/// <summary>Maps wire names to the handlers that consume them.</summary>
internal sealed class HandlerRegistry
{
    internal delegate Task Invoker(IServiceProvider services, string payload, CancellationToken cancellationToken);

    private readonly Dictionary<string, List<(Type HandlerType, Invoker Invoke)>> _handlers = new(StringComparer.Ordinal);

    public void Add<TEvent, THandler>()
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>
    {
        // The generic closure deserializes into the consumer's own contract type: no reflection at dispatch time.
        Invoker invoke = static (services, payload, cancellationToken) =>
        {
            var @event = JsonSerializer.Deserialize<TEvent>(payload)
                ?? throw new JsonException($"The payload of {IntegrationEventName.Of<TEvent>()} is empty.");
            return services.GetRequiredService<THandler>().HandleAsync(@event, cancellationToken);
        };

        var name = IntegrationEventName.Of<TEvent>();
        if (!_handlers.TryGetValue(name, out var list))
        {
            _handlers[name] = list = [];
        }

        list.Add((typeof(THandler), invoke));
    }

    public IReadOnlyList<(Type HandlerType, Invoker Invoke)> For(string eventName) =>
        _handlers.TryGetValue(eventName, out var list) ? list : [];
}
