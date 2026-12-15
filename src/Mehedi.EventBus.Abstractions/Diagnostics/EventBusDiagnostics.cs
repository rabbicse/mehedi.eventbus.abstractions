using System.Diagnostics;

namespace Mehedi.EventBus.Diagnostics;

/// <summary>
/// The <see cref="ActivitySource"/> the event bus traces with. Subscribe to <see cref="SourceName"/> (for example
/// <c>tracing.AddSource(EventBusDiagnostics.SourceName)</c> in OpenTelemetry) to see publish and process spans.
/// </summary>
public static class EventBusDiagnostics
{
    public const string SourceName = "Mehedi.EventBus";

    public static ActivitySource ActivitySource { get; } =
        new(SourceName, typeof(EventBusDiagnostics).Assembly.GetName().Version?.ToString());
}
