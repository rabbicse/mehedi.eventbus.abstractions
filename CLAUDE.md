# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

`Mehedi.EventBus.Abstractions` is a small .NET 10 class library published to NuGet. It defines broker-agnostic contracts for event-driven messaging; concrete broker integrations (Kafka, RabbitMQ, etc.) live in separate packages that reference this one and implement these interfaces. Keep this package free of broker-specific dependencies.

## Commands

```bash
dotnet restore
dotnet build --configuration Release --no-restore
dotnet test --no-restore --verbosity normal   # CI also passes --collect:"XPlat Code Coverage" --logger trx --results-directory coverage
dotnet test --filter "FullyQualifiedName~<TestName>"   # single test
dotnet pack src/Mehedi.EventBus.Abstractions -c Release
```

There is currently no test project in the solution (the `tests/` folder is empty and untracked). README lists xUnit as the intended framework; a new test project must be added to `Mehedi.EventBus.Abstractions.sln` for CI's `dotnet test` to pick it up.

## Architecture

All public types are in namespace `Mehedi.EventBus` (note: not `Mehedi.EventBus.Abstractions`), in `src/Mehedi.EventBus.Abstractions/`:

- `IntegrationEvent` — base `record` (adapted from dotnet/eShop) with `Id` (Guid) and `CreationDate` (UTC), both `[JsonInclude]` for System.Text.Json serialization. Concrete events derive from it.
- `IEventProducer` — `PublishAsync(IntegrationEvent, CancellationToken)` returning `Task<bool>` success.
- `IEventConsumer` — `Subscribe(topicName)` then `StartConsumeAsync(...)`; delivers events via the `EventReceived` (async `EventReceivedHandler`) and `ExceptionThrown` (`ExceptionThrownHandler`) events rather than callbacks/handlers registered per type.

Any change to these interfaces is a breaking change for downstream implementation packages.

## Release / versioning

Two release lines:
- `master` → 2.x, targets `net10.0`.
- `release/net8` → 1.x, targets `net8.0`; maintenance only. Its workflows trigger on `release/net8` instead of `master`. Port fixes there by cherry-picking; don't merge `master` into it.

On each branch, `.github/workflows/publish.yml` runs on every push to that branch that touches `src/Mehedi.EventBus.Abstractions/**`: it auto-bumps the build number in the `<Version>` element of the `.csproj`, commits that bump back to the branch as `github-actions`, then publishes to NuGet and tags `v<version>`. Consequently:
- Don't bump the third (patch) segment by hand, because the workflow increments it before every publish. Setting `2.1.0` therefore publishes `2.1.1`. Edit `<Version>` yourself only for major or minor changes.
- Expect a bot commit on the branch after merging source changes — pull before further work.

The root `README.md` is packed into the NuGet package (`PackageReadmeFile`), so it doubles as the nuget.org package page.
