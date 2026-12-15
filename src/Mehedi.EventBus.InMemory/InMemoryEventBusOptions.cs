namespace Mehedi.EventBus.InMemory;

/// <summary>Configures the in-memory event bus.</summary>
public sealed class InMemoryEventBusOptions
{
    /// <summary>
    /// Gets or sets the maximum number of events waiting to be handled. When the queue is full,
    /// <see cref="IEventProducer.PublishAsync"/> waits for space (back-pressure).
    /// <see langword="null"/>, the default, means the queue is unbounded.
    /// </summary>
    public int? Capacity { get; set; }
}
