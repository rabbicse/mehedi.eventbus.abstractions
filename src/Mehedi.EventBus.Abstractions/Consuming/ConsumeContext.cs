namespace Mehedi.EventBus;

/// <summary>Everything about the message being handled.</summary>
public sealed class ConsumeContext
{
    /// <summary>The message as the broker delivered it.</summary>
    public required IncomingMessage Message { get; init; }

    /// <summary>The consumer handling it (the consumer group, for Kafka). Inboxes are kept per consumer.</summary>
    public required string ConsumerName { get; init; }

    /// <summary>The event's wire name.</summary>
    public required string EventName { get; init; }

    /// <summary>The deserialized event.</summary>
    public required IntegrationEvent Event { get; init; }

    /// <summary>The services of this message's scope.</summary>
    public required IServiceProvider Services { get; init; }

    /// <summary>The event's id.</summary>
    public Guid EventId => Event.EventId;
}

/// <summary>The rest of the consume pipeline.</summary>
public delegate Task ConsumeDelegate(ConsumeContext context, CancellationToken cancellationToken);

/// <summary>
/// Runs around the handlers of every message, like middleware. The first filter registered is the outermost.
/// The inbox in Mehedi.EventBus.Outbox is one.
/// </summary>
public interface IConsumeFilter
{
    Task InvokeAsync(ConsumeContext context, ConsumeDelegate next, CancellationToken cancellationToken);
}
