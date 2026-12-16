using System.Globalization;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Mehedi.EventBus.InMemory;

/// <summary>
/// Turns each queued <see cref="OutgoingMessage"/> into the <see cref="IncomingMessage"/> a broker would
/// deliver, and hands it to <see cref="IMessageDispatcher"/>, one message at a time and in publish order.
/// </summary>
internal sealed partial class InMemoryMessagePump(
    Channel<OutgoingMessage> channel,
    IMessageDispatcher dispatcher,
    InMemoryTransportOptions options,
    ILogger<InMemoryMessagePump> logger) : BackgroundService
{
    // A field, not the primary-constructor parameter: the .NET 8 logging source generator only finds fields.
    private readonly ILogger _logger = logger;
    private long _position;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in channel.Reader.ReadAllAsync(stoppingToken).ConfigureAwait(false))
        {
            var incoming = ToIncoming(message, ++_position);
            try
            {
                var outcome = await dispatcher.DispatchAsync(incoming, options.ConsumerName, stoppingToken).ConfigureAwait(false);
                if (outcome != DispatchOutcome.Handled)
                {
                    LogNotHandled(message.EventName, outcome);
                }
            }
#pragma warning disable CA1031 // A failing handler must not stop the pump. A broker transport would retry and dead-letter.
            catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
            {
                LogFailed(exception, message.EventName, message.EventId);
            }
        }
    }

    /// <summary>The headers a broker transport writes: the standard ones plus the trace context.</summary>
    internal static IncomingMessage ToIncoming(OutgoingMessage message, long position)
    {
        var headers = new Dictionary<string, string>(message.Headers, StringComparer.Ordinal)
        {
            [EventHeaders.EventName] = message.EventName,
            [EventHeaders.EventId] = message.EventId.ToString(),
            [EventHeaders.OccurredOn] = message.OccurredOnUtc.ToString("O", CultureInfo.InvariantCulture),
        };

        return new IncomingMessage(message.Topic, message.Key, message.Payload, headers)
        {
            Position = position.ToString(CultureInfo.InvariantCulture),
        };
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "{EventName} was not handled: {Outcome}.")]
    private partial void LogNotHandled(string eventName, DispatchOutcome outcome);

    [LoggerMessage(Level = LogLevel.Error, Message = "Handling {EventName} {EventId} failed; the message is dropped.")]
    private partial void LogFailed(Exception exception, string eventName, Guid eventId);
}
