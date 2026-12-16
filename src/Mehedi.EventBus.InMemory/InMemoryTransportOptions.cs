namespace Mehedi.EventBus.InMemory;

/// <summary>Configures the in-memory transport.</summary>
public sealed class InMemoryTransportOptions
{
    /// <summary>
    /// Gets or sets the maximum number of messages waiting to be handled. When the queue is full,
    /// publishing waits for space (back-pressure). <see langword="null"/>, the default, means unbounded.
    /// </summary>
    public int? Capacity { get; set; }

    /// <summary>
    /// Gets or sets the consumer name passed to <see cref="IMessageDispatcher"/>, which shows up in
    /// traces as the consumer group. Defaults to <c>in-memory</c>.
    /// </summary>
    public string ConsumerName { get; set; } = "in-memory";
}
