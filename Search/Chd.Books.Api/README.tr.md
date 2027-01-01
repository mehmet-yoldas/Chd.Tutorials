# Kitap arama

Bu demo, [Chd.ElasticSearch](https://www.nuget.org/packages/Chd.ElasticSearch) ile iki dilde, 6.500'den fazla sayfada arama sunucusu olmadan tam metin aramayı gösterir. Sekiz Türkçe ve yedi İngilizce hadis külliyatı canlı ilerleme göstergesiyle indirilir, 10 hadislik sayfalara bölünür ve kendi dilinin analizörüyle diskteki bir Lucene indeksine yazılır. Arama, kelimenin geçtiği her sayfayı bulur; kitabı ve sayfa numarasını gösterir, sayfa sayfa ya da sonuç sonuç gezinmeyi sağlar. Ekran giriş gerektirmez.

Kitap kartları solda, **Turkish** ve **English** sekmelerinin altında, kendi içinde kayan bir sütunda durur. İndekslenmiş kitaplar mavi, henüz indirilip indekslenmemiş kitaplar yeşildir. Arama kutusunun yanındaki dil listesi hangi kitapların aranacağını ve arama metnini hangi analizörün okuyacağını seçer. Sekme değiştirildiğinde arama dili de onunla birlikte değişir.

[English](README.md)

## Açılış

`Chd.Tutorials.Launcher` çalıştırın ve **8** seçin. Docker gerekmez.

| Ne | Adres |
|---|---|
| Kitap arama | http://localhost:3357 |
| API | http://localhost:3356 |

## Kitaplar

**Turkish sekmesi**

| Kitap | Kaynak | Sayfa | Hadis |
|---|---|---|---|
| Sahih-i Buhari | [tur-bukhari.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-bukhari.json) | 753 | 7.521 |
| Sahih-i Müslim | [tur-muslim.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-muslim.json) | 738 | 7.380 |
| Sünen-i Ebu Davud | [tur-abudawud.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-abudawud.json) | 527 | 5.266 |
| Sünen-i Tirmizi | [tur-tirmidhi.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-tirmidhi.json) | 377 | 3.769 |
| Sünen-i Nesai | [tur-nasai.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-nasai.json) | 63 | 629 |
| Sünen-i İbn Mace | [tur-ibnmajah.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-ibnmajah.json) | 432 | 4.319 |
| Muvatta İmam Malik | [tur-malik.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-malik.json) | 156 | 1.558 |
| Kırk Hadis / Nevevi | [tur-nawawi.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/tur-nawawi.json) | 5 | 42 |
| **Toplam** | | **3.051** | **30.484** |

**English sekmesi**

| Kitap | Kaynak | Sayfa | Hadis |
|---|---|---|---|
| Sahih al-Bukhari | [eng-bukhari.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-bukhari.json) | 758 | 7.580 |
| Sahih Muslim | [eng-muslim.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-muslim.json) | 736 | 7.360 |
| Sunan Abu Dawud | [eng-abudawud.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-abudawud.json) | 528 | 5.272 |
| Jami at-Tirmidhi | [eng-tirmidhi.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-tirmidhi.json) | 393 | 3.926 |
| Sunan an-Nasai | [eng-nasai.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-nasai.json) | 568 | 5.679 |
| Sunan Ibn Majah | [eng-ibnmajah.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-ibnmajah.json) | 434 | 4.340 |
| Muwatta Malik | [eng-malik.json](https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/eng-malik.json) | 182 | 1.818 |
| **Toplam** | | **3.599** | **35.975** |

Bir sayfa, kaynaktaki sırayla metni olan ardışık 10 hadistir.

## Ekranda çalışan çağrılar

**Download and index** arka planda çalışır; kart her adımı yüzdesiyle gösterir:

| Adım | Ne olur |
|---|---|
| Downloading | JSON, jsDelivr'dan akış olarak iner. Boyut ETag'den okunur; yanıtta `Content-Length` olmasa da yüzde gerçektir |
| Indexing | Sayfalar 25'erli parçalar halinde `indexer.WriteIndex(batch, deleteAll: first, book.Language)` ile yazılır; yüzde, yazılan sayfanın toplama oranıdır |
| Indexed | Kitap aranabilir; uygulama yeniden başlasa da aranabilir kalır |

Her kitabın kendi indeks klasörü vardır. Bir kitap inerken ya da indekslenirken diğerlerinde arama yapabilirsiniz; on beş kitabın hepsi aynı anda indekslenebilir.

İndekslenen tip sade bir sınıftır. Her özelliği saklanan ve aranabilen bir alana dönüşür:

```csharp
public class BookPage
{
    public string Book { get; set; } = "";
    public string BookName { get; set; } = "";
    public string Page { get; set; } = "";
    public string Text { get; set; } = "";
}
```

**Search**, seçilen dili metinle birlikte gönderir, `GET /api/search?q=prayer&language=English`. Dil verilmezse arama İngilizce yapılır, ve o dildeki indekslenmiş her kitap için kütüphaneyi bir kez çağırır:

```csharp
new Indexer(IndexDirectory(book.Id)).Search<BookPage>(query, language, page => page.Text);
```

Her kitap kendi dilinin analizörüyle indekslenir ve aranır:

| Dil | Analizör ne yapar |
|---|---|
| Turkish | Küçük harfe Türkçe kurallarla çevirir; `ilim` araması *İlim*, `ışık` araması *Işık* kelimesini bulur. *ve*, *bir* gibi sık kelimeler indekse girmez |
| English | Küçük harfe çevirir; *the*, *and*, *of* gibi sık kelimeler indekse girmez |

Her kitabın `ready` dosyası indeks dilini kaydeder; başka bir dille indekslenmiş kitap yeniden indekslenene kadar yeşil görünür.

Arama kelimenin başından eşleşir; `namaz` araması *namazı* ve *namazını* kelimelerini de bulur. Birden çok kelime yazıldığında herhangi birini içeren sayfalar gelir. Her eşleşme saklanan `Book`, `BookName`, `Page` ve `Text` alanlarıyla döner; sonuç listesi kaynağı ve metin parçasını doğrudan indeksten gösterir. Önek eşleşmeleri aynı skoru aldığı için sonuçlar kitap ve sayfa sırasıyla listelenir.

| Düğme | Ne yapar |
|---|---|
| Turkish / English sekmesi | O dildeki kitapları gösterir ve arama dilini ayarlar |
| Dil listesi | Aranacak kitapları ve arama metnini okuyacak analizörü seçer |
| Listedeki sonuç | O sayfayı açar ve ilk eşleşmeye kaydırır |
| Previous page / Next page | Kitapta, sonuçların dışına da çıkarak sayfa sayfa ilerler |
| Previous result / Next result | Sonuç listesindeki önceki ya da sonraki sayfaya geçer |

Sayfanın üstündeki kaynak satırı örneğin şöyledir: *Source: Sahih-i Buhari, page 4 of 753 · result 1 of 153*.

## Veri nerede durur

`Search/Chd.Books.Api/data/{kitap}/` altında okuyucu için `pages.json`, Lucene için `index/` bulunur. Boş bir kütüphaneyle başlamak için `data` klasörünü silin. **Download and index again** tek bir kitabı yeniden kurar.

## Elle çalıştırma

```bash
cd Search/Chd.Books.Api
dotnet run --urls http://localhost:3356
```

Başka bir terminalde:

```bash
npm run dev --prefix Search/chd.books.web
```
