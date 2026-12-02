# Chd.Mapping ve AutoMapper: eşlemeyi yazın, derlemede doğrulayın

[![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn.Advanced?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced)
[![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)

DTO ile entity arasında her alanı elle kopyalamak ve ayrı bir eşleme profili tutmak yerine, Chd.Mapping dönüşüm kodunu derlemede üretir. Kullanırken `OrderEntity entity = dto` yazmanız yeterlidir. Jeneratörün tanıdığı eşleme hataları uygulamayı çalıştırmayı beklemeden derlemede görünür; oluşan C# kodunu da açıp inceleyebilirsiniz.

CHD Tutorials benchmark'ında tekil eşleme Chd.Mapping ile yaklaşık 4,7 kat, 20 öğeli koleksiyon ise yaklaşık 4,5 kat kısa sürdü. Ölçümün kapsamını ve kendi bilgisayarınızda çalıştırma adımlarını aşağıda bulabilirsiniz.

## Eşleme kuralı derlemede denetlenir

Net toplam gibi hesaplanan bir alanı hedef tipte tanımlayıp, formülü alacağı değerin yanına yazarsınız:

```csharp
public partial class OrderEntity
{
    [MapProperty("Price * (Tax + 100) / 100 - Discount")]
    public decimal NetTotal { get; set; }
}
```

`[MapProperty]` hedef özelliğin üstündedir; formüldeki alan adları kaynak DTO'dan gelir. İfade derlemede denetlendiği için `Pricee` gibi kaynakta bulunmayan bir alan build'i durdurur.

Parantez kapanmadıysa ya da ifade C# değilse sonuç aynıdır. Derleme durur. Bunu görmek için programı açmanız gerekmez.

AutoMapper'da lambda içindeki `s.Pricee` gibi bir ad C# derleyicisi tarafından da denetlenir. Hedef alan adını string olarak verirseniz derleyici bu adı `OrderEntity` ile karşılaştıramaz:

```csharp
.ForMember("NetTotall", o => o.MapFrom(s => s.Price))
```

AutoMapper profilini `AssertConfigurationIsValid()` ile doğrulayarak hatalı hedef adlarını test sırasında yakalayabilirsiniz.

| İfadeyi yazarken | AutoMapper | Chd.Mapping |
|---|---|---|
| `Pricee` gibi yanlış ad | Lambda derlemede denetlenir; string için konfigürasyon doğrulaması gerekir | Derleme durur, kelime işaretlenir |
| Bozuk ifade | Lambda derlemede denetlenir; string tabanlı kural ayrıca doğrulanmalıdır | Derleme durur |
| Nerede görürsünüz | Lambda'da derlerken, string adında profil doğrulanırken | Hedef özelliğin attribute'unda, derlerken |

Karşılaştırmada aynı sipariş tipleri ve aynı adlı alanlar kullanılır. Hesaplanan alanların sonuçları eşleme başlamadan önce giriş nesnesine konur.

## İki farklı eşleme modeli

AutoMapper eşlemeyi bir profil sınıfında tanımlar; uygulama çalışırken `_mapper.Map` ile bu profili kullanır. Profil önceden hazırlanır ve sonraki çağrılarda tekrar kullanılır.

Chd.Mapping dönüşüm kodunu derlemede üretir. Çağrı normal, tür denetimli bir C# atamasıdır; jeneratörün yakalayabildiği hatalar derleme sırasında bildirilir. Benchmark burada aynı adlı alanların kopyalanma süresini karşılaştırır; hesaplanan özellik kuralları bu ölçümün parçası değildir.

### AutoMapper profili ayrı bir yerde tanımlanır

Aşağıdaki profil, iki kütüphanenin kullanım şeklini anlatan örnektir; benchmark'ta ise aynı adlı alanların kopyalanması ölçülür.

```csharp
// AutoMapper eşleme profili
CreateMap<OrderDto, OrderEntity>()
    .ForMember(d => d.NetTotal, o => o.MapFrom(s => s.Price * (s.Tax + 100) / 100 - s.Discount))
    .ForMember(d => d.StatusText, o => o.MapFrom(s => s.IsActive ? "Active" : "Passive"));

// Şimdi bakım yapmanız gereken ÜÇ yer var:
// 1. OrderDto
// 2. OrderEntity
// 3. Bu mapping config
```

Chd.Mapping ise jeneratörün tanıdığı alan ve ifade hatalarını derleme hatası olarak bildirir. Her iki yaklaşımda da iş kurallarının sonucunu sınayan testler önemini korur.

## Chd.Mapping ile aynı eşleme

DTO'yu `[MapTo]` ile işaretleyin. Aynı adlı alanlar kendiliğinden eşlenir; hesaplanan alanın kuralını ise hedef özelliğin üstünde belirtirsiniz.

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }
    public bool IsActive { get; set; }
}

public partial class OrderEntity
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }

    [MapProperty("Price * (Tax + 100) / 100 - Discount")]
    public decimal NetTotal { get; set; }

    public bool IsActive { get; set; }

    [MapProperty("IsActive ? 'Active' : 'Passive'")]
    public string StatusText { get; set; }
}

OrderEntity entity = dto;
```

Derleyicinin ürettiği dönüşüm, çalışma anında çağrılan sıradan C# kodudur:

```csharp
public static implicit operator OrderEntity(OrderDto dto)
{
    return new OrderEntity
    {
        Price = dto.Price,
        Tax = dto.Tax,
        Discount = dto.Discount,
        NetTotal = dto.Price * (dto.Tax + 100) / 100 - dto.Discount,
        IsActive = dto.IsActive,
        StatusText = dto.IsActive ? "Active" : "Passive"
    };
}
```

`OrderEntity entity = dto` satırında F12 ile bu kodu açabilir, F11 ile içine girebilirsiniz. Dönüşüm için ayrıca mapper çağrısı veya profil çözümlemesi yoktur.

## Ölçüm neyi karşılaştırıyor?

Ölçümler CHD Tutorials deposundaki `Chd.Mapping.Bechmark` projesindendir. İki yöntem de `OrderDto` içindeki aynı adlı özellikleri `OrderEntity` üzerine kopyalar. Hesaplanan alanlar profil tarafından ayrıca hesaplanmıyor; değerler giriş nesnesinde önceden hazır. AutoMapper profili ölçüm başlamadan oluşturuluyor. Sonuçlar ısınmış eşleme çağrısının süresidir; API'nin, veritabanının veya ağın toplam yanıt süresi değildir.

## Ölçümü kendiniz çalıştırın

Benchmark projesi [CHD Tutorials deposundadır](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Chd.Mapping.Bechmark). Proje .NET 8 hedefler; BenchmarkDotNet, AutoMapper ve Chd.Mapping paket sürümleri `Chd.Mapping.Bechmark.csproj` içinde sabitlenmiştir.

Git ve .NET 8 SDK'yı kurduktan sonra PowerShell'de:

```powershell
git clone https://github.com/mehmet-yoldas/Chd.Tutorials.git
Set-Location .\Chd.Tutorials
dotnet run --project .\Chd.Mapping.Bechmark\Chd.Mapping.Bechmark.csproj -c Release
```

İlk çalıştırmada NuGet paketleri otomatik geri yüklenir. BenchmarkDotNet hem tek nesne eşlemesini hem de 20 öğeli koleksiyonu çalıştırır. Sonuçları konsolda ve `Chd.Mapping.Bechmark\BenchmarkDotNet.Artifacts\results` klasöründe görürsünüz. İşlemci ve .NET sürümüne göre süre değişebileceği için kendi bilgisayarınızda da çalıştırın.

## Ölçüm sonucu

Aşağıdaki değerler Windows 11, .NET SDK 11.0.100, .NET 8.0.34 ve AMD Ryzen AI 9 HX 370 kullanan bir makinedeki tek BenchmarkDotNet çalıştırmasındandır. Bu bir örnek ölçümdür; başka işlemci ve çalışma zamanlarında sonuç değişir.

### Tekil nesne

```
| Yöntem      | Ortalama | Ayrılan |
|------------ |---------:|--------:|
| Chd.Mapping | 11,92 ns | 112 B   |
| AutoMapper  | 55,54 ns | 112 B   |
```

Ortalama süreleri kıyaslayınca Chd.Mapping tekil eşlemede yaklaşık 4,7 kat, 20 öğeli koleksiyonda yaklaşık 4,5 kat daha hızlıydı.

### Koleksiyon (20 nesne)

```
| Yöntem      | Ortalama  | Ayrılan |
|------------ |----------:|--------:|
| Chd.Mapping | 265,2 ns   | 2,4 KB  |
| AutoMapper  | 1.190,2 ns | 2,4 KB  |
```

Bu değerler 20 nesnenin tamamını tek çağrıda eşlemenin süresidir. Kendi makinenizde aynı komutla çalıştırıp sonucu karşılaştırabilirsiniz.

## Derleme zamanı güvenliği

Hatalı eşleme derleme aşamasında yakalanır.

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
    public decimal Price { get; set; }
}

public partial class OrderEntity
{
    [MapProperty("Pricee * 100")] // Kaynakta Price var, Pricee yok
    public decimal NetTotal { get; set; }
}

// Jeneratör kaynak tipte Pricee alanını bulamaz.
// Derleme başarısız olur.
```

## Chd.Mapping size ne kazandırır?

- **Daha kısa kullanım:** `IMapper` çağrısı yerine `OrderEntity entity = dto` yazın. Ters dönüşüm de aynı doğrudanlıkta kullanılabilir.
- **Daha az eşleme altyapısı:** Profil sınıfı, DI kaydı ve çalışma anında profil çözümlemesi gerekmez.
- **Kural, verinin yanında:** Hesaplanan alanın ifadesi ilgili özelliğin üstünde durur; ayrı profildeki karşılığını bulup DTO ve entity ile birlikte güncellemeniz gerekmez.
- **Hatalar derlemede:** Jeneratör yanlış alan adını veya bozuk ifadeyi saptarsa build başarısız olur. Sorunu bir eşleme ilk kez çalıştırıldığında aramazsınız.
- **Çalışan kod görünür:** F12 ile üretilen C#'a gidip atamaları inceleyebilir, hata ayıklayabilirsiniz.
- **Ölçülen örnekte daha kısa eşleme süresi:** Sonuçlar yukarıdaki tabloya ve o makinenin koşullarına aittir; uygulamanızdaki toplam performans artışını garanti etmez.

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

## Bir milyon eşleme ne kadar sürer?

Tekil eşlemenin ölçülen ortalamasını bir milyon çağrıya uygularsak Chd.Mapping yaklaşık **12 ms**, AutoMapper yaklaşık **56 ms** sürer. Bu örnekte eşleme süresi yaklaşık **4,7 kat daha kısadır**. Bu, tek çağrı ölçümünden yapılan çarpımdır; ayrıca çalıştırılmış bir milyon çağrılık test değildir.

### Ne zaman AutoMapper tercih edilir?

Kaynak veya hedef tipin çalışma anında seçilmesi gerekiyorsa ya da mevcut uygulama AutoMapper profillerine dayanıyorsa AutoMapper uygun seçim olabilir. Tipler önceden belliyse ve istediğiniz şey DTO ile entity arasında açık, derlemede üretilen bir dönüşümse Chd.Mapping daha doğrudan bir kullanım sunar.

## Kaynaklar

- [![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn.Advanced?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced)
- [![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)
- [CHD Tutorials içindeki benchmark kaynak kodu](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Chd.Mapping.Bechmark)
- [BenchmarkDotNet](https://benchmarkdotnet.org)

## Özet

Benchmark projesi CHD Tutorials deposundaki `Chd.Mapping.Bechmark` dizinindedir. Bu ölçüm AutoMapper 16.3.0, Chd.Mapping.Roslyn.Advanced 8.1.1 ve BenchmarkDotNet 0.15.8 ile; Windows 11, .NET 8.0.34 ve AMD Ryzen AI 9 HX 370 üzerinde alındı. Tekil eşlemede 11,92 ns'ye karşı 55,54 ns, 20 nesneli koleksiyonda 265,2 ns'ye karşı 1.190,2 ns ölçüldü. Kendi ortamınızda tekrarlamak için yukarıdaki komutu kullanın.
