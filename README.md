[![Nuget](https://img.shields.io/nuget/v/Mehedi.EventBus.Abstractions)](https://www.nuget.org/packages/Mehedi.EventBus.Abstractions/)
[![Nuget](https://img.shields.io/nuget/dt/Mehedi.EventBus.Abstractions)](https://www.nuget.org/packages/Mehedi.EventBus.Abstractions/)

# Mehedi.EventBus.Abstractions
Some useful base classes and interfaces, mainly used with the Message Brokers. Apache Kafka, RabbitMQ or any other message broker integration will use or implement in generic fashion inside ASP.NET Core applications.

## Technologies
- .NET 10
- C#
- xUnit

## Prerequisites
- net10.0

## Versions
| Package version | Target framework | Branch |
|---|---|---|
| 2.x | net10.0 | `master` |
| 1.x | net8.0 | `release/net8` |

Applications still on .NET 8 should stay on the 1.x line:
```bash
dotnet add package Mehedi.EventBus.Abstractions --version 1.*
```

## References
- [eShop](https://github.com/dotnet/eShop/tree/main/src/EventBus)
- [SuperSafeBank](https://github.com/mizrael/SuperSafeBank)
