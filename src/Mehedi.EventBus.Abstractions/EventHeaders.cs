namespace Mehedi.EventBus;

/// <summary>The message headers every transport writes and reads.</summary>
public static class EventHeaders
{
    /// <summary>The event's wire name (see <see cref="EventNameAttribute"/>).</summary>
    public const string EventName = "event-name";

    /// <summary>The event id, as a 36-character GUID.</summary>
    public const string EventId = "event-id";

    /// <summary>When the event happened, as an ISO 8601 UTC timestamp.</summary>
    public const string OccurredOn = "occurred-on";

    /// <summary>The W3C trace context of the operation that raised the event.</summary>
    public const string TraceParent = "traceparent";

    /// <summary>The W3C trace state that goes with <see cref="TraceParent"/>.</summary>
    public const string TraceState = "tracestate";
}
