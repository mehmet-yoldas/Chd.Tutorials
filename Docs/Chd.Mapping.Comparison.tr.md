# Chd.Mapping ve AutoMapper: eşlemeyi yazın, derlemede doğrulayın

[![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn)
[![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)

DTO'dan entity'ye (ve gerektiğinde geri) alanları elle kopyalamak kolay görünür. Fakat DTO değiştikçe iki yöndeki atamaları, hesaplanan alanları ve bunların kullanıldığı profili birlikte güncel tutmanız gerekir. Chd.Mapping bu kopyalama kodunu derlemede üretir; kullanım yerinde `OrderEntity entity = dto` yazarsınız. Üretilen C# uygulamanın parçasıdır: bu dönüşüm için çalışma anında profil bulma veya reflection ile özellik arama yoktur. Jeneratörün denetleyebildiği eşleme hataları build sırasında görünür; kodu F12 ile açıp inceleyebilirsiniz.

Burada BenchmarkDotNet'in tek nesne ve 20 nesnelik kopyalama ölçümleri ile `Chd.LoadTests` menüsündeki 6. seçenek anlatılıyor. İki benchmark'ta da `OrderDto`'dan `OrderEntity`'ye aynı adlı alanlar aktarılır. Yük testi aynı dönüşümü 1.000 DTO'luk toplu işlemlerle ve farklı eşzamanlılık seviyelerinde gözlemler; bu ölçüm BenchmarkDotNet sonucuyla aynı şekilde yorumlanmamalıdır.

## İçindekiler

- [Eşleme kuralı derlemede denetlenir](#eşleme-kuralı-derlemede-denetlenir)
- [Aynı kuralı iki yaklaşımda nasıl tutarsınız?](#aynı-kuralı-iki-yaklaşımda-nasıl-tutarsınız)
- [Chd.Mapping'de hesaplama DTO'da kalır](#chdmappingde-hesaplama-dtoda-kalır)
- [Ölçüm neyi karşılaştırıyor?](#ölçüm-neyi-karşılaştırıyor)
- [Ölçümü kendiniz çalıştırın](#ölçümü-kendiniz-çalıştırın)
- [1.000 öğelik yük testini çalıştırın](#1000-öğelik-yük-testini-çalıştırın)
- [Ölçüm sonucu](#ölçüm-sonucu)
- [Derleme zamanı güvenliği](#derleme-zamanı-güvenliği)
- [Chd.Mapping size ne kazandırır?](#chdmapping-size-ne-kazandırır)
- [Geçiş: AutoMapper’dan Chd.Mapping’e](#geçiş-automapperdan-chdmappinge)
- [Ne zaman hangisi?](#ne-zaman-hangisi)
- [Kaynaklar](#kaynaklar)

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

Burada `NetTotal`, `Price` değerini alır. İhtiyaç formülse `MapFrom` içindeki lambda'yı formülle değiştirirsiniz; bu tipli lambda'da kaynak ve hedef üyeleri C# derleyicisi denetler. AutoMapper profilini `AssertConfigurationIsValid()` ile doğrulayarak eksik hedef eşlemelerini de testte yakalayabilirsiniz.

| İfadeyi yazarken | AutoMapper | Chd.Mapping |
|---|---|---|
| Kaynak veya hedef üyeyi seçerken | Tipli lambda derlemede denetlenir | Eşleme kuralı derlemede denetlenir |
| Bozuk ifade | C# derleme hatası verir | Jeneratörün tanıdığı hatalarda derleme durur |
| Hedef üye eksik eşlenmişse | `AssertConfigurationIsValid()` ile testte yakalanabilir | Jeneratörün denetlediği eşleme hataları derlemede görünür |

Chd.Mapping'deki `[MapProperty]` değeri metin olarak yazılır; jeneratör desteklediği ifadeyi derleme sırasında çözümler ve denetler. Bu, AutoMapper'ın tipli `MapFrom` lambda'sından farklı bir yazım biçimidir; lambda da C# derleyicisi tarafından denetlenir. Karşılaştırma benchmark'ında AutoMapper'ın tipli eşlemesi kullanılır, string tabanlı üye seçimi kullanılmaz; iki tarafta da aynı adlı alanlar kopyalanır, hesaplanan alan eşlemesi yoktur.

6. yük testinde de `OrderDto`'daki hazır değerler `OrderEntity`'ye aktarılır. `NetTotal` ve `StatusText` DTO'da ölçümden önce doldurulur; dönüşüm sırasında hesaplanmaz.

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

BenchmarkDotNet ölçümleri CHD Tutorials deposundaki `Chd.Mapping.Bechmark` projesindendir; 6. seçenek ayrı `Chd.LoadTests` senaryosudur. İki testte de `OrderDto`'daki hazır değerler `OrderEntity`'ye aktarılır. BenchmarkDotNet tek nesne ve 20 öğelik koleksiyonu; yük testi ise 1.000 DTO'yu eşzamanlılık seviyelerinde işler. `NetTotal` ve `StatusText` ölçülen dönüşüm sırasında hesaplanmaz. Hiçbiri API'nin, veritabanının veya ağın toplam yanıt süresini ölçmez.

## Ölçümü kendiniz çalıştırın

Benchmark projesi [CHD Tutorials deposundadır](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Benchmarks/Chd.Mapping.Bechmark). Proje .NET 8 hedefler; BenchmarkDotNet, AutoMapper ve Chd.Mapping paket sürümleri `Chd.Mapping.Bechmark.csproj` içinde sabitlenmiştir.

Git ve .NET 8 SDK'yı kurduktan sonra PowerShell'de:

```powershell
git clone https://github.com/mehmet-yoldas/Chd.Tutorials.git
Set-Location .\Chd.Tutorials
dotnet run --project .\Benchmarks\Chd.Mapping.Bechmark\Chd.Mapping.Bechmark.csproj -c Release
```

İlk çalıştırmada NuGet paketleri otomatik geri yüklenir. BenchmarkDotNet hem tek nesne eşlemesini hem de 20 öğeli koleksiyonu çalıştırır. Sonuçları konsolda ve `Benchmarks\Chd.Mapping.Bechmark\BenchmarkDotNet.Artifacts\results` klasöründe görürsünüz. Kaynak kodda DTO'lar ve AutoMapper eşleyicisi `GlobalSetup` içinde hazırlanır; DI ve profil kurma süreleri ölçüme dahil değildir. Ölçülen, hazır nesneleri eşleme çağrısıdır. İşlemci ve .NET sürümüne göre süre değişebileceği için kendi bilgisayarınızda da çalıştırın.

## 1.000 öğelik yük testini çalıştırın

Test aynı 1.000 `OrderDto` nesnesini önce Chd.Mapping, sonra AutoMapper ile `OrderEntity`'ye dönüştürür. `NetTotal` ve `StatusText` değerleri DTO'larda önceden hazırlanmıştır; eşleme sırasında hesaplanmaz, diğer alanlarla birlikte hedefe aktarılır. İlk dönüşümün sonuçları karşılaştırılır, AutoMapper profili test başlamadan hazırlanır.

1. Docker Desktop'ı başlatın. Metrik ve Grafana panosu için izleme servisleri gerekir; `Chd.LoadTests` başlarken izleme yığını kapalıysa başlatmayı dener.
2. Visual Studio'da `Chd.LoadTests` projesine sağ tıklayıp **Set as Startup Project** (Türkçe arayüzde **Başlangıç Projesi Olarak Ayarla**) seçin.
3. Araç çubuğundan **Release** yapılandırmasını seçip F5'e basın.
4. Konsol menüsünde **6**'yı seçin. Senaryo 1, 2 ve 4 eşzamanlı kopya seviyelerinde 20'şer saniye çalışır.
5. [Grafana Mapping panosunu](http://localhost:3347/d/chd-mapping) açın (`admin` / `admin`) ve **p95 slowdown (AutoMapper / CHD)** panelini izleyin. NBomber raporları depo kökündeki `reports` klasörüne yazılır.

Docker kullanılamıyorsa testin metrikleri ve Grafana panosu çalışmaz. Paneldeki p95 oranının neyi ölçtüğü ve sınırları bir sonraki bölümde açıklanmıştır.

Bu senaryoda her ölçüm 1.000 dönüşümün toplam süresini alır ve 1.000'e bölerek öğe başına ortalama süre histogramına yazar; panel bu gözlemlerin p95 oranını hesaplar. Dolayısıyla grafikteki p95, tek tek 1.000 nesnenin dönüşüm sürelerinin p95'i değildir. Ayrıca aynı senaryo adımı her seferinde önce Chd.Mapping'i, sonra AutoMapper'ı ölçer ve dashboard iki dakikalık pencerede 1, 2, 4 kopya aşamalarını birlikte toplar. Bu düzen yük altındaki davranışı gözlemlemeye yarar; tek başına hassas ve dengeli bir mapper benchmark'ı değildir, pencere değiştikçe oran da değişebilir.

İki Release koşusu `Chd.LoadTests` ile .NET 10, Chd.Mapping.Roslyn 10.0.0 ve AutoMapper 16.3.0 kullanılarak alındı. Panelin p95 oranı sırasıyla **5,97×** ve **6,53×** çıktı (iki koşunun ortalaması **6,25×**, yaklaşık **6,3×**). BenchmarkDotNet sonuçları ise .NET 8 ve Chd.Mapping.Roslyn 8.1.1 ile alınmıştır; farklı çalışma zamanı ve paket sürümlerindeki sonuçları tek ortalamada birleştirmeyin. Yük testi değerlerini genel performans vaadi değil, bu ortamdan sınırlı bir gözlem olarak değerlendirin.

## Ölçüm sonucu

Aşağıdaki değerler Windows 11, .NET SDK 11.0.100, .NET 8.0.34 ve AMD Ryzen AI 9 HX 370 kullanan bir makinedeki tek BenchmarkDotNet çalıştırmasındandır. Bu bir örnek ölçümdür; başka işlemci ve çalışma zamanlarında sonuç değişir.

### Tekil nesne

```
| Yöntem      | Ortalama | Ayrılan |
|------------ |---------:|--------:|
| Chd.Mapping | 11,92 ns | 112 B   |
| AutoMapper  | 55,54 ns | 112 B   |
```

Bu çalıştırmada tek nesne için AutoMapper'ın ortalama süresi Chd.Mapping'in yaklaşık **4,7 katıydı**. Her iki yöntem de 112 B ayırdı. Sonuç yalnızca bu testteki eşleme çağrısını ve belirtilen makineyi kapsar; uygulamanın toplam performansını göstermez.

### Koleksiyon (20 nesne)

```
| Yöntem      | Ortalama  | Ayrılan |
|------------ |----------:|--------:|
| Chd.Mapping | 265,2 ns   | 2,4 KB  |
| AutoMapper  | 1.190,2 ns | 2,4 KB  |
```

Bu değerler 20 nesnenin tamamını tek çağrıda eşlemenin süresidir; AutoMapper'ın ortalama süresi bu çalıştırmada yaklaşık **4,5 kat daha uzundu**. İki yöntem de 2,4 KB ayırdı. Bu 20 nesnelik sonuç 1.000 öğeli yük testiyle karıştırılmamalıdır; kendi makinenizde aynı komutla çalıştırıp karşılaştırabilirsiniz.

## Derleme zamanı güvenliği

Jeneratörün tanıyabildiği bazı eşleme hataları derleme aşamasında yakalanır.

### AutoMapper: tipli eşleme ve profil doğrulaması

Yukarıdaki `ForMember(d => d.NetTotal, ...)` örneğinde hedef özellik tipli lambda ile seçilir; C# derleyicisi kaynak ve hedef üyeleri doğrular. `AssertConfigurationIsValid()` ile profilin eksik veya geçersiz eşlemelerini ayrıca test edebilirsiniz.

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
- **Bu dönüşüm için çalışma zamanı mapper kurulumu yok:** Chd.Mapping çağrı noktasında `IMapper` veya profil çözümlemesi istemez; üretilen C# atamaları çalıştırır. AutoMapper'da eşleme `IMapper` ve profil üzerinden yürür. Tipli lambda'lar C# tarafından denetlenir; eksik veya geçersiz profil eşlemelerini yakalamak için `AssertConfigurationIsValid()` testini çalıştırabilirsiniz.
- **Kural DTO'da görünür:** hesaplanan alanın ifadesi değeri alacak DTO özelliğinde durur; ayrı profildeki karşılığını arayıp güncellemeniz gerekmez.
- **Desteklenen eşleme hataları build'de çıkar:** yanlış kaynak alanı veya geçersiz ifade derlemeyi durdurur. İş kuralının doğru sonucu verdiğini yine test etmek gerekir.
- **Üretilen C# görünür ve hata ayıklanabilir:** F12 ile atamaları inceleyip F11 ile içinden geçebilirsiniz.
- **Performans ölçümü senaryoya bağlıdır:** kısa kopyalama testinin ve 1.000 öğelik yük testinin sonuçları farklıdır; kendi iş yükünüzde tekrarlayın.

AutoMapper'ın çalışma anında tip veya kural seçme esnekliğine ihtiyacınız varsa ya da uygulamanız zaten bu altyapıya dayanıyorsa AutoMapper uygun seçim olabilir. Tipler önceden belli ve dönüşümler kodun parçasıysa Chd.Mapping daha doğrudan bir yol sunar.

## Geçiş: AutoMapper’dan Chd.Mapping’e

### Adım 1: Chd.Mapping’i kurun

```bash
dotnet add package Chd.Mapping.Roslyn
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

- [![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn)
- [![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)
- [CHD Tutorials içindeki benchmark kaynak kodu](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Benchmarks/Chd.Mapping.Bechmark)
- [BenchmarkDotNet](https://benchmarkdotnet.org)

Ölçüm ortamı: Windows 11, .NET 8.0.34, AMD Ryzen AI 9 HX 370; AutoMapper 16.3.0, Chd.Mapping.Roslyn 8.1.1 ve BenchmarkDotNet 0.15.8. Değerleri yukarıdaki benchmark tablolarında görebilir, komutları kendi makinenizde çalıştırabilirsiniz.
