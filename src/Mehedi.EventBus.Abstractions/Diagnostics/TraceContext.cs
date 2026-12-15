using System.Diagnostics;

namespace Mehedi.EventBus.Diagnostics;

/// <summary>Carries the W3C trace context through message headers, so one trace follows an event across services.</summary>
public static class TraceContext
{
    /// <summary>The <c>traceparent</c> and <c>tracestate</c> headers of <paramref name="activity"/> (empty when it is null or not W3C).</summary>
    public static IReadOnlyDictionary<string, string> ToHeaders(Activity? activity)
    {
        if (activity is null || activity.IdFormat != ActivityIdFormat.W3C || activity.Id is null)
        {
            return EmptyHeaders.Instance;
        }

        var headers = new Dictionary<string, string>(2) { [EventHeaders.TraceParent] = activity.Id };
        if (!string.IsNullOrEmpty(activity.TraceStateString))
        {
            headers[EventHeaders.TraceState] = activity.TraceStateString;
        }

        return headers;
    }

    /// <summary>Reads the remote parent context from <paramref name="headers"/>.</summary>
    public static bool TryGetParent(IReadOnlyDictionary<string, string> headers, out ActivityContext parent)
    {
        ArgumentNullException.ThrowIfNull(headers);
        parent = default;
        return headers.TryGetValue(EventHeaders.TraceParent, out var traceParent)
               && ActivityContext.TryParse(
                   traceParent,
                   headers.TryGetValue(EventHeaders.TraceState, out var traceState) ? traceState : null,
                   isRemote: true,
                   out parent);
    }
}
