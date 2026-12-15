using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Mehedi.EventBus.Examples.InMemory;

/// <summary>
/// Reads envelopes from the channel and calls every registered handler, each in its own DI scope,
/// the same way a broker consumer would.
/// </summary>
internal sealed partial class InMemoryEventDispatcher(
    Channel<Envelope> channel,
    HandlerRegistry registry,
    IServiceScopeFactory scopeFactory,
    ILogger<InMemoryEventDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var envelope in channel.Reader.ReadAllAsync(stoppingToken).ConfigureAwait(false))
        {
            var handlers = registry.For(envelope.EventName);
            if (handlers.Count == 0)
            {
                LogNoHandler(envelope.EventName);
                continue;
            }

            foreach (var (handlerType, invoke) in handlers)
            {
                var scope = scopeFactory.CreateAsyncScope();
                await using (scope.ConfigureAwait(false))
                {
                    try
                    {
                        await invoke(scope.ServiceProvider, envelope.Payload, stoppingToken).ConfigureAwait(false);
                    }
#pragma warning disable CA1031 // A failing handler must not stop the dispatcher; a real transport would retry and dead-letter.
                    catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
                    {
                        LogHandlerFailed(exception, handlerType.Name, envelope.EventName);
                    }
                }
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "No handler is registered for {EventName}; the event is skipped.")]
    private partial void LogNoHandler(string eventName);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Handler} failed to handle {EventName}.")]
    private partial void LogHandlerFailed(Exception exception, string handler, string eventName);
}
