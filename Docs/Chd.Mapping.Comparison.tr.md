# Chd.Mapping ve AutoMapper: derleme güvenliği ve tekrarlanabilir ölçüm

[![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn.Advanced?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced)
[![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)

Bu sayfa, CHD Tutorials deposundaki benchmark projesiyle Chd.Mapping'in ürettiği eşleme kodunu AutoMapper ile karşılaştırır. Kod ve ölçüm sonuçları bu örneğe aittir; hız oranı çalıştırdığınız ortama göre değişebilir.

## İfadeyi yazarken: derleme mi, çalışma anı mı

Net toplamı şöyle yazarsınız:

```csharp
[MapProperty("Price * (Tax + 100) / 100 - Discount")]
public decimal NetTotal { get; set; }
```

Bu bir string’dir. Chd.Mapping onu yazdığınız anda derlemede okur. `Price`, `Tax` ve `Discount` karşı tipin özelliği olmak zorundadır. `Pricee` yazarsanız proje derlenmez. Editör o kelimeyi işaret eder ve “bu isim karşı tipte yok” der. Uygulamayı çalıştıramazsınız.

Parantez kapanmadıysa ya da ifade C# değilse sonuç aynıdır. Derleme durur. Bunu görmek için programı açmanız gerekmez.

AutoMapper’da aynı formül bir lambda ise derleyici `s.Pricee` yazımını görür. Formül string olarak duruyorsa veya hedef üye adı string ise proje derlenir:

```csharp
.ForMember("NetTotall", o => o.MapFrom(s => s.Price * (s.Tax + 100) / 100 - s.Discount))
```

String tabanlı bir hatanın ne zaman görüleceği konfigürasyon doğrulamasının ne zaman çalıştırıldığına bağlıdır.

| İfadeyi yazarken | AutoMapper | Chd.Mapping |
|---|---|---|
| `Pricee` gibi yanlış ad | Lambda derlemede denetlenir; string için konfigürasyon doğrulaması gerekir | Derleme durur, kelime işaretlenir |
| Bozuk ifade | String derleyici tarafından denetlenmez; konfigürasyonu doğrulayın | Derleme durur |
| Nerede görürsünüz | Lambda'da derlerken, string'de doğrulama sırasında | Attribute’un üstünde, derlerken |

Bu sayfa Chd.Mapping ile AutoMapper’ı aynı sipariş tipi üzerinde karşılaştırır.

## İki farklı eşleme modeli

AutoMapper eşleme konfigürasyonunu kullanır ve `IMapper.Map` çağrısında eşlemeyi çalışma anında çözer. Konfigürasyon ve eşleme planları hazırlanıp tekrar kullanılır; bu benchmark AutoMapper'ın her çağrıda expression tree oluşturduğunu veya reflection kullandığını iddia etmez.

Chd.Mapping ise derleme sırasında sıradan C# dönüşüm kodu üretir. Çağrı tür güvenli bir atamadır; jeneratörün saptayabildiği hatalar derlemede görünür. Benchmark bu iki yaklaşımın ısınmış eşleme çağrılarını karşılaştırır; her uygulamanın her senaryodaki davranışı hakkında sonuç çıkarmaz.

### Ayrı bir eşleme profili

```csharp
// "Konfigürasyon" denilen şey
CreateMap<OrderDto, OrderEntity>()
    .ForMember(d => d.NetTotal, o => o.MapFrom(s => s.Price * (s.Tax + 100) / 100 - s.Discount))
    .ForMember(d => d.StatusText, o => o.MapFrom(s => s.IsActive ? "Active" : "Passive"))
    .ForMember(d => d.FullName, o => o.MapFrom(s => s.Name + " " + s.Surname));

// Şimdi bakım yapmanız gereken ÜÇ yer var:
// 1. OrderDto
// 2. OrderEntity
// 3. Bu mapping config
```

String olarak yazılan özellik adını derleyici hedef sınıftaki üyelerle karşılaştıramaz; AutoMapper konfigürasyon doğrulamasını testlerde çalıştırın.

### 4. Kurulumu doğrulayan test

```csharp
// Mapping'inizin çalıştığını doğrulamak için test yazmanız gerek
[Fact]
public void AutoMapper_Configuration_Should_Be_Valid()
{
    _mapper.ConfigurationProvider.AssertConfigurationIsValid();
}

// Neden bir kütüphanenin işi için test yazıyoruz?
```

## Chd.Mapping

Chd.Mapping eşleme kodunu derleme sırasında üretir. Eşleme çağrısı, projede derlenen tür güvenli bir C# dönüşümüdür; çalışma anında profil aramaz veya özellikleri reflection ile eşlemez.

### Nasıl çalışır

```csharp
// 1. DTO'nuzu işaretleyin
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }

    // Chd.Mapping karmaşık expression'ları halleder
    [MapProperty("Price * (Tax + 100) / 100 - Discount")]
    public decimal NetTotal { get; set; }

    public string Name { get; set; }
    public string Surname { get; set; }

    [MapProperty("Name + ' ' + Surname")]
    public string FullName { get; set; }

    public bool IsActive { get; set; }

    [MapProperty("IsActive ? 'Active' : 'Passive'")]
    public string StatusText { get; set; }
}

// 2. Kullanın
OrderEntity entity = dto; // Implicit operator
```

### Üretilen kod

Chd.Mapping derleme sırasında sade C# yazar:

```csharp
// Üretilen kod (F12 ile gidebilirsiniz)
public static implicit operator OrderEntity(OrderDto dto)
{
    return new OrderEntity
    {
        Price = dto.Price,
        Tax = dto.Tax,
        Discount = dto.Discount,
        NetTotal = dto.Price * (dto.Tax + 100) / 100 - dto.Discount,
        Name = dto.Name,
        Surname = dto.Surname,
        FullName = dto.Name + " " + dto.Surname,
        IsActive = dto.IsActive,
        StatusText = dto.IsActive ? "Active" : "Passive"
    };
}
```

Bundan dört şey çıkar:

- Gerçek kodu görürsünüz
- F11 ile içine girersiniz
- Code review’da atamayı okursunuz
- IntelliSense bu üyeleri bilir

## Benchmark kapsamı

Bu karşılaştırmadaki kod örnekleri ve performans ölçümleri CHD Tutorials deposundaki `Chd.Mapping.Bechmark` projesinden alınmıştır. Rakamlar tam bir API'nin veya üretim uygulamasının gecikmesini değil, aynı `OrderDto` → `OrderEntity` eşlemesini ölçer. AutoMapper profili zaman ölçümü başlamadan hazırlanır; ölçülen çağrı ısınmış eşlemedir. Başlangıç, veritabanı, ağ ve uçtan uca istek süresi bu ölçüme dahil değildir.

## Ölçümü kendiniz çalıştırın

Benchmark projesi [CHD Tutorials deposundadır](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Chd.Mapping.Bechmark). Proje .NET 8 hedefler; BenchmarkDotNet, AutoMapper ve Chd.Mapping paket sürümleri `Chd.Mapping.Bechmark.csproj` içinde sabitlenmiştir.

Git ve .NET 8 SDK'yı kurduktan sonra PowerShell'de:

```powershell
git clone https://github.com/mehmet-yoldas/Chd.Tutorials.git
Set-Location .\Chd.Tutorials
dotnet run --project .\Chd.Mapping.Bechmark\Chd.Mapping.Bechmark.csproj -c Release
```

İlk çalıştırmada NuGet paketleri otomatik geri yüklenir. BenchmarkDotNet hem tek nesne hem de 20 elemanlı koleksiyon ölçümünü çalıştırır. Sonuç konsola yazılır ve `Chd.Mapping.Bechmark\BenchmarkDotNet.Artifacts\results` altında saklanır. CPU, .NET çalışma zamanı, güç profili ve arka plan yükü süreleri etkiler; kendi makinenizde yeniden çalıştırıp sonucu o ortam için değerlendirin.

## Performans rakamları

Aşağıdaki sonuçlar Windows 11, .NET SDK 11.0.100, .NET 8.0.34 çalışma zamanı ve AMD Ryzen AI 9 HX 370 kullanan bir makinede alınan tek bir çalıştırmadır; başka makineler için garanti değildir.

### Tekil nesne

```
| Yöntem      | Ortalama | Oran  | Ayrılan |
|------------ |---------:|------:|--------:|
| Chd.Mapping | 14,02 ns | 1,00x | 112 B   |
| AutoMapper  | 75,70 ns | 5,69x | 112 B   |
```

Tekil eşlemede iki yöntem de 112 B, 20 elemanlı koleksiyon eşlemesinde ise 2,4 KB ayırdı. Bu benchmark sıfır bellek ayırma iddiasını desteklemiyor.

### Koleksiyon (20 nesne)

```
| Yöntem      | Ortalama | Oran  | Ayrılan |
|------------ |---------:|------:|--------:|
| Chd.Mapping | 261,9 ns   | 1,00x | 2,4 KB   |
| AutoMapper  | 1.527,8 ns | 5,85x | 2,4 KB   |
```

Koleksiyon tablosu aynı komutla üretilmiştir. Sonuçlar bu makinedeki ölçümdür; başka donanımda ve çalışma zamanı sürümünde değişebilir.

## Derleme zamanı güvenliği

Bozuk eşleme derlemeden çıkmaz.

### AutoMapper: string üye adı derleyici tarafından doğrulanmaz

```csharp
CreateMap<OrderDto, OrderEntity>()
    .ForMember("NetTotall", // String içindeki yazım hatası
        o => o.MapFrom(s => s.Price));

// Derleyici bu adı OrderEntity üyeleriyle karşılaştıramaz.
// Hatalı adı yakalamak için AutoMapper konfigürasyonunu doğrulayın.
```

### Chd.Mapping: derleme hatası

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    [MapProperty("Pricee * 100")] // TYPO!
    public decimal NetTotal { get; set; }
}

// Derleyici: 'Pricee' diye bir isim yok
// Proje derlenmez. Çalıştıramazsınız.
```

## Kendi projenizde doğrulayabileceğiniz eşleme durumları

Aşağıdaki örnekler, eşleme yaklaşımını değiştirirken sınamaya değer durumları gösterir. Bu depoda yaşanmış üretim hataları değildir ve benchmark ölçümüne dahil edilmemiştir.

### Örnek 1: Nullable kaynak ve nullable olmayan hedef

`int?` değerini `int` alanına eşlerken kaynak null ise uygulamanın ne yapması gerektiğini belirleyin; örneğin işlemi reddetmek veya hedef tipin varsayılan değerini kullanmak. Eşleme kütüphanesini değiştirmeden önce bu davranışı test edin.

### Örnek 2: Çalışma anında belirlenen eşleme

Kaynak veya hedef tipi çalışma anında seçmeniz gerekiyorsa sabit DTO/entity çifti için üretilen eşleme uygun olmayabilir. Bu bir esneklik tercihidir; benchmark ölçümü değildir.

## Bu benchmark'ta bellek ayırma

Her iki yöntem de hedef `OrderEntity` nesnesini oluşturur; sonuç nesnesinin bellek ayırması beklenir. Kaydedilen tekil nesne ölçümünde BenchmarkDotNet iki yöntem için de 112 B raporladı. Üretilen eşleme kodu, eşlenen nesnenin hiç bellek ayırmadığı anlamına gelmez.

## Hangisini ne zaman kullanmalı

Chd.Mapping şu durumlarda tercih edilebilir:

- Eşleme derlemede denetlensin istiyorsanız
- DTO ve entity tipleri önceden belliyse
- Üretilen C# kodunu incelemek ve hata ayıklamak istiyorsanız
- Çalışma anında eşleme profili çözümlemesinden kaçınmak tasarımınıza uyuyorsa

AutoMapper şu durumlarda mevcut ihtiyaca daha uygun olabilir:

- Eşleme tiplerini veya kurallarını çalışma anında seçmeniz gerekiyorsa
- Uygulama zaten geniş bir AutoMapper kullanımına dayanıyorsa
- Konfigürasyon modeli veya ekosistemi uygulamanızın gereksinimlerini karşılıyorsa

Performans kararını benchmark örneğine değil, uygulamanızın kendi iş yüküne göre verin.

## Geçiş: AutoMapper’dan Chd.Mapping’e

### Adım 1: Chd.Mapping’i kurun

```bash
dotnet add package Chd.Mapping.Roslyn.Advanced
```

### Adım 2: DTO’yu çevirin

Önce (AutoMapper):

```csharp
public class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
}

// Profile'da:
CreateMap<OrderDto, OrderEntity>()
    .ForMember(d => d.NetTotal, 
        o => o.MapFrom(s => s.Price * (s.Tax + 100) / 100));
```

Sonra (Chd.Mapping):

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }

    [MapProperty("Price * (Tax + 100) / 100")]
    public decimal NetTotal { get; set; }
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

### Adım 4: Profili kaldırın

```bash
rm -rf Mappings/
# AutoMapper'ı DI'dan kaldırın
# services.AddAutoMapper(typeof(Program));
```

Bittiğinde eşleme daha hızlıdır, hata derlemede görünür ve formül üçüncü bir dosyada durmaz.

## Bu ölçüm neyi kapsamaz?

Depodaki benchmark yalnızca eşleme metotlarını ölçer. Uygulama P95 gecikmesini, toplam süreç belleğini, çalışan servisteki GC duraksamalarını veya üretim hatası oranını ölçmez. Bu sonuçlar uygulamanın tamamına ve kendi iş yüküne bağlıdır; ayrıca ölçülmelidir.

## Kütüphanenin faydası

Chd.Mapping’i eklediğinizde eşleme sizin projenizin derlemesine girer. Kullandığınız taraf şudur:

- `IMapper` kaydı ve profil sınıfı yoktur. Çağrı `OrderEntity entity = dto` atamasıdır.
- Formül, değeri alan özelliğin üstündedir. DTO, entity ve üçüncü bir konfigürasyon dosyası birlikte bakılmaz.
- Yanlış özellik adı derlemeyi kırar. Hata, uygulama o üyeyi eşleyene kadar beklemez.
- Üretilen metot düz C#’tır. F12 ile açılır, F11 ile içine girilir ve kod incelemesinde okunur.
- Kaydedilen çalıştırmada Chd.Mapping'in ısınmış tekil eşlemesi daha kısa sürdü. Bu örnekte iki yöntem de sonuç nesnesi için 112 B ayırdı; benchmark sıfır bellek ayırma sonucu göstermiyor.

## Sık duyulan üç itiraz

### “AutoMapper yeterince hızlı”

AutoMapper uygulamanız için yeterince hızlı olabilir. Bu benchmark yalnızca eşleme çağrılarını karşılaştırır; kütüphane değişikliğinin uçtan uca yanıt süresini veya işletim maliyetini düşüreceğini kanıtlamaz. Kararı vermeden önce gerçek iş yükünüzün sıcak yolunu ölçün.

### “Chd.Mapping karmaşık”

AutoMapper profili daha uzun durur:

```csharp
// AutoMapper: 15 satır
public class OrderProfile : Profile
{
    public OrderProfile()
    {
        CreateMap<OrderDto, OrderEntity>()
            .ForMember(...)
            .ForMember(...)
            .ForMember(...);
    }
}

// Chd.Mapping: 3 satır
[MapTo(typeof(OrderEntity))]
public partial class OrderDto { }
```

### “AutoMapper’ın özelliklerine ihtiyacım var”

Çoğu kod tabanı AutoMapper yüzeyinin küçük bir kısmını kullanır. En sık örüntü DTO ile entity eşlemesidir. Chd.Mapping bu örüntüyü doğrudan üretir.

## Kaynaklar

- [![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn.Advanced?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced)
- [![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)
- [CHD Tutorials içindeki benchmark kaynak kodu](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Chd.Mapping.Bechmark)
- [BenchmarkDotNet](https://benchmarkdotnet.org)

## Özet

Bu sayfadaki kod karşılaştırması ve ölçümler CHD Tutorials deposundaki `Chd.Mapping.Bechmark` projesinden alınmıştır. Proje şu anda AutoMapper 16.3.0, Chd.Mapping.Roslyn.Advanced 8.1.1 ve BenchmarkDotNet 0.15.8 kullanıyor. Aşağıdaki sonuçlar Windows 11, .NET SDK 11.0.100, .NET 8.0.34 çalışma zamanı ve AMD Ryzen AI 9 HX 370 kullanan bir makinedeki tek çalıştırmadan alınmıştır; başka donanım ve uygulama iş yükleri için garanti değildir.

- Tekil nesne: Chd.Mapping 14,02 ns, AutoMapper 75,70 ns; ikisi de 112 B ayırdı
- 20 nesneli koleksiyon: sırasıyla 261,9 ns ve 1.527,8 ns; ikisi de 2,4 KB ayırdı
- Üretilen eşlemelerde derleme zamanı denetimi
- Çağrı yerinde doğrudan ve incelenebilir C# ataması
- Ölçüm projesini kendi makinenizde çalıştırabilme

Geçiş, yukarıdaki dört adımdır.
