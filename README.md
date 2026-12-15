[![Nuget](https://img.shields.io/nuget/v/Mehedi.EventBus.Abstractions)](https://www.nuget.org/packages/Mehedi.EventBus.Abstractions/)
[![Nuget](https://img.shields.io/nuget/dt/Mehedi.EventBus.Abstractions)](https://www.nuget.org/packages/Mehedi.EventBus.Abstractions/)

# Mehedi.EventBus.Abstractions

Broker-agnostic contracts for event-driven .NET 10 services: integration events with stable wire names, a publisher,
typed handlers, consume filters and a dispatcher. A transport package does the broker work:

| Package | What it adds |
|---|---|
| [Mehedi.EventBus.Kafka](https://github.com/rabbicse/mehedi.eventbus.kafka) | Apache Kafka producer and hosted consumers, retries, dead-letter topics |
| [Mehedi.EventBus.Outbox](https://github.com/rabbicse/mehedi.eventbus.outbox) | Transactional outbox and idempotent inbox on EF Core |

## Events

```csharp
using Mehedi.EventBus;

[EventName("kyc.customer-verified.v1")]
public sealed record CustomerVerified(Guid CustomerId) : IntegrationEvent;
```

`IntegrationEvent` gives every event an `EventId` and `OccurredOnUtc`. The `[EventName]` is what travels on the wire
(header `event-name`), never a .NET type name, so services in other languages, or with other class names, can read the
same topic. Version the name when the payload changes incompatibly. Payloads are System.Text.Json with web defaults
(camelCase).

## Registering

```csharp
builder.Services.AddEventBus(bus => bus
    .AddEvent<CustomerRegistered>()                          // publish only: register the name
    .AddHandler<CustomerVerified, OpenWalletHandler>()       // consume: registers the name and the handler
    .AddConsumeFilter<LoggingFilter>()                       // optional middleware around the handlers
    .AddKafka(builder.Configuration.GetSection("Kafka")));   // a transport
```

`AddEventsFromAssembly` and `AddHandlersFromAssembly` scan an assembly instead.

## Publishing

```csharp
await publisher.PublishAsync("kyc.customers", customer.Id.ToString(), new CustomerVerified(customer.Id), ct);
```

`IEventPublisher` sends straight to the broker. The key is the partition key, so events with the same key stay in
order. To publish exactly when a database change commits, stage the event with `IIntegrationEventOutbox` from
Mehedi.EventBus.Outbox instead.

## Handling

```csharp
public sealed class OpenWalletHandler(WalletDbContext db) : IIntegrationEventHandler<CustomerVerified>
{
    public async Task HandleAsync(CustomerVerified @event, ConsumeContext context, CancellationToken ct)
    {
        db.Wallets.Add(Wallet.Open(@event.CustomerId));
        await db.SaveChangesAsync(ct);
    }
}
```

The transport hands each message to `IMessageDispatcher`. It opens one DI scope per message, finds the event type by its
name, deserializes it, runs the consume filters (the first one added is the outermost) and then every handler for that
event. It returns `Handled`, `UnknownEvent` (no type registered for the name; the message is skipped) or `NoHandlers`.
Exceptions from handlers reach the transport, which decides whether to retry.

Delivery is at least once. Make handlers idempotent, or add the inbox from Mehedi.EventBus.Outbox.

A consume filter is middleware:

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

## Tracing

Publishing and consuming create activities on the `ActivitySource` named `Mehedi.EventBus`
(`EventBusDiagnostics.SourceName`) and carry the W3C trace context in the `traceparent` and `tracestate` headers:

```csharp
builder.Services.AddOpenTelemetry().WithTracing(t => t.AddSource(EventBusDiagnostics.SourceName));
```

## Writing a transport

Implement `IEventProducer.PublishAsync(OutgoingMessage, CancellationToken)`, and call
`IMessageDispatcher.DispatchAsync(IncomingMessage, consumerName, CancellationToken)` for each received message.
`EventHeaders` lists the standard header names.

## Versions

| Package version | Target framework | Branch |
|---|---|---|
| 3.x | net10.0 | `master` |
| 1.x | net8.0 | `release/net8` |

**3.0 is a breaking release.** It replaces the `IEventProducer`/`IEventConsumer` pair (events with `Id` and
`CreationDate`, .NET type names on the wire, an `EventReceived` callback) with the model above. Applications still on
.NET 8 should stay on 1.x:

```bash
dotnet add package Mehedi.EventBus.Abstractions --version 1.*
```

## References
- [eShop](https://github.com/dotnet/eShop/tree/main/src/EventBus)
- [SuperSafeBank](https://github.com/mizrael/SuperSafeBank)
