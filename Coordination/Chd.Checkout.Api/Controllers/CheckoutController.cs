using System.Diagnostics;
using Chd.Checkout.Api.Services;
using Chd.Coordination.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace Chd.Checkout.Api.Controllers;

[ApiController]
[Route("api/checkout")]
public sealed class CheckoutController : ControllerBase
{
    private readonly ICoordinator _coordinator;
    private readonly CheckoutStore _store;
    private readonly IConfiguration _configuration;

    public CheckoutController(
        ICoordinator coordinator,
        CheckoutStore store,
        IConfiguration configuration)
    {
        _coordinator = coordinator;
        _store = store;
        _configuration = configuration;
    }

    [HttpGet]
    public IActionResult Status()
    {
        return Ok(new
        {
            redis = _configuration["Redis:ConnectionString"] ?? "localhost:3334",
            stock = _store.Stock,
            soldCount = _store.SoldCount,
            totalChargesExecuted = _store.TotalChargesExecuted
        });
    }

    [HttpPost("lock/reset")]
    public IActionResult ResetLockStock([FromBody] ResetStockRequest? request)
    {
        var stock = request?.Stock ?? 1;
        _store.ResetStock(stock);
        return Ok(new
        {
            stock = _store.Stock,
            soldCount = _store.SoldCount
        });
    }

    [HttpPost("lock/purchase")]
    public async Task<IActionResult> PurchaseWithLock(
        [FromBody] PurchaseRequest? request,
        CancellationToken cancellationToken)
    {
        var buyer = string.IsNullOrWhiteSpace(request?.Buyer) ? "Buyer" : request.Buyer.Trim();
        var sw = Stopwatch.StartNew();
        var sold = false;
        var remainingStock = _store.Stock;

        await _coordinator.Lock.RunAsync(
            key: "checkout:stock:last-item",
            ttl: TimeSpan.FromSeconds(10),
            async ct =>
            {
                // Hold the critical section briefly so concurrent requests visibly queue on Redis.
                await Task.Delay(80, ct);
                (sold, remainingStock) = _store.TryReserveOne();
            },
            cancellationToken);

        return Ok(new
        {
            buyer,
            acquiredLock = true,
            sold,
            remainingStock,
            soldCount = _store.SoldCount,
            reason = sold ? "Reserved item under distributed lock" : "Out of stock",
            elapsedMs = sw.ElapsedMilliseconds
        });
    }

    [HttpPost("idempotency/charge")]
    public async Task<IActionResult> ChargeIdempotent(
        [FromBody] ChargeRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Key))
            return BadRequest("Idempotency key is required.");

        var key = request.Key.Trim();
        var amount = request.Amount > 0 ? request.Amount : 149.90m;
        var sw = Stopwatch.StartNew();
        var executed = false;

        await _coordinator.Idempotency.RunAsync(
            key: $"checkout:payment:{key}",
            ttl: TimeSpan.FromMinutes(5),
            async () =>
            {
                executed = true;
                await Task.Delay(150, cancellationToken);
                _store.RecordCharge(key, amount);
            },
            cancellationToken);

        var found = _store.TryGetReceipt(key, out var receipt);
        receipt ??= new PaymentReceipt(
            ReceiptId: "PRIOR-SESSION",
            Key: key,
            Amount: amount,
            ChargeNumber: _store.TotalChargesExecuted,
            ChargedAtUtc: DateTimeOffset.UtcNow);

        return Ok(new
        {
            key,
            executed,
            duplicate = !executed,
            fromPriorSession = !found,
            receipt,
            totalChargesExecuted = _store.TotalChargesExecuted,
            elapsedMs = sw.ElapsedMilliseconds
        });
    }

    [HttpPost("saga/order")]
    public async Task<IActionResult> RunOrderSaga(
        [FromBody] OrderSagaRequest? request,
        CancellationToken cancellationToken)
    {
        var failStep = string.IsNullOrWhiteSpace(request?.FailStep) || request.FailStep == "none"
            ? null
            : request.FailStep.Trim();

        // Completed steps stay in Redis for a day, so every run gets a fresh saga id.
        var sagaId = $"order-{Guid.NewGuid():N}";
        var sw = Stopwatch.StartNew();
        var events = new List<SagaEvent>();

        var stockReserved = false;
        var paymentCharged = false;
        var shipmentCreated = false;
        var succeeded = true;
        string? error = null;

        try
        {
            await _coordinator.Saga.RunAsync(sagaId, async saga =>
            {
                await saga.Step(
                    "reserve-stock",
                    async () =>
                    {
                        await Task.Delay(120, cancellationToken);
                        if (failStep == "reserve-stock")
                        {
                            events.Add(new SagaEvent("reserve-stock", "error", "failed", "Warehouse rejected stock reservation", sw.ElapsedMilliseconds));
                            throw new InvalidOperationException("Warehouse rejected stock reservation");
                        }

                        stockReserved = true;
                        events.Add(new SagaEvent("reserve-stock", "action", "ok", "Reserved stock for order", sw.ElapsedMilliseconds));
                    },
                    async () =>
                    {
                        await Task.Delay(90, cancellationToken);
                        stockReserved = false;
                        events.Add(new SagaEvent("reserve-stock", "compensation", "ok", "Released reserved stock", sw.ElapsedMilliseconds));
                    });

                await saga.Step(
                    "charge-payment",
                    async () =>
                    {
                        await Task.Delay(120, cancellationToken);
                        if (failStep == "charge-payment")
                        {
                            events.Add(new SagaEvent("charge-payment", "error", "failed", "Card declined by payment gateway", sw.ElapsedMilliseconds));
                            throw new InvalidOperationException("Card declined by payment gateway");
                        }

                        paymentCharged = true;
                        events.Add(new SagaEvent("charge-payment", "action", "ok", "Charged customer payment", sw.ElapsedMilliseconds));
                    },
                    async () =>
                    {
                        await Task.Delay(90, cancellationToken);
                        paymentCharged = false;
                        events.Add(new SagaEvent("charge-payment", "compensation", "ok", "Refunded customer payment", sw.ElapsedMilliseconds));
                    });

                await saga.Step("create-shipment", async () =>
                {
                    await Task.Delay(120, cancellationToken);
                    if (failStep == "create-shipment")
                    {
                        events.Add(new SagaEvent("create-shipment", "error", "failed", "Carrier service unavailable", sw.ElapsedMilliseconds));
                        throw new InvalidOperationException("Carrier service unavailable");
                    }

                    shipmentCreated = true;
                    events.Add(new SagaEvent("create-shipment", "action", "ok", "Created shipment label", sw.ElapsedMilliseconds));
                });
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            succeeded = false;
            error = ex.Message;
        }

        return Ok(new
        {
            sagaId,
            succeeded,
            failStep = failStep ?? "none",
            error,
            events,
            finalState = new
            {
                stockReserved,
                paymentCharged,
                shipmentCreated
            }
        });
    }

    public sealed record ResetStockRequest(int? Stock);
    public sealed record PurchaseRequest(string? Buyer);
    public sealed record ChargeRequest(string Key, decimal Amount);
    public sealed record OrderSagaRequest(string? FailStep);
    public sealed record SagaEvent(string Step, string Kind, string Status, string Detail, long AtMs);
}
