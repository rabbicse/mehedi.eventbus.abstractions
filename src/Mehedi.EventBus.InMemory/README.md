# Mehedi.EventBus.InMemory

[![NuGet](https://img.shields.io/nuget/v/Mehedi.EventBus.InMemory?logo=nuget)](https://www.nuget.org/packages/Mehedi.EventBus.InMemory/)

An in-process transport for [Mehedi.EventBus.Abstractions](https://www.nuget.org/packages/Mehedi.EventBus.Abstractions/). It publishes integration events and runs your typed handlers and consume filters inside the same application, through the same `IMessageDispatcher` that broker transports use.

Use it for **integration tests, local development, samples and modular monoliths**. When you need a real broker, swap `AddInMemory()` for a broker transport such as Kafka. Events, handlers and filters stay the same.

```bash
dotnet add package Mehedi.EventBus.InMemory
```

## Usage

```csharp
using Mehedi.EventBus;

[EventName("kyc.customer-created.v1")]
public sealed record CustomerCreatedEvent(Guid CustomerId, string Name) : IntegrationEvent;

public sealed class CustomerCreatedHandler(ILogger<CustomerCreatedHandler> logger)
    : IIntegrationEventHandler<CustomerCreatedEvent>
{
    public Task HandleAsync(CustomerCreatedEvent @event, ConsumeContext context, CancellationToken cancellationToken)
    {
        logger.LogInformation("Customer {Name} created ({EventId})", @event.Name, context.EventId);
        return Task.CompletedTask;
    }
}
```

```csharp
builder.Services
    .AddEventBus(bus => bus.AddHandler<CustomerCreatedEvent, CustomerCreatedHandler>())
    .AddInMemory();

// Anywhere in the app:
await publisher.PublishAsync("kyc.customers", customerId.ToString(), new CustomerCreatedEvent(customerId, "Ada Lovelace"), ct);
```

## How it behaves

- **Same path as a broker.** Each event is serialized and gets the standard headers (`event-name`, `event-id`, `occurred-on`, trace context). Then it goes through `IMessageDispatcher`: one DI scope per message, consume filters, then every handler.
- **In order, one at a time.** Messages are handled in publish order, whatever their topic.
- **Failures are isolated.** An exception from a handler is logged and the message is dropped. The bus keeps running.
- **Asynchronous.** `PublishAsync` returns once the message is queued. Use `AddInMemory(o => o.Capacity = 1000)` to make publishers wait when the queue is full.
- **Not durable.** Queued messages are lost when the process stops. For events that must survive restarts or reach other services, use a broker transport and a transactional outbox.

## Versions

| Mehedi.EventBus.InMemory | Mehedi.EventBus.Abstractions |
|---|---|
| 2.x | 3.x (this README) |
| 1.x | 2.x (`AddInMemoryEventBus().AddHandler<TEvent, THandler>()`) |

Supports .NET 8 and .NET 10. Source, examples and docs: https://github.com/rabbicse/mehedi.eventbus.abstractions
