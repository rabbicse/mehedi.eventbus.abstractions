# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

`Mehedi.EventBus.Abstractions` is a small .NET 10 class library published to NuGet. It defines broker-agnostic contracts for event-driven messaging. Concrete broker integrations (for example `Mehedi.EventBus.Kafka`, in a separate repository) reference this package and implement its interfaces. Keep it free of broker-specific dependencies.

## Commands

```bash
dotnet restore
dotnet build --configuration Release --no-restore
dotnet test                                          # xunit.v3 on Microsoft.Testing.Platform (see global.json)
dotnet test -- --filter-method "*<TestName>*"        # single test
dotnet pack src/Mehedi.EventBus.Abstractions -c Release
dotnet run --project examples/Mehedi.EventBus.Examples.WebApi
```

Tests live in `tests/Mehedi.EventBus.Abstractions.Tests` (xunit.v3, AwesomeAssertions). Package versions are in `Directory.Packages.props`.

## Architecture

All public types are in namespace `Mehedi.EventBus` (not `Mehedi.EventBus.Abstractions`), in `src/Mehedi.EventBus.Abstractions/`.

- `IntegrationEvent` (`EventId`, `OccurredOnUtc`) plus `[EventName("svc.event.v1")]`. The wire name, never a .NET type name, identifies an event; `EventTypeRegistry` maps names to types.
- Publishing: `IEventPublisher`/`EventPublisher` serializes (`IEventSerializer`, System.Text.Json web defaults) via `EventMessageFactory` into an `OutgoingMessage` and hands it to the transport's `IEventProducer`. `IEventPublisher` is registered as a factory so consume-only services pass `ValidateOnBuild`.
- Consuming: transports call `IMessageDispatcher.DispatchAsync(IncomingMessage, consumerName, ct)`. `MessageDispatcher` opens one DI scope per message and runs `IConsumeFilter`s (first added is outermost) then every `IIntegrationEventHandler<T>`; returns `DispatchOutcome`.
- `EventHeaders` (standard header names), `TraceContext` (W3C) and `EventBusDiagnostics` (ActivitySource `Mehedi.EventBus`).
- `AddEventBus(bus => ...)` returns an `EventBusBuilder`; transport packages add extension methods on it (`AddKafka`, `AddOutbox`, ...).

Any change to the public interfaces is a breaking change for downstream transport packages.

## Release / versioning

Two release lines:
- `master` → 3.x, targets `net10.0`.
- `release/net8` → 1.x, targets `net8.0`; maintenance only. Its workflows trigger on `release/net8` instead of `master`. Port fixes there by cherry-picking; don't merge `master` into it.

On `master`, `.github/workflows/publish.yml` runs on every push that touches `src/Mehedi.EventBus.Abstractions/**`. It bumps the third segment of `<Version>` in the `.csproj` (`3.0.0` → `3.0.1`), tests, packs and pushes to NuGet. Only after a successful push does it commit the bump back to `master` and tag `v<version>`. Consequently:
- Don't bump the third segment by hand. Edit `<Version>` yourself only for major or minor changes; setting `3.1.0` publishes `3.1.1`.
- Expect a bot commit on `master` after merging source changes. Pull before further work.
- Changes only to examples, tests, workflows or the README don't publish.
- It uses nuget.org trusted publishing (OIDC through `NuGet/login@v1`), not a stored API key. It depends on the `NUGET_USER` repo secret (the nuget.org profile name), the `nuget` GitHub environment, and a nuget.org policy for workflow file `publish.yml`. Renaming the file or the environment breaks publishing until the policy is updated.

The root `README.md` is packed into the NuGet package and is the nuget.org package page, so keep its links absolute (GitHub URLs); relative links break on nuget.org.
