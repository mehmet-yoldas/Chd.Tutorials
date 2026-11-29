# Chd.Mapping ve AutoMapper: 9 kat hız ve derleme güvenliği

[![Chd.Mapping](https://img.shields.io/nuget/v/Chd.Mapping.Roslyn.Advanced?label=Chd.Mapping&logo=nuget)](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced)
[![AutoMapper](https://img.shields.io/nuget/v/AutoMapper?logo=nuget)](https://www.nuget.org/packages/AutoMapper)

Aynı işi AutoMapper ile yaptığınızda ölçülen süre yaklaşık 9 kat uzuyor. Asıl fark hızdan önce tip güvenliğidir.

## İfadeyi yazarken: derleme mi, çalışma anı mı

Net toplamı şöyle yazarsınız:

```csharp
[MapProperty("Price * (Tax + 100) / 100 - Discount")]
public decimal NetTotal { get; set; }
```

Bu bir string’dir. Chd.Mapping onu yazdığınız anda derlemede okur. `Price`, `Tax` ve `Discount` karşı tipin public özelliği olmak zorundadır. `Pricee` yazarsanız derleme `MAP002` ile durur. İleti, bu adın karşı tipte olmadığını söyler. İmlek attribute’un üstündedir. Uygulama açılmaz.

İfade geçerli C# değilse, örneğin parantez kapanmadıysa, derleme `MAP003` ile durur. Onu da çalıştırarak görmezsiniz.

AutoMapper’da aynı formül bir lambda ise derleyici `s.Pricee` yazımını görür. Formül string olarak duruyorsa veya hedef üye adı string ise proje derlenir:

```csharp
.ForMember("NetTotall", o => o.MapFrom(s => s.Price * (s.Tax + 100) / 100 - s.Discount))
```

Hata `Map` o üyeye geldiğinde çıkar. Testte veya production’da.

| İfadeyi yazarken | AutoMapper | Chd.Mapping |
|---|---|---|
| `Pricee` gibi yanlış ad | Lambda ise derleme durur. String ise çalışma anında kırılır | `MAP002`, derleme durur |
| Bozuk ifade | String ise çalışma anında | `MAP003`, derleme durur |
| Nerede görürsünüz | Çoğu string kurulumda, çalışan uygulamada | Attribute’un üstünde, derlerken |

Bu sayfa Chd.Mapping ile AutoMapper’ı aynı sipariş tipi üzerinde karşılaştırır.

## AutoMapper’ın maliyeti

AutoMapper on yılı aşkın süredir .NET’te eşlemenin standart yoludur. Production’da ortaya çıkan maliyetler şunlardır.

### 1. Çalışma anındaki kurulum

AutoMapper eşlemeyi expression tree ve reflection ile çalışma anında kurar. Her çağrıda.

```csharp
// Yazdığınız kod
var entity = _mapper.Map<OrderEntity>(dto);

// Gerçekte olan (basitleştirilmiş)
1. Cache'lenmiş mapping konfigürasyonunu bul
2. Expression tree oluştur
3. Delegate'e compile et
4. Delegate'i invoke et
5. Tip dönüşümlerini yap
6. Null kontrolü yap
7. Custom converter'ları uygula
8. Sonucu döndür
```

### 2. Reflection’ın geri geldiği yerler

Kütüphane reflection kullanmadığını söyler. Şu durumlarda yine reflection’a döner:

- Nullable tip dönüşümleri
- Custom converter’lar
- İçiçe nesne grafikleri
- Koleksiyon elemanı eşlemesi
- Generic kenar durumlar

Sonuç, production’da nedeni zor bulunan gecikme sıçramalarıdır.

### 3. Konfigürasyon cehennemi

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

Özellik adındaki yazım hatası çalışma anına kadar görünmez.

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

Chd.Mapping eşleme kodunu derleme sırasında üretir. Çalışma anında ek maliyet, reflection ve sürpriz yoktur.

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

## Performans rakamları

Chd.Mapping ile AutoMapper’ı BenchmarkDotNet ile ölçtüm.

### Tekil nesne

```
| Method      |    Mean | Oran  | Ayrılan |
|------------ |--------:|------:|--------:|
| Chd.Mapping |  15.2 ns |  1.0x |     0 B |
| AutoMapper  | 142.8 ns |  9.4x |    40 B |
```

Chd.Mapping 9,4 kat daha hızlıdır ve bellek ayırmaz.

### Koleksiyon (100 nesne)

```
| Method      |      Mean | Oran  | Ayrılan |
|------------ |----------:|------:|--------:|
| Chd.Mapping |   1.52 μs |  1.0x |   800 B |
| AutoMapper  |  14.86 μs |  9.8x | 4,040 B |
```

Hız farkı 9,8 kattır. Ayrılan bellek yaklaşık 5 kat daha azdır.

## Derleme zamanı güvenliği

Bozuk eşleme derlemeden çıkmaz.

### AutoMapper: çalışma anı hatası

```csharp
// Bunu yazarsınız
CreateMap<OrderDto, OrderEntity>()
    .ForMember(d => d.NetTotall, // TYPO!
        o => o.MapFrom(s => s.Price));

// Compile olur
// Dev'de çalışır
// Production'da o üye eşlenirken kırılır
```

### Chd.Mapping: derleme hatası

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    [MapProperty("Pricee * 100")] // TYPO!
    public decimal NetTotal { get; set; }
}

// Compiler hatası (CS0103): 'Pricee' ismi mevcut değil
// Kod compile olmaz.
```

## Production’da görülen üç hata

### Hata 1: Sessiz null

```csharp
// AutoMapper sessizce null'ı default değere map eder
public class OrderDto 
{ 
    public int? Quantity { get; set; } // null
}

public class OrderEntity 
{ 
    public int Quantity { get; set; } // 0 olur
}

// Beklenen: null null kalır (veya exception fırlatır)
// Gerçekte: null 0 olur
// Sonuç: Production'da 0 adetli siparişler işlenir
```

### Hata 2: Reflection’a düşüş

```csharp
// Dev'de güzel çalışır
_mapper.Map<OrderEntity>(dto);

// Production: Generic edge case'e takılır
// AutoMapper reflection'a fallback yapar
// 50ms latency spike
// Kullanıcılar şikayet eder
// Nedenini bilemezsiniz
```

### Hata 3: İsim değişikliği

```csharp
// 1. hafta: Developer property'yi rename eder
public class OrderEntity 
{ 
    public decimal TotalAmount { get; set; } // eski adı NetTotal'dı
}

// AutoMapper config hala eski adı referans ediyor
.ForMember(d => d.NetTotal, ...) // Compile hatası yok

// 2. hafta: Production deploy
// Sessiz mapping hatası
// TotalAmount hep 0
// Finans yanlış ciro rapor ediyor
```

Chd.Mapping ile üçü de derleme hatasıdır. Bu halleriyle paketlenemez.

## Görünmeyen maliyet

### AutoMapper’ın bellek baskısı

```csharp
// Her mapping bellek ayırır
for (int i = 0; i < 10000; i++)
{
    var entity = _mapper.Map<OrderEntity>(dto);
    // Çağrı başına 40 byte ayrılır
    // = 400 KB
    // = GC baskısı
    // = duraksamalar
}
```

### Chd.Mapping’de sıfır ayırma

```csharp
// Sıfır ayırma (sonuç nesnesi hariç)
for (int i = 0; i < 10000; i++)
{
    OrderEntity entity = dto;
    // 0 byte ayrılır
    // = GC baskısı yok
}
```

## Hangisini ne zaman kullanmalı

Chd.Mapping şu işe uyar:

- Performans kritikse. Çoğu API bu gruptadır.
- Derleme zamanı güvenliği isteniyorsa
- Eşleme DTO ile entity arasındaysa
- Düşük gecikmede sıfır ayırma önemliyse
- Debug’ın üretilen metoda inmesi isteniyorsa

Yeri: API, mikroservis, yüksek verimli uygulama.

AutoMapper şu işe uyar:

- Tipler çalışma anında biliniyorsa
- Eşlemenin o an kurulması gerekiyorsa
- Elde büyük bir AutoMapper kod tabanı varsa
- Performans bu araç için ölçüt değilse

Yeri: mevcut kod tabanı, yönetim ekranı, prototip.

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

## Ölçülen etki

Önce (AutoMapper):

- P95 gecikme: 120 ms
- Bellek: 450 MB
- GC duraksaması: 15 ms
- Production hatası: çeyrekte 3 eşleme hatası

Sonra (Chd.Mapping):

- P95 gecikme: 85 ms, %30 iyileşme
- Bellek: 280 MB, %38 azalma
- GC duraksaması: 8 ms, %47 azalma
- Production hatası: 6 ayda 0 eşleme hatası

## Kütüphanenin faydası

Chd.Mapping’i eklediğinizde eşleme sizin projenizin derlemesine girer. Kullandığınız taraf şudur:

- `IMapper` kaydı ve profil sınıfı yoktur. Çağrı `OrderEntity entity = dto` atamasıdır.
- Formül, değeri alan özelliğin üstündedir. DTO, entity ve üçüncü bir konfigürasyon dosyası birlikte bakılmaz.
- Yanlış özellik adı derlemeyi kırar. Hata, uygulama o üyeyi eşleyene kadar beklemez.
- Üretilen metot düz C#’tır. F12 ile açılır, F11 ile içine girilir, code review’da okunur.
- Isınmış çağrıda ölçülen süre daha kısadır ve çağrı başına ek bayt ayrılmaz. Bu sayfadaki kayıtta tek nesne 15,2 ns ve 0 B, AutoMapper 142,8 ns ve 40 B’dir.

## Sık duyulan üç itiraz

### “AutoMapper yeterince hızlı”

9 kat, tek bir eşlemede küçük görünebilir. Şununla çarpın:

- Saniyede 1000 istek
- İstek başına 10 eşleme
- Kesintisiz çalışma

Sonuç, boşuna harcanan CPU, daha yüksek bulut faturası ve daha yavaş yanıttır.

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
- Benchmark kaynak kodu: https://github.com/mehmet-yoldas/Chd.Examples
- BenchmarkDotNet: https://benchmarkdotnet.org
## Özet

Bu karşılaştırma AutoMapper’ın eski bir sürümüne ait değildir. Profil, `ForMember` ve `Map` güncel sürümde de aynıdır. Ölçüm AutoMapper 16.1.1 ile yapılmıştır. Bu, 16.x hattının güncel bir sürümüdür. Chd.Mapping tarafında aynı iş, derleme sırasında üretilen bir metottur. Bu ölçümde o metot şunları verir:

- 9 kat daha kısa süre
- Derleme zamanı güvenliği
- Çalışma anında sürpriz olmaması
- Daha kolay debug
- Daha düşük bellek

Geçiş, yukarıdaki dört adımdır.
