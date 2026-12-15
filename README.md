# Mehedi.EventBus.Abstractions

[![NuGet](https://img.shields.io/nuget/v/Mehedi.EventBus.Abstractions?logo=nuget)](https://www.nuget.org/packages/Mehedi.EventBus.Abstractions/)
[![NuGet downloads](https://img.shields.io/nuget/dt/Mehedi.EventBus.Abstractions)](https://www.nuget.org/packages/Mehedi.EventBus.Abstractions/)
[![Build and Test](https://github.com/rabbicse/mehedi.eventbus.abstractions/actions/workflows/build.yml/badge.svg)](https://github.com/rabbicse/mehedi.eventbus.abstractions/actions/workflows/build.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![.NET 8](https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet)
[![License: GPL v3](https://img.shields.io/badge/license-GPLv3-blue)](https://github.com/rabbicse/mehedi.eventbus.abstractions/blob/master/LICENSE)

**A small set of contracts for event-driven .NET services.** Define your integration events and handlers once, and run them over Apache Kafka, RabbitMQ or an in-memory bus. Your services stay independent of each other and of the broker.

```csharp
// Service A publishes a fact...
[IntegrationEventName("orders.order-placed.v1")]
public sealed record OrderPlaced(Guid OrderId, decimal Total) : IntegrationEvent
{
    public override Guid GetPartitionKey() => OrderId;      // per-order ordering
}

await producer.PublishAsync(new OrderPlaced(orderId, 99.90m), ct);

// ...service B reacts to it, with its own copy of the contract.
public sealed class ReserveStock(IStock stock) : IIntegrationEventHandler<OrderPlaced>
{
    public Task HandleAsync(OrderPlaced e, CancellationToken ct) => stock.ReserveAsync(e.OrderId, ct);
}
```

No configuration and no runtime dependencies: the whole API is seven small types.

## Contents

- [Why use it](#why-use-it)
- [Install](#install)
- [Quick start (5 minutes)](#quick-start-5-minutes)
- [Choose a transport](#choose-a-transport)
- [Integration recipes](#integration-recipes)
- [Production checklist](#production-checklist)
- [API at a glance](#api-at-a-glance)
- [Is it the right tool?](#is-it-the-right-tool)
- [Versions and .NET support](#versions-and-net-support)
- [Contributing](#contributing)

## Why use it

- **Services don't share assemblies.** Producer and consumer agree on a versioned wire name such as `orders.order-placed.v1`, not on a .NET type. Each service owns its copy of the contract, so renaming or moving a class can't break another team's service.
- **Typed handlers with DI.** Implement `IIntegrationEventHandler<TEvent>`; the transport resolves it with its dependencies, one scope per message. No `switch` over event types.
- **Ordering where you need it.** Return the aggregate id from `GetPartitionKey()`, and every event for that aggregate goes to the same partition, in order.
- **No lost events.** `IIntegrationEventOutbox` lets you save events in the same transaction as your data (the transactional outbox pattern) instead of risking a dual write.
- **Built for .NET 10.** Event ids are time-ordered UUID v7 values, which index well in outbox and inbox tables. The package is AOT-compatible, has no dependencies, and ships with XML docs, Source Link and symbols.
- **Broker-agnostic.** Switch from an in-memory bus in tests to Kafka in production without touching events or handlers.

## Install

```bash
dotnet add package Mehedi.EventBus.Abstractions   # the contracts
dotnet add package Mehedi.EventBus.InMemory       # an in-process transport, to get going right away
```

Move to a broker later by swapping the transport; see [Choose a transport](#choose-a-transport).

## Quick start (5 minutes)

This walks through a complete publish-and-consume flow in an ASP.NET Core app, using the [`Mehedi.EventBus.InMemory`](https://www.nuget.org/packages/Mehedi.EventBus.InMemory/) transport.

**1. Define an event.** Records are a natural fit: immutable, with value equality.

```csharp
using Mehedi.EventBus;

[IntegrationEventName("kyc.customer-created.v1")]
public sealed record CustomerCreatedEvent(Guid CustomerId, string FirstName, string LastName) : IntegrationEvent
{
    public override Guid GetPartitionKey() => CustomerId;
}
```

Every event gets an `Id` (UUID v7) and a UTC `CreationDate` automatically. Neither `EventName` nor the partition key goes into the JSON payload.

**2. Write a handler.** It's a plain class, resolved from DI.

```csharp
public sealed class CustomerCreatedHandler(ICustomerDirectory customers) : IIntegrationEventHandler<CustomerCreatedEvent>
{
    // Delivery is at least once, so make handlers idempotent (an upsert here).
    public Task HandleAsync(CustomerCreatedEvent @event, CancellationToken cancellationToken) =>
        customers.UpsertAsync(@event.CustomerId, $"{@event.FirstName} {@event.LastName}", cancellationToken);
}
```

**3. Register the transport and the handler.**

```csharp
builder.Services.AddScoped<ICustomerDirectory, CustomerDirectory>();
builder.Services.AddInMemoryEventBus()
    .AddHandler<CustomerCreatedEvent, CustomerCreatedHandler>();
```

**4. Publish from an endpoint.**

```csharp
app.MapPost("/customers", async (RegisterCustomer request, IEventProducer producer, CancellationToken ct) =>
{
    var customerId = Guid.CreateVersion7();
    await producer.PublishAsync(new CustomerCreatedEvent(customerId, request.FirstName, request.LastName), ct);
    return Results.Accepted($"/customers/{customerId}");
});
```

**5. Run it.** The repository contains this flow as a ready-to-run app:

```bash
git clone https://github.com/rabbicse/mehedi.eventbus.abstractions.git
cd mehedi.eventbus.abstractions
dotnet run --project examples/Mehedi.EventBus.Examples.WebApi

curl -X POST http://localhost:5080/kyc/customers -H "Content-Type: application/json" \
     -d '{"firstName":"Ada","lastName":"Lovelace","email":"ada@example.com"}'
curl http://localhost:5080/ordering/customers
```

The example has a KYC "service" that publishes, an ordering "service" that consumes the event through its own copy of the contract, and a notifications handler that consumes the same event independently. Its [`.http` file](https://github.com/rabbicse/mehedi.eventbus.abstractions/blob/master/examples/Mehedi.EventBus.Examples.WebApi/Mehedi.EventBus.Examples.WebApi.http) has the requests ready for Visual Studio and VS Code.

## Choose a transport

| Transport | Package | Status |
|---|---|---|
| Apache Kafka | [![NuGet](https://img.shields.io/nuget/v/Mehedi.EventBus.Kafka?logo=nuget)](https://www.nuget.org/packages/Mehedi.EventBus.Kafka/) [`Mehedi.EventBus.Kafka`](https://github.com/rabbicse/mehedi.eventbus.kafka) | Implements `IEventProducer` and `IEventConsumer`. |
| In-process | [![NuGet](https://img.shields.io/nuget/v/Mehedi.EventBus.InMemory?logo=nuget)](https://www.nuget.org/packages/Mehedi.EventBus.InMemory/) [`Mehedi.EventBus.InMemory`](https://github.com/rabbicse/mehedi.eventbus.abstractions/tree/master/src/Mehedi.EventBus.InMemory) | Typed handlers, name-based routing, one DI scope per handler. For tests, local development and modular monoliths. Not durable. |
| Your broker | Implement the interfaces | See [Write your own transport](#write-your-own-transport). |

> **Kafka today:** `Mehedi.EventBus.Kafka` 2.0.x routes messages by .NET type name and delivers them through `IEventConsumer.EventReceived`, so producer and consumer share a contracts assembly. Typed handlers and wire names are not in a Kafka release yet.

### Write your own transport

A transport for RabbitMQ, Azure Service Bus, NATS or anything else follows the same steps. [`Mehedi.EventBus.InMemory`](https://github.com/rabbicse/mehedi.eventbus.abstractions/tree/master/src/Mehedi.EventBus.InMemory) does all of them in under 250 lines, so use it as a template:

1. **Publish:** implement `IEventProducer`. Serialize the event with its runtime type (`JsonSerializer.Serialize(e, e.GetType())`), send `e.EventName` as a header and `e.GetPartitionKey()` as the message or routing key.
2. **Register:** for each `AddHandler<TEvent, THandler>()`, map `IntegrationEventName.Of<TEvent>()` to a delegate that deserializes into `TEvent` and calls the handler. Building this generic delegate once at registration avoids reflection on every message.
3. **Dispatch:** for each received message, look up the handlers by the name header and invoke each in its own DI scope (`IServiceScopeFactory.CreateAsyncScope()`).
4. **Fail safely:** treat an exception from `HandleAsync` as "not handled", then retry and finally dead-letter, without stopping the consumer loop.

## Integration recipes

### Unit-test a handler

Handlers are plain classes, so test them directly. No broker or host is needed.

```csharp
[Fact]
public async Task Registers_the_customer()
{
    var directory = new InMemoryCustomerDirectory();
    var handler = new CustomerCreatedHandler(directory);

    await handler.HandleAsync(new CustomerCreatedEvent(id, "Ada", "Lovelace"), CancellationToken.None);

    Assert.Equal("Ada Lovelace", directory.Find(id)?.DisplayName);
}
```

### Assert what an endpoint publishes

Swap in a fake `IEventProducer` that records the events:

```csharp
public sealed class RecordingProducer : IEventProducer
{
    public List<IntegrationEvent> Published { get; } = [];

    public Task<bool> PublishAsync(IntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        Published.Add(@event);
        return Task.FromResult(true);
    }
}
```

### Save events with your data (transactional outbox)

Calling `PublishAsync` right after `SaveChangesAsync` is a dual write: if the process stops in between, the event is lost. Implement `IIntegrationEventOutbox` to store the event in the same transaction, and let a background relay publish the stored rows. For example, with EF Core:

```csharp
public sealed class EfCoreOutbox(AppDbContext db) : IIntegrationEventOutbox
{
    public void Add(IntegrationEvent e) => db.OutboxMessages.Add(new OutboxMessage
    {
        Id = e.Id,                                           // UUID v7: inserts stay in index order
        EventName = e.EventName,
        PartitionKey = e.GetPartitionKey(),
        Payload = JsonSerializer.Serialize(e, e.GetType()),
        CreatedAt = e.CreationDate,
    });
}

// Application code: one transaction for the customer and its event.
db.Customers.Add(customer);
outbox.Add(new CustomerCreatedEvent(customer.Id, customer.FirstName, customer.LastName));
await db.SaveChangesAsync(ct);
```

### Evolve an event without breaking consumers

1. Add optional fields freely. Consumers ignore JSON properties they don't know.
2. For a breaking change, create `orders.order-placed.v2` alongside v1, and publish both.
3. Move consumers to v2, then stop publishing v1.

## Production checklist

- [ ] Every event has an `[IntegrationEventName("<service>.<event>.v<n>")]`. Without one, the name is the class name, which changes silently on a rename.
- [ ] Handlers are idempotent: an upsert, or a check of `@event.Id` against already processed ids. Brokers deliver at least once.
- [ ] Events for one aggregate override `GetPartitionKey()` to return the aggregate id.
- [ ] Events that accompany a database write go through `IIntegrationEventOutbox`, not a direct `PublishAsync`.
- [ ] Payloads carry facts and ids, not secrets or more personal data than the consumers need.

## API at a glance

| Type | Purpose |
|---|---|
| `IntegrationEvent` | Base record: `Id` (UUID v7), `CreationDate` (UTC), wire `EventName`, overridable `GetPartitionKey()`. |
| `IntegrationEventNameAttribute` | Gives an event a stable, versioned wire name. |
| `IntegrationEventName` | Resolves the wire name of an event type (cached); used by transports for routing. |
| `IEventProducer` | Publishes an event; returns `true` when the broker accepted it. |
| `IIntegrationEventOutbox` | Stores an event with the business transaction, to be published afterwards. |
| `IIntegrationEventHandler<TEvent>` | Handles one event type; resolved from DI by the transport. |
| `IEventConsumer` | Low-level, callback-style consumer, kept for compatibility. Prefer typed handlers. |

All types are in the `Mehedi.EventBus` namespace and have XML documentation, so IntelliSense explains them as you type.

## Is it the right tool?

Use it when you want **lightweight, broker-agnostic contracts** that you own: a shared vocabulary for events across services, with a transport you pick or write yourself.

If you need sagas, scheduled messages, built-in retry policies and many transports out of the box, a full framework such as [MassTransit](https://masstransit.io/), [NServiceBus](https://particular.net/nservicebus), [Wolverine](https://wolverinefx.net/) or [CAP](https://cap.dotnetcore.xyz/) is a better fit.

## Versions and .NET support

| Package | Target | Branch | Highlights |
|---|---|---|---|
| **2.x** | .NET 10 | [`master`](https://github.com/rabbicse/mehedi.eventbus.abstractions/tree/master) | UUID v7 ids, `init`-only identity, AOT-compatible, Source Link and symbols. |
| **1.1.x** | .NET 8 | [`release/net8`](https://github.com/rabbicse/mehedi.eventbus.abstractions/tree/release/net8) | Typed handlers, wire names, partition keys and outbox, on .NET 8. |

```bash
dotnet add package Mehedi.EventBus.Abstractions --version 1.*   # .NET 8 applications
```

**Upgrading from 1.x to 2.x:** retarget to .NET 10. `Id` and `CreationDate` are now `init`-only, so set them in an object initializer or a `with` expression instead of assigning them later. JSON deserialization works unchanged.

## Contributing

Issues and pull requests are welcome, especially new transports, recipes and documentation fixes.

```bash
dotnet build   # .NET 10 SDK; analyzers run with warnings as errors
dotnet test
```

If the package saves you time, **give the repository a star**. It helps other .NET developers find it.

## License

[GPL-3.0](https://github.com/rabbicse/mehedi.eventbus.abstractions/blob/master/LICENSE)

## Acknowledgements

The `IntegrationEvent` design builds on Microsoft's [eShop](https://github.com/dotnet/eShop/tree/main/src/EventBus) reference application and [SuperSafeBank](https://github.com/mizrael/SuperSafeBank).
