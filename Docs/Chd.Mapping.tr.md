# Chd.Mapping

[English](./Chd.Mapping.md)

[Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn), DTO ile entity arasındaki eşleme kodunu derleme sırasında üretir. Uygulama çalışırken `IMapper` aramaz, profil çözümlemez; özellikleri reflection ile de bulmaz. Siz DTO'yu `partial` yaparsınız, gerisini kaynak oluşturucu tamamlar.

Aşağıda paketi ekleyip bir sipariş nesnesini nasıl eşleyeceğinizi görebilirsiniz. AutoMapper'la hız ve bellek sonuçlarını merak ediyorsanız [karşılaştırma yazısına](./Chd.Mapping.Comparison.tr.md) da göz atın.

## İçindekiler

- [Kurulum](#kurulum)
- [1.000 öğelik yük testini çalıştır](#1000-öğelik-yük-testini-çalıştır)
- [Neden Chd.Mapping?](#neden-chdmapping)
- [DTO ile entity'yi tanımlayın](#dto-ile-entityyi-tanımlayın)
- [Aynı adlı özellikler](#aynı-adlı-özellikler)
- [Hesaplanan özellikler](#hesaplanan-özellikler)
- [Üretilen kodu inceleyin](#üretilen-kodu-inceleyin)
- [Listeleri eşleme](#listeleri-eşleme)
- [Yanlış yazınca ne olur?](#yanlış-yazınca-ne-olur)
- [Örnek proje ve benchmark](#örnek-proje-ve-benchmark)

## Kurulum

Paketi projeye eklemeniz yeterli. Ayrı bir Fody ya da analyzer paketi kurmanız gerekmez; oluşturucu ve IDE desteği NuGet paketinin içinden gelir.

```bash
dotnet add package Chd.Mapping.Roslyn
```

Attribute'lar `Chd.Mapping.Abstractions` ad alanındadır:

```csharp
using Chd.Mapping.Abstractions;
```

Ek servis kaydı da yok. `Program.cs` dosyasına `AddAutoMapper` benzeri bir satır eklemeniz gerekmiyor.

## 1.000 öğelik yük testini çalıştır

Kütüphaneyi denemek için yük testini çalıştırmanız şart değil. Yine de Chd.Mapping ile AutoMapper'ın 1.000 DTO'yu nasıl eşlediğini ve ölçümlerin Grafana'da nasıl göründüğünü incelemek isterseniz:

1. Depoyu klonlayın, ardından `Chd.Tutorials.slnx` dosyasını Visual Studio'da açın:

   ```powershell
   git clone https://github.com/mehmet-yoldas/Chd.Tutorials.git
   Set-Location .\Chd.Tutorials
   ```

2. Docker Desktop'ı başlatın. Metrikler ve Grafana panosu izleme servislerini kullanır; yığın çalışmıyorsa `Chd.LoadTests` başlatmayı dener.
3. `Chd.LoadTests` projesine sağ tıklayın ve **Set as Startup Project** (Türkçe arayüzde **Başlangıç Projesi Olarak Ayarla**) seçin.
4. Araç çubuğundan **Release** yapılandırmasını seçip F5'e basın.
5. Konsol menüsünden **6**'yı seçin. Test 1, 2 ve 4 eşzamanlı kopya seviyelerinde 20'şer saniye çalışır.
6. Sonuçları [Grafana Mapping panosunda](http://localhost:3000/d/chd-mapping) izleyin. NBomber raporları deponun kökündeki `reports` klasörüne yazar.

Docker veya izleme yığını başlamazsa önce Docker Desktop'ın çalıştığını kontrol edin. Ölçümün ne anlattığını ve sınırlarını [karşılaştırma yazısında](./Chd.Mapping.Comparison.tr.md) açıkladım.

## Neden Chd.Mapping?

İki tipiniz ve aralarındaki kurallar kod yazarken belliyse, eşleme için ayrıca servis ve profil kurmak zorunda değilsiniz:

- Aynı adlı özellikleri `[MapTo]` kendisi eşler; tek tek atama yazmazsınız.
- Dönüşüm çağrısı bildiğiniz atama gibi görünür: `OrderEntity entity = dto;`. Arada `Map()` çağrısı veya `IMapper` bağımlılığı yok.
- `[MapProperty]` yazarken `Ctrl+Space` ile karşı tipteki özellikleri listeden seçebilirsiniz. İsimleri ezberleyip tırnakların içinde tek tek yazmanıza gerek kalmaz.
- Bir özellik adını yanlış yazarsanız IDE daha derlemeden hatayı gösterir; jeneratörün tanıdığı eşleme sorunları build'de de yakalanır.
- Üretilen kod sıradan C# atamalarıdır. F12 ile açıp bakabilir, F11 ile içine girebilirsiniz; sihirli kutuya güvenmeniz gerekmiyor.

Kısacası: daha az kurulum, doğrudan atama ve hatayı mümkün olduğunca erken görme. Elbette iş kuralının doğru hesap yaptığını yine test etmelisiniz.

## DTO ile entity'yi tanımlayın

`[MapTo]` attribute'unu DTO'ya koyup eşlemek istediğiniz entity tipini verin. Attribute'u taşıyan DTO `partial` olmalı; kaynak oluşturucu dönüşüm kodunu bu sınıfın diğer parçasına ekler. `partial` unutulursa derleyici zaten hatırlatır.

Kaynakta olup hedefte olmayan özellik atlanır. Hedefte olup kaynakta karşılığı bulunmayan özellik de kendiliğinden değer kazanmaz; o durumda ne olacağını ayrıca belirlemeniz gerekir.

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

## Aynı adlı özellikler

Adı aynı olan özellikler otomatik eşlenir; `[MapProperty]` yazmanız gerekmez. Büyük-küçük harf farkı da eşleşmeyi bozmaz.

Tek nesneyi dönüştürürken mapper çağırmazsınız; atama yeter:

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

`dto` null ise dönüşüm de null döner; ayrıca null kontrolü yazmanız gerekmez. `Price`, `Tax`, `Discount`, `Name`, `Surname` ve `IsActive` iki yönde de olduğu gibi aktarılır.

## Hesaplanan özellikler

Bir değeri yalnızca kopyalamak değil, eşleme sırasında hesaplamak istiyorsanız `[MapProperty]` kullanın. Kuralı, hesaplanan değerin yazılacağı özelliğin üstüne koyarsınız. Aşağıdaki örneklerde kurallar `OrderDto`'da durduğu için hesaplamalar `OrderDto back = entity` dönüşümünde çalışır.

İfadede kullandığınız adlar karşı tipteki özelliklere karşılık gelir. Tırnakların içine gelip `Ctrl+Space`'e basın; IDE uygun özellikleri önerir. Tek tırnaklı metinler üretilen C# kodunda çift tırnağa çevrilir. Örneğin `Name + ' ' + Surname`, `Name + " " + Surname` olur.

| Girdi | İfade | Sonuç |
|---|---|---|
| Price 100, Tax 18, Discount 2 | `Price * (Tax + 100) / 100 - Discount` | 116 |
| Name Mehmet, Surname Yoldas | `Name + ' ' + Surname` | Mehmet Yoldas |
| IsActive true | `IsActive ? 'Active' : 'Passive'` | Active |

Ters yönde, yani `OrderEntity entity = dto` dönüşümünde bu kurallar çalışmaz; `[MapProperty]` entity'de değil DTO'dadır. Hesaplanan değerin entity'ye yazılmasını istiyorsanız kuralı `OrderEntity` tarafındaki hedef özelliğe koyun. İfade yine karşı tip olan `OrderDto`'nun özelliklerini kullanır.

## Üretilen kodu inceleyin

Derlemeden sonra Solution Explorer'da `Generated` düğümünü açıp şu dosyaları bulun:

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

Dosyayı açınca eşlemenin nasıl yapıldığını saklamaya gerek kalmaz: üretilen atamaları doğrudan görürsünüz. Beklediğiniz hesaplama yoksa önce `[MapProperty]` attribute'unu doğru hedef özelliğe koyduğunuzu kontrol edin.

## Listeleri eşleme

`[MapTo]`, listeler için `Map` genişletme metodunu da üretir. Listeyi siz oluşturursunuz; her eleman tek nesnede kullanılan dönüşümden geçer.

```csharp
List<OrderDto> orders = LoadOrders();
IEnumerable<OrderEntity> entities = orders.Map();
```

`orders` null ise `Map()` hata fırlatmak yerine boş bir sıra döndürür. Sonuç `IEnumerable` olur; `List` gerekiyorsa sonuna `.ToList()` ekleyin.

## Yanlış yazınca ne olur?

`[MapProperty]` yazarken IntelliSense karşı tipteki özellikleri önerir. Bir adı yine de yanlış yazarsanız Roslyn analyzer hatayı editörde işaretler; derlemede de jeneratörün desteklediği ifade ve özellik adları denetlenir. Örneğin kaynakta `Price` varken ifadeye `Pricee` yazdığınızı düşünelim:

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

`OrderEntity` üzerinde `Pricee` olmadığı için analyzer hatayı doğrudan attribute içindeki bu kelimede gösterir; üretilen `.g.cs` dosyasını aramanıza gerek kalmaz. Build de bu eşleme hatasını bildirir. Yazımı düzeltin, devam edin.

| Hata | Ne zaman görünür? |
|---|---|
| `[MapTo]` olan sınıf `partial` değil | Derleme sırasında |
| İfadede karşı tipte bulunmayan özellik adı var | Derleme sırasında |
| İfade jeneratörün desteklediği sözdizimine uymuyor | Derleme sırasında |

Bu denetim, iş kuralının doğru sonucu verdiğini kanıtlamaz; hesaplamanın beklenen değeri ürettiğini yine test etmelisiniz.

## Örnek proje ve benchmark

Bu sayfadaki `OrderDto` ve `OrderEntity` örneği `Chd.Mapping.Bechmark` projesinde. Projeyi Release modunda çalıştırınca BenchmarkDotNet hem tek nesne hem de 20 öğelik koleksiyon ölçümünü alır.

```bash
cd Chd.Mapping.Bechmark
dotnet run -c Release
```

Sonuçlar konsola ve `Chd.Mapping.Bechmark\BenchmarkDotNet.Artifacts\results` klasörüne yazılır. Bu ölçümlerde Chd.Mapping doğrudan implicit dönüşümü, AutoMapper ise hazır profil üzerinden eşlemeyi kullanır.

Sayıların yorumu [Karşılaştırma](./Chd.Mapping.Comparison.tr.md) yazısındadır.
