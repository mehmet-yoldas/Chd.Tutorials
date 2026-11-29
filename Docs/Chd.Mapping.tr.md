# Chd.Mapping

[English](./Chd.Mapping.md)

[Chd.Mapping.Roslyn.Advanced](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced) iki tip arasındaki kopyayı derleme sırasında üretir. Çalışırken bir `IMapper` kaydı, profil sınıfı veya reflection yoktur. Yazdığınız sınıf `partial` olur, jeneratör eksik parçayı ekler.

Bu sayfa kütüphaneyi kurmayı ve bir sipariş nesnesini uçtan uca eşlemeyi anlatır. AutoMapper ile hız ve bellek karşılaştırması ayrı yazıdadır: [Karşılaştırma](./Chd.Mapping.Comparison.tr.md).

## İçindekiler

- [Kurulum](#kurulum)
- [İki tipi tanımla](#iki-tipi-tanımla)
- [Aynı isimli özellikler](#aynı-isimli-özellikler)
- [Hesaplanan özellik](#hesaplanan-özellik)
- [Üretilen kodu aç](#üretilen-kodu-aç)
- [Liste](#liste)
- [Derleyicinin yakaladığı hatalar](#derleyicinin-yakaladığı-hatalar)
- [Örnek projeyi çalıştır](#örnek-projeyi-çalıştır)

## Kurulum

.NET projesine paket yeter. Ayrı bir Fody veya analyzer referansı eklemezsiniz. Jeneratör paketin içinden gelir.

```bash
dotnet add package Chd.Mapping.Roslyn.Advanced
```

Kodda attribute’lar `Chd.Mapping.Abstractions` içindedir.

```csharp
using Chd.Mapping.Abstractions;
```

`Program.cs` içinde servis kaydı yoktur. `AddAutoMapper` karşılığı bir satır yazılmaz.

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

İfadedeki kelimeler karşı tipin özellikleridir. Tek tırnak, üretilecek kodda çift tırnağa çevrilir. `Name + ' ' + Surname` bu yüzden `" "` olur.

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

Hata, çalışırken değil, derlerken çıkar.

| Ne görürsünüz | Ne zaman |
|---|---|
| “Sınıf `partial` olmalı” | `[MapTo]` olan sınıf `partial` değil |
| “Bu isim karşı tipte yok” | İfadedeki bir ad, karşı tipin özelliği değil |
| “Bu ifade geçerli C# değil” | Parantez veya yazım bozuk |

Yazım hatası üretilen dosyanın içinde değil, attribute’un üstünde görünür. `FullNam` yazdıysanız imleç o kelimededir.

## Örnek projeyi çalıştır

Hazır tipler ve BenchmarkDotNet ölçümü `Chd.Mapping.Bechmark` projesindedir. `OrderDto` bu sayfadaki attribute’larla yazılıdır.

```bash
cd Chd.Mapping.Bechmark
dotnet run -c Release
```

Release şarttır. Debug ölçümü jeneratörün süresini göstermez. Program `MappingBenchmark` sınıfını çalıştırır. Koleksiyon ölçümü aynı projedeki `CollectionBenchmark` sınıfındadır. Onu da çalıştırmak için `Program.Main` içine `BenchmarkRunner.Run<CollectionBenchmark>()` eklersiniz.

Ölçülen iki yol şudur. CHD tarafı implicit dönüşümdür. AutoMapper tarafı profildeki `ForMember` ile aynı hesabı çalışırken yapar.

Sayıların yorumu [Karşılaştırma](./Chd.Mapping.Comparison.tr.md) yazısındadır.
