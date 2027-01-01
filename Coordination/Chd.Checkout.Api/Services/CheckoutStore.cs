using System.Collections.Concurrent;

namespace Chd.Checkout.Api.Services;

public sealed class CheckoutStore
{
    private readonly ConcurrentDictionary<string, PaymentReceipt> _receipts = new();
    private int _stock = 1;
    private int _soldCount;
    private int _totalCharges;

    public int Stock => Volatile.Read(ref _stock);
    public int SoldCount => Volatile.Read(ref _soldCount);
    public int TotalChargesExecuted => Volatile.Read(ref _totalCharges);

    public void ResetStock(int stock)
    {
        Volatile.Write(ref _stock, Math.Max(0, stock));
        Volatile.Write(ref _soldCount, 0);
    }

    // Must be called while holding the distributed lock.
    public (bool Sold, int RemainingStock) TryReserveOne()
    {
        if (_stock <= 0)
            return (false, 0);

        _stock--;
        _soldCount++;
        return (true, _stock);
    }

    public PaymentReceipt RecordCharge(string key, decimal amount)
    {
        var chargeNumber = Interlocked.Increment(ref _totalCharges);
        var receipt = new PaymentReceipt(
            ReceiptId: $"RCP-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            Key: key,
            Amount: amount,
            ChargeNumber: chargeNumber,
            ChargedAtUtc: DateTimeOffset.UtcNow);
        _receipts[key] = receipt;
        return receipt;
    }

    public bool TryGetReceipt(string key, out PaymentReceipt? receipt)
        => _receipts.TryGetValue(key, out receipt);
}

public sealed record PaymentReceipt(
    string ReceiptId,
    string Key,
    decimal Amount,
    int ChargeNumber,
    DateTimeOffset ChargedAtUtc);
