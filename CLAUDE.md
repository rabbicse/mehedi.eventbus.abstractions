# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

`Mehedi.EventBus.Abstractions` is a small .NET 10 class library published to NuGet. It defines broker-agnostic contracts for event-driven messaging. Concrete broker integrations (for example `Mehedi.EventBus.Kafka`, in a separate repository) reference this package and implement its interfaces. Keep this package free of dependencies; it currently has none.

## Commands

```bash
dotnet build                                              # whole solution: library, tests, examples
dotnet test                                               # CI adds: --collect:"XPlat Code Coverage" --logger trx --logger GitHubActions
dotnet test --filter "FullyQualifiedName~<TestName>"      # single test
dotnet pack src/Mehedi.EventBus.Abstractions -c Release   # .nupkg + .snupkg
dotnet run --project examples/Mehedi.EventBus.Examples.WebApi   # http://localhost:5080, requests in the .http file
```

`Directory.Build.props` applies to every project: `net10.0`, nullable, `AnalysisLevel=latest-recommended` and `TreatWarningsAsErrors`, so analyzer findings fail the build. CA1716 and CA1711 are suppressed on purpose (the `@event` parameters and `*EventHandler` names are public API).

## Architecture

All public types are in namespace `Mehedi.EventBus` (not `Mehedi.EventBus.Abstractions`), in `src/Mehedi.EventBus.Abstractions/`.

- **Contracts are matched by wire name, not by .NET type.** `IntegrationEvent.EventName` comes from `[IntegrationEventName("svc.event.v1")]`, or from the class name if the attribute is missing, through the cached `IntegrationEventName.Of(Type)`. Producer and consumer each define their own record with the same name. Transports route by that name and deserialize into the consumer's type.
- `IntegrationEvent` sets `Id` (UUID v7, from the same instant as `CreationDate`) in its constructor. Both properties are `init` plus `[JsonInclude]`. `EventName` is `[JsonIgnore]`, and the partition key is a method (`GetPartitionKey()`), so neither ends up in the payload. Keep it that way.
- Producing: `IEventProducer.PublishAsync` sends immediately, while `IIntegrationEventOutbox.Add` stores the event for the transactional outbox (implemented elsewhere, for EF Core).
- Consuming: transports resolve `IIntegrationEventHandler<TEvent>` from DI. `IEventConsumer`, which raises C# events, is the legacy low-level API and is kept for compatibility.
- `src/Mehedi.EventBus.InMemory` is a second NuGet package: an in-process transport and the reference for how real transports work. It uses a JSON envelope with the name and the partition key, a registry of generic delegates keyed by wire name, and dispatch in one DI scope per handler. It uses reflection-based System.Text.Json, so it is deliberately not marked AOT-compatible. It references Abstractions as a project, which packs as a NuGet dependency on the Abstractions `<Version>` in its csproj, so that version must already be on nuget.org. `examples/Mehedi.EventBus.Examples.WebApi` uses it.

Any change to the public interfaces is a breaking change for downstream transport packages.

## Release / versioning

Two release lines:
- `master` → 2.x, targets `net10.0`.
- `release/net8` → 1.x, targets `net8.0`, maintenance only. Its workflows trigger on `release/net8` instead of `master`, and it still uses the older publish workflow. Port fixes there by cherry-picking; don't merge `master` into it.

On `master`, `.github/workflows/publish.yml` runs on every push that touches `src/Mehedi.EventBus.Abstractions/**`. It bumps the third segment of `<Version>` in the `.csproj` (`2.0.0` → `2.0.1`), tests, packs and pushes to NuGet. Only after a successful push does it commit the bump back to `master` and tag `v<version>`. Consequently:
- Don't bump the third segment by hand. Edit `<Version>` yourself only for major or minor changes; setting `2.1.0` publishes `2.1.1`.
- Expect a bot commit on `master` after merging source changes. Pull before further work.
- Changes only to examples, tests, workflows or the README don't publish.
- `Mehedi.EventBus.InMemory` has its own workflow, `publish-inmemory.yml`, triggered by `src/Mehedi.EventBus.InMemory/**`. It publishes the csproj `<Version>` as-is if nuget.org doesn't have it yet, otherwise the next patch, and tags `inmemory-v<version>`. Its trusted publishing policy is separate (workflow file `publish-inmemory.yml`).
- It uses nuget.org trusted publishing (OIDC through `NuGet/login@v1`), not a stored API key. It depends on the `NUGET_USER` repo secret (the nuget.org profile name), the `nuget` GitHub environment, and a nuget.org policy for workflow file `publish.yml`. Renaming the file or the environment breaks publishing until the policy is updated.

The root `README.md` is packed into the NuGet package and is the nuget.org package page, so keep its links absolute (GitHub URLs); relative links break on nuget.org.
