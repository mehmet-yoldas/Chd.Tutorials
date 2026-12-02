# Chd.Mapping

[English](./Chd.Mapping.md)

[Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) iki tip arasındaki kopyayı derleme sırasında üretir. Çalışırken bir `IMapper` kaydı, profil sınıfı veya reflection yoktur. Yazdığınız sınıf `partial` olur, jeneratör eksik parçayı ekler.

Bu sayfa kütüphaneyi kurmayı ve bir sipariş nesnesini uçtan uca eşlemeyi anlatır. AutoMapper ile hız ve bellek karşılaştırması ayrı yazıdadır: [Karşılaştırma](./Chd.Mapping.Comparison.tr.md).

## İçindekiler

- [Kurulum](#kurulum)
- [Neden Chd.Mapping?](#neden-chdmapping)
- [İki tipi tanımla](#iki-tipi-tanımla)
- [Aynı isimli özellikler](#aynı-isimli-özellikler)
- [Hesaplanan özellik](#hesaplanan-özellik)
- [Üretilen kodu aç](#üretilen-kodu-aç)
- [Liste](#liste)
- [Derleyicinin yakaladığı hatalar](#derleyicinin-yakaladığı-hatalar)
- [1.000 öğelik yük testini çalıştır](#1000-öğelik-yük-testini-çalıştır)
- [Örnek projeyi çalıştır](#örnek-projeyi-çalıştır)

## Kurulum

.NET projesine paket yeter. Ayrı bir Fody veya analyzer referansı eklemezsiniz. Jeneratör paketin içinden gelir.

```bash
dotnet add package Chd.Mapping.Roslyn
```

Kodda attribute’lar `Chd.Mapping.Abstractions` içindedir.

```csharp
using Chd.Mapping.Abstractions;
```

`Program.cs` içinde servis kaydı yoktur. `AddAutoMapper` karşılığı bir satır yazılmaz.

## Neden Chd.Mapping?

Eşlemenin iki tipi ve kuralları derleme sırasında belliyse, Chd.Mapping günlük kullanımda araya ayrı bir mapper servisi veya profil koymadan çalışır:

- Aynı adlı özellikler için kural yazmazsınız; `[MapTo]` yeterlidir.
- Dönüşüm çağrısı doğrudan atamadır: `OrderEntity entity = dto;`. Ayrı bir `Map()` çağrısı veya `IMapper` bağımlılığı gerekmez.
- `[MapProperty]` ifadesini yazarken `Ctrl+Space` ile karşı tipteki özellikler için IntelliSense önerileri alırsınız; özellik adlarını ezberleyip elle tamamlamanız gerekmez.
- Yanlış bir özellik adı yazarsanız IDE, hatayı derlemeden önce ifadede işaretler; jeneratör de desteklediği eşleme hatalarını build aşamasında bildirir.
- Jeneratörün oluşturduğu atamalar normal C# kodudur; F12 ile açıp inceleyebilir, hata ayıklarken içine girebilirsiniz.

Yani amaç yalnızca daha kısa bir eşleme satırı değil: profil kaydı ve çalışma anındaki mapper çözümlemesi olmadan, görünür C# atamalarıyla dönüşüm yapmak ve desteklenen eşleme hatalarını build aşamasında görmek. İfadelerin desteklenen kapsamı ve örnek hata aşağıda gösterilmiştir.

## İki tipi tanımla

Kaynak, üzerinde `[MapTo]` duran tiptir. Hedef, attribute’a verilen tiptir. Kaynak `partial` olmak zorundadır. Jeneratör dönüşümü bu parçanın içine yazar. `partial` yoksa proje derlenmez. İleti, sınıfın `partial` olması gerektiğini söyler.

Hedefte olmayan, yalnızca kaynakta duran bir alan kopyalanmaz. Hedefte olup kaynakta karşılığı bulunmayan alan da boş bırakılır.

Bu depodaki örnek `Chd.Mapping.Bechmark/OrderDto.cs` dosyasındadır. Aynı şekli kendi projenizde şöyle kurarsınız.

```csharp
using Chd.Mapping.Abstractions;

[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }

    [MapProperty("Price * (Tax + 100) / 100 - Discount")]
    public decimal NetTotal { get; set; }

    public string Name { get; set; } = "";
    public string Surname { get; set; } = "";

    [MapProperty("Name + ' ' + Surname")]
    public string FullName { get; set; } = "";

    public bool IsActive { get; set; }

    [MapProperty("IsActive ? 'Active' : 'Passive'")]
    public string StatusText { get; set; } = "";
}

public partial class OrderEntity
{
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }
    public decimal NetTotal { get; set; }
    public string Name { get; set; } = "";
    public string Surname { get; set; } = "";
    public string FullName { get; set; } = "";
    public bool IsActive { get; set; }
    public string StatusText { get; set; } = "";
}
```

`OrderEntity` de `partial` olabilir. Zorunlu olan, `[MapTo]` yazdığınız sınıftır.

## Aynı isimli özellikler

`[MapProperty]` yazılmayan özellikler ada göre kopyalanır. Büyük küçük harf farkı eşleşmeyi bozmaz.

Tek nesne, implicit operator ile döner. Metot çağrısı yazmazsınız.

```csharp
var dto = new OrderDto
{
    Price = 100,
    Tax = 18,
    Discount = 2,
    Name = "Mehmet",
    Surname = "Yoldas",
    IsActive = true
};

OrderEntity entity = dto;
OrderDto back = entity;
```

`dto` null ise üretilen operator `null` döner. Ek bir null kontrolü üretmezsiniz.

`Price`, `Tax`, `Discount`, `Name`, `Surname` ve `IsActive` iki yönde de olduğu gibi gider.

## Hesaplanan özellik

`[MapProperty]` bir C# ifadesidir. İfade, özelliğin durduğu tipin üstüne yazılır. Bu örnekte üç ifade `OrderDto` üstündedir. Jeneratör o ifadeyi, hedefi `OrderDto` olan dönüşte kullanır. Yani `OrderDto back = entity` satırında.

İfadedeki kelimeler karşı tipin özellikleridir. İmleci tırnakların içine getirip `Ctrl+Space` tuşlarına bastığınızda IDE karşı tipteki public instance özelliklerini önerir; seçim yaptıkça ifadeyi tamamlamanıza yardım eder. Tek tırnak, üretilecek kodda çift tırnağa çevrilir. `Name + ' ' + Surname` bu yüzden `" "` olur.

| Girdi | İfade | Sonuç |
|---|---|---|
| Price 100, Tax 18, Discount 2 | `Price * (Tax + 100) / 100 - Discount` | 116 |
| Name Mehmet, Surname Yoldas | `Name + ' ' + Surname` | Mehmet Yoldas |
| IsActive true | `IsActive ? 'Active' : 'Passive'` | Active |

`OrderEntity entity = dto` yönünde bu üç alanda attribute `OrderEntity` üzerinde değildir. O yönde jeneratör aynı isimli alanı kopyalar. Hesabın `entity.NetTotal` içine yazılmasını istiyorsanız `[MapProperty]` ifadesini `OrderEntity` tarafındaki özelliğe koyun. İfade yine karşı tipin, yani `OrderDto`nun, özellik adlarını kullanır.

## Üretilen kodu aç

Derlemeden sonra çözümde `Generated` düğümü oluşur. İki dosya arayın:

- `OrderDto_To_OrderEntity_MappingDtoToEntity.g.cs`
- `OrderEntity_To_OrderDto_MappingEntityToDto.g.cs`

Visual Studio’da `OrderEntity entity = dto` satırında F12, ilk dosyadaki operator’a iner. Gövde sizin yazdığınız sınıfların parçasıdır. F11 ile satır satır girilir.

Entity’den DTO’ya üretilen operator özünde şöyledir:

```csharp
public static implicit operator OrderDto(OrderEntity entity)
{
    if (entity == null) return null;
    return new OrderDto
    {
        Price = entity.Price,
        Tax = entity.Tax,
        Discount = entity.Discount,
        NetTotal = entity.Price * (entity.Tax + 100) / 100 - entity.Discount,
        Name = entity.Name,
        Surname = entity.Surname,
        FullName = entity.Name + " " + entity.Surname,
        IsActive = entity.IsActive,
        StatusText = entity.IsActive ? "Active" : "Passive"
    };
}
```

Dosyayı açıp atamayı okuyun. İfade orada yoksa attribute hedef özelliğin üstünde değildir. Eşleme, bu dosyada gördüğünüz atamadır.

## Liste

`[MapTo]` bir de `Map` genişletmesi üretir. Listeyi siz kurarsınız. Her eleman aynı implicit operator’den geçer.

```csharp
List<OrderDto> orders = LoadOrders();
IEnumerable<OrderEntity> entities = orders.Map();
```

`orders` null ise `Map` boş sıra döner, fırlatmaz. Dönüş `IEnumerable`dir. Liste istiyorsanız `orders.Map().ToList()` yazın.

## Derleyicinin yakaladığı hatalar

`[MapProperty]` içindeki ifade için IntelliSense önerileri yazarken kullanılabilir. Buna ek olarak Roslyn analyzer, bilinen hataları editörde anında işaretler; build de jeneratörün desteklediği ifade ve kaynak özellik adlarını derleme sırasında denetler. Örneğin kaynakta `Price` varken ifadede `Pricee` yazılırsa:

```csharp
[MapTo(typeof(OrderEntity))]
public partial class OrderDto
{
    [MapProperty("Pricee * 100")]
    public decimal NetTotal { get; set; }
}

public partial class OrderEntity
{
    public decimal Price { get; set; }
}
```

Jeneratör `OrderEntity` üzerinde `Pricee` özelliğini bulamaz ve derleme hatası üretir. Visual Studio hatayı üretilen `.g.cs` dosyasında değil, hatalı attribute/ifade üzerinde gösterir; `Pricee` yazımını doğrudan düzeltirsiniz.

| Hata | Ne zaman görünür? |
|---|---|
| `[MapTo]` olan sınıf `partial` değil | Derleme sırasında |
| İfadede karşı tipte bulunmayan özellik adı var | Derleme sırasında |
| İfade jeneratörün desteklediği sözdizimine uymuyor | Derleme sırasında |

Bu denetim, iş kuralının doğru sonucu verdiğini kanıtlamaz; hesaplamanın beklenen değeri ürettiğini yine test etmelisiniz.

## 1.000 öğelik yük testini çalıştır

`Chd.LoadTests` projesi, aynı 1.000 DTO'yu Chd.Mapping ve AutoMapper ile entity'ye dönüştürür. Bu senaryo kütüphaneyi uygulamanızda kullanmak için gerekli değildir; ölçümü ve Grafana panosunu incelemek isteyenler içindir.

1. Docker Desktop'ı başlatın. Yük testi metrikleri ve Grafana panosu için Docker'daki izleme servisleri gerekir; proje çalışırken izleme yığını kapalıysa başlatmayı dener.
2. Visual Studio'da `Chd.LoadTests` projesine sağ tıklayıp **Set as Startup Project** (Türkçe arayüzde **Başlangıç Projesi Olarak Ayarla**) seçin.
3. Araç çubuğundan **Release** yapılandırmasını seçip F5'e basın.
4. Konsol menüsünde **6**'yı seçin. Test 1, 2 ve 4 eşzamanlı kopya seviyelerinde 20'şer saniye çalışır.
5. Sonuçları [Grafana Mapping panosunda](http://localhost:3000/d/chd-mapping) izleyin. Test NBomber raporlarını `reports` klasörüne yazar.

İzleme yığını başlamazsa Docker Desktop'ın çalıştığını kontrol edin. Bu yük testi ölçümünün nasıl yorumlanacağı ve benchmark değerleri için [Karşılaştırma](./Chd.Mapping.Comparison.tr.md) sayfasına bakın.

## Örnek projeyi çalıştır

Hazır tipler ve BenchmarkDotNet ölçümü `Chd.Mapping.Bechmark` projesindedir. `OrderDto` bu sayfadaki attribute’larla yazılıdır.

```bash
cd Chd.Mapping.Bechmark
dotnet run -c Release
```

Release yapılandırmasında çalıştırın; BenchmarkDotNet hem `MappingBenchmark` sınıfındaki tek nesne ölçümünü hem de `CollectionBenchmark` sınıfındaki 20 öğelik ölçümü çalıştırır. Sonuçları konsolda ve `Chd.Mapping.Bechmark\BenchmarkDotNet.Artifacts\results` klasöründe görebilirsiniz.

Ölçülen iki yol şudur. CHD tarafı implicit dönüşümdür. AutoMapper tarafı profildeki `ForMember` ile aynı hesabı çalışırken yapar.

Sayıların yorumu [Karşılaştırma](./Chd.Mapping.Comparison.tr.md) yazısındadır.
