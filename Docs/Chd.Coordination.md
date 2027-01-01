# Chd.Coordination

[Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination) aynı işi birden fazla süreçte tek sahibi olacak şekilde yürütür. Arka uç Redis’tir.

Kayıt:

```csharp
services.AddCoordination(opt =>
{
    opt.RedisConnectionString = "localhost:3334";
});
```

`ICoordinator` üç kapı sunar: `Lock`, `Idempotency`, `Saga`.

## Kilit

Aynı anahtarı alan ikinci çağrı, ilki bitene kadar bekler. Farklı anahtarlar birbirini beklemez.

```csharp
await coordinator.Lock.RunAsync(
    key: "inventory:update:product-123",
    ttl: TimeSpan.FromSeconds(10),
    async ct =>
    {
        await UpdateStock(ct);
    });
```

`ttl` kilidin en fazla ne kadar tutulacağını söyler. İş bitince kilit bırakılır.

## Idempotency

Aynı anahtar süre dolmadan ikinci kez gelirse gövde yeniden çalışmaz.

```csharp
await coordinator.Idempotency.RunAsync(
    key: $"notification:send:{notificationId}",
    ttl: TimeSpan.FromMinutes(5),
    async () =>
    {
        await SendEmail();
    });
```

## Saga

Uzun işi adlı adımlara böler. Adım durumu Redis’te durur; yarım kalan iş kaldığı yerden okunabilir.

```csharp
await coordinator.Saga.RunAsync("user-onboarding-123", async saga =>
{
    await saga.Step("create-account", async () => await CreateAccount());
    await saga.Step("send-welcome-email", async () => await SendWelcome());
    await saga.Step("setup-preferences", async () => await SetupPreferences());
});
```

### Telafi (compensation)

`Step` metodunun, adımı geri alan bir telafi alan aşırı yüklemesi vardır. Sonraki bir adım hata verirse tamamlanan adımların telafileri ters sırada çalışır ve asıl hata çağırana iletilir. Telafi edilen adımın tamamlandı kaydı Redis'ten silinir; aynı saga yeniden çalıştırıldığında bu adımlar tekrar yürütülür.

`SagaExample.Example4_SagaWithCompensation` stoğu ayırır, ödemeyi alır, kargo adımında hata verir:

```csharp
await coordinator.Saga.RunAsync($"order-compensate-{orderId}", async saga =>
{
    await saga.Step("reserve-stock", ReserveStockAsync, ReleaseStockAsync);
    await saga.Step("charge-payment", ChargePaymentAsync, RefundPaymentAsync);
    await saga.Step("ship-order", ShipOrderAsync); // hata verir
});
```

Kargo adımı başarısız olunca önce `RefundPaymentAsync`, sonra `ReleaseStockAsync` çalışır. Örnek her çalıştırmada yeni bir `orderId` üretir; tamamlanan adımlar Redis'te bir gün kaldığı için sabit bir kimlik sonraki çalıştırmada adımları atlatırdı.

## Çalıştır

Redis ayakta olsun.

```bash
cd Coordination/Chd.Coordination.Tutorials
dotnet run
```

Menü:

1. Distributed Lock. Dört örnek: temel kilit, sonuçlu kilit, aynı anahtarı bekleyen üç iş, zaman aşımı.
2. Idempotency. Bildirim, önbellek ve ödeme.
3. Saga. Onboarding, hatalı rezervasyon, sipariş, telafi ile sipariş.
4. Gerçek dünya senaryoları. Bu üçünü bir arada kullanan akışlar.

Üç yapıyı (dağıtık kilit, idempotency ve telafili saga) tarayıcıdan denemek için `Chd.Tutorials.Launcher` içinde **12. Distributed Coordination** seçeneğini açın (ekran http://localhost:3371, API http://localhost:3370, Redis 3334; bkz. [web demo anlatımı](../Coordination/Chd.Checkout.Api/README.tr.md)).

Aynı çağrıların testleri `Chd.UnitTest` içindedir. `dotnet test` Redis ister.
