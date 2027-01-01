# Chd.Coordination - Usage Examples

This project contains comprehensive examples demonstrating all features of the [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination) library.

## Getting Started

### Requirements

- .NET 8 SDK
- Redis server (default: `localhost:3334`)

### Redis Setup

From the repository root, start the shared Redis container `chd-redis`. It listens on port 3334:

```bash
docker compose -f docker-compose.monitoring.yml up -d redis
```

If you install Redis yourself instead, for example with Homebrew (`brew install redis`), it listens on port 6379 by default. Start it on 3334 instead, for example `redis-server --port 3334`, or point `RedisConnectionString` at the port it uses.

### Running

```bash
cd Coordination/Chd.Coordination.Tutorials
dotnet run
```

## Examples

### 1. Distributed Lock Examples

The distributed lock feature ensures that critical code sections are executed by only one server/instance at a time in distributed systems.

**Example Scenarios:**
- ✅ Basic lock usage
- ✅ Lock with action execution
- ✅ Sequential lock acquisition
- ✅ Parallel locks on different keys

**Use Cases:**
- Critical data updates (inventory, balance, etc.)
- Unique job execution
- Rate limiting
- Cache updates

### 2. Idempotency Examples

The idempotency feature guarantees that when the same operation is called multiple times, it executes only once and returns the same result.

**Example Scenarios:**
- ✅ Basic idempotency
- ✅ Idempotency with caching behavior
- ✅ Payment processing (double-click protection)

**Use Cases:**
- Payment processing
- Email/SMS sending
- Webhook processing
- API retry mechanisms
- Event sourcing

### 3. Saga Examples

Saga pattern manages long-running distributed transactions consisting of multiple steps. Each step can have a compensation (rollback) defined.

**Example Scenarios:**
- ✅ Basic saga usage
- ✅ Saga with error handling
- ✅ Order processing saga
- ✅ Saga with compensation (rollback)

**Use Cases:**
- E-commerce order processing
- Reservation systems
- User onboarding
- Microservice orchestration

### 4. Real-World Scenarios

Complex scenarios combining multiple features.

**Example Scenarios:**
- ✅ Bank transfer (Saga + Lock + Idempotency)
- ✅ Concurrent job processing (Lock + Context)
- ✅ Event processing (Idempotency + deduplication)

## Libraries Used in This Demo

This console project references one Chd package, [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination).

### Chd.Coordination in this demo

**Where it is wired.** `Program.cs` registers the library once with the Redis address, then registers the four example classes. Each of them gets `ICoordinator` from dependency injection:

```csharp
services.AddCoordination(opt =>
{
    opt.RedisConnectionString = "localhost:3334";
});

services.AddTransient<DistributedLockExample>();
services.AddTransient<IdempotencyExample>();
services.AddTransient<SagaExample>();
services.AddTransient<RealWorldScenarios>();
```

**What it does here.** The console menu picks one example class; each class calls one part of `ICoordinator`:

| Menu | File | What it uses |
|---|---|---|
| 1 | `DistributedLockExample.cs` | `_coordinator.Lock.RunAsync`: basic lock, lock with a return value, competing locks, lock timeout |
| 2 | `IdempotencyExample.cs` | `_coordinator.Idempotency.RunAsync`: basic, with a return value, and a payment clicked three times |
| 3 | `SagaExample.cs` | `_coordinator.Saga.RunAsync` with named `saga.Step` calls: onboarding, a failing booking, order processing, and an order whose shipping fails and is compensated |
| 4 | `RealWorldScenarios.cs` | All three together, plus `CoordinationContext.Create()` for a correlation id |

The lock, from `DistributedLockExample.Example1_BasicLock`:

```csharp
await _coordinator.Lock.RunAsync(
    key: "inventory:update:product-123",
    ttl: TimeSpan.FromSeconds(10),
    async ct =>
    {
        await Task.Delay(2000, ct); // simulated work
    });
```

The payment from `IdempotencyExample.Example3_PaymentIdempotency` is started three times at once with the same key, and the body runs once:

```csharp
await _coordinator.Idempotency.RunAsync(
    key: $"payment:process:{orderId}",
    ttl: TimeSpan.FromMinutes(10),
    async () => { /* charge the card */ });
```

The saga steps, from `SagaExample.Example1_BasicSaga`:

```csharp
await _coordinator.Saga.RunAsync("user-onboarding-123", async saga =>
{
    await saga.Step("create-account", async () => { /* ... */ });
    await saga.Step("send-welcome-email", async () => { /* ... */ });
    await saga.Step("setup-preferences", async () => { /* ... */ });
});
```

The bank transfer in `RealWorldScenarios.Scenario1_BankTransfer` nests them: an idempotency key for the whole transfer, a saga inside it, and a lock on the account inside each `withdraw` and `deposit` step, with a `CoordinationContext` carrying the correlation id.

**See it working.** Start Redis on port 3334 (the shared `chd-redis` container, see above), run `cd Coordination/Chd.Coordination.Tutorials` and `dotnet run`, and choose 1 to 4. In menu 2 the console prints the total charged next to the amount that should have been charged: one payment, although the button was clicked three times.

### Saga Compensation

`Step` has an overload that takes a compensation, the action that undoes the step. If a later step throws, the compensations of the steps that completed run in reverse order, and the original exception is thrown to the caller. The completion record of each compensated step is removed from Redis, so running the same saga again executes those steps again.

`SagaExample.Example4_SagaWithCompensation` reserves stock and charges the payment, then shipping fails:

```csharp
var orderId = $"ORD-{Guid.NewGuid():N}";

await _coordinator.Saga.RunAsync($"order-compensate-{orderId}", async saga =>
{
    await saga.Step("reserve-stock", ReserveStockAsync, ReleaseStockAsync);
    await saga.Step("charge-payment", ChargePaymentAsync, RefundPaymentAsync);
    await saga.Step("ship-order", ShipOrderAsync); // throws
});
```

When `ship-order` fails, `RefundPaymentAsync` runs first and `ReleaseStockAsync` after it. The saga id contains a new GUID on every run, because completed steps stay in Redis for one day and a fixed id would skip them on the next run.

To try distributed lock, idempotency, and saga compensation from a browser, start `Chd.Tutorials.Launcher` and choose **12. Distributed Coordination** ([web demo walkthrough](./Chd.Checkout.Api/README.md)).

## Feature Comparison

| Feature | Purpose | When to Use |
|---------|---------|-------------|
| **Distributed Lock** | Critical section protection | Only one instance should run at a time |
| **Idempotency** | Retry safety | Operation may be called multiple times |
| **Saga** | Long transaction management | Multiple steps, rollback needed |
| **CoordinationContext** | Traceability | Request tracking, correlation |

## Architecture Notes

### Distributed Lock vs Idempotency

```csharp
// ❌ Wrong - Lock usage unnecessary
await coordinator.Lock.RunAsync("send-email:123", TimeSpan.FromSeconds(30), async ct => 
{
    await SendEmail(); // Should be idempotent already
});

// ✅ Right - Idempotency is sufficient
await coordinator.Idempotency.RunAsync("send-email:123", TimeSpan.FromMinutes(5), async () => 
{
    await SendEmail();
});
```

**Lock:** Concurrency control (mutual exclusion)  
**Idempotency:** Retry safety (duplicate protection)

### Saga Best Practices

```csharp
await coordinator.Saga.RunAsync("order-123", async saga =>
{
    // ✅ Define steps for important operations
    await saga.Step("charge-payment", async () => await ChargeCard());
    await saga.Step("reserve-inventory", async () => await ReserveItems());
    await saga.Step("create-shipment", async () => await CreateShipment());
    
    // ❌ Don't put all business logic in one step
    // Each logical operation should be a separate step
});
```

## Configuration

```csharp
services.AddCoordination(opt =>
{
    // Redis connection string
    opt.RedisConnectionString = "localhost:3334";
});
```

## Related Resources

- [NuGet Package](https://www.nuget.org/packages/Chd.Coordination)
- [Source Code](https://github.com/mehmet-yoldas/Chd.Tutorials)
- [Unit Tests](../Benchmarks/Chd.UnitTest/)

## Contributing

Feel free to send pull requests for new example scenarios or improvements!

## 📄 License

These examples are provided under the MIT License.
