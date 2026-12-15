# Mehedi.EventBus.InMemory

[![NuGet](https://img.shields.io/nuget/v/Mehedi.EventBus.InMemory?logo=nuget)](https://www.nuget.org/packages/Mehedi.EventBus.InMemory/)

An in-process transport for [Mehedi.EventBus.Abstractions](https://www.nuget.org/packages/Mehedi.EventBus.Abstractions/). It publishes integration events and runs your typed `IIntegrationEventHandler<T>` handlers inside the same application.

Use it for **integration tests, local development, samples and modular monoliths**. When you need a real broker, swap it for a transport such as [Mehedi.EventBus.Kafka](https://www.nuget.org/packages/Mehedi.EventBus.Kafka/). Events and handlers stay the same.

```bash
dotnet add package Mehedi.EventBus.InMemory
```

## Usage

```csharp
using Mehedi.EventBus;

[IntegrationEventName("kyc.customer-created.v1")]
public sealed record CustomerCreatedEvent(Guid CustomerId, string Name) : IntegrationEvent;

public sealed class CustomerCreatedHandler(ILogger<CustomerCreatedHandler> logger)
    : IIntegrationEventHandler<CustomerCreatedEvent>
{
    public Task HandleAsync(CustomerCreatedEvent @event, CancellationToken cancellationToken)
    {
        logger.LogInformation("Customer {Name} created", @event.Name);
        return Task.CompletedTask;
    }
}
```

```csharp
builder.Services.AddInMemoryEventBus()
    .AddHandler<CustomerCreatedEvent, CustomerCreatedHandler>();

// Anywhere in the app:
await producer.PublishAsync(new CustomerCreatedEvent(Guid.CreateVersion7(), "Ada Lovelace"), ct);
```

## How it behaves

- **Routed by wire name.** A handler receives every event whose `[IntegrationEventName]` matches its own event type, even when publisher and handler use different classes. Each event goes through a JSON round trip, just as it would over a broker.
- **Several handlers per event.** Each handler runs in its own DI scope, in registration order.
- **Failures are isolated.** An exception from a handler is logged and doesn't stop the other handlers or the bus.
- **Asynchronous.** `PublishAsync` returns once the event is queued; a hosted service handles it in the background. Set `AddInMemoryEventBus(o => o.Capacity = 1000)` to make publishers wait when the queue is full.
- **Not durable.** Queued events are lost when the process stops. For events that must survive restarts or reach other services, use a broker transport and the transactional outbox.

Requires .NET 10 and Mehedi.EventBus.Abstractions 2.x. Source, examples and docs: https://github.com/rabbicse/mehedi.eventbus.abstractions
