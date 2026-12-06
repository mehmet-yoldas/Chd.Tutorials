# Chd.Coordination

[Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination) aynı işi birden fazla süreçte tek sahibi olacak şekilde yürütür. Arka uç Redis’tir.

Kayıt:

```csharp
services.AddCoordination(opt =>
{
    opt.RedisConnectionString = "localhost:6379";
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

## Çalıştır

Redis ayakta olsun.

```bash
cd Coordination/Chd.Coordination.Examples
dotnet run
```

Menü:

1. Distributed Lock. Dört örnek: temel kilit, sonuçlu kilit, aynı anahtarı bekleyen üç iş, zaman aşımı.
2. Idempotency. Bildirim, önbellek ve ödeme.
3. Saga. Onboarding, hatalı rezervasyon, sipariş.
4. Gerçek dünya senaryoları. Bu üçünü bir arada kullanan akışlar.

Aynı çağrıların testleri `Chd.UnitTest` içindedir. `dotnet test` Redis ister.
