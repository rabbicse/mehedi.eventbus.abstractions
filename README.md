# Mehedi.EventBus.Abstractions

[![NuGet](https://img.shields.io/nuget/v/Mehedi.EventBus.Abstractions)](https://www.nuget.org/packages/Mehedi.EventBus.Abstractions/)
[![NuGet downloads](https://img.shields.io/nuget/dt/Mehedi.EventBus.Abstractions)](https://www.nuget.org/packages/Mehedi.EventBus.Abstractions/)
[![Build and Test](https://github.com/rabbicse/mehedi.eventbus.abstractions/actions/workflows/build.yml/badge.svg)](https://github.com/rabbicse/mehedi.eventbus.abstractions/actions/workflows/build.yml)

Small, dependency-free contracts for event-driven .NET services. Write your integration events and handlers once, then run them on Apache Kafka, RabbitMQ or any other broker by switching the transport package.

- **No shared assemblies between services.** Producer and consumer agree on a versioned wire name such as `kyc.customer-created.v1`, not on a .NET type, so each service keeps its own copy of the contract.
- **Typed handlers.** Implement `IIntegrationEventHandler<TEvent>`. The transport resolves it from dependency injection, one scope per message.
- **Ordering where it matters.** Override `GetPartitionKey()` to return the aggregate id, and all events for that aggregate stay in order.
- **Ready for the transactional outbox.** `IIntegrationEventOutbox` stores events in the same transaction as your data, so an event is never published for a write that rolled back.
- **Built for .NET 10.** Event ids are time-ordered UUID v7 values, the package is AOT-compatible, and it ships XML docs, Source Link and symbols.

## Getting started

### 1. Install

```bash
dotnet add package Mehedi.EventBus.Abstractions
```

Then add a transport, for example [`Mehedi.EventBus.Kafka`](https://www.nuget.org/packages/Mehedi.EventBus.Kafka/), or implement `IEventProducer` for your own broker. The [in-memory example transport](https://github.com/rabbicse/mehedi.eventbus.abstractions/tree/master/examples/Mehedi.EventBus.Examples.InMemory) shows how, in under 200 lines.

### 2. Define an event

```csharp
using Mehedi.EventBus;

[IntegrationEventName("kyc.customer-created.v1")]
public sealed record CustomerCreatedEvent(Guid CustomerId, string FirstName, string LastName) : IntegrationEvent
{
    // Keep all events of one customer in order (same partition).
    public override Guid GetPartitionKey() => CustomerId;
}
```

Every event gets an `Id` (UUID v7) and a UTC `CreationDate` automatically. Neither `EventName` nor the partition key is written to the JSON payload.

### 3. Publish it

```csharp
app.MapPost("/customers", async (RegisterCustomer request, IEventProducer producer, CancellationToken ct) =>
{
    var customerId = Guid.CreateVersion7();
    await producer.PublishAsync(new CustomerCreatedEvent(customerId, request.FirstName, request.LastName), ct);
    return Results.Accepted($"/customers/{customerId}");
});
```

When the event goes with a database write, add it through `IIntegrationEventOutbox.Add(...)` before saving instead. Publishing straight after the save is a dual write: the event is lost if the process stops in between.

### 4. Handle it in another service

The consumer keeps its own copy of the contract with the same name, and only the fields it needs:

```csharp
[IntegrationEventName("kyc.customer-created.v1")]
public sealed record CustomerCreatedEvent(Guid CustomerId, string FirstName, string LastName) : IntegrationEvent;

public sealed class CustomerCreatedHandler(IKnownCustomers customers) : IIntegrationEventHandler<CustomerCreatedEvent>
{
    // Delivery is at least once: make the handler idempotent (an upsert here).
    public Task HandleAsync(CustomerCreatedEvent @event, CancellationToken cancellationToken) =>
        customers.UpsertAsync(@event.CustomerId, $"{@event.FirstName} {@event.LastName}", cancellationToken);
}
```

### 5. Register the handler with your transport

```csharp
// Kafka
builder.Services.AddKafkaConsumer(/* ... */).AddHandler<CustomerCreatedEvent, CustomerCreatedHandler>();

// In-memory example transport (samples and tests)
builder.Services.AddInMemoryEventBus().AddHandler<CustomerCreatedEvent, CustomerCreatedHandler>();
```

## Run the example

[`examples/Mehedi.EventBus.Examples.WebApi`](https://github.com/rabbicse/mehedi.eventbus.abstractions/tree/master/examples/Mehedi.EventBus.Examples.WebApi) is an ASP.NET Core minimal API with three parts in one process:

- a KYC "service" that publishes `kyc.customer-created.v1`;
- an ordering "service" that consumes it through its own contract copy and builds a read model;
- a notifications handler that consumes the same event independently.

```bash
git clone https://github.com/rabbicse/mehedi.eventbus.abstractions.git
cd mehedi.eventbus.abstractions
dotnet run --project examples/Mehedi.EventBus.Examples.WebApi
```

```bash
curl -X POST http://localhost:5080/kyc/customers -H "Content-Type: application/json" \
     -d '{"firstName":"Ada","lastName":"Lovelace","email":"ada@example.com"}'
curl http://localhost:5080/ordering/customers
```

The same requests are in [`Mehedi.EventBus.Examples.WebApi.http`](https://github.com/rabbicse/mehedi.eventbus.abstractions/blob/master/examples/Mehedi.EventBus.Examples.WebApi/Mehedi.EventBus.Examples.WebApi.http) for Visual Studio and VS Code.

## What's inside

| Type | Purpose |
|---|---|
| `IntegrationEvent` | Base record for events that cross service boundaries: `Id` (UUID v7), `CreationDate`, the wire `EventName` and an overridable `GetPartitionKey()`. |
| `IntegrationEventNameAttribute` | Gives an event a stable, versioned name, so producer and consumer don't share a .NET type. |
| `IntegrationEventName` | Resolves the wire name of an event type (cached). Transports use it for routing. |
| `IEventProducer` | Publishes an integration event. |
| `IIntegrationEventOutbox` | Stores an event with the business transaction, to be published afterwards (transactional outbox). |
| `IIntegrationEventHandler<TEvent>` | Handles one event type on the consuming side. The transport resolves it from DI. |
| `IEventConsumer` | Low-level, event-based consumer, kept for compatibility. Prefer typed handlers. |

## Naming events

- Use `<service>.<event>.v<version>`, for example `kyc.customer-created.v1`.
- A breaking change to the payload gets a new name (`.v2`). Publish both while consumers migrate.
- Without the attribute, the name is the class name, which breaks silently when someone renames the class.

## Versions

| Package version | Target framework | Branch |
|---|---|---|
| 2.x | .NET 10 | [`master`](https://github.com/rabbicse/mehedi.eventbus.abstractions/tree/master) |
| 1.x | .NET 8 | [`release/net8`](https://github.com/rabbicse/mehedi.eventbus.abstractions/tree/release/net8) |

Applications still on .NET 8 should stay on the 1.x line:

```bash
dotnet add package Mehedi.EventBus.Abstractions --version 1.*
```

**Upgrading from 1.x:** `Id` and `CreationDate` are now `init`-only, and new ids are UUID v7. Code that assigned them after construction should use an object initializer or a `with` expression. JSON deserialization works unchanged.

## Building from source

```bash
dotnet build
dotnet test
```

This requires the .NET 10 SDK.

## License

[GPL-3.0](https://github.com/rabbicse/mehedi.eventbus.abstractions/blob/master/LICENSE)

## References

- [eShop](https://github.com/dotnet/eShop/tree/main/src/EventBus)
- [SuperSafeBank](https://github.com/mizrael/SuperSafeBank)
