# CHD Tutorials

Bu depoda CHD kütüphanelerini tek başına API çağrıları olarak değil, gerçek uygulama akışlarının içinde görebilirsiniz. Amaç yalnızca bir paketin nasıl eklendiğini göstermek değil; tekrar eden kodu, çalışma zamanı riskini ve iş kuralı değişikliğinin maliyetini nerede azalttığını örneklemektir.

Bu yaklaşımın karşılığını DTO ile entity arasındaki alanları tek tek kopyalamadan eşlemede, Redis önbelleğini kısa bir tanımla kullanıp yazma sonrasında doğru grubu temizlemede ve aynı ödeme isteğinin iki kez işlenmesini önlemede görebilirsiniz. İş akışı tarafında aynı satın alma sürecinin iki sürümü yan yana duruyor: birinde sıradaki adım C# koşullarından seçiliyor, diğerinde yönlendirme kuralı Designer'dan düzenleniyor. Farkı çalışan demoda ve kodda kendiniz inceleyebilirsiniz.

## Bu depoda hangi sorunlara çözüm bulabilirsiniz?

| Uygulamada sık karşılaşılan ihtiyaç | CHD'nin yaklaşımı | Günlük geliştirmedeki karşılığı |
|---|---|---|
| Birden fazla sunucu aynı sipariş veya ödemeyi eşzamanlı işliyor | Redis tabanlı kilit, idempotency ve Saga | Aynı işi çakıştırmadan yürütmek; yarım kalan çok adımlı işlemin nerede olduğunu izlemek |
| DTO ile entity arasında alanları tekrar tekrar kopyalamak | Derlemede üretilen, doğrudan C# atamalarından oluşan eşlemeler | `Product product = dto` ile iki yönlü dönüşüm; çalışma anında mapper profili veya reflection yok |
| Her metoda log kodu eklemek ve olayları merkezi sisteme ayrı ayrı bağlamak | `[Logged]` ile ortak metot kayıtları, tek uygulama yapılandırmasıyla Graylog çıkışı | Her metot için ayrı log altyapısı yazmadan aynı kayıt düzenini kullanmak |
| Redis okuma/yazma kodu yazmak, değişiklikten sonra önbelleği temizlemeyi unutmamak | TTL'li `[Cache]` ve aynı gruba bağlı `[UnCache]` | Ürün listesi önbellekte bulunduğunda veritabanı sorgusu tekrarlanmaz; ürün değişikliğinde ilgili grup temizlenir |
| Veritabanı şemasını ve başlangıç verisini ortamlarda aynı sırayla kurmak | Sürümlü `Up` / `Down` C# migration'ları | POS tabloları ve örnek veriler için tekrarlanabilir kurulum/değişiklik adımları |
| Karmaşık yönlendirme kuralları değiştikçe kodun farklı yerlerini güncellemek | Adımlar ve koşullu geçişler kayıtlı workflow tanımında; Designer'dan düzenlenir | Süreç sahibi, mevcut kurallar içinde akışı değiştirebilir; sırf yönlendirme kuralı için yeni sürüm gerekmez |
| Her CRUD ekranı için form ve tabloyu baştan yazmak | C# modelindeki alan tanımlarını API üzerinden React ekranına taşımak | Alan ve sütun tanımı tekrar etmez; aynı CRUD arayüzü ortak biçimde üretilir |
| Resim ve dosyayı S3 kurmadan saklamak | MinIO'ya yükleme, resim hattı ve API'nin yanındaki klasör | Media gallery |
| Notu ilişkisel şemanın dışında belge olarak tutmak | Tip adıyla ya da verilen adla açılan MongoDB koleksiyonu | NoSQL notes |
| Notu Kafka'ya veya RabbitMQ'ya verip hangisinin aldığını görmek | Produce, SendMessage ve MQUtils.Send; her broker kendi sütununda | MessageBrokers |
| Açık olan her tarayıcının sıradaki cümleyi duyması | Açık kalan soket ve API'den yapılan yayın | WebSocket room |

## İçindekiler

- [Önce çalışan demoyu görün](#once-calisan-demoyu-gorun)
- [Örneklerde nasıl ilerlemeli?](#orneklerde-nasil-ilerlemeli)
- [Projeleri çalıştırma](#projeleri-calistirma)
- [Kütüphaneler ve kullanım alanları](#kutuphaneler-ve-kullanim-alanlari)
- [Chd.Coordination](#chdcoordination)
- [Chd.Mapping.Roslyn](#chdmappingroslyn)
- [Chd.Logging](#chdlogging)
- [Chd.Caching](#chdcaching)
- [Chd.Migrations](#chdmigrations)
- [Chd.Workflow](#chdworkflow)
- [Chd.AutoUI](#chdautoui)
- [Chd.Min.IO](#chdminio)
- [Chd.Mongo.Client](#chdmongoclient)
- [Chd.Kafka](#chdkafka)
- [Chd.MQ](#chdmq)
- [Chd.Web.Socket](#chdwebsocket)
- [Lisans](#lisans)

## Önce çalışan demoyu görün

Depoyu tanımanın en kolay yolu `Chd.Demo.Launcher` ile bir örneği çalıştırmak:

1. **Workflow After**, **Chd Auto UI**, **Media gallery**, **NoSQL notes** ve **MessageBrokers** için Docker Desktop'ı açın. **Workflow Before** ve **WebSocket room** Docker gerektirmez.
2. Visual Studio'da `Chd.Demo.Launcher` projesini başlangıç projesi seçin.
3. F5'e basıp menüden bir demo açın.
4. Önce ekranı kullanarak işi deneyin; sonra kararın verildiği API ve kaynak kodunu inceleyin.

Workflow karşılaştırması için menüdeki iki satın alma demosunu açın:

- **Workflow Before:** Satın alma talebinin sıradaki onay adımını API içindeki `Route` koşulları belirler. Arayüz `http://localhost:3337/`, API `http://localhost:3336/` adresindedir.
- **Workflow After:** Aynı talep, sıradaki onay adımını veritabanındaki düzenlenebilir workflow tanımından alır. Arayüz `http://localhost:3339/`, API `http://localhost:3338/` adresindedir.

Bu fark yalnızca ekrandaki düğmelerde değil: Before sürümünde onay rotası kaynak kodda; After sürümünde bu rotayı yetkili kullanıcı Designer üzerinden değiştirebilir. Yalnızca yönlendirme kuralı değişiyorsa kod güncellemesi veya yeni sürüm gerekmez.

Menüde **Chd Auto UI** POS demosu bulunur.

**Media gallery** menü 4'tür ve [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) kullanır. Ekran http://localhost:3349/ , API http://localhost:3348/ adresindedir. Resim hattını, dosyayı olduğu gibi saklamayı, okurken boyutlandırmayı, eski kopyası duran değiştirmeyi, kopya bırakarak silmeyi, kalıcı silmeyi ve yerel klasöre yazmayı gösterir. MinIO konsolu http://localhost:9011/ , kullanıcı `minioadmin`, şifre `minioadmin`, bucket `gallery`. Çağrılar [Gallery/Chd.Gallery.Api/README.tr.md](Gallery/Chd.Gallery.Api/README.tr.md) dosyasındadır.

**NoSQL notes** menü 5'tir ve [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) kullanır. Ekran http://localhost:3351/ , API http://localhost:3350/ adresindedir. `AddMongoDB` çağrısının `MongoDB` bölümünü okumasını, ardından aynı notun `GetTable<Note>()` veya `GetTable<Note>("notes")` ile eklenmesini, değiştirilmesini ve silinmesini gösterir. MongoDB 27018 portundadır, kullanıcı `mongoadmin`, şifre `mongoadmin`, veritabanı `notes`. Çağrılar [NoSql/Chd.Notes.Api/README.tr.md](NoSql/Chd.Notes.Api/README.tr.md) dosyasındadır.

**MessageBrokers** menü 6'dır ve [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) ile [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) kullanır. Ekran http://localhost:3353/ , API http://localhost:3352/ adresindedir. Kafka'da `MessageProducer.Produce`, RabbitMQ'da `Producer.SendMessage` ve `MQUtils.Send` gösterir. Not, tüketici alınca o broker'ın sütununa döner. Kafka 9094 portundadır. RabbitMQ 5673 portundadır, kullanıcı `rabbitadmin`, şifre `rabbitadmin`; yönetim ekranı http://localhost:15673/ . Çağrılar [MessageBrokers/Chd.Dispatch.Api/README.tr.md](MessageBrokers/Chd.Dispatch.Api/README.tr.md) dosyasındadır.

**WebSocket room** menü 7'dir ve [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) kullanır. Ekran http://localhost:3355/ , API http://localhost:3354/ adresindedir. Soketin açık kaldığını gösterir: bir gönderim açık olan her masaya gider, `BroadcastMessage` ile API de konuşur. Soket `ws://localhost:6502/room`. Docker gerekmez. Çağrılar [Socket/Chd.Room.Api/README.tr.md](Socket/Chd.Room.Api/README.tr.md) dosyasındadır.

## Örneklerde nasıl ilerlemeli?

- **Coordination:** Aynı ödemenin iki kez işlenmesi veya iki sunucunun aynı stoğu güncellemesi senaryosuyla başlayın. Kilit, idempotency ve saga örneklerini `Chd.Coordination.Examples` içinde ayrı ayrı deneyin.
- **Mapping:** `Chd.LoadTests` menüsünde 6'yı seçip 1.000 öğelik yük karşılaştırmasını Grafana'da izleyin; ardından `Chd.Mapping.Bechmark` içindeki DTO'yu ve derlemenin ürettiği kodu açın.
- **POS:** AutoUI demosunda ürün ekleyip düzenleyin. C# modelindeki alan tanımlarının API üzerinden React formu ve tablosuna nasıl ulaştığını takip edin.
- **Workflow:** Menü 2 ve 3'ü karşılaştırın. Birinde sırayı `Route`, diğerinde veritabanındaki workflow tanımı belirler.

## Projeleri çalıştırma

Visual Studio'da aşağıdaki projelerden birini başlangıç projesi seçip F5'e basın.

| Başlangıç projesi | Ne yapar? |
|---|---|
| `Chd.Demo.Launcher` | Seçilen API ve web demosunu başlatır, hazır olunca tarayıcıyı açar. |
| `Chd.LoadTests` | Yük senaryolarını çalıştırır; ölçümleri Grafana'da gösterir. |

### POS ve satın alma demoları

| Menü | Tarayıcı | API ve veri |
|---|---|---|
| **Chd Auto UI** | http://localhost:4000 | API http://localhost:5218 adresinde; veri `chd_pos` veritabanında |
| **Workflow Before** | http://localhost:3337 | API http://localhost:3336 adresinde; SQLite kullanır |
| **Workflow After** | http://localhost:3339 | API http://localhost:3338 adresinde; `chd_purchasing_workflow` veritabanını kullanır |
| **Media gallery** | http://localhost:3349 | [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO). API http://localhost:3348 adresinde; resim ve video MinIO'da, port 9010. [Anlatım](Gallery/Chd.Gallery.Api/README.tr.md) |
| **NoSQL notes** | http://localhost:3351 | [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client). API http://localhost:3350 adresinde; belgeler MongoDB'de, port 27018. [Anlatım](NoSql/Chd.Notes.Api/README.tr.md) |
| **MessageBrokers** | http://localhost:3353 | [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) ve [Chd.MQ](https://www.nuget.org/packages/Chd.MQ). API http://localhost:3352 adresinde; Kafka port 9094, RabbitMQ port 5673. [Anlatım](MessageBrokers/Chd.Dispatch.Api/README.tr.md) |
| **WebSocket room** | http://localhost:3355 | [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket). API http://localhost:3354 adresinde; soket ws://localhost:6502/room. [Anlatım](Socket/Chd.Room.Api/README.tr.md) |

PostgreSQL kullanan demolar için Docker Desktop açık olmalıdır. Launcher, PostgreSQL'i 3333 portunda başlatır ve eksik veritabanlarını oluşturur. POS demosu ayrıca Redis'i 3334 portunda kullanır; Graylog olayları 3335 portuna gönderilir.

Coordination ve yük testleri için Redis'i ayrıca 6379 portunda başlatın:

```bash
docker run -d -p 6379:6379 redis:7-alpine
```

## Kütüphaneler: hangi işte ne sağlar?

| Kütüphane | Ne kazandırır? | Depodaki örnek |
|---|---|---|
| [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination) | Dağıtık kilit ve idempotency ile eşzamanlı/tekrarlı işleri yönetir; Saga adımlarını izler | Sipariş, stok ve ödeme |
| [Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) | DTO/entity kopyalama kodunu derlemede üretir; doğrudan atama, build'de görünen desteklenen hatalar, bu dönüşüm için IMapper/profil kurulumu yok | POS API ve 1.000 öğelik eşleme yük testi |
| [Chd.Logging](https://www.nuget.org/packages/Chd.Logging) | `[Logged]` ile ortak metot kayıtlarını uygular; logları dosyaya ve Graylog'a yönlendirir | POS ürün işlemleri |
| [Chd.Caching](https://www.nuget.org/packages/Chd.Caching) | Redis önbelleği ve geçersiz kılmayı attribute'larla tanımlar; elle get/set kodunu azaltır | 30 saniyelik ürün listesi önbelleği |
| [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) | Şema ve veri değişikliklerini sürümlü, tekrarlanabilir C# adımlarıyla yönetir | POS PostgreSQL kurulumu |
| [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) | Koda gömülü adım seçimini düzenlenebilir workflow tanımına taşır | İzin, destek ve satın alma |
| [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI) | C# modelindeki alan tanımlarından form ve tablo üretir; ekran tanımını iki yerde tutma ihtiyacını azaltır | POS yönetim ekranları |
| [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) | Dosyayı MinIO'da saklar, resim hattını çalıştırır, aynı yüklemeyi yerel klasöre de yazar | [Media gallery](Gallery/Chd.Gallery.Api/README.tr.md) |
| [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) | MongoDB'yi `MongoDB` bölümünden açar; koleksiyonu tip adıyla ya da verilen adla okur | [NoSQL notes](NoSql/Chd.Notes.Api/README.tr.md) |
| [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) | `MessageProducer.Produce` ile yayınlar, `OnMessageDelivered` ile alır | [MessageBrokers](MessageBrokers/Chd.Dispatch.Api/README.tr.md) |
| [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) | `SendMessage` veya `MQUtils.Send` ile yayınlar, `ReceiveAction` ile alır | [MessageBrokers](MessageBrokers/Chd.Dispatch.Api/README.tr.md) |
| [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) | Soketi açık tutar; bir gönderimi bağlı her tarayıcıya iletir | [WebSocket room](Socket/Chd.Room.Api/README.tr.md) |

## Chd.Coordination

Paketi ekleyip servislere bir kez kaydedin; kullanacağınız yerde `ICoordinator` bağımlılığını alın.

```csharp
services.AddCoordination(opt =>
{
	opt.RedisConnectionString = "localhost:6379";
});
```

**Kilit.** Aynı anahtar için aynı anda yalnızca bir iş kritik bölüme girer; diğer çağrı kilit bırakılana veya TTL dolana kadar bekler. Farklı anahtarlar birbirini engellemez. Örneğin iki sunucu aynı stok kaydını güncellerken kayıp güncelleme ve çakışma riskini azaltır.

```csharp
await coordinator.Lock.RunAsync(
	key: "inventory:product-123",
	ttl: TimeSpan.FromSeconds(10),
	async ct => await UpdateStock(ct));
```

**Idempotency.** Aynı anahtarla gelen ödeme gibi yinelenebilir istek, belirlenen TTL boyunca tekrar yürütülmez. İstemci zaman aşımından sonra isteği yeniden gönderse bile aynı işin ikinci kez yapılmasını önlemeye yarar.

```csharp
await coordinator.Idempotency.RunAsync(
	key: "payment:456",
	ttl: TimeSpan.FromMinutes(10),
	async () => await ProcessPayment());
```

**Saga.** Siparişte stok ayırma, ödeme alma ve gönderim gibi adımlar tek bir veritabanı işlemi değildir. Saga adımları ayrı ayrı izler; süreç yarıda kalırsa hangi adımda durduğunu bulup devam/uzlaştırma mantığını kurmak kolaylaşır.

```csharp
await coordinator.Saga.RunAsync("order:789", async saga =>
{
	await saga.Step("reserve", async () => await Reserve());
	await saga.Step("charge", async () => await Charge());
	await saga.Step("ship", async () => await Ship());
});
```

Konsol menüsünden kilit, idempotency, saga örneklerinden birini veya üçünü birleştiren senaryoyu seçin.

```bash
cd Coordination/Chd.Coordination.Examples
dotnet run
```

Bu çağrıların testleri `Chd.UnitTest` projesindedir. Kurulum ve örnekler için [Chd.Coordination rehberine](./Docs/Chd.Coordination.md) bakın.

## Chd.Mapping.Roslyn

[Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) DTO ile entity arasındaki özellik atamalarını derleme sırasında üretir. DTO'yu `[MapTo]` ile işaretleyin ve kaynak sınıfı `partial` tanımlayın; derleyici iki yönde de implicit conversion operatörü oluşturur. Sonuç, çalışma anında profil arayan veya reflection kullanan ayrı bir mapper değil, projede derlenen sıradan C# atama kodudur.

```bash
dotnet add package Chd.Mapping.Roslyn
```

Elle yazıldığında her dönüşüm, özellikleri tek tek atadığınız bir kod bloğudur:

```csharp
var product = new Product
{
	Name = dto.Name,
	Price = dto.Price,
	Barcode = dto.Barcode
};

var back = new ProductDto
{
	Name = product.Name,
	Price = product.Price,
	Barcode = product.Barcode
};
```

Üretilen eşlemede aynı adlı özellikler otomatik aktarılır. `[MapProperty]` ifadesi kaynakta bulunmayan bir üyeye başvurursa jeneratör hatayı derleme sırasında bildirir.

```csharp
using Chd.Mapping.Abstractions;

[MapTo(typeof(Product))]
public partial class ProductDto
{
	public string Name { get; set; }
	public decimal Price { get; set; }
	public string? Barcode { get; set; }
}

public partial class Product
{
	public string Name { get; set; }
	public decimal Price { get; set; }
	public string? Barcode { get; set; }
}

Product product = dto;
ProductDto back = product;
```

Bu kullanım `Chd.Pos.Api` içindeki ürün akışında yer alır: `Product product = dto` veritabanına yazılacak entity'yi, `ProductDto dto = product` ise ekrana dönecek modeli oluşturur. Yalnızca DTO'da bulunan `CategoryName` gibi alanlar dönüşümden sonra ayrıca doldurulur.

Bu dönüşüm operatörleri derlemede üretilir ve uygulamada sıradan C# olarak doğrudan çağrılır. DTO'dan entity'ye dönüşüm `Product product = dto` kadar kısadır; alanları elle kopyalayıp iki yön için ayrı kod tutmazsınız. Bu dönüşüm için çalışma anında mapper profili veya reflection gerekmez. Jeneratörün yakalayabildiği eşleme hataları uygulama çalışırken değil build sırasında çıkar; üretilen atamaları açıp inceleyebilir, hata ayıklayabilirsiniz. 1.000 öğelik toplu karşılaştırmayı `Chd.LoadTests` menüsündeki 6. seçenekle Grafana'da deneyin. Kısa BenchmarkDotNet testi ile yük testi farklı işleri ölçer; ayrıntıları [karşılaştırma yazısında](./Docs/Chd.Mapping.Comparison.tr.md) anlattım.

Hesaplanan alan için `[MapProperty("Price * (Tax + 100) / 100 - Discount")]` ifadesi kullanılabilir. `Price = 100`, `Tax = 18`, `Discount = 2` olduğunda sonuç `116` olur.

Kurulum, listeler ve derleyici hataları için [Chd.Mapping rehberine](./Docs/Chd.Mapping.tr.md); AutoMapper ölçüm ve karşılaştırması için [karşılaştırma yazısına](./Docs/Chd.Mapping.Comparison.tr.md) bakın.

Ölçüm örneğini Release kipinde çalıştırın:

```bash
cd Benchmarks/Chd.Mapping.Bechmark
dotnet run -c Release
```

## Chd.Logging

Log kaydını her metoda elle eklemek hem iş kodunu altyapı çağrılarıyla doldurur hem de bir yerde unutulmasına yol açar. [Chd.Logging](https://www.nuget.org/packages/Chd.Logging), seçilen metotları `[Logged]` ile işaretleyip ortak kayıt düzenini uygular; uygulama yapılandırmasındaki Graylog hedefiyle kayıtları tek yerde toplamanızı sağlar.

```bash
dotnet add package Chd.Logging
```

```csharp
[Logged]
public async Task<List<ProductDto>> GetAll()
{
	var products = await _context.Products.ToListAsync();
	return products.Select(p => (ProductDto)p).ToList();
}
```

`[Logged]` derleme sırasında Fody ile metoda işlenir; çağrıyı çalışma anında proxy üzerinden yönlendirmez. Bu aspect'in eklediği kayıt için metoda ayrıca `ILogger` enjekte etmek, servisleri proxy ile sarmak veya DI'a her servis için ayrı interceptor kaydetmek gerekmez. Logger'ı `app.UseLogger()` ile bir kez başlatıp `LogConfig` içinde uygulama adı, dosya ve Graylog adresini belirlersiniz. POS demosunda kayıtlar dosyaya `C:\Temp\logs\chd-pos.txt` yoluyla ve `localhost:3335` adresindeki Graylog'a gider.

Böylece ortak metot kayıtları iş koduna dağılmaz; hangi metotların izleneceği özniteliklerde, kayıt hedefleri ise uygulama yapılandırmasında görünür. POS API'deki `ILogger` çağrıları uygulamaya özel ek kayıtlardır; `[Logged]` bunları yazma zorunluluğu getirmez. Ürün metotlarında iki yaklaşımın kullanımını inceleyebilirsiniz.

## Chd.Caching

Redis önbelleğini elle uygulamak; anahtar üretme, okuma/yazma ve veri değişince temizleme kodunu her yerde doğru tutmak demektir. [Chd.Caching](https://www.nuget.org/packages/Chd.Caching) okuma metoduna TTL'li `[Cache]`, veriyi değiştiren metoda `[UnCache]` ekleyerek bu işi kısa ve açık hale getirir.

```bash
dotnet add package Chd.Caching
```

POS API'de `GetAll` metodunun üzerinde `[Cache(30, "products")]`; ürün ekleme, güncelleme ve silme metotlarının üzerinde ise `[UnCache("products")]` bulunur.

Uygulamada `app.UseRedis()` bir kez çağrılır. POS örneği `localhost:3334` adresindeki Redis'i kullanır. `GetAll` sonucu 30 saniye saklanır; bu süre içinde önbellekte kayıt bulunduğunda ürün sorgusu ve DTO dönüşümü tekrarlanmaz. Ürün ekleme, güncelleme ve silme metotları aynı `products` grubunu temizler; böylece değişiklikten sonra eski liste sunulmaz. Redis'e gidip gelmenin de maliyeti vardır: önbellek, sık okunan ve üretimi pahalı sonuçlarda asıl işi tekrar yapmaktan kazandırır. Bu nedenle doğru TTL ve temizleme kuralı önemlidir.

## Chd.Migrations

[Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations), veritabanı değişikliğini bir defalık SQL dosyası veya elle hazırlanmış kurulum adımı olmaktan çıkarıp uygulamayla birlikte sürümlenen C# migration'ı haline getirir. `Up` değişikliği uygular, `Down` geri alır; aynı migration sınıfları PostgreSQL, SQL Server, Oracle ve SQLite üzerinde çalışabilir. Böylece geliştirme ve kurulum ortamlarında hangi şema/veri adımlarının uygulanacağı izlenebilir.

Şema değişiklikleri 1'den, veri değişiklikleri 1000000'den başlayan sürüm numaraları kullanır.

```bash
dotnet add package Chd.Migrations
```

```csharp
[Migration(1, "Mehmet Yoldaş")]
public class SchemaChanges1 : Migration
{
	public override void Up()
	{
		Create.Table("Products")
			.WithColumn("Id").AsInt32().PrimaryKey().Identity()
			.WithColumn("Name").AsString(100).NotNullable();
	}

	public override void Down()
	{
		Delete.Table("Products");
	}
}

[Migration(1000000, "Mehmet Yoldaş")]
public class DataChanges1 : Migration
{
	public override void Up()
	{
		Insert.IntoTable("Products").Row(new { Name = "Türk Kahvesi" });
	}

	public override void Down()
	{
		Delete.FromTable("Products").Row(new { Name = "Türk Kahvesi" });
	}
}
```

Migration sınıflarının bulunduğu assembly'yi bir kez kaydedin.

```csharp
builder.Services.AddMigration<Program>(DatabaseType.PostgreSQL, "DefaultConnection");
```

Örnek PostgreSQL'i 3333 portunda kullanır. `SchemaChanges1` tabloları oluşturur; `DataChanges1` ise Türk kahvesi, çay ve defter örnek kayıtlarını ekler.

## Chd.Workflow

Bir satın alma talebinin sonraki adımı tutara, kategoriye, departmana veya istisnaya bağlıysa karar ağacı kısa sürede servis koduna gömülür. Üstelik aynı kurallar geçmiş açıklamalarında ve ekran durumlarında yeniden yazılabilir. Bir eşik değiştiğinde bütün kopyaları bulup güncellemek, akışı sınamak ve yeni sürüm yayımlamak gerekir.

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow), **adım seçme ve koşullu yönlendirme kurallarını** kaydedilen iş akışı tanımına taşır. Uygulama talep verisini alır, doğrulamaları ve gerçek işi yürütür; motor tanıma göre sıradaki adımı seçer. Yetkili kullanıcı mevcut adımları ve koşulları Designer'dan düzenleyebilir. Yalnızca yönlendirme kuralı değişiyorsa kodu güncellemek ve yeni sürüm çıkarmak gerekmez. Yeni alan, doğrulama, entegrasyon veya iş davranışı eklenecekse geliştirici yine kodu değiştirir.

İki demo aynı satın alma akışını karşılaştırır: **Workflow Before**'da `Route` sonraki adımı C# koşullarıyla seçer; **Workflow After**'da motor kararı veritabanındaki tanımdan alır. After uygulamasında **General Manager** rolüyle Designer'ı açıp bir geçiş koşulunu değiştirin. Yeni talepler güncel tanımla başlar; açık talepler başladıkları tanım kopyasıyla devam eder. Ayrıntılar: [Chd.Workflow rehberi](./Docs/Chd.Workflow.tr.md) ve [satın alma Before/After incelemesi](./Docs/Chd.Workflow.Purchasing.tr.md).

`Chd.Demo.Launcher` başlangıç projesi seçilip F5'e basılır. Menü 2 `Chd.Purchasing`, menü 3 `Chd.Purchasing.Workflow` demosudur. Kurulum ve workflow kavramları [Türkçe Chd.Workflow rehberinde](./Docs/Chd.Workflow.tr.md) açıklanır.

## Chd.AutoUI

Bir CRUD modülünde benzer form ve tabloyu yeniden yazmak, asıl iş kuralına ayrılacak zamanı alır. Chd.AutoUI'da alan, zorunluluk ve sütun sırası C# modelinin özniteliklerinde tanımlanır; API bu bilgileri yayımlar, React bileşenleri de form ve tabloyu oluşturur.

Ekran tanımı modelle birlikte kalır ve ortak CRUD davranışı tekrar kullanılabilir. Bu, her arayüzü özelleştirme ihtiyacını ortadan kaldırmaz; ancak standart yönetim ekranlarında aynı alan ve sütun tanımlarını API ile React tarafında ayrı ayrı tutma yükünü azaltır.

```csharp
[AutoCRUD(Title = "Products", Route = "/products")]
public class ProductDto
{
	[GridColumn(Order = 1)]
	[FormField(Label = "Product Name", Type = FieldType.Text, Required = true)]
	public string Name { get; set; }
}
```

DTO sınıflarını içeren assembly'yi kaydedin.

```csharp
builder.UseAutoUI<UserRepoesitory>(typeof(ProductDto).Assembly);
```

React paketi [@mehmetyoldas/chd-auto-ui-react](https://www.npmjs.com/package/@mehmetyoldas/chd-auto-ui-react), .NET paketi ise [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI)'dır.

`Chd.Demo.Launcher`'ı başlangıç projesi yapıp F5'e basın ve **Chd Auto UI**'ı seçin. Arayüz `http://localhost:4000/`, API `http://localhost:5218/` adresinde açılır. POS uygulamasının ayrıntıları için [Türkçe kullanım rehberine](./AutoUI/Chd.Pos.Api/README.tr.md) bakın.

## Chd.Min.IO

[Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) dosyayı MinIO'da saklar. `UseMinIO` `Minio` bölümünü okur. Resimler `ImageUtils` üzerinden, diğer dosyalar `FileUtils` üzerinden gider. Aynı yükleme API'nin yanındaki klasöre de yazılabilir.

Menü 4, http://localhost:3349/ adresindeki galeridir. Ekran resim hattını çalıştırır, dosyayı olduğu gibi saklar, okurken boyutlandırır, nesneyi değiştirip eskisini `updated/` altında tutar, silip kopyasını `deleted/` altında bırakır ve `FileUtils.Remove` ile geride bir şey bırakmadan siler. Her düğme bir kütüphane çağrısıdır. Liste [galeri anlatımında](./Gallery/Chd.Gallery.Api/README.tr.md) durur.

## Chd.Mongo.Client

[Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) MongoDB'yi yapılandırmadan açar. `AddMongoDB` `MongoDB` bölümünü okur, bağlantı metnini kurar ve sunucuyu kaydeder. `ConnectionManager.GetTable<Note>()` koleksiyon adı olarak sınıf adını kullanır. `GetTable<Note>("notes")` verilen adı kullanır. Ekleme, değiştirme ve silme bu tablo üzerinden gider.

Menü 5, http://localhost:3351/ adresindeki not ekranıdır. **Çağrı** listesi `GetTable` yüklemesidir. Değiştirme ve silme, notu kaydeden yüklemeyi kullanır. Çağrılar [not anlatımında](./NoSql/Chd.Notes.Api/README.tr.md) durur.

## Chd.Kafka

[Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) JSON yayınlar ve tüketir. `AddKafkaProducer` ve `AddKafkaConsumer<T>(topic)` `Kafka` bölümünü okur. `MessageProducer.Produce` notu gönderir. `OnMessageDelivered` JSON'u alır.

## Chd.MQ

[Chd.MQ](https://www.nuget.org/packages/Chd.MQ) RabbitMQ tarafıdır. `AddMQ` ve `AddMQProducer<T>` `MQ` bölümünü okur. `Producer<T>.SendMessage` adlandırdığınız kuyruğa yazar. `MQUtils.Send` `default` kuyruğuna yazar. `ConsumerBase<T>.ReceiveAction` notu alır.

Menü 6, http://localhost:3353/ adresindeki MessageBrokers ekranıdır. Produce Kafka sütununa düşer. SendMessage ve MQUtils.Send RabbitMQ sütununa düşer. Ekran notu tüketici aldıktan sonra çizer; ulaşmayan gönderim listede görünmez. Üç çağrı [MessageBrokers anlatımında](./MessageBrokers/Chd.Dispatch.Api/README.tr.md) durur.

## Chd.Web.Socket

[Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) soketi açık tutar. `AddWebSocketServices<RoomSocket>` `WebSocketConfig` bölümünü okur ve sunucuyu başlatır. Tarayıcıdan gelen gönderim `OnMessage` içine düşer; `Sessions.Broadcast` aynı metni gönderen dahil her açık sokete iletir. `WebSocketClient.BroadcastMessage` API'nin konuşmasıdır. Gönderen satırı yerelde çizmez. Satır geri gelince görünür.

Menü 7, http://localhost:3355/ adresindeki odadır. Soket `ws://localhost:6502/room`. Ada ve Can aynı sayfada iki açık sokettir. İkinci bir tarayıcı penceresi üçüncü sokettir. Docker gerekmez. Düğmeler [oda anlatımında](./Socket/Chd.Room.Api/README.tr.md) durur.

## Lisans

MIT. Ayrıntı için [LICENSE](LICENSE) dosyasına bakın.
