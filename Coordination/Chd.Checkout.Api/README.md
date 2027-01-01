# Distributed Coordination

This demo shows [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination) handling distributed locking, idempotency, and saga compensation over Redis. One screen lets you fire concurrent purchases against a single item in stock, send duplicate payment requests with the same key, and run a three-step order saga that rolls back completed steps in reverse order when a later step fails. The screen requires no login.

[Türkçe](README.tr.md)

## Open it

Run `Chd.Tutorials.Launcher` and choose **12**. Docker Desktop must be running; the launcher starts the shared `chd-redis` container on port 3334 if it is not up.

| What | Address |
|---|---|
| Distributed Coordination | http://localhost:3371 |
| API | http://localhost:3370 |
| Redis | localhost:3334 |

`Program.cs` registers the library with `AddCoordination(opt => opt.RedisConnectionString = ...)`.

## What the screen shows

| Section | What you do | What runs |
|---|---|---|
| Distributed Lock | Reset stock to 1 and fire 5 concurrent buys | `_coordinator.Lock.RunAsync` queues callers on `checkout:stock:last-item`. One buyer gets the item; the rest see out of stock and stock never goes negative |
| Idempotency | Send 4 concurrent charges with the same key, or retry once | `_coordinator.Idempotency.RunAsync` runs the payment body once for `checkout:payment:{key}`. Concurrent and repeated calls skip execution and receive the same receipt |
| Saga with Compensation | Pick a step to fail (default `create-shipment`) and run the order saga | `_coordinator.Saga.RunAsync` runs `reserve-stock`, `charge-payment`, and `create-shipment`. On failure, compensations registered with `saga.Step(name, action, compensate)` run in reverse order |

## Run it yourself

Start Redis from the repository root:

```bash
docker compose -f docker-compose.monitoring.yml up -d redis
```

Run the API:

```bash
cd Coordination/Chd.Checkout.Api
dotnet run --urls http://localhost:3370
```

In another terminal:

```bash
npm run dev --prefix Coordination/chd.checkout.web
```

## Libraries used in this demo

The API project references one Chd package, [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination).

### Chd.Coordination in this demo

**Where it is wired.** `Program.cs` registers Redis coordination once:

```csharp
builder.Services.AddCoordination(opt =>
{
    opt.RedisConnectionString = builder.Configuration["Redis:ConnectionString"] ?? "localhost:3334";
});
```

**What it does here.** `CheckoutController` injects `ICoordinator` and uses all three primitives:

- `POST /api/checkout/lock/purchase` wraps stock reservation in `_coordinator.Lock.RunAsync("checkout:stock:last-item", TimeSpan.FromSeconds(10), async ct => ...)`.
- `POST /api/checkout/idempotency/charge` wraps payment recording in `_coordinator.Idempotency.RunAsync($"checkout:payment:{key}", TimeSpan.FromMinutes(5), async () => ...)`.
- `POST /api/checkout/saga/order` runs `_coordinator.Saga.RunAsync(sagaId, async saga => ...)` with a fresh `sagaId` per request and registers compensations for `reserve-stock` and `charge-payment` via `saga.Step(name, action, compensate)`.

**See it working.** Run menu **12**. Fire 5 concurrent buys with stock at 1 and verify only one succeeds. Send 4 concurrent charges with the same key and verify the server charge counter increments once while all four receive the same receipt ID. Run the order saga with `create-shipment` set to fail and watch `charge-payment` refund first, followed by `reserve-stock` releasing stock.
