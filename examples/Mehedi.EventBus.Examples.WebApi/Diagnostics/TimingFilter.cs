using System.Diagnostics;

namespace Mehedi.EventBus.Examples.WebApi.Diagnostics;

/// <summary>
/// A consume filter: middleware around every message's handlers. Use filters for logging, metrics,
/// inbox deduplication or tenant scoping, instead of repeating that code in each handler.
/// </summary>
public sealed partial class TimingFilter(ILogger<TimingFilter> logger) : IConsumeFilter
{
    public async Task InvokeAsync(ConsumeContext context, ConsumeDelegate next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var started = Stopwatch.GetTimestamp();
        await next(context, cancellationToken);
        var elapsedMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        LogHandled(context.EventName, context.EventId, elapsedMs);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Handled {EventName} {EventId} in {ElapsedMs:0.0} ms.")]
    private partial void LogHandled(string eventName, Guid eventId, double elapsedMs);
}
