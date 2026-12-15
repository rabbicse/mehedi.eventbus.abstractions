# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

`Mehedi.EventBus.Abstractions` is a small .NET 10 class library published to NuGet. It defines broker-agnostic contracts for event-driven messaging; concrete broker integrations (Kafka, RabbitMQ, etc.) live in separate packages that reference this one and implement these interfaces. Keep this package free of broker-specific dependencies.

## Commands

```bash
dotnet restore
dotnet build --configuration Release --no-restore
dotnet test                                          # xunit.v3 on Microsoft.Testing.Platform (see global.json)
dotnet test -- --filter-method "*<TestName>*"        # single test
dotnet pack src/Mehedi.EventBus.Abstractions -c Release
```

Tests live in `tests/Mehedi.EventBus.Abstractions.Tests` (xunit.v3, AwesomeAssertions). Package versions are in `Directory.Packages.props`.

## Architecture

All public types are in namespace `Mehedi.EventBus` (note: not `Mehedi.EventBus.Abstractions`), in `src/Mehedi.EventBus.Abstractions/`:

- `IntegrationEvent` (`EventId`, `OccurredOnUtc`) plus `[EventName("svc.event.v1")]`. The wire name, never a .NET type name, identifies an event; `EventTypeRegistry` maps names to types.
- Publishing: `IEventPublisher`/`EventPublisher` serializes (`IEventSerializer`, System.Text.Json web defaults) via `EventMessageFactory` into an `OutgoingMessage` and hands it to the transport's `IEventProducer`. `IEventPublisher` is registered as a factory so consume-only services pass `ValidateOnBuild`.
- Consuming: transports call `IMessageDispatcher.DispatchAsync(IncomingMessage, consumerName, ct)`. `MessageDispatcher` opens one DI scope per message and runs `IConsumeFilter`s (first added is outermost) then every `IIntegrationEventHandler<T>`; returns `DispatchOutcome`.
- `EventHeaders` (standard header names), `TraceContext` (W3C) and `EventBusDiagnostics` (ActivitySource `Mehedi.EventBus`).
- `AddEventBus(bus => ...)` returns an `EventBusBuilder`; transport packages add extension methods on it (`AddKafka`, `AddOutbox`, ...).

Any change to these interfaces is a breaking change for downstream implementation packages.

## Release / versioning

Two release lines:
- `master` → 3.x, targets `net10.0`.
- `release/net8` → 1.x, targets `net8.0`; maintenance only. Its workflows trigger on `release/net8` instead of `master`. Port fixes there by cherry-picking; don't merge `master` into it.

On each branch, `.github/workflows/publish.yml` runs on every push to that branch that touches `src/Mehedi.EventBus.Abstractions/**`: it auto-bumps the build number in the `<Version>` element of the `.csproj`, commits that bump back to the branch as `github-actions`, then publishes to NuGet and tags `v<version>`. Consequently:
- Don't bump the third (patch) segment by hand, because the workflow increments it before every publish. Setting `2.1.0` therefore publishes `2.1.1`. Edit `<Version>` yourself only for major or minor changes.
- Expect a bot commit on the branch after merging source changes — pull before further work.

The root `README.md` is packed into the NuGet package (`PackageReadmeFile`), so it doubles as the nuget.org package page.
