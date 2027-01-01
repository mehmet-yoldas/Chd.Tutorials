# Dağıtık Koordinasyon

Bu demo, [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination) kütüphanesinin Redis üzerinde dağıtık kilit, idempotency ve telafili saga işlemlerini nasıl yönettiğini gösterir. Tek bir ekrandan stoktaki son ürün için eşzamanlı satın alma istekleri gönderebilir, aynı anahtarla tekrarlı ödeme çağrısı yapabilir ve sonraki bir adım hata verdiğinde tamamlanan adımları ters sırada geri alan üç adımlı sipariş sagasını çalıştırabilirsiniz. Ekran giriş gerektirmez.

[English](README.md)

## Aç

`Chd.Tutorials.Launcher` projesini çalıştırın ve **12** seçeneğini seçin. Docker Desktop açık olmalıdır; launcher, paylaşılan `chd-redis` konteynerı çalışmıyorsa 3334 portunda başlatır.

| Ne | Adres |
|---|---|
| Distributed Coordination | http://localhost:3371 |
| API | http://localhost:3370 |
| Redis | localhost:3334 |

`Program.cs` kütüphaneyi `AddCoordination(opt => opt.RedisConnectionString = ...)` ile kaydeder.

## Ekranın anlattığı şey

| Bölüm | Ne yaparsınız | Ne çalışır |
|---|---|---|
| Distributed Lock | Stoğu 1'e sıfırlayıp 5 eşzamanlı satın alma gönderin | `_coordinator.Lock.RunAsync`, `checkout:stock:last-item` anahtarında istekleri sıraya koyar. Yalnızca bir alıcı ürünü alır; diğerleri stok yok yanıtı alır ve stok eksiye düşmez |
| Idempotency | Aynı anahtarla 4 eşzamanlı ödeme gönderin veya bir kez daha deneyin | `_coordinator.Idempotency.RunAsync`, `checkout:payment:{key}` için ödeme gövdesini yalnızca bir kez çalıştırır. Eşzamanlı ve tekrarlı çağrılar gövdeyi atlar ve aynı makbuzu alır |
| Saga with Compensation | Hata verecek adımı seçip (varsayılan `create-shipment`) siparişi çalıştırın | `_coordinator.Saga.RunAsync`, `reserve-stock`, `charge-payment` ve `create-shipment` adımlarını yürütür. Hata oluştuğunda `saga.Step(name, action, compensate)` ile kaydedilen telafiler ters sırada çalışır |

## Kendiniz çalıştırın

Depo kökünden Redis'i başlatın:

```bash
docker compose -f docker-compose.monitoring.yml up -d redis
```

API'yi çalıştırın:

```bash
cd Coordination/Chd.Checkout.Api
dotnet run --urls http://localhost:3370
```

Başka bir terminalde:

```bash
npm run dev --prefix Coordination/chd.checkout.web
```

## Bu demoda kullanılan kütüphaneler

API projesi tek bir Chd paketine başvurur: [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination).

### Bu demoda Chd.Coordination

**Nerede bağlanıyor?** `Program.cs` Redis koordinasyonunu tek çağrıyla kaydeder:

```csharp
builder.Services.AddCoordination(opt =>
{
    opt.RedisConnectionString = builder.Configuration["Redis:ConnectionString"] ?? "localhost:3334";
});
```

**Bu demoda ne yapıyor?** `CheckoutController`, `ICoordinator` enjekte eder ve üç yapıyı da kullanır:

- `POST /api/checkout/lock/purchase` stok ayırma işlemini `_coordinator.Lock.RunAsync("checkout:stock:last-item", TimeSpan.FromSeconds(10), async ct => ...)` içine alır.
- `POST /api/checkout/idempotency/charge` ödeme kaydını `_coordinator.Idempotency.RunAsync($"checkout:payment:{key}", TimeSpan.FromMinutes(5), async () => ...)` içine alır.
- `POST /api/checkout/saga/order` her çağrıda yeni bir `sagaId` ile `_coordinator.Saga.RunAsync(sagaId, async saga => ...)` çalıştırır; `reserve-stock` ve `charge-payment` adımlarına `saga.Step(name, action, compensate)` ile telafi ekler.

**Çalışırken görmek için.** Menü **12**'yi çalıştırın. Stok 1 iken 5 eşzamanlı satın alma gönderin ve yalnızca birinin başarılı olduğunu görün. Aynı anahtarla 4 eşzamanlı ödeme gönderin; sunucudaki ödeme sayacının yalnızca 1 arttığını ve dört isteğin de aynı makbuz numarasını aldığını doğrulayın. `create-shipment` adımı hata verecek şekilde sagayı çalıştırın; önce `charge-payment` iadesinin, ardından `reserve-stock` stok bırakma işleminin çalıştığını izleyin.
