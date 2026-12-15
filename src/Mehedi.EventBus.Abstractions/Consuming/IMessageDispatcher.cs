namespace Mehedi.EventBus;

/// <summary>What happened to a message.</summary>
public enum DispatchOutcome
{
    /// <summary>Its handlers ran.</summary>
    Handled,

    /// <summary>No <c>event-name</c> header, or a name this service has not registered. Skipped on purpose.</summary>
    UnknownEvent,

    /// <summary>A registered event with no handler in this service. Skipped.</summary>
    NoHandlers,
}

/// <summary>
/// Turns an incoming message into handler calls: finds the type by wire name, deserializes it, and runs the consume
/// filters and handlers in a new DI scope. Transports call it; it knows nothing about any broker.
/// </summary>
public interface IMessageDispatcher
{
    /// <exception cref="Exception">Whatever a filter or handler threw. The transport decides whether to retry.</exception>
    Task<DispatchOutcome> DispatchAsync(IncomingMessage message, string consumerName, CancellationToken cancellationToken);
}
