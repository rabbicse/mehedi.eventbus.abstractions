using System.Globalization;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Mehedi.EventBus.Examples.InMemory;

/// <summary>
/// Reads messages from the channel and hands them to the shared dispatcher, just like a broker consumer would.
/// </summary>
internal sealed partial class InMemoryEventDispatcher(
    Channel<OutgoingMessage> channel,
    IMessageDispatcher dispatcher,
    ILogger<InMemoryEventDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var envelope in channel.Reader.ReadAllAsync(stoppingToken).ConfigureAwait(false))
        {
            var headers = envelope.Headers.ToDictionary(header => header.Key, header => header.Value, StringComparer.Ordinal);
            headers[EventHeaders.EventName] = envelope.EventName;
            headers[EventHeaders.EventId] = envelope.EventId.ToString("D");
            headers[EventHeaders.OccurredOn] = envelope.OccurredOnUtc.ToString("O", CultureInfo.InvariantCulture);
            var message = new IncomingMessage(envelope.Topic, envelope.Key, envelope.Payload, headers);

            try
            {
                await dispatcher.DispatchAsync(message, "in-memory", stoppingToken).ConfigureAwait(false);
            }
#pragma warning disable CA1031 // A failing handler must not stop the dispatcher; a real transport would retry and dead-letter.
            catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
            {
                LogHandlerFailed(exception, envelope.EventName);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to dispatch {EventName}.")]
    private partial void LogHandlerFailed(Exception exception, string eventName);
}
