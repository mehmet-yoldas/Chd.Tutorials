# Chd.Coordination Reference

Detailed reference for [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination/). The package README covers installation, quick start and one example of each primitive.

## Contents

- [Features](#features)
- [Metrics and Observability](#metrics-and-observability)
- [Retry Policies](#retry-policies)
- [Quick Start](#quick-start)
- [Dependency Injection](#dependency-injection)
- [Distributed Lock Examples](#distributed-lock-examples)
- [Idempotency Examples](#idempotency-examples)
- [Saga Examples](#saga-examples)
- [CoordinationContext Usage](#coordinationcontext-usage)
- [Key-Value Stores](#key-value-stores)
- [Advanced Usage](#advanced-usage)
- [Design Principles](#design-principles)
- [Security and Reliability](#security-and-reliability)
- [NuGet Package Metadata](#nuget-package-metadata)
- [Contributing](#contributing)
- [Links](#links)

## Features

Available since v2.0.4: Redis distributed locks with safe acquire and release, idempotent execution for retries, and step-by-step saga orchestration. The Redis backend is `RedisKeyValueStore`, which implements `IKeyValueStore`. All async operations accept cancellation tokens. The library uses dependency injection, supports testing, and targets .NET Standard 2.0.

v2.1.0 added OpenTelemetry / Prometheus metrics, retry policies with exponential backoff and jitter, and a circuit breaker to stop cascading failures. v2.x also has fencing tokens: `AcquireAsync` returns a `LockHandle` with a monotonically increasing token from Redis `INCR`. Linearizable locking is still in progress.

Exactly-once execution (which requires 2PC) and global distributed transactions are out of scope.

## Metrics and Observability

### Optional packages

Install these packages in an ASP.NET Core application if you want to expose the coordination metrics to Prometheus. They are not needed to use locks, idempotency or sagas.

```bash
# For ASP.NET Core with Prometheus exporter
dotnet add package OpenTelemetry.Exporter.Prometheus.AspNetCore
dotnet add package OpenTelemetry.Extensions.Hosting
```

### Enable OpenTelemetry Metrics

Metrics are off by default. Call `AddCoordinationMetrics()` after `AddCoordination()` to turn on the OpenTelemetry meter.

```csharp
using OpenTelemetry.Metrics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCoordination(opt =>
{
    opt.RedisConnectionString = "localhost:6379";
});

builder.Services.AddCoordinationMetrics();

builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics
        .AddMeter("Chd.Coordination")
        .AddPrometheusExporter());

var app = builder.Build();

app.MapPrometheusScrapingEndpoint();  // /metrics endpoint

app.Run();
```

### Available Metrics

Lock metrics:
- `chd_coordination_lock_acquired_total` - Total locks acquired
- `chd_coordination_lock_failed_total` - Failed lock attempts
- `chd_coordination_lock_released_total` - Locks released
- `chd_coordination_lock_timeout_total` - Lock acquisition timeouts
- `chd_coordination_lock_acquisition_duration_seconds` - Lock acquisition time
- `chd_coordination_lock_contention_attempts` - Retry attempts before success

Idempotency metrics:
- `chd_coordination_idempotency_hit_total` - Cache hits (duplicate requests)
- `chd_coordination_idempotency_miss_total` - Cache misses (new requests)
- `chd_coordination_idempotency_executed_total` - Operations executed
- `chd_coordination_idempotency_failed_total` - Failed operations
- `chd_coordination_idempotency_execution_duration_seconds` - Execution time

Saga metrics:
- `chd_coordination_saga_started_total` - Sagas started
- `chd_coordination_saga_completed_total` - Successfully completed sagas
- `chd_coordination_saga_failed_total` - Failed sagas
- `chd_coordination_saga_compensated_total` - Compensated saga steps
- `chd_coordination_saga_duration_seconds` - Total saga duration
- `chd_coordination_saga_step_duration_seconds` - Individual step duration

### Grafana Dashboard Query Examples

These PromQL queries show how often locks are acquired, how long acquisition takes, the share of failed lock attempts, and how often idempotent requests are duplicates. Use a separate Grafana panel for each query.

```promql
# Lock acquisition rate (per second)
rate(chd_coordination_lock_acquired_total[5m])

# Average lock acquisition time
rate(chd_coordination_lock_acquisition_duration_seconds_sum[5m]) / 
rate(chd_coordination_lock_acquisition_duration_seconds_count[5m])

# Lock failure percentage
(rate(chd_coordination_lock_failed_total[5m]) / 
 (rate(chd_coordination_lock_acquired_total[5m]) + rate(chd_coordination_lock_failed_total[5m]))) * 100

# Idempotency hit ratio
rate(chd_coordination_idempotency_hit_total[5m]) / 
(rate(chd_coordination_idempotency_hit_total[5m]) + rate(chd_coordination_idempotency_miss_total[5m]))

# Top contended resources (total acquisition attempts in the last 5 minutes)
topk(10, sum by (resource) (increase(chd_coordination_lock_contention_attempts_sum[5m])))
```

## Retry Policies

### Exponential Backoff with Jitter

The policy randomizes retry delays so that many clients don't retry at the same time.

```csharp
using Chd.Coordination.Policies;

// Use default exponential backoff (50 retries, 100ms-10s, with jitter)
var policy = ExponentialBackoffRetryPolicy.Default;

var result = await policy.ExecuteAsync(async ct =>
{
    return await CallUnreliableApiAsync(ct);
});
```

### Custom Exponential Backoff

This policy retries a failed payment operation up to 20 times. The first delay is 200 ms, and each following delay doubles up to a base value of 5 seconds; jitter changes each delay by up to 25%. Cancellation is not retried, and if all attempts fail the policy throws an `InvalidOperationException` with the last error inside it.

```csharp
var policy = new ExponentialBackoffRetryPolicy(
    maxRetryCount: 20,
    initialDelay: TimeSpan.FromMilliseconds(200),
    maxDelay: TimeSpan.FromSeconds(5),
    useJitter: true,
    backoffMultiplier: 2.0);

await policy.ExecuteAsync(async ct =>
{
    await ProcessPaymentAsync(ct);
});
```

### Fluent Builder API

`RetryPolicyBuilder.CreateDefault()` starts with the default settings: 50 retries, delays from 100 ms to 10 seconds, jitter enabled, and a multiplier of 2. Set only the values you want to change and call `Build()`. Here the operation returns a value, which `ExecuteAsync` returns to the caller after the first successful attempt.

```csharp
var policy = RetryPolicyBuilder.CreateDefault()
    .WithMaxRetryCount(30)
    .WithInitialDelay(TimeSpan.FromMilliseconds(100))
    .WithMaxDelay(TimeSpan.FromSeconds(15))
    .WithJitter(enabled: true)
    .WithBackoffMultiplier(2.5)
    .Build();

await policy.ExecuteAsync(async ct =>
{
    return await FetchDataAsync(ct);
});
```

### Circuit Breaker Pattern

The circuit opens after consecutive failures to prevent cascading failures.

```csharp
var policy = RetryPolicyBuilder.CreateDefault()
    .WithMaxRetryCount(10)
    .WithCircuitBreaker(
        failureThreshold: 5,      // Open after 5 consecutive failures
        resetTimeout: TimeSpan.FromMinutes(1))  // Try again after 1 minute
    .BuildWithCircuitBreaker();

try
{
    await policy.ExecuteAsync(async ct =>
    {
        await CallExternalServiceAsync(ct);
    });
}
catch (InvalidOperationException ex) when (ex.Message.Contains("Circuit breaker"))
{
    // Circuit is open - service is down
    Console.WriteLine("Service unavailable, fast-failing");
}
```

### Preset Policies

Use `Fast` when the caller cannot wait long, `Default` for general use, and `Conservative` when the resource is busy and longer waits are acceptable. All three enable jitter and double the base delay on each retry.

```csharp
// Fast: 10 retries, 50ms-1s (low latency scenarios)
var fast = ExponentialBackoffRetryPolicy.Fast;

// Default: 50 retries, 100ms-10s (balanced)
var balanced = ExponentialBackoffRetryPolicy.Default;

// Conservative: 20 retries, 500ms-30s (high contention)
var conservative = ExponentialBackoffRetryPolicy.Conservative;
```

### Monitoring Retry Behavior

`GetDelay` calculates the wait before a given retry without running or retrying an operation. The attempt number starts at 0. Call it with jitter disabled to see predictable values, or leave jitter on to see the range of actual delays.

```csharp
var policy = ExponentialBackoffRetryPolicy.Default;

for (int attempt = 0; attempt < 5; attempt++)
{
    var delay = policy.GetDelay(attempt);
    Console.WriteLine($"Attempt {attempt}: {delay.TotalMilliseconds:F0}ms");
}

// Output (approximate with jitter):
// Attempt 0: 95ms
// Attempt 1: 220ms
// Attempt 2: 380ms
// Attempt 3: 850ms
// Attempt 4: 1640ms
```

## Quick Start

Register the coordination services in `Program.cs`:

```csharp
using Chd.Coordination.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCoordination(opt =>
{
    opt.RedisConnectionString = "localhost:6379";
});
```

Then inject `ICoordinator` into the class that needs it. `OrderService` processes each order under a lock named after the order ID, so two instances cannot run `DoWorkAsync` for the same order at the same time.

```csharp
using Chd.Coordination.Abstractions;

public class OrderService
{
    private readonly ICoordinator _coordinator;

    public OrderService(ICoordinator coordinator)
    {
        _coordinator = coordinator;
    }

    public async Task ProcessOrderAsync(string orderId)
    {
        await _coordinator.Lock.RunAsync(
            $"order:{orderId}",
            TimeSpan.FromSeconds(30),
            async ct =>
            {
                // Only one instance processes this order at a time
                await DoWorkAsync(orderId, ct);
            });
    }
}
```

## Dependency Injection

### Basic Setup with Redis

`AddCoordination` registers a shared Redis connection and the lock, idempotency and saga services as singletons. The connection is opened when one of these services is first resolved.

```csharp
using Chd.Coordination;
using Chd.Coordination.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

// In your Startup.cs or Program.cs
services.AddCoordination(opt =>
{
    opt.RedisConnectionString = "localhost:6379";
});
```

### ASP.NET Core Minimal API

The endpoint reads the Redis connection string from `ConnectionStrings:Redis` in the application configuration. ASP.NET Core injects `ICoordinator` into the request handler, which locks the order while processing it and releases the lock before returning the response.

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCoordination(opt =>
{
    opt.RedisConnectionString = builder.Configuration
        .GetConnectionString("Redis");
});

var app = builder.Build();

app.MapPost("/orders/{orderId}/process", async (
    string orderId,
    ICoordinator coordinator) =>
{
    await coordinator.Lock.RunAsync(
        $"order:{orderId}",
        TimeSpan.FromSeconds(30),
        ct =>
        {
            // Process order
            return Task.CompletedTask;
        });

    return Results.Ok($"Order {orderId} processed");
});
```

## Distributed Lock Examples

### Basic Usage

The action runs while holding the lock for `order:123`. The 30-second value is both how long the lock is held and how long the call waits to acquire it; if the lock cannot be acquired in that time, the call throws a `TimeoutException`. The lock is released when the action finishes or throws, and it is not renewed while the action runs.

```csharp
await _coordinator.Lock.RunAsync(
    key: "order:123",
    ttl: TimeSpan.FromSeconds(30),
    async ct =>
    {
        Console.WriteLine("Processing order 123...");
        await UpdateInventoryAsync("order:123", ct);
    });
```

### Prevent Duplicate Order Processing

This service serializes payment and stock updates for the same order and checks the order status after acquiring the lock. The status check matters because the lock is released when processing ends, so a later call can acquire it again. If the order is no longer pending or another step fails, the method logs the error and returns `false`.

```csharp
public class OrderProcessor
{
    private readonly ICoordinator _coordinator;
    private readonly IOrderRepository _orderRepo;
    private readonly ILogger<OrderProcessor> _logger;

    public OrderProcessor(
        ICoordinator coordinator,
        IOrderRepository orderRepo,
        ILogger<OrderProcessor> logger)
    {
        _coordinator = coordinator;
        _orderRepo = orderRepo;
        _logger = logger;
    }

    public async Task<bool> ProcessOrderAsync(
        string orderId,
        CancellationToken ct = default)
    {
        var lockKey = $"order:process:{orderId}";
        
        try
        {
            await _coordinator.Lock.RunAsync(
                lockKey,
                TimeSpan.FromMinutes(5),
                async lockCt =>
                {
                    var order = await _orderRepo.GetAsync(orderId, lockCt);
                    
                    if (order.Status != OrderStatus.Pending)
                    {
                        throw new InvalidOperationException(
                            $"Order {orderId} already processed");
                    }

                    await ChargePaymentAsync(order, lockCt);
                    
                    await DecrementStockAsync(order.Items, lockCt);
                    
                    order.Status = OrderStatus.Completed;
                    await _orderRepo.UpdateAsync(order, lockCt);
                    
                    _logger.LogInformation(
                        "Order {OrderId} processed successfully", orderId);
                },
                ct);
                
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to process order {OrderId}", orderId);
            return false;
        }
    }
}
```

### Lock with Timeout and Cancellation

The cancellation token stops the call if it is still waiting for the lock, and it is passed through to the action so the action can stop its own work. Here cancellation happens after 10 minutes, while the Redis lock itself expires after 30 seconds unless released earlier. The lock is released when the action exits.

```csharp
using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(10));

try
{
    await _coordinator.Lock.RunAsync(
        "resource:critical",
        TimeSpan.FromSeconds(30),
        async ct =>
        {
            await LongRunningOperationAsync(ct);
        },
        cancellationToken: cts.Token);
}
catch (OperationCanceledException)
{
    Console.WriteLine("Operation was cancelled");
}
```

### Scheduled Job with Lock

Use one fixed lock key when several instances of a service run the same background job. The lock only prevents concurrent runs: it is released when the job finishes, so another instance that was waiting for it can then run the job again. To run the job only once per day, wrap `GenerateDailyReportAsync` in `Idempotency.RunAsync` with a key such as `$"daily-report:{DateTime.UtcNow:yyyy-MM-dd}"` and a TTL of two days. This service starts a run immediately at startup and waits 24 hours after each run.

```csharp
public class ScheduledJobService : BackgroundService
{
    private readonly ICoordinator _coordinator;
    private readonly ILogger<ScheduledJobService> _logger;

    public ScheduledJobService(ICoordinator coordinator, ILogger<ScheduledJobService> logger)
    {
        _coordinator = coordinator;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Prevent concurrent runs of this job
                await _coordinator.Lock.RunAsync(
                    "scheduled:daily-report",
                    TimeSpan.FromMinutes(30),
                    async ct =>
                    {
                        _logger.LogInformation("Generating daily report...");
                        await GenerateDailyReportAsync(ct);
                    },
                    stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate daily report");
            }

            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }
}
```

## Idempotency Examples

### Basic Idempotency

The payment runs once for this key. While the first call is running, other calls with the same key wait; after it completes, later calls return without running the action. The completed record is kept for 10 minutes, and if the action throws, the record is removed and the exception is rethrown.

```csharp
await _coordinator.Idempotency.RunAsync(
    key: "payment:order:123",
    ttl: TimeSpan.FromMinutes(10),
    async () =>
    {
        await ProcessPaymentAsync();
    });
```

### Idempotent Payment Processing

Charges a customer at most once for a given order and customer within 24 hours after the first completed charge. Only the first call fills in `result`, because the library stores whether the action completed, not its return value. A repeated call returns an empty `PaymentResult`, so load the original payment from your own storage if the caller needs it.

```csharp
public class PaymentService
{
    private readonly ICoordinator _coordinator;
    private readonly IPaymentGateway _paymentGateway;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        ICoordinator coordinator,
        IPaymentGateway paymentGateway,
        ILogger<PaymentService> logger)
    {
        _coordinator = coordinator;
        _paymentGateway = paymentGateway;
        _logger = logger;
    }

    public async Task<PaymentResult> ProcessPaymentAsync(
        string orderId,
        decimal amount,
        string customerId)
    {
        var idempotencyKey = $"payment:{orderId}:{customerId}";
        var result = new PaymentResult();
        var charged = false;
        
        await _coordinator.Idempotency.RunAsync(
            key: idempotencyKey,
            ttl: TimeSpan.FromHours(24),
            async () =>
            {
                _logger.LogInformation(
                    "Processing payment for order {OrderId}", orderId);
                
                var response = await _paymentGateway.ChargeAsync(
                    customerId,
                    amount,
                    $"Order {orderId}");
                
                result.TransactionId = response.TransactionId;
                result.Success = response.IsSuccess;
                result.Message = response.Message;
                charged = true;
                
                _logger.LogInformation(
                    "Payment processed: {TransactionId}",
                    response.TransactionId);
            });
        
        if (!charged)
        {
            // Duplicate call: fetch the original payment from your database here.
            result.Message = "Payment already processed. The original result is not stored by the library.";
        }

        return result;
    }
}
```

### Webhook Handler with Idempotency

Payment providers often deliver the same webhook more than once. This handler uses the `X-Webhook-Id` header to process each delivery ID once during 7 days and acknowledges duplicates with 200. If processing throws, the idempotency record is removed and the handler returns 500 so the provider can deliver the webhook again.

```csharp
[ApiController]
[Route("api/webhooks")]
public class WebhookController : ControllerBase
{
    private readonly ICoordinator _coordinator;
    private readonly ILogger<WebhookController> _logger;

    public WebhookController(ICoordinator coordinator, ILogger<WebhookController> logger)
    {
        _coordinator = coordinator;
        _logger = logger;
    }

    [HttpPost("payment")]
    public async Task<IActionResult> HandlePaymentWebhook(
        [FromBody] PaymentWebhookDto webhook,
        [FromHeader(Name = "X-Webhook-Id")] string webhookId)
    {
        try
        {
            await _coordinator.Idempotency.RunAsync(
                key: $"webhook:payment:{webhookId}",
                ttl: TimeSpan.FromDays(7),
                async () =>
                {
                    _logger.LogInformation(
                        "Processing webhook {WebhookId}", webhookId);
                    await ProcessPaymentWebhookAsync(webhook);
                });
            
            return Ok(new { processed = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to process webhook {WebhookId}", webhookId);
            return StatusCode(500);
        }
    }
}
```

### Message Queue Handler

Ignores messages that are delivered again with the same message ID within one hour of processing. Set this period to cover the time during which your broker may redeliver a message. If message processing throws, the exception reaches the consumer and the same message can be processed again.

```csharp
public class MessageConsumer
{
    private readonly ICoordinator _coordinator;
    private readonly ILogger<MessageConsumer> _logger;

    public MessageConsumer(ICoordinator coordinator, ILogger<MessageConsumer> logger)
    {
        _coordinator = coordinator;
        _logger = logger;
    }

    public async Task HandleMessageAsync(Message message)
    {
        await _coordinator.Idempotency.RunAsync(
            key: $"message:{message.Id}",
            ttl: TimeSpan.FromHours(1),
            async () =>
            {
                _logger.LogInformation(
                    "Processing message {MessageId}", message.Id);
                await ProcessMessageAsync(message);
            });
    }

    private async Task ProcessMessageAsync(Message message)
    {
        // Your message processing logic
        await Task.Delay(100);
    }
}
```

### API Idempotency Pattern

The client sends an `Idempotency-Key` header so that it can retry an order creation request without creating another order. The header is required, and the key is kept for 24 hours after completion. On a repeated request the order is not created again, and this endpoint returns 409 Conflict because previous results are not stored.

```csharp
[HttpPost("orders")]
public async Task<IActionResult> CreateOrder(
    [FromBody] CreateOrderDto dto,
    [FromHeader(Name = "Idempotency-Key")] string idempotencyKey)
{
    if (string.IsNullOrEmpty(idempotencyKey))
    {
        return BadRequest("Idempotency-Key header is required");
    }

    var orderId = string.Empty;
    var created = false;
    
    await _coordinator.Idempotency.RunAsync(
        key: $"order:create:{idempotencyKey}",
        ttl: TimeSpan.FromHours(24),
        async () =>
        {
            orderId = await CreateOrderInternalAsync(dto);
            created = true;
        });

    if (!created)
    {
        // Duplicate request: the original order ID is not stored by the library.
        return Conflict(new { Message = "This Idempotency-Key has already been used." });
    }

    return CreatedAtAction(
        nameof(GetOrder),
        new { id = orderId },
        new { orderId });
}
```

## Saga Examples

### Basic Saga Pattern

Runs the three steps in order and records each completed step in Redis for one day. If a step fails, the remaining steps do not run and completed steps are not undone, because this example defines no compensations. Running the saga again with the same ID skips the steps already recorded as completed.

```csharp
await _coordinator.Saga.RunAsync("order:123", async saga =>
{
    await saga.Step("reserve-stock", ReserveStockAsync);
    await saga.Step("charge-payment", ChargePaymentAsync);
    await saga.Step("notify-user", NotifyUserAsync);
});
```

### Saga with Compensation

Pass a compensation action as the third argument to `saga.Step(name, action, compensate)` to undo a step. If a later step fails, the compensations of completed steps run in reverse order and the original exception is rethrown. Steps without a compensation are left as they are.

```csharp
await _coordinator.Saga.RunAsync("order:123", async saga =>
{
    await saga.Step("charge-payment", ChargePaymentAsync, RefundPaymentAsync);
    await saga.Step("reserve-stock", ReserveStockAsync, ReleaseStockAsync);
    await saga.Step("ship-order", ShipOrderAsync);
});
```

If `ship-order` fails, stock is released first and then the payment is refunded. A compensated step's completion record is removed, so running the saga again with the same id executes that step again.

Steps completed in an earlier run are skipped, but their compensations are still registered. If the resumed saga fails, those steps are compensated too.

If a compensation throws, the remaining compensations still run. The saga then throws an `AggregateException` containing the original exception and all compensation failures.

### E-Commerce Order Saga

Reserves inventory, charges the customer, creates a shipment and sends a notification. None of the steps has its own compensation; on any failure, the catch block releases the inventory and refunds the payment itself. That cleanup also runs if the failure happened before those steps, so it must tolerate orders with no reservation or payment.

```csharp
public class OrderSagaCoordinator
{
    private readonly ICoordinator _coordinator;
    private readonly IInventoryService _inventory;
    private readonly IPaymentService _payment;
    private readonly IShippingService _shipping;
    private readonly INotificationService _notification;
    private readonly ILogger<OrderSagaCoordinator> _logger;

    public OrderSagaCoordinator(
        ICoordinator coordinator,
        IInventoryService inventory,
        IPaymentService payment,
        IShippingService shipping,
        INotificationService notification,
        ILogger<OrderSagaCoordinator> logger)
    {
        _coordinator = coordinator;
        _inventory = inventory;
        _payment = payment;
        _shipping = shipping;
        _notification = notification;
        _logger = logger;
    }

    public async Task<OrderResult> CreateOrderAsync(CreateOrderRequest request)
    {
        var orderId = Guid.NewGuid().ToString();
        var sagaId = $"order:saga:{orderId}";
        
        try
        {
            await _coordinator.Saga.RunAsync(sagaId, async saga =>
            {
                await saga.Step("reserve-inventory", async () =>
                {
                    _logger.LogInformation(
                        "Reserving inventory for order {OrderId}", orderId);
                    await _inventory.ReserveAsync(orderId, request.Items);
                });

                await saga.Step("process-payment", async () =>
                {
                    _logger.LogInformation(
                        "Processing payment for order {OrderId}", orderId);
                    await _payment.ChargeAsync(
                        orderId,
                        request.CustomerId,
                        request.TotalAmount);
                });

                await saga.Step("create-shipment", async () =>
                {
                    _logger.LogInformation(
                        "Creating shipment for order {OrderId}", orderId);
                    await _shipping.CreateShipmentAsync(
                        orderId,
                        request.ShippingAddress);
                });

                await saga.Step("send-notifications", async () =>
                {
                    _logger.LogInformation(
                        "Sending notifications for order {OrderId}", orderId);
                    await _notification.SendOrderConfirmationAsync(
                        request.CustomerId,
                        orderId);
                });
            });

            return OrderResult.Success(orderId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Order saga failed for {OrderId}", orderId);
            await CompensateFailedOrderAsync(orderId);
            return OrderResult.Failed(ex.Message);
        }
    }

    private async Task CompensateFailedOrderAsync(string orderId)
    {
        await _inventory.ReleaseReservationAsync(orderId);
        await _payment.RefundAsync(orderId);
    }
}
```

### Long-Running Data Import Saga

Splits an import into validation, transformation, batches and finalization, and gives each batch its own step name. If the process stops partway through, call the method again with the same `importId` and the same batches in the same order; completed steps are skipped while their records exist. Each completed step is stored for one day from the time that step finished.

```csharp
public class DataImportSaga
{
    private readonly ICoordinator _coordinator;

    public DataImportSaga(ICoordinator coordinator)
    {
        _coordinator = coordinator;
    }

    public async Task ProcessLargeDataImportAsync(
        string importId,
        List<DataBatch> batches)
    {
        var sagaId = $"import:{importId}";
        
        await _coordinator.Saga.RunAsync(sagaId, async saga =>
        {
            await saga.Step("validate-data", async () =>
            {
                await ValidateDataAsync(batches);
            });

            await saga.Step("transform-data", async () =>
            {
                await TransformDataAsync(batches);
            });

            // Process in batches - each is idempotent
            for (int i = 0; i < batches.Count; i++)
            {
                var stepName = $"process-batch-{i}";
                var batchIndex = i; // Capture for closure
                
                await saga.Step(stepName, async () =>
                {
                    await ProcessBatchAsync(batches[batchIndex]);
                    Console.WriteLine(
                        $"Batch {batchIndex + 1}/{batches.Count} completed");
                });
            }

            await saga.Step("finalize-import", async () =>
            {
                await FinalizeImportAsync(importId);
            });
        });
    }
}
```

### Multi-Service Orchestration Saga

Books a flight, a hotel and a car, then takes payment and sends a confirmation, stopping at the first step that throws. Each call uses a new booking ID, and no compensations are defined. To undo earlier bookings when a later step fails, pass a compensation action as the third argument to each step.

```csharp
public class TravelBookingSaga
{
    private readonly ICoordinator _coordinator;

    public TravelBookingSaga(ICoordinator coordinator)
    {
        _coordinator = coordinator;
    }

    public async Task BookTravelAsync(TravelBookingRequest request)
    {
        var bookingId = Guid.NewGuid().ToString();
        
        await _coordinator.Saga.RunAsync($"travel:{bookingId}", async saga =>
        {
            await saga.Step("book-flight", async () =>
            {
                await BookFlightAsync(request.FlightDetails);
            });

            await saga.Step("book-hotel", async () =>
            {
                await BookHotelAsync(request.HotelDetails);
            });

            await saga.Step("book-car-rental", async () =>
            {
                await BookCarRentalAsync(request.CarRentalDetails);
            });

            await saga.Step("process-payment", async () =>
            {
                await ProcessTravelPaymentAsync(bookingId, request.Total);
            });

            await saga.Step("send-confirmation", async () =>
            {
                await SendBookingConfirmationAsync(bookingId, request.Email);
            });
        });
    }
}
```

## CoordinationContext Usage

### Basic Context Creation

`CoordinationContext.Create()` generates a new correlation ID. The other two contexts reuse that ID and add a lock key or a saga ID, which lets you log related operations together. The context only carries these values; creating one does not acquire a lock or start a saga.

```csharp
var context = CoordinationContext.Create();
Console.WriteLine($"Correlation ID: {context.CorrelationId}");

// Create context with lock key
var lockedContext = new CoordinationContext(
    context.CorrelationId,
    lockKey: "order:123");

// Create context with saga ID
var sagaContext = new CoordinationContext(
    context.CorrelationId,
    sagaId: "order:123");
```

### Request Tracking with Context

Uses the current HTTP request's trace identifier as the correlation ID and returns it to the client. The order is saved under a lock per customer, and the same correlation ID is written to the logs for success and for failure. Pass the context between your own methods, because the library does not propagate it automatically.

```csharp
[ApiController]
[Route("api/orders")]
public class OrderController : ControllerBase
{
    private readonly ICoordinator _coordinator;
    private readonly ILogger<OrderController> _logger;

    public OrderController(ICoordinator coordinator, ILogger<OrderController> logger)
    {
        _coordinator = coordinator;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDto dto)
    {
        // Create context with correlation ID from request
        var correlationId = HttpContext.TraceIdentifier;
        var context = new CoordinationContext(correlationId);

        _logger.LogInformation(
            "Creating order with correlation ID: {CorrelationId}",
            context.CorrelationId);

        try
        {
            var orderId = await ProcessOrderWithContextAsync(dto, context);
            return Ok(new
            {
                orderId,
                correlationId = context.CorrelationId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create order. CorrelationId: {CorrelationId}",
                context.CorrelationId);
            return StatusCode(500);
        }
    }

    private async Task<string> ProcessOrderWithContextAsync(
        CreateOrderDto dto,
        CoordinationContext context)
    {
        var orderId = Guid.NewGuid().ToString();
        
        var lockContext = new CoordinationContext(
            context.CorrelationId,
            lockKey: $"order:create:{dto.CustomerId}");

        await _coordinator.Lock.RunAsync(
            lockContext.LockKey,
            TimeSpan.FromSeconds(30),
            async ct =>
            {
                _logger.LogInformation(
                    "Processing order {OrderId} - CorrelationId: {CorrelationId}",
                    orderId,
                    context.CorrelationId);

                await SaveOrderAsync(orderId, dto, ct);
            });

        return orderId;
    }
}
```

## Key-Value Stores

### RedisKeyValueStore

This registration makes `AddCoordination` store coordination data in the Redis server at `localhost:6379`. It registers `RedisKeyValueStore` as the singleton implementation of `IKeyValueStore`.

```csharp
services.AddCoordination(opt =>
{
    opt.RedisConnectionString = "localhost:6379";
});
```

Redis is the only backend supported by `AddCoordination`, and `RedisConnectionString` is its only option. All store operations support TTLs. Locks are acquired with `SET NX PX` and released with atomic Lua scripts.

## Advanced Usage

### Combining Multiple Coordination Primitives

The lock prevents concurrent processing of the same order while the payment and the following saga run. The payment is recorded for 24 hours, so calling the method again within that period skips it. The saga skips its own completed steps for one day after each step completed.

```csharp
public class ComplexOrderProcessor
{
    private readonly ICoordinator _coordinator;

    public ComplexOrderProcessor(ICoordinator coordinator)
    {
        _coordinator = coordinator;
    }

    public async Task ProcessComplexOrderAsync(string orderId, string customerId)
    {
        // Use lock to prevent concurrent processing
        await _coordinator.Lock.RunAsync(
            $"order:lock:{orderId}",
            TimeSpan.FromMinutes(5),
            async lockCt =>
            {
                // Use idempotency for payment
                await _coordinator.Idempotency.RunAsync(
                    $"payment:{orderId}",
                    TimeSpan.FromHours(24),
                    async () =>
                    {
                        await ProcessPaymentAsync(orderId);
                    });

                // Use saga for multi-step process
                await _coordinator.Saga.RunAsync(
                    $"order:saga:{orderId}",
                    async saga =>
                    {
                        await saga.Step("allocate-inventory",
                            () => AllocateInventoryAsync(orderId));
                        
                        await saga.Step("generate-invoice",
                            () => GenerateInvoiceAsync(orderId));
                        
                        await saga.Step("schedule-shipping",
                            () => ScheduleShippingAsync(orderId));
                    });
            });
    }
}
```

### Error Handling and Retry Logic

Retries the whole locked operation up to three attempts, catching both lock timeouts and errors thrown by the action. The waits between attempts are 2 and 4 seconds. If the last attempt fails, the exception is rethrown; every action exit releases its lock before the retry.

```csharp
public class ResilientProcessor
{
    private readonly ICoordinator _coordinator;
    private readonly ILogger<ResilientProcessor> _logger;

    public ResilientProcessor(ICoordinator coordinator, ILogger<ResilientProcessor> logger)
    {
        _coordinator = coordinator;
        _logger = logger;
    }

    public async Task<bool> ProcessWithRetryAsync(
        string resourceId,
        int maxRetries = 3)
    {
        int retryCount = 0;

        while (retryCount < maxRetries)
        {
            try
            {
                await _coordinator.Lock.RunAsync(
                    $"resource:{resourceId}",
                    TimeSpan.FromSeconds(30),
                    async ct =>
                    {
                        await ProcessResourceAsync(resourceId, ct);
                    });
                
                return true;
            }
            catch (Exception ex)
            {
                retryCount++;
                _logger.LogWarning(ex,
                    "Attempt {RetryCount}/{MaxRetries} failed",
                    retryCount, maxRetries);
                
                if (retryCount >= maxRetries)
                {
                    _logger.LogError(
                        "All retry attempts exhausted for {ResourceId}",
                        resourceId);
                    throw;
                }
                
                // Exponential backoff
                var delay = TimeSpan.FromSeconds(Math.Pow(2, retryCount));
                await Task.Delay(delay);
            }
        }

        return false;
    }
}
```

### Parallel Processing with Coordination

Starts processing all items concurrently, with a separate lock for each item. Different items can run at the same time, while identical items wait for each other. There is no concurrency limit in this example, and each lock lasts one minute unless released earlier.

```csharp
public class BatchProcessor
{
    private readonly ICoordinator _coordinator;

    public BatchProcessor(ICoordinator coordinator)
    {
        _coordinator = coordinator;
    }

    public async Task ProcessBatchInParallelAsync(List<string> items)
    {
        var tasks = items.Select(item => ProcessItemAsync(item));
        await Task.WhenAll(tasks);
    }

    private async Task ProcessItemAsync(string item)
    {
        // Each item gets its own lock
        await _coordinator.Lock.RunAsync(
            $"item:{item}",
            TimeSpan.FromMinutes(1),
            async ct =>
            {
                await ProcessSingleItemAsync(item, ct);
            });
    }
}
```

## Design Principles

Locks, idempotency and sagas work independently of each other. The library integrates with `IServiceCollection`, targets .NET Standard 2.0, and has unit and integration tests. Locks are released automatically when their TTL expires, which prevents deadlocks. The library also supports logging and tracing.

## Security and Reliability

A lock is released only by its owner. Idempotency makes retries safe, and saga state is stored in Redis so a saga can recover after a crash. TTLs expire unused data to prevent resource leaks, and Lua scripts keep operations consistent. Cancellation tokens allow a graceful shutdown.

## NuGet Package Metadata

Chd.Coordination, by Mehmet Yoldaş. MIT license. Targets .NET Standard 2.0. Provides distributed lock, idempotency, and saga coordination.

## Contributing

Pull requests are welcome.

## Links

- [NuGet Package](https://www.nuget.org/packages/Chd.Coordination/)
- [GitHub Repository](https://github.com/mehmet-yoldas/Chd.Tutorials)
- [Documentation](https://github.com/mehmet-yoldas/Chd.Tutorials)

Issues and feedback are welcome in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).
