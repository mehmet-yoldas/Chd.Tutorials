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
- [Changelog](#changelog)
- [Contributing](#contributing)
- [Links](#links)

## Features

Available since v2.0.4: Redis distributed locks with safe acquire and release, idempotent execution for retries, and step-by-step saga orchestration. The Redis backend is `RedisKeyValueStore`, which implements `IKeyValueStore`. All async operations accept cancellation tokens. The library uses dependency injection, supports testing, and targets .NET Standard 2.0.

v2.1.0 added OpenTelemetry / Prometheus metrics, retry policies with exponential backoff and jitter, and a circuit breaker to stop cascading failures. v2.x also has fencing tokens: `AcquireAsync` returns a `LockHandle` with a monotonically increasing token from Redis `INCR`. Linearizable locking is still in progress.

Exactly-once execution (which requires 2PC) and global distributed transactions are out of scope.

## Metrics and Observability

### Optional packages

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

# Top contended resources
topk(10, sum by (resource) (chd_coordination_lock_contention_attempts))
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

```csharp
// Fast: 10 retries, 50ms-1s (low latency scenarios)
var fast = ExponentialBackoffRetryPolicy.Fast;

// Default: 50 retries, 100ms-10s (balanced)
var balanced = ExponentialBackoffRetryPolicy.Default;

// Conservative: 20 retries, 500ms-30s (high contention)
var conservative = ExponentialBackoffRetryPolicy.Conservative;
```

### Monitoring Retry Behavior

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

```csharp
using Chd.Coordination;
using Chd.Coordination.Abstractions;
using Chd.Coordination.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

services.AddCoordination(opt =>
{
    opt.RedisConnectionString = "localhost:6379";
});

// 2. Inject and use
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

```csharp
public class OrderProcessor
{
    private readonly ICoordinator _coordinator;
    private readonly IOrderRepository _orderRepo;
    private readonly ILogger<OrderProcessor> _logger;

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

```csharp
public class ScheduledJobService : BackgroundService
{
    private readonly ICoordinator _coordinator;
    private readonly ILogger<ScheduledJobService> _logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Ensure only one instance runs this job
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

```csharp
public class PaymentService
{
    private readonly ICoordinator _coordinator;
    private readonly IPaymentGateway _paymentGateway;
    private readonly ILogger<PaymentService> _logger;

    public async Task<PaymentResult> ProcessPaymentAsync(
        string orderId,
        decimal amount,
        string customerId)
    {
        var idempotencyKey = $"payment:{orderId}:{customerId}";
        var result = new PaymentResult();
        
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
                
                _logger.LogInformation(
                    "Payment processed: {TransactionId}",
                    response.TransactionId);
            });
        
        return result;
    }
}
```

### Webhook Handler with Idempotency

```csharp
[ApiController]
[Route("api/webhooks")]
public class WebhookController : ControllerBase
{
    private readonly ICoordinator _coordinator;
    private readonly ILogger<WebhookController> _logger;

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

```csharp
public class MessageConsumer
{
    private readonly ICoordinator _coordinator;
    private readonly ILogger<MessageConsumer> _logger;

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
    
    await _coordinator.Idempotency.RunAsync(
        key: $"order:create:{idempotencyKey}",
        ttl: TimeSpan.FromHours(24),
        async () =>
        {
            orderId = await CreateOrderInternalAsync(dto);
        });

    return CreatedAtAction(
        nameof(GetOrder),
        new { id = orderId },
        new { orderId });
}
```

## Saga Examples

### Basic Saga Pattern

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

```csharp
public class OrderSagaCoordinator
{
    private readonly ICoordinator _coordinator;
    private readonly IInventoryService _inventory;
    private readonly IPaymentService _payment;
    private readonly IShippingService _shipping;
    private readonly INotificationService _notification;
    private readonly ILogger<OrderSagaCoordinator> _logger;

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

```csharp
public class DataImportSaga
{
    private readonly ICoordinator _coordinator;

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

```csharp
public class TravelBookingSaga
{
    private readonly ICoordinator _coordinator;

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

```csharp
[ApiController]
[Route("api/orders")]
public class OrderController : ControllerBase
{
    private readonly ICoordinator _coordinator;
    private readonly ILogger<OrderController> _logger;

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

```csharp
services.AddCoordination(opt =>
{
    opt.RedisConnectionString = "localhost:6379";
});
```

Redis is the only backend supported by `AddCoordination`, and `RedisConnectionString` is its only option. All store operations support TTLs. Locks are acquired with `SET NX PX` and released with atomic Lua scripts.

## Advanced Usage

### Combining Multiple Coordination Primitives

```csharp
public class ComplexOrderProcessor
{
    private readonly ICoordinator _coordinator;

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

```csharp
public class ResilientProcessor
{
    private readonly ICoordinator _coordinator;
    private readonly ILogger<ResilientProcessor> _logger;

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

```csharp
public class BatchProcessor
{
    private readonly ICoordinator _coordinator;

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

Chd.Coordination, version 2.1.9, by Mehmet Yoldaş. MIT license. Targets .NET Standard 2.0. Provides distributed lock, idempotency, and saga coordination.

## Changelog

### v2.2.0

- README shortened; full documentation moved to this reference.

### v2.1.9

- Saga steps can take a compensation action: `saga.Step(name, action, compensate)`. See [Saga with Compensation](#saga-with-compensation).

### v2.1.8

- `AddCoordination` now registers `IDatabase` and `IFencingTokenProvider` (`RedisFencingTokenProvider`, backed by Redis `INCR`), so it works on its own. Both use `TryAdd`, so your own registrations are kept.
- `RedisIdempotency.RunAsync` claims the key atomically (`SET NX`) before running the action. Concurrent calls with the same key wait until the running call finishes, and the action runs once. If the action throws, the claim is removed and the exception is rethrown, so a later call can try again. The method now observes its `CancellationToken`.
- `CoordinationContext` implements value equality (`Equals`, `GetHashCode`) and `ToString`.
- Lock, idempotency and saga operations now record the metrics listed under [Available Metrics](#available-metrics).

### v2.1.6

- Restored `IDistributedLock.RunAsync` for callers using the pre-2.1 lock API.
- Restored the public `CoordinationContext` constructor and `LockKey` property.
- Preserved both parameterless and saga-aware `CoordinationContext.Create` methods.
- Kept `AcquireAsync` and the fencing-token lock API introduced in 2.1.x.

### v2.0.6

Added XML documentation for 80+ public interfaces, classes and methods, including parameter descriptions, return values and usage examples. This made the API easier to discover in Visual Studio and VS Code through IntelliSense tooltips, and improved navigation.

Documented interfaces include `ICoordinationMetrics`, `ICoordinator`, `IIdempotency`, `IKeyValueStore`, `IDistributedLock`, `IFencingLockCoordinator` and `ISagaCoordinator`. Documented classes include `LockHandle`, `CoordinationContext`, `FencingLockCoordinator`, `RetryPolicy` and all stores: `RedisKeyValueStore`, `InMemoryKeyValueStore`, `EtcdKeyValueStore`, `ZooKeeperKeyValueStore` and `CompositeKeyValueStore`.

This was a documentation-only release with no breaking changes and full backward compatibility with 2.0.5. To migrate, update the package; no code changes are needed:

```bash
dotnet add package Chd.Coordination --version 2.0.6
```

### v2.0.5

Redis-based distributed coordination with fencing tokens, idempotency, saga orchestration and multiple store implementations.

### v2.0.4

#### Completed Features

All key-value stores implement the full `IKeyValueStore` interface:

- `TryAcquireAsync()`: acquire a distributed lock with a TTL
- `ReleaseAsync()`: release a lock after validating the owner
- `ExistsAsync()`: check whether a key exists and hasn't expired
- `SetAsync()`: set a key-value pair with a TTL
- `TrySetAsync()`: conditional set (`SET NX`)
- `GetAsync()`: get a value
- `CompareAndDeleteAsync()`: atomically compare and delete

`InMemoryKeyValueStore` uses a thread-safe `ConcurrentDictionary` with automatic TTL expiration and can be used for unit tests and lightweight scenarios.

`RedisKeyValueStore` implements all interface methods. It uses Lua scripts for atomic operations and `SET NX PX` to acquire locks, and supports `CancellationToken` throughout.

`CompositeKeyValueStore` wraps another store and forwards calls to it, including cancellation tokens, for multi-backend scenarios.

#### In Progress

As recorded for v2.0.4:

- Fencing tokens / linearizable lock: infrastructure ready, production hardening in progress.
- Retry policies: basic implementation available; advanced backoff strategies planned.
- OpenTelemetry / metrics: interface defined, full telemetry integration planned.
- ZooKeeper / etcd backends: stubs created, full implementations planned for future releases.

#### Key Improvements

Along with the unified store interface and in-memory testing, all async operations gained `CancellationToken` support, nullable reference types were enabled, and the core components were completed and tested.

## Contributing

Pull requests are welcome.

## Links

- [NuGet Package](https://www.nuget.org/packages/Chd.Coordination/)
- [GitHub Repository](https://github.com/mehmet-yoldas/Chd.Tutorials)
- [Documentation](https://github.com/mehmet-yoldas/Chd.Tutorials)

Issues and feedback are welcome in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).
