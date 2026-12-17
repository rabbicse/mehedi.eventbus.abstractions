# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Two NuGet packages for event-driven .NET services. Both target `net8.0` and `net10.0`:

- `Mehedi.EventBus.Abstractions` (3.x): the broker-agnostic core. It covers events and wire names, the publisher, typed handlers, consume filters, the dispatcher and tracing. It may depend on `Microsoft.Extensions.*.Abstractions`, but never on a broker client.
- `Mehedi.EventBus.InMemory` (2.x): an in-process transport, and the reference for how transports work.

Other transports and companions live in separate repositories and build on the same API: `Mehedi.EventBus.Kafka` (3.x on NuGet; its `Directory.Packages.props` pins the Abstractions version) and `Mehedi.EventBus.Outbox` (on NuGet, with its own `IOutbox`; publishes on a `v*` tag push).

## Commands

```bash
dotnet build                                         # whole solution; analyzers run with warnings as errors
dotnet test                                          # xunit.v3 on Microsoft.Testing.Platform (see global.json)
dotnet test -- --filter-method "*<TestName>*"        # single test
dotnet pack src/Mehedi.EventBus.Abstractions -c Release
dotnet run --project examples/Mehedi.EventBus.Examples.WebApi   # http://localhost:5080, requests in the .http file
```

- **Package versions** live only in `Directory.Packages.props` (central package management). A `Version` on a `PackageReference` fails the build (NU1008). `Microsoft.Extensions.*` versions depend on the target: 8.0.x for `net8.0`, `$(ExtensionsVersion)` (10.0.x) otherwise. Update both groups together, and don't let a tool raise the `net8.0` ones to 10.0. That would push .NET 8 apps onto the 10.0 libraries and hide .NET 8 gaps, such as the 8.0 logging generator not seeing primary-constructor loggers.
- **Shared build settings** come from `Directory.Build.props`: `net10.0`, `AnalysisLevel=latest-recommended` and `TreatWarningsAsErrors`. `src/Directory.Build.props` and `tests/Directory.Build.props` switch packages and tests to `net8.0;net10.0`; examples stay on `net10.0`. `dotnet test` runs every test on both runtimes, so the .NET 8 runtime must be installed.
- **.NET 8 gaps:** APIs newer than .NET 8 need `#if NET9_0_OR_GREATER` with a fallback, as with `Guid.CreateVersion7` and the internal `UuidV7`. Build a project with `-f net8.0` to see only those errors.
- **Test projects** use `tests/Directory.Build.props`, which also relaxes the test-only rules (CA1707, CA1515, CA2263, xUnit1051).

## Architecture

All public types are in namespace `Mehedi.EventBus` (not `Mehedi.EventBus.Abstractions`).

- **Events.** An event is an `IntegrationEvent` (abstract record; `EventId` is a UUID v7 from the same instant as `OccurredOnUtc`) plus `[EventName("svc.event.v1")]`. The wire name, never a .NET type name, identifies an event. `EventTypeRegistry` maps each name to exactly one type per process, so one process can't register two contract types with the same name.
- **Publishing.** `IEventPublisher.PublishAsync(topic, key, event)` → `EventMessageFactory` → `IEventSerializer` (System.Text.Json web defaults, camelCase) → `OutgoingMessage` → the transport's `IEventProducer`. The key is the partition key. `IEventPublisher` is registered as a factory, so consume-only services pass `ValidateOnBuild`.
- **Consuming.** Transports build an `IncomingMessage` (standard `EventHeaders`) and call `IMessageDispatcher.DispatchAsync`. `MessageDispatcher` opens one DI scope per message, runs the `IConsumeFilter`s (the first added is the outermost) and then every `IIntegrationEventHandler<T>`, and returns a `DispatchOutcome`. Handler exceptions propagate, and the transport decides whether to retry.
- **Tracing.** `TraceContext` carries W3C headers, and `EventBusDiagnostics` provides the ActivitySource `Mehedi.EventBus`.
- **Registration.** `AddEventBus(bus => ...)` returns an `EventBusBuilder`. Transports are extension methods on it: `AddInMemory()`, `AddKafka()`.
- **The InMemory transport** is a channel-backed `IEventProducer` and a `BackgroundService` pump that feeds the dispatcher in publish order. `InMemoryMessagePump.ToIncoming` writes the same headers a broker transport would.

Any change to the public interfaces is a breaking change for downstream transport packages. Follow semver: don't remove a public type in a minor release; mark it `[Obsolete]` and remove it in the next major (as with `IIntegrationEventOutbox`, which goes in 4.0).

## Release / versioning

Release lines:
- `master` → Abstractions 3.x and InMemory 2.x, `net8.0` and `net10.0` (from Abstractions 3.2 and InMemory 2.1).
- `release/net8` → Abstractions 1.x (the old API), `net8.0`, maintenance only. New .NET 8 users should take 3.x. Its workflows trigger on `release/net8`. Port fixes there by cherry-picking; don't merge `master` into it.
- Abstractions 2.x and InMemory 1.x (the 2.x model on .NET 10) have no maintenance branch.

Each package has a workflow on `master`, triggered by changes under its `src/` folder: `publish.yml` for Abstractions and `publish-inmemory.yml` for InMemory.
- **Versioning:** a workflow publishes the csproj `<Version>` if nuget.org doesn't have it yet, otherwise the next patch. Only after a successful push does it commit the bump back and tag the release (`v<version>` or `inmemory-v<version>`). So set `<Version>` to the exact version you want for a new major or minor. Expect a bot commit after merging source changes, and pull before further work.
- **Dependencies:** InMemory references Abstractions as a project, which packs as a NuGet dependency on the Abstractions `<Version>`, so that version must be published too.
- **Publishing:** both workflows use nuget.org trusted publishing (`NuGet/login@v1`), with the `NUGET_USER` secret, the `nuget` environment, and one nuget.org policy per workflow file. Renaming a workflow file or the environment breaks publishing until the policy is updated.
- **What doesn't publish:** changes only to examples, tests, workflows or the READMEs.

The root `README.md` and `src/Mehedi.EventBus.InMemory/README.md` are packed into their packages and are the nuget.org pages, so keep their links absolute (GitHub URLs).
