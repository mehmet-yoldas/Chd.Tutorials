# ChdRoslynMediator.Demo

Console demo for [Chd.Mediator.Roslyn](https://www.nuget.org/packages/Chd.Mediator.Roslyn). It sends queries and commands through the mediator, runs pipeline behaviors, publishes a notification to two handlers, and compares dispatch speed and allocations with MediatR 12.4.1.

## Run

```bash
cd Mediator/ChdRoslynMediator.Demo
dotnet run -c Release
```

## What it shows

- `GetProductQuery` returns a `ProductDto`.
- `CreateOrderCommand` goes through `LoggingBehavior` and `OrderValidationBehavior`, then publishes `OrderCreatedNotification` to the email and inventory handlers.
- `CancelOrderCommand` returns nothing.
- `CheckStockQuery` is cancelled through its `CancellationToken`.
- A benchmark of 100,000 `Send` calls against MediatR 12.4.1. The benchmark request has no pipeline behavior, so it measures dispatch only.
- `Scenarios/DuplicateHandlerExample.cs`: uncomment the second handler and the build fails with CHDM001.

## Package reference

The project uses the [Chd.Mediator.Roslyn](https://www.nuget.org/packages/Chd.Mediator.Roslyn) NuGet package:

```xml
<PackageReference Include="Chd.Mediator.Roslyn" Version="10.0.9" />
```
