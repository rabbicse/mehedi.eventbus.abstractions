using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using Mehedi.EventBus.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Mehedi.EventBus;

/// <summary>The default <see cref="IMessageDispatcher"/>.</summary>
public sealed partial class MessageDispatcher(
    IServiceScopeFactory scopeFactory,
    EventTypeRegistry registry,
    IEventSerializer serializer,
    ILogger<MessageDispatcher> logger) : IMessageDispatcher
{
    private delegate Task HandlerInvoker(object handler, IntegrationEvent @event, ConsumeContext context, CancellationToken cancellationToken);

    private static readonly ConcurrentDictionary<Type, (Type HandlerType, HandlerInvoker Invoke)> Invokers = new();

    private static readonly MethodInfo InvokeMethod =
        typeof(MessageDispatcher).GetMethod(nameof(Invoke), BindingFlags.NonPublic | BindingFlags.Static)!;

    public async Task<DispatchOutcome> DispatchAsync(IncomingMessage message, string consumerName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(consumerName);

        var eventName = message.EventName;
        if (eventName is null || !registry.TryGetType(eventName, out var eventType))
        {
            LogSkippedUnknown(logger, eventName ?? "(none)", message.Topic, message.Position);
            return DispatchOutcome.UnknownEvent;
        }

        var (handlerType, invoke) = Invokers.GetOrAdd(eventType, CreateInvoker);

        await using var scope = scopeFactory.CreateAsyncScope();
        var handlers = scope.ServiceProvider.GetServices(handlerType).OfType<object>().ToArray();
        if (handlers.Length == 0)
        {
            return DispatchOutcome.NoHandlers;
        }

        TraceContext.TryGetParent(message.Headers, out var parent);
        using var activity = EventBusDiagnostics.ActivitySource.StartActivity($"process {eventName}", ActivityKind.Consumer, parent);
        activity?.SetTag("messaging.operation.type", "process");
        activity?.SetTag("messaging.destination.name", message.Topic);
        activity?.SetTag("messaging.consumer.group.name", consumerName);

        try
        {
            var context = new ConsumeContext
            {
                Message = message,
                ConsumerName = consumerName,
                EventName = eventName,
                Event = serializer.Deserialize(message.Payload, eventType),
                Services = scope.ServiceProvider,
            };
            activity?.SetTag("messaging.message.id", context.EventId.ToString());

            ConsumeDelegate pipeline = async (ctx, ct) =>
            {
                foreach (var handler in handlers)
                {
                    await invoke(handler, ctx.Event, ctx, ct).ConfigureAwait(false);
                }
            };

            foreach (var filter in scope.ServiceProvider.GetServices<IConsumeFilter>().Reverse())
            {
                var next = pipeline;
                pipeline = (ctx, ct) => filter.InvokeAsync(ctx, next, ct);
            }

            await pipeline(context, cancellationToken).ConfigureAwait(false);
            return DispatchOutcome.Handled;
        }
        catch (Exception exception)
        {
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            throw;
        }
    }

    private static (Type, HandlerInvoker) CreateInvoker(Type eventType) =>
        (typeof(IIntegrationEventHandler<>).MakeGenericType(eventType),
         InvokeMethod.MakeGenericMethod(eventType).CreateDelegate<HandlerInvoker>());

    private static Task Invoke<TEvent>(object handler, IntegrationEvent @event, ConsumeContext context, CancellationToken cancellationToken)
        where TEvent : IntegrationEvent =>
        ((IIntegrationEventHandler<TEvent>)handler).HandleAsync((TEvent)@event, context, cancellationToken);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Skipped {EventName} from {Topic} at {Position}: not an event this service handles")]
    private static partial void LogSkippedUnknown(ILogger logger, string eventName, string topic, string? position);
}
