# Mehedi.EventBus.Abstractions

[![NuGet](https://img.shields.io/nuget/v/Mehedi.EventBus.Abstractions?logo=nuget)](https://www.nuget.org/packages/Mehedi.EventBus.Abstractions/)
[![NuGet downloads](https://img.shields.io/nuget/dt/Mehedi.EventBus.Abstractions)](https://www.nuget.org/packages/Mehedi.EventBus.Abstractions/)
[![Build and Test](https://github.com/rabbicse/mehedi.eventbus.abstractions/actions/workflows/build.yml/badge.svg)](https://github.com/rabbicse/mehedi.eventbus.abstractions/actions/workflows/build.yml)
![.NET 8 | 10](https://img.shields.io/badge/.NET-8%20%7C%2010-512BD4?logo=dotnet)
[![License: GPL v3](https://img.shields.io/badge/license-GPLv3-blue)](https://github.com/rabbicse/mehedi.eventbus.abstractions/blob/master/LICENSE)

**A small, broker-agnostic event bus core for .NET 8 and .NET 10.** Define integration events and typed handlers once, add middleware and tracing, and run it all over Apache Kafka or an in-memory transport. Your services stay independent of each other and of the broker.

```csharp
// Service A publishes a fact...
[EventName("orders.order-placed.v1")]
public sealed record OrderPlaced(Guid OrderId, decimal Total) : IntegrationEvent;

await publisher.PublishAsync("orders", orderId.ToString(), new OrderPlaced(orderId, 99.90m), ct);

// ...service B reacts to it, with its own copy of the contract.
public sealed class ReserveStock(IStock stock) : IIntegrationEventHandler<OrderPlaced>
{
    public Task HandleAsync(OrderPlaced e, ConsumeContext context, CancellationToken ct) =>
        stock.ReserveAsync(e.OrderId, ct);
}
```

## Contents

- [Why use it](#why-use-it)
- [Install](#install)
- [Quick start (5 minutes)](#quick-start-5-minutes)
- [Transports and companion packages](#transports-and-companion-packages)
- [Concepts](#concepts)
- [Recipes](#recipes)
- [Production checklist](#production-checklist)
- [Is it the right tool?](#is-it-the-right-tool)
- [Versions and upgrading](#versions-and-upgrading)
- [Contributing](#contributing)

## Why use it

- **Services don't share assemblies.** Events travel under a versioned wire name such as `orders.order-placed.v1` (the `event-name` header), never a .NET type name. Each service owns its copy of the contract, and services in other languages can read the same topic.
- **Typed handlers with DI.** Implement `IIntegrationEventHandler<TEvent>`; each message gets its own DI scope. No `switch` over event types.
- **Middleware for cross-cutting concerns.** Consume filters wrap every handler, for logging, metrics, inbox deduplication or tenant scoping.
- **Tracing built in.** Publishing and consuming create `Activity` spans and carry the W3C trace context across the broker, ready for OpenTelemetry.
- **Ordering where you need it.** The message key is the partition key: give an aggregate's events the same key and they stay in order.
- **One dispatcher for every transport.** Kafka and in-memory transports hand messages to the same `IMessageDispatcher`, so behaviour in tests matches production.
- **Built for .NET 8 and .NET 10 (both LTS).** Event ids are time-ordered UUID v7 values on both, which index well in outbox and inbox tables. The package ships with XML docs, Source Link and symbols.

## Install

```bash
dotnet add package Mehedi.EventBus.Abstractions   # events, publisher, handlers, dispatcher
dotnet add package Mehedi.EventBus.InMemory       # an in-process transport, to get going right away
```

Move to a broker later by swapping the transport; see [Transports and companion packages](#transports-and-companion-packages).

## Quick start (5 minutes)

A complete publish-and-consume flow in an ASP.NET Core app, using the in-memory transport.

**1. Define an event.** Records are a natural fit: immutable, with value equality.

```csharp
using Mehedi.EventBus;

[EventName("kyc.customer-created.v1")]
public sealed record CustomerCreatedEvent(Guid CustomerId, string FirstName, string LastName) : IntegrationEvent;
```

Every event gets an `EventId` (UUID v7) and an `OccurredOnUtc` automatically. Payloads are JSON (System.Text.Json, camelCase).

**2. Write a handler.** It's a plain class, resolved from DI.

```csharp
public sealed class CustomerCreatedHandler(ICustomerDirectory customers) : IIntegrationEventHandler<CustomerCreatedEvent>
{
    // Delivery is at least once, so make handlers idempotent (an upsert here).
    public Task HandleAsync(CustomerCreatedEvent @event, ConsumeContext context, CancellationToken ct) =>
        customers.UpsertAsync(@event.CustomerId, $"{@event.FirstName} {@event.LastName}", ct);
}
```

**3. Register the event bus, the handler and a transport.**

```csharp
builder.Services.AddScoped<ICustomerDirectory, CustomerDirectory>();
builder.Services
    .AddEventBus(bus => bus.AddHandler<CustomerCreatedEvent, CustomerCreatedHandler>())
    .AddInMemory();
```

**4. Publish from an endpoint.**

```csharp
app.MapPost("/customers", async (RegisterCustomer request, IEventPublisher publisher, CancellationToken ct) =>
{
    var customerId = Guid.CreateVersion7();
    await publisher.PublishAsync("kyc.customers", customerId.ToString(),
        new CustomerCreatedEvent(customerId, request.FirstName, request.LastName), ct);
    return Results.Accepted($"/customers/{customerId}");
});
```

**5. Run it.** The repository contains this flow as a ready-to-run app, with a consume filter and two handlers:

```bash
git clone https://github.com/rabbicse/mehedi.eventbus.abstractions.git
cd mehedi.eventbus.abstractions
dotnet run --project examples/Mehedi.EventBus.Examples.WebApi

curl -X POST http://localhost:5080/kyc/customers -H "Content-Type: application/json" \
     -d '{"firstName":"Ada","lastName":"Lovelace","email":"ada@example.com"}'
curl http://localhost:5080/ordering/customers
```

The [`.http` file](https://github.com/rabbicse/mehedi.eventbus.abstractions/blob/master/examples/Mehedi.EventBus.Examples.WebApi/Mehedi.EventBus.Examples.WebApi.http) has the same requests for Visual Studio and VS Code.

## Transports and companion packages

| Package | What it adds | Status |
|---|---|---|
| [`Mehedi.EventBus.InMemory`](https://github.com/rabbicse/mehedi.eventbus.abstractions/tree/master/src/Mehedi.EventBus.InMemory) | In-process transport for tests, local development and modular monoliths. Not durable. | [![NuGet](https://img.shields.io/nuget/v/Mehedi.EventBus.InMemory?logo=nuget)](https://www.nuget.org/packages/Mehedi.EventBus.InMemory/) |
| [`Mehedi.EventBus.Kafka`](https://github.com/rabbicse/mehedi.eventbus.kafka) | Apache Kafka producer and hosted consumers, retries, dead-letter topics. | [![NuGet](https://img.shields.io/nuget/v/Mehedi.EventBus.Kafka?logo=nuget)](https://www.nuget.org/packages/Mehedi.EventBus.Kafka/) 3.x works with this API; 2.x and older use the 1.x/2.x API. |
| [`Mehedi.EventBus.Outbox`](https://github.com/rabbicse/mehedi.eventbus.outbox) | Transactional outbox and idempotent inbox on EF Core (8 and 10). | [![NuGet](https://img.shields.io/nuget/v/Mehedi.EventBus.Outbox?logo=nuget)](https://www.nuget.org/packages/Mehedi.EventBus.Outbox/) |

### Write your own transport

A transport for RabbitMQ, Azure Service Bus, NATS or anything else does two things:

1. **Publish:** implement `IEventProducer.PublishAsync(OutgoingMessage, CancellationToken)`. Send `message.Payload` with `message.Key` as the partition or routing key, and write the `EventHeaders` (`event-name`, `event-id`, `occurred-on`) plus `message.Headers` (the trace context) as message headers.
2. **Consume:** for each received message, build an `IncomingMessage` and call `IMessageDispatcher.DispatchAsync(message, consumerName, ct)`. It returns `Handled`, `UnknownEvent` or `NoHandlers`, and throws when a handler fails, so your transport decides whether to retry or dead-letter.

[`Mehedi.EventBus.InMemory`](https://github.com/rabbicse/mehedi.eventbus.abstractions/tree/master/src/Mehedi.EventBus.InMemory) does both in under 150 lines, so use it as a template. Register your transport as an extension method on `EventBusBuilder`, like `AddInMemory()`.

## Concepts

### Registering

```csharp
builder.Services.AddEventBus(bus => bus
    .AddEvent<CustomerRegistered>()                          // publish only: register the name
    .AddHandler<CustomerVerified, OpenWalletHandler>()       // consume: registers the name and the handler
    .AddConsumeFilter<LoggingFilter>());                     // optional middleware around the handlers
```

`AddEventsFromAssembly` and `AddHandlersFromAssembly` scan an assembly instead. Each wire name maps to exactly one type per service. Registering two types under one name throws at startup.

### Dispatching

The transport hands each message to `IMessageDispatcher`. It opens one DI scope per message, finds the event type by its name, deserializes it, runs the consume filters (the first one added is the outermost) and then every handler for that event. Messages with a name this service doesn't know are skipped, so services can share a topic and each consume only the events it cares about.

### Consume filters

```csharp
public sealed class LoggingFilter(ILogger<LoggingFilter> logger) : IConsumeFilter
{
    public async Task InvokeAsync(ConsumeContext context, ConsumeDelegate next, CancellationToken ct)
    {
        logger.LogInformation("Handling {EventName} {EventId}", context.EventName, context.EventId);
        await next(context, ct);
    }
}
```

`ConsumeContext` carries the event, its name and id, the raw `IncomingMessage` (topic, key, headers, position) and the scoped `IServiceProvider`.

### Tracing

Publishing and consuming create activities on the `ActivitySource` named `Mehedi.EventBus` (`EventBusDiagnostics.SourceName`), and carry the W3C trace context in the `traceparent` and `tracestate` headers:

```csharp
builder.Services.AddOpenTelemetry().WithTracing(t => t.AddSource(EventBusDiagnostics.SourceName));
```

## Recipes

### Unit-test a handler

Handlers are plain classes, so test them directly. No broker or host is needed.

```csharp
var directory = new InMemoryCustomerDirectory();
var handler = new CustomerCreatedHandler(directory);

// This handler doesn't use the context, so the test doesn't build one.
await handler.HandleAsync(new CustomerCreatedEvent(id, "Ada", "Lovelace"), context: null!, CancellationToken.None);

Assert.Equal("Ada Lovelace", directory.Find(id)?.DisplayName);
```

### Integration-test the whole flow

Register `AddInMemory()` in a test host and publish through `IEventPublisher`. Messages go through the same dispatcher, filters and handlers as in production.

### Move from in-memory to Kafka

Install [`Mehedi.EventBus.Kafka`](https://www.nuget.org/packages/Mehedi.EventBus.Kafka/) and swap `AddInMemory()` for the Kafka producer and a consumer group. Events, handlers, filters and publishing code stay the same.

```csharp
builder.Services.AddEventBus(bus => bus
    .AddHandler<CustomerCreatedEvent, CustomerCreatedHandler>()
    .AddKafka(builder.Configuration.GetSection("Kafka"))   // { "BootstrapServers": "localhost:9092", "ClientId": "billing" }
    .AddKafkaConsumer(consumer =>
    {
        consumer.GroupId = "billing";
        consumer.Topics = ["kyc.customers"];
    }));
```

Kafka delivers at least once and retries failed messages before moving them to a dead-letter topic, so make handlers idempotent.

### Evolve an event without breaking consumers

1. Add optional fields freely. Consumers ignore JSON properties they don't know.
2. For a breaking change, create `orders.order-placed.v2` alongside v1, and publish both.
3. Move consumers to v2, then stop publishing v1.

## Production checklist

- [ ] Every event has an `[EventName("<service>.<event>.v<n>")]`.
- [ ] Handlers are idempotent: an upsert, or a check of `context.EventId` against already processed ids (an inbox).
- [ ] Events of one aggregate are published with the aggregate id as the key.
- [ ] Events that accompany a database write go through a transactional outbox, not a direct `PublishAsync`. [Mehedi.EventBus.Outbox](https://www.nuget.org/packages/Mehedi.EventBus.Outbox/) does this on EF Core: `IOutbox.Add(topic, key, @event)` before `SaveChanges`.
- [ ] The trace source `Mehedi.EventBus` is added to OpenTelemetry.
- [ ] Payloads carry facts and ids, not secrets or more personal data than the consumers need.

## Is it the right tool?

Use it when you want a **lightweight, broker-agnostic core** that you own: shared conventions for events across services, typed handlers, middleware and tracing, and a transport you pick or write yourself.

If you need sagas, scheduled messages and many transports out of the box, a full framework such as [MassTransit](https://masstransit.io/), [NServiceBus](https://particular.net/nservicebus), [Wolverine](https://wolverinefx.net/) or [CAP](https://cap.dotnetcore.xyz/) is a better fit.

## Versions and upgrading

| Package | Target | Branch | Model |
|---|---|---|---|
| **3.x** | .NET 8 and .NET 10 (from 3.2) | [`master`](https://github.com/rabbicse/mehedi.eventbus.abstractions/tree/master) | This README: `[EventName]`, `IEventPublisher`, `IMessageDispatcher`, filters, tracing. |
| 2.x | .NET 10 | none, superseded by 3.x | `[IntegrationEventName]`, `IEventProducer.PublishAsync(IntegrationEvent)`, `GetPartitionKey()`. |
| 1.x | .NET 8 | [`release/net8`](https://github.com/rabbicse/mehedi.eventbus.abstractions/tree/release/net8), maintenance only | Same model as 2.x, on .NET 8. |

```bash
dotnet add package Mehedi.EventBus.Abstractions                # .NET 8 or .NET 10: the 3.x API
dotnet add package Mehedi.EventBus.Abstractions --version 1.*   # .NET 8 code that still uses the 1.x API
```

**Upgrading to 3.0 (breaking):**

| 1.x / 2.x | 3.x |
|---|---|
| `[IntegrationEventName("x.v1")]` | `[EventName("x.v1")]`, plus registration with `AddEvent` or `AddHandler` |
| `IntegrationEvent.Id`, `CreationDate` | `EventId`, `OccurredOnUtc` (`IntegrationEvent` is now abstract) |
| `IEventProducer.PublishAsync(@event)` | `IEventPublisher.PublishAsync(topic, key, @event)` |
| `override GetPartitionKey()` | Pass the key to `PublishAsync` |
| `HandleAsync(@event, ct)` | `HandleAsync(@event, context, ct)` |
| `IEventConsumer.EventReceived` | Typed handlers, dispatched by the transport |
| PascalCase JSON payloads | camelCase JSON payloads (reading is case-insensitive) |

During a rolling upgrade, 1.x and 2.x consumers can't read 3.x messages, because property names and casing differ. Upgrade the consumers of a topic before, or together with, its producers.

## Contributing

Issues and pull requests are welcome, especially new transports, recipes and documentation fixes.

```bash
dotnet build   # .NET 10 SDK; tests run on .NET 8 and .NET 10, so install both runtimes
dotnet test    # xunit.v3 on Microsoft.Testing.Platform
```

If the package saves you time, **give the repository a star**. It helps other .NET developers find it.

## License

[GPL-3.0](https://github.com/rabbicse/mehedi.eventbus.abstractions/blob/master/LICENSE)

## Acknowledgements

The design builds on Microsoft's [eShop](https://github.com/dotnet/eShop/tree/main/src/EventBus) reference application and [SuperSafeBank](https://github.com/mizrael/SuperSafeBank).
