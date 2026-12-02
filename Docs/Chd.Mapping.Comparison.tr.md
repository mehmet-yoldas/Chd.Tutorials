# Chd.Mapping ve AutoMapper: eşlemeyi yazın, derlemede doğrulayın

[![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn.Advanced?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced)
[![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)

DTO'dan entity'ye (ve gerektiğinde geri) alanları elle kopyalamak kolay görünür. Fakat DTO değiştikçe iki yöndeki atamaları, hesaplanan alanları ve bunların kullanıldığı profili birlikte güncel tutmanız gerekir. Chd.Mapping bu kopyalama kodunu derlemede üretir; kullanım yerinde `OrderEntity entity = dto` yazarsınız. Üretilen C# uygulamanın parçasıdır: bu dönüşüm için çalışma anında profil bulma veya reflection ile özellik arama yoktur. Jeneratörün denetleyebildiği eşleme hataları build sırasında görünür; kodu F12 ile açıp inceleyebilirsiniz.

Burada iki ayrı test var: BenchmarkDotNet'in kısa, aynı adlı alanları kopyalama testi ve `Chd.LoadTests` menüsündeki 6. seçeneğin 1.000 nesnelik toplu testi. İkinci testte aynı hesaplamalar iki eşleyicide de çalışır.

## Eşleme kuralı derlemede denetlenir

Net toplamı DTO'da hesaplatmak için `[MapProperty]` ifadesini değeri alacak DTO özelliğine yazarsınız. İfadede kullanılan `Price`, `Tax` ve `Discount` alanları diğer tipten, yani `OrderEntity`'den gelir. Bu kural `OrderEntity`'den `OrderDto`'ya dönüşümde çalışır:

```csharp
public partial class OrderDto
{
    [MapProperty("Price * (Tax + 100) / 100 - Discount")]
    public decimal NetTotal { get; set; }
}
```

Jeneratör, ifadede kaynak tipte bulunmayan `Pricee` gibi bir alanı saptarsa build'i durdurur. Parantez kapanmadıysa veya ifade geçerli C# değilse yine derleme hatası alırsınız.

AutoMapper'da bu eşleme tek bir alan için şöyle yazılır:

```csharp
CreateMap<OrderEntity, OrderDto>()
    .ForMember(d => d.NetTotal, o => o.MapFrom(s => s.Price));
```

Burada `NetTotal`, `Price` değerini alır. İhtiyaç formülse `MapFrom` içindeki lambda'yı formülle değiştirirsiniz; iki yöntemi hız açısından karşılaştırırken de aynı dönüşümü kurmak gerekir. Lambda içindeki `s.Pricee` gibi bir alan adı C# derleyicisi tarafından denetlenir. Hedef özelliği string ile belirtirseniz derleyici bu adı `OrderDto` üzerinde doğrulayamaz:

```csharp
CreateMap<OrderEntity, OrderDto>()
    .ForMember("NetTotall", o => o.MapFrom(s => s.Price));
```

AutoMapper profilini `AssertConfigurationIsValid()` ile test ederek hatalı hedef adlarını yakalayabilirsiniz.

| İfadeyi yazarken | AutoMapper | Chd.Mapping |
|---|---|---|
| `Pricee` gibi yanlış ad | Lambda derlemede denetlenir; string için konfigürasyon doğrulaması gerekir | Derleme durur, kelime işaretlenir |
| Bozuk ifade | Lambda derlemede denetlenir; string tabanlı kural ayrıca doğrulanmalıdır | Derleme durur |
| Nerede görürsünüz | Lambda'da derlerken, string adında profil doğrulanırken | Hedef özelliğin attribute'unda, derlerken |

Yukarıdaki kısa BenchmarkDotNet testinde aynı sipariş tipleri ve aynı adlı alanlar kopyalanır; hesaplanan alanlar bu ölçüme dahil değildir. 6. yük testinde ise `NetTotal` ve `StatusText` iki eşleyicide de hesaplanır.

## Aynı kuralı iki yaklaşımda nasıl tutarsınız?

AutoMapper'da eşleme kuralı profil sınıfındadır. Tiplerin yapısı, hesaplama veya alan adları değiştiğinde DTO/entity tanımlarını ve ilgili profili birlikte gözden geçirirsiniz. Profilinizi `AssertConfigurationIsValid()` ile test ederek hatalı üye adlarını yayına çıkmadan yakalayabilirsiniz; bu kontrolü yapmak önemlidir.

```csharp
CreateMap<OrderEntity, OrderDto>()
    .ForMember(d => d.NetTotal,
        o => o.MapFrom(s => s.Price * (s.Tax + 100) / 100 - s.Discount))
    .ForMember(d => d.StatusText,
        o => o.MapFrom(s => s.IsActive ? "Active" : "Passive"));
```

Chd.Mapping'de aynı adlı alanlar için ayrıca kural yazmazsınız. Hesaplanan değer gerekiyorsa ifadeyi değeri alacak DTO özelliğine koyarsınız. Böylece kural DTO'da görünür; ayrı profildeki karşılığını aramanız gerekmez. Her iki yaklaşımda da iş kuralının doğru sonucu verdiğini test etmek gerekir.

## Chd.Mapping'de hesaplama DTO'da kalır

DTO'yu `[MapTo]` ile işaretleyin. Aynı adlı alanlar iki yönde otomatik eşlenir. `NetTotal` ve `StatusText` hesaplamaları DTO'da tanımlıdır; `OrderDto dto = entity` dönüşümünde çalışırlar.

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }

    [MapProperty("Price * (Tax + 100) / 100 - Discount")]
    public decimal NetTotal { get; set; }

    public bool IsActive { get; set; }

    [MapProperty("IsActive ? 'Active' : 'Passive'")]
    public string StatusText { get; set; } = string.Empty;
}

public partial class OrderEntity
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }
    public decimal NetTotal { get; set; }
    public bool IsActive { get; set; }
    public string StatusText { get; set; } = string.Empty;
}

OrderDto dto = entity;
```

Kurallar DTO üzerinde kalır; entity tarafına taşınmaz. Jeneratörün oluşturduğu dönüşüm, uygulama çalışırken çağrılan sıradan C# kodudur:

```csharp
public static implicit operator OrderDto(OrderEntity entity)
{
    return new OrderDto
    {
        Price = entity.Price,
        Tax = entity.Tax,
        Discount = entity.Discount,
        NetTotal = entity.Price * (entity.Tax + 100) / 100 - entity.Discount,
        IsActive = entity.IsActive,
        StatusText = entity.IsActive ? "Active" : "Passive"
    };
}
```

`OrderDto dto = entity` satırında F12 ile bu kodu açabilir, F11 ile içine girebilirsiniz. Dönüşüm için ayrıca mapper çağrısı veya profil çözümlemesi yoktur.

## Ölçüm neyi karşılaştırıyor?

BenchmarkDotNet ölçümleri CHD Tutorials deposundaki `Chd.Mapping.Bechmark` projesindendir; 6. seçenek ayrı `Chd.LoadTests` senaryosudur. Kısa benchmark'ta iki yöntem de aynı adlı alanları kopyalar; hesaplanan alanlar bu ölçüme dahil değildir. Yük testinde ise aynı hesaplamalar iki tarafta da çalışır. Hiçbiri API'nin, veritabanının veya ağın toplam yanıt süresini ölçmez.

## Ölçümü kendiniz çalıştırın

Benchmark projesi [CHD Tutorials deposundadır](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Chd.Mapping.Bechmark). Proje .NET 8 hedefler; BenchmarkDotNet, AutoMapper ve Chd.Mapping paket sürümleri `Chd.Mapping.Bechmark.csproj` içinde sabitlenmiştir.

Git ve .NET 8 SDK'yı kurduktan sonra PowerShell'de:

```powershell
git clone https://github.com/mehmet-yoldas/Chd.Tutorials.git
Set-Location .\Chd.Tutorials
dotnet run --project .\Chd.Mapping.Bechmark\Chd.Mapping.Bechmark.csproj -c Release
```

İlk çalıştırmada NuGet paketleri otomatik geri yüklenir. BenchmarkDotNet hem tek nesne eşlemesini hem de 20 öğeli koleksiyonu çalıştırır. Sonuçları konsolda ve `Chd.Mapping.Bechmark\BenchmarkDotNet.Artifacts\results` klasöründe görürsünüz. İşlemci ve .NET sürümüne göre süre değişebileceği için kendi bilgisayarınızda da çalıştırın.

## Yük testi: Chd.LoadTests menüsündeki 6. seçenek

Bu test aynı 1.000 `OrderEntity` nesnesini önce Chd.Mapping, sonra AutoMapper ile `OrderDto`'ya dönüştürür. İki tarafta da `NetTotal` aynı formülle, `StatusText` aynı koşulla hesaplanır. Test başlamadan önce üretilen değerlerin eşit olduğu doğrulanır; AutoMapper profili ve ilk eşlemeler de ölçüm başlamadan hazırlanır.

Visual Studio'da `Chd.LoadTests` projesini başlangıç projesi yapıp F5'e basın ve menüden **6**'yı seçin. Test 1, 2 ve 4 eşzamanlı kopya seviyelerinde 20'şer saniye çalışır. Grafana'da [Mapping panosunu](http://localhost:3000/d/chd-mapping) açın. **p95 slowdown (AutoMapper / CHD)** paneli iki dakikalık pencere üzerinden p95 süre oranını gösterir; kısa testte grafiğin güncellenmesi için pencerenin dolmasını bekleyin.

Daha önce gördüğünüz yaklaşık 9 kat farkın nedeni, o sürümde AutoMapper'ın iki alanı hesaplaması; Chd.Mapping'in ise DTO'dan entity'ye dönüşümde bu alanları yalnızca kopyalamasıydı. Bu, o iki yapılandırmanın toplam farkını gösteren gerçek bir ölçümdü; fakat aynı işi yapan eşleyicilerin hız farkını göstermiyordu. Şimdiki test iki tarafta da hesaplamayı çalıştırır. Yeni oranı ancak bu sürümü çalıştırdıktan sonra raporlayabiliriz. BenchmarkDotNet'teki 4,7 ve 4,5 kat değerleri ise yalnızca aynı adlı özellik kopyalama testlerine aittir.

## Ölçüm sonucu

Aşağıdaki değerler Windows 11, .NET SDK 11.0.100, .NET 8.0.34 ve AMD Ryzen AI 9 HX 370 kullanan bir makinedeki tek BenchmarkDotNet çalıştırmasındandır. Bu bir örnek ölçümdür; başka işlemci ve çalışma zamanlarında sonuç değişir.

### Tekil nesne

```
| Yöntem      | Ortalama | Ayrılan |
|------------ |---------:|--------:|
| Chd.Mapping | 11,92 ns | 112 B   |
| AutoMapper  | 55,54 ns | 112 B   |
```

Tek nesne ölçümü aşağıda. Bu sonuç belirtilen test ve makineye aittir; uygulamanızdaki toplam performans farkını göstermez.

### Koleksiyon (20 nesne)

```
| Yöntem      | Ortalama  | Ayrılan |
|------------ |----------:|--------:|
| Chd.Mapping | 265,2 ns   | 2,4 KB  |
| AutoMapper  | 1.190,2 ns | 2,4 KB  |
```

Bu değerler 20 nesnenin tamamını tek çağrıda eşlemenin süresidir. Kendi makinenizde aynı komutla çalıştırıp sonucu karşılaştırabilirsiniz.

## Derleme zamanı güvenliği

Jeneratörün tanıyabildiği bazı eşleme hataları derleme aşamasında yakalanır.

### AutoMapper: string üye adı derleyici tarafından doğrulanmaz

```csharp
CreateMap<OrderEntity, OrderDto>()
    .ForMember("NetTotall", // String içindeki yazım hatası
        o => o.MapFrom(s => s.Price));

// Derleyici bu adı OrderDto üyeleriyle karşılaştıramaz.
// Hatalı adı yakalamak için AutoMapper konfigürasyonunu doğrulayın.
```

### Chd.Mapping: derleme hatası

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    [MapProperty("Pricee * 100")] // Kaynakta Price var, Pricee yok
    public decimal NetTotal { get; set; }
}

public partial class OrderEntity
{
    public decimal Price { get; set; }
}

// Jeneratör kaynak tipte Pricee alanını bulamaz.
// Derleme başarısız olur.
```

## Chd.Mapping size ne kazandırır?

- **Elle yazılan kopyalama kodu ortadan kalkar:** her alanı iki yön için ayrı ayrı atamak yerine `OrderEntity entity = dto` kullanırsınız; aynı adlı alanlar kendiliğinden eşlenir.
- **Çalışırken mapper kurulumu yok:** bu dönüşüm için `IMapper` kaydı, profil taraması/çözümlemesi veya reflection ile alan arama eklemezsiniz. Daha az yapılandırma, başlangıçta ve ilk eşlemede karşılaşılabilecek bir hata sınıfını da ortadan kaldırır.
- **Kural DTO'da görünür:** hesaplanan alanın ifadesi değeri alacak DTO özelliğinde durur; ayrı profildeki karşılığını arayıp güncellemeniz gerekmez.
- **Desteklenen eşleme hataları build'de çıkar:** yanlış kaynak alanı veya geçersiz ifade derlemeyi durdurur. İş kuralının doğru sonucu verdiğini yine test etmek gerekir.
- **Üretilen C# görünür ve hata ayıklanabilir:** F12 ile atamaları inceleyip F11 ile içinden geçebilirsiniz.
- **Performans ölçümü senaryoya bağlıdır:** kısa kopyalama testinin ve 1.000 öğelik yük testinin sonuçları farklıdır; kendi iş yükünüzde tekrarlayın.

AutoMapper'ın çalışma anında tip veya kural seçme esnekliğine ihtiyacınız varsa ya da uygulamanız zaten bu altyapıya dayanıyorsa AutoMapper uygun seçim olabilir. Tipler önceden belli ve dönüşümler kodun parçasıysa Chd.Mapping daha doğrudan bir yol sunar.

## Geçiş: AutoMapper’dan Chd.Mapping’e

### Adım 1: Chd.Mapping’i kurun

```bash
dotnet add package Chd.Mapping.Roslyn.Advanced
```

### Adım 2: DTO'yu işaretleyin

AutoMapper profilinde tanımladığınız aynı adlı alan eşlemelerini Chd.Mapping'de tek tek yazmazsınız:

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
}

public class OrderEntity
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
}
```

### Adım 3: Çağrıyı değiştirin

Önce:

```csharp
var entity = _mapper.Map<OrderEntity>(dto);
```

Sonra:

```csharp
OrderEntity entity = dto;
```

### Adım 4: Kullanılmayan kurulumu kaldırın

Geçiş tamamlandıktan ve başka eşleme çağrılarının bu profili kullanmadığını doğruladıktan sonra AutoMapper profilini ve DI kaydını kaldırabilirsiniz. Uygulamadaki diğer AutoMapper eşlemelerini etkilemeyin.

Çağrı doğrudan atamaya dönüşür; hesaplanan alanın kuralı hedef özelliğin yanında durur ve jeneratörün yakalayabildiği hatalar derlemede görünür.

## Ne zaman hangisi?

Kaynak/hedef tipleri ve dönüşüm kuralları derleme zamanında belliyse Chd.Mapping; doğrudan atama, görünür üretilmiş kod ve derlemede yakalanabilen eşleme hataları sağlar. Kuralları veya tipleri çalışma anında seçmeniz gerekiyorsa ya da mevcut uygulama AutoMapper profilleri ve ekosistemi üzerine kuruluysa AutoMapper daha uygun olabilir.

## Kaynaklar

- [![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn.Advanced?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced)
- [![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)
- [CHD Tutorials içindeki benchmark kaynak kodu](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Chd.Mapping.Bechmark)
- [BenchmarkDotNet](https://benchmarkdotnet.org)

Ölçüm ortamı: Windows 11, .NET 8.0.34, AMD Ryzen AI 9 HX 370; AutoMapper 16.3.0, Chd.Mapping.Roslyn.Advanced 8.1.1 ve BenchmarkDotNet 0.15.8. Değerleri yukarıdaki benchmark tablolarında görebilir, komutları kendi makinenizde çalıştırabilirsiniz.
