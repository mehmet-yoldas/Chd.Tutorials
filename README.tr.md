![Chd.Tutorials](Docs/images/banners/tutorials.gif)

<p align="center">
  <img src="Docs/images/logo.gif" alt="Project logo" width="200" />
</p>

# CHD Tutorials

**Her .NET projesi, ilk özellik yazılmadan önce aynı temeli baştan kurar. CHD bu temeli birbirine gevşek bağlı (loosely coupled) paketlere böler; böylece ekibiniz doğrudan iş problemine odaklanır. Tek bir framework'e bağlı kalmak zorunda değilsiniz: ihtiyacınız olan paketi tek başına mevcut projenize ekleyip kullanabilirsiniz.**

- **Hız.** Altyapıya gidecek zaman ürüne kalır. Ekip ilk çalışan özelliğe günler içinde ulaşır, sonraki her özellik de aynı hazır zeminle başlar. *Örneğin mesaj broker'ı `Program.cs` içinde tek satırdır.*
- **Her serviste aynı düzen.** Önbellek, log, yapılandırma ve mesajlaşma hep aynı kalıpla yazılır. Kod incelemesi iş mantığına odaklanır, ekipte herkes başkasının servisini rahatça okur. *Örneğin `[Cache]` onu kullanan her metotta aynı görünür.*
- **Mimariyi baştan tasarlamazsınız.** Dependency injection, yapılandırma ve arka plan servisleri zaten kararlaştırılmıştır. Yeni gelen geliştirici ilk haftasında verimli olur, yeni proje de ekibin güvendiği bir yapıyla başlar. *Örneğin her consumer, aynı şekilde kaydedilen bir arka plan servisidir.*
- **Canlıda daha az sürpriz.** Zor durumları kütüphane kendi içinde çözer: eşzamanlı istekler, yeniden denemeler, başarısız mesajlar ve güvenli olmayan girdiler. Genelde ancak gerçek yük altında ortaya çıkan hatalar, yayına çıkmadan kapanır. *Örneğin aynı ödeme iki kez işlenmez.*
- **Daha düşük işletme maliyeti.** Kurup yönetmeniz ve ödemeniz gereken altyapı azalır. Bazı özellikler uygulamanın içinde çalışır, saklanan veri de daha az yer tutar. *Örneğin tam metin arama, diskteki bir klasörden çalışır.*
- **Sürüm çıkmadan değişen iş.** Sık değişen kurallar ve ekranlar tanımlarda durur. İş tarafı değişikliği saatler içinde yapar, geliştiriciler yeni işlerine devam eder. *Örneğin onay rotası Designer'da düzenlenir.*

Daha az kod yazarsınız, daha az kod incelersiniz, hatanın saklanacağı yer de azalır: CHD teslimatı böyle hızlandırır.

## İçindekiler

- [Demo Uygulamalar ve Performans Testleri](#demolar-benchmarklar)
  - [Her benchmark ne ölçer?](#benchmark-olcumleri)
  - [Bu depoda hangi sorunlara çözüm bulabilirsiniz?](#cozumler)
- [Önce çalışan demoyu görün](#önce-çalışan-demoyu-görün)
- [Demo Bilgileri](#demo-bilgileri)
- [Örneklerde nasıl ilerlemeli?](#örneklerde-nasıl-ilerlemeli)
- [Projeleri çalıştırma](#projeleri-çalıştırma)
- [Kütüphaneler ve kullanım alanları](#kutuphaneler-hangi-iste-ne-saglar)
- [Lisans](#lisans)

<details>
<summary><h2><a id="demolar-benchmarklar"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Demo Uygulamalar ve Performans Testleri</h2></summary>

<blockquote>

Bu eğitim, demo uygulamalardan ve benchmark testlerinden oluşur. İkisini de `Chd.Tutorials.Launcher` açar. Projeyi başlangıç projesi yapıp F5'e basın.

**Demo uygulamalar, menü 1–12.** Her demo bir ekran ve bir API'den oluşur. İşi ekranda kendiniz yaparsınız, sonra o işi yapan koda bakarsınız.

**Benchmark testleri, menü B1–B8.** Aynı kütüphaneler yük altında ölçülür. Her test kendi Grafana ekranını açar: http://localhost:3347 (`admin` / `admin`). İlk sayılar gelene kadar ekranın üst satırında neyin ölçüldüğü yazar. Grafiklerin nasıl okunacağı, ekranın en altında anlatılır. İzleme yığını kurulurken, ister `Chd.LoadTests` içindeki benchmark çalışırken ister `Executables/start-monitoring.bat` (`.sh`) ile, pano dili sorulur: English (varsayılan, Enter) ya da Turkce.

<details>
<summary><h3><a id="benchmark-olcumleri"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Her benchmark ne ölçer?</h3></summary>

<blockquote>

| Menü | Ne çalışır? | Neyi karşılaştırır? | Bir sayı ne demektir? |
|---|---|---|---|
| **B1** Kilit | 60 saniye boyunca her çağrı Redis'ten kilit alır, 50 ms bekler ve kilidi bırakır. Dört çağrının her birinin kendi kilidi vardır; başka dört çağrı ise tek bir kilidi paylaşır. | **Own key:** her çağrının kendi kapısı vardır, kimse beklemez. **Shared key:** tek kapı vardır, diğerleri dışarıda bekler. İş her iki durumda da aynı 50 ms'dir. | Shared/own oranı **3** ise ortak kilit yaklaşık üç kat uzun sürmüş demektir. **0,05** saniye, 50 milisaniyedir. |
| **B2** Idempotency | 60 saniye boyunca aynı anda 8 çağrı yapılır ve aynı ödeme numarası tekrar tekrar gönderilir. İlk çağrı 30 ms'lik işi yapıp Redis'e "yapıldı" yazar; sonrakiler bu kaydı okur ve işi yeniden yapmaz. | Tek bir iş ölçülür; iki kütüphane yan yana karşılaştırılmaz. | Çağrı sayısı, çağrılar bittikçe yükselir. **p50** sıradan bir çağrıyı, **p95** yavaş bir çağrıyı gösterir. **0,04** saniye, 40 milisaniyedir; işin kendisi 30 milisaniye sürer. |
| **B3** Saga | 2 dakika boyunca aynı anda 10 sipariş çalışır. Her sipariş üç adımı Redis'e yazar: stok ayırma (20 ms), ödeme alma (30 ms), sevkiyat açma (25 ms). | Tek bir iş ölçülür. Grafik, bir siparişin ilk adımdan son adıma kadar geçen süresini gösterir. | Üç adımın toplamı **0,075** saniyedir. Bunun üstündeki süre Redis kaydına aittir. |
| **B4** Karışık | 3 dakika boyunca kilit, tekrarlı ödeme ve saga aynı anda çalışır. | Üçü birlikte çalışırken her birinin ne kadar hızlı kaldığına bakılır. Bu çalıştırmada ortak kilit yoktur. | Shared key çizgisi boş kalır; bu testte böyle olması beklenir. |
| **B5** Kilit, idempotency, saga ve karışık | Bu dört test sırayla çalışır; toplam yaklaşık 10 dakika sürer. Mapping ve logging bu çalıştırmaya dahil değildir. | Bir zaman çizelgesidir: bir test bitince çizgisi düzleşir, sıradaki testin çizgisi yükselmeye başlar. | Kilit bölümü B1 gibi okunur. Ödeme ve saga bölümleri, kendi testleri başlayınca dolar. |
| **B6** Mapping | İki kütüphane de aynı 1.000 sipariş satırını kopyalar. Fiyat, vergi, iskonto ve Active/Passive hesabı aynı formülle yapılır. Önce 20 saniye 1 kopya, sonra 20 saniye 2 kopya, sonra 20 saniye 4 kopya çalışır. | **CHD:** kopyalama kodu proje derlenirken üretilir. **AutoMapper:** kopyalama çalışma anında yapılır. Çizgisi daha yüksek olan kütüphane saniyede daha çok satır kopyalar. | Yavaşlama **2** ise AutoMapper, yavaş satırda yaklaşık iki kat uzun sürmüş demektir. Batch sayısı, yavaş giden 1.000 satırlık kopyanın süresidir (saniye); küçük sayı daha hızlıdır. |
| **B7** Logging | Aynı iki metot 60 saniye boyunca loglanır: biri iki sayıyı toplar, diğeri hata fırlatır. İki kütüphane de aynı alanları ayrı dosyalara yazar. Önce 20 saniye 1 kopya, sonra 20 saniye 2 kopya, sonra 20 saniye 4 kopya çalışır. | **Castle** için interceptor enjeksiyonunun tamamı kurulur. **CHD** ise metodun üstündeki `[Logged]` ve kurulumdaki `UseLogger` ile çalışır; enjeksiyon yoktur. Castle biraz daha yavaştır. | Castle/CHD oranı **1,5** ise Castle, yavaş çağrıda yaklaşık yüzde 50 daha uzun sürmüş demektir. **entry**, metot başlarken yazılan logdur; **exception**, metot hata verince yazılan logdur. |
| **B8** Mediator | İki kütüphane de 60 saniye boyunca her turda 1.000 `Send` ve 1.000 `Publish` çağrısı yapar; pipeline behavior yoktur. Önce 20 saniye 1 kopya, sonra 20 saniye 2 kopya, sonra 20 saniye 4 kopya çalışır. | **CHD** handler yönlendirmesini ve DI kaydını proje derlenirken üretir. **MediatR** handler'ları çalışma anında reflection ile çözer. | MediatR/CHD oranı **2** ise MediatR, yavaş çağrıda yaklaşık iki kat uzun sürmüş demektir. Bellek grafiği çağrı başına ayrılan byte miktarını gösterir. |

</blockquote>

</details>

<details>
<summary><h3><a id="cozumler"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Bu depoda hangi sorunlara çözüm bulabilirsiniz?</h3></summary>

<blockquote>

| Uygulamada sık karşılaşılan ihtiyaç | CHD'nin yaklaşımı | Günlük geliştirmedeki karşılığı |
|---|---|---|
| Birden fazla sunucu aynı sipariş veya ödemeyi eşzamanlı işliyor | Redis tabanlı kilit, idempotency ve Saga | Aynı işi çakıştırmadan yürütmek; yarım kalan çok adımlı işlemin nerede kaldığını görmek |
| DTO ile entity arasında alanları tekrar tekrar kopyalamak | Derleme sırasında üretilen, düz C# atamalarından oluşan mapping kodu | `Product product = dto` ile iki yönlü dönüşüm; çalışma anında mapper profili ya da reflection kullanılmaz |
| Her metoda log kodu eklemek ve olayları merkezi sisteme ayrı ayrı bağlamak | `[Logged]` ile ortak metot logları, tek bir yapılandırmayla Graylog çıkışı | Her metot için ayrı log kodu yazmadan aynı kayıt düzenini kullanmak |
| Redis okuma/yazma kodu yazmak, değişiklikten sonra önbelleği temizlemeyi unutmamak | TTL'li `[Cache]` ve aynı gruba bağlı `[UnCache]` | Ürün listesi önbellekte bulunduğunda veritabanı sorgusu tekrarlanmaz; ürün değişikliğinde ilgili grup temizlenir |
| Veritabanı şemasını ve başlangıç verisini ortamlarda aynı sırayla kurmak | Sürümlü `Up` / `Down` C# migration'ları | POS tabloları ve örnek veriler için tekrarlanabilir kurulum ve değişiklik adımları |
| Karmaşık yönlendirme kuralları değiştikçe kodun farklı yerlerini güncellemek | Adımlar ve koşullu geçişler kayıtlı workflow tanımında; Designer'dan düzenlenir | Süreç sahibi, mevcut kurallar içinde akışı değiştirebilir; sırf yönlendirme kuralı için yeni sürüm gerekmez |
| Her CRUD ekranı için form ve tabloyu baştan yazmak | C# modelindeki alan tanımlarını API üzerinden React ekranına taşımak | Alan ve sütun tanımını iki kez yazmazsınız; her CRUD ekranı aynı düzenle üretilir |
| Dosyaları saklamak, görselleri doğru boyut ve ağırlıkta sunmak | S3 uyumlu depolama; yüklerken ve okurken stream üzerinde görsel işleme | Kullanıcının yüklediği ham görsel, depoya istenen biçim ve boyutta girer; ayrı bir medya servisi gerekmez |
| Sürekli değişen veriyi migration'sız tutmak | Paylaşılan MongoDB bağlantısı, dependency injection'a hazır `IMongoDatabase` | Yeni alan, sınıfa eklendiği anda belgeye yansır; bağlantı tek satırla hazırdır |
| Kullanıcıya hızlı cevap verip ağır işi arkaya bırakmak | Kafka'ya tek çağrıyla mesaj gönderme, arka planda çalışan consumer; RabbitMQ'da tipli kuyruk | E-posta, stok ve fiş kullanıcıyı bekletmeden işlenir |
| Değişikliği tüm ekranlara anında yansıtmak | Yapılandırmadan açılan WebSocket sunucusu; tüm bağlantılara yayın ve sunucudan bildirim | Pano, destek masası ve fiyat ekranı sayfa yenilemeden güncel kalır |
| Kendi içeriğinizde arama sunucusu kurmadan tam metin arama yapmak | Diskte duran gömülü Lucene indeksi; hem yazma hem arama tek çağrıyla yapılır | Binlerce sayfalık içerikte aranan kelime, kitabı ve sayfasıyla bulunur |
| Sensör okumasını ayrı bir broker kurmadan toplamak | Uygulamayla birlikte başlayan MQTT broker'ı ve subscriber'ı | İklim sensörü |
| Bir sayfayı kimin açacağına karar vermek | Kimlik sunucusundan gelen token; rol de token'ın üzerinde taşınır | Chd Identity Server |

</blockquote>

</details>

</blockquote>

</details>

## Önce çalışan demoyu görün

Demolar menü 1–12, benchmark'lar B1–B8 arasındadır; benchmark'ların neyi ölçtüğünü yukarıdaki tabloda bulabilirsiniz. İkisini de `Chd.Tutorials.Launcher` açar:

1. **Workflow After**, **Chd Auto UI**, **Object storage**, **NoSQL notes**, **MessageBrokers**, **Chd Identity Server** ve **Distributed Coordination** için önce Docker Desktop'ı açın. **Workflow Before**, **WebSocket room**, **Book search** ve **Climate sensor** Docker gerektirmez.
2. Visual Studio'da `Chd.Tutorials.Launcher` projesini başlangıç projesi seçin.
3. F5'e basıp menüden bir demo açın.
4. Önce ekranda işi kendiniz deneyin; sonra kararı veren API'ye ve kaynak koduna bakın.

<details>
<summary><h2><a id="demo-bilgileri"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Demo Bilgileri</h2></summary>

<blockquote>

`Chd.Tutorials.Launcher` projesini başlangıç projesi yapıp **F5**'e basın; ardından her demonun altında yazan menü numarasını seçin.


<details>
<summary><h3><a id="demo-1-chd-auto-ui"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 1. Chd Auto UI</h3></summary>

<blockquote>

Ürün, kategori, müşteri, tedarikçi, satış ve stok hareketi ekranları olan bir satış noktası (POS) uygulaması. Formların ve tabloların hepsi C# sınıfları üzerindeki attribute'lardan gelir: API bu tanımı yayınlar, tek bir React paketi de ekrana çizer.

**Nasıl çalıştırılır:** menü **1**. Ekran http://localhost:4000/ , API http://localhost:5218/ , veriler `chd_pos` içinde. Docker Desktop açık olmalıdır. [POS anlatımı](AutoUI/Chd.Pos.Api/README.tr.md).

**Ne kazanırsınız:**

- Yeni bir ekran açmak için birkaç [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI) attribute'u olan bir C# sınıfı yazmanız yeterlidir; zamanınız sayfa tasarımına değil, veriye ve iş sürecine gider.
- Her modül aynı form ve tabloyu kullanır; hepsini tek bir React paketi, [qp-auto-ui-react](https://www.npmjs.com/package/qp-auto-ui-react), çizer.
- Aynı uygulamada [Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) (DTO ve entity atamaları proje derlenirken üretilir), [Chd.Logging](https://www.nuget.org/packages/Chd.Logging), [Chd.Caching](https://www.nuget.org/packages/Chd.Caching) ve [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) birlikte çalışır.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-2-3-workflow"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 2–3. Workflow: satın alma onayı</h3></summary>

<blockquote>

Aynı satın alma talebi uygulaması iki ayrı biçimde yazılmıştır. Talep; IT güvenliği, departman yöneticisi, finans, uyumluluk ve genel müdür adımlarından geçer. Hangi onaylayıcıya gideceği; talebin tutarına, departmanına, kategorisine, aciliyetine ve alımın yurt dışı olup olmadığına bağlıdır.

**Nasıl çalıştırılır:** menüden iki seçeneği de açıp karşılaştırın.

- **Chd.Workflow Entegre Edilmeden Önceki Hali (geleneksel yaklaşım):** menü **2**. Sıradaki onay adımına, API kaynak kodundaki `Route` metodunda yazılı C# koşulları karar verir. Ekran http://localhost:3337/ , API http://localhost:3336/ . Veritabanı bağımsız bir SQLite dosyasıdır; Docker gerekmez.
- **Chd.Workflow Entegre Edildikten Sonraki Hali:** menü **3**. Sıradaki onay adımı, veritabanında saklanan [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) tanımından gelir; yetkili bir kullanıcı bu tanımı Designer'dan değiştirebilir. Ekran http://localhost:3339/ , API http://localhost:3338/ , veriler `chd_purchasing_workflow` içinde. Docker Desktop açık olmalıdır.

**Ne kazanırsınız:**

- Onay rotası Designer'da çizilir. Yönlendirme kuralını Designer'dan değiştirirsiniz; kod güncellemesi ya da yeni sürüm gerekmez.
- Rotada ilerlemekte olan bir talep kendi rota kopyasıyla devam eder; yeni talepler güncel rotayla başlar.
- Servis yalnızca eylemin adını söyler (gönder, onayla, reddet, revize iste). Motor eşleşen geçişi seçer, guard ile handler'ı çalıştırır ve geçmişe bir satır ekler.

Ayrıntılar için [Chd.Workflow rehberine](./Docs/Chd.Workflow.tr.md) ve [öncesi/sonrası kod karşılaştırmasına](./Docs/Chd.Workflow.Purchasing.tr.md) bakın.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-4-object-storage"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 4. Object storage</h3></summary>

<blockquote>

Fotoğraf, video ve dosyalar [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) ile S3 uyumlu MinIO'ya yüklenir. Görseller yükleme stream'i üzerinde işlenir (biçim, boyut sınırı ve ölçüler); okurken de yeniden boyutlandırılabilir.

**Nasıl çalıştırılır:** menü **4**. Ekran http://localhost:3349/ , API http://localhost:3348/ , resimler ve videolar MinIO'da, 3340 portunda tutulur; MinIO konsolu http://localhost:3341/ (`minioadmin` / `minioadmin`, bucket `gallery`). Docker Desktop açık olmalıdır. [Object storage anlatımı](ObjectStorage/Chd.Gallery.Api/README.tr.md).

**Ne kazanırsınız:**

- Görseller son haliyle saklanır; depolama alanı şişmez, sayfalar hızlı açılır ve görsel işleme kodu yazmazsınız.
- Depoda tek bir orijinal durur; okurken istediğiniz boyutu ve en-boy oranını seçersiniz.
- Saydamlığı olmayan PNG ekran görüntüsü JPEG olarak saklanır; PNG yalnızca gerçekten saydamlık varsa korunur. Ne kadar kazandığınızı, kartta görünen saklanan boyuttan hemen görürsünüz.
- Değiştirdiğiniz dosyanın önceki sürümü saklanır, sildiğiniz dosya geri alınabilir kalır. Aynı çağrılarla yerel bir dosya sunucusu klasörüne de yazabilirsiniz.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-5-nosql-notes"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 5. NoSQL notes</h3></summary>

<blockquote>

[Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) ile MongoDB üzerinde çalışan bir not ekranı. Controller, `IMongoDatabase`'i dependency injection ile alır ve sürücünün bütün özelliklerini kullanır.

**Nasıl çalıştırılır:** menü **5**. Ekran http://localhost:3351/ , API http://localhost:3350/ , MongoDB 3342 portunda (`mongoadmin` / `mongoadmin`, veritabanı `notes`). Docker Desktop açık olmalıdır. [Not anlatımı](NoSql/Chd.Notes.Api/README.tr.md).

**Ne kazanırsınız:**

- Tek çağrı olan `AddMongoDB()`, `MongoDB` bölümünü okur ve paylaşılan bir istemciyle `IMongoDatabase`'i kaydeder.
- Doğrudan sürücüyle çalıştığınız için filtre, projeksiyon ve sürücünün diğer tüm özellikleri emrinizdedir.
- Sınıfa yeni bir alan eklediğinizde belgeye de yansır; migration yazmanız gerekmez.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-6-messagebrokers"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 6. MessageBrokers</h3></summary>

<blockquote>

İş, [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) ve [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) ile Kafka'ya ve RabbitMQ'ya devredilir. API hemen cevap verir; her not, ilgili consumer onu aldığında ekranda belirir.

**Nasıl çalıştırılır:** menü **6**. Ekran http://localhost:3353/ , API http://localhost:3352/ , Kafka 3343, RabbitMQ 3344 (`rabbitadmin` / `rabbitadmin`, yönetim http://localhost:3345/). Docker Desktop açık olmalıdır. [MessageBrokers anlatımı](MessageBrokers/Chd.Dispatch.Api/README.tr.md).

**Ne kazanırsınız:**

- Kullanıcı hızlı cevap alır, takip eden iş arka planda yürür.
- Kafka ve RabbitMQ aynı şekilde kurulur: bir producer kaydı ve bir tipli consumer kaydı; mesaj göndermek de tek çağrıdır.
- Consumer, mesajı `HandleAsync` içinde hazır nesne olarak alır. Başarısız olan mesaj yeniden denenir ve dead-letter topic'ine ya da kuyruğuna taşınabilir.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-7-websocket-room"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 7. WebSocket room</h3></summary>

<blockquote>

İki istemci bağlı kalır, her mesaj ikisine de ulaşır ve API isterse kendiliğinden duyuru gönderir. [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) kullanılır.

**Nasıl çalıştırılır:** menü **7**. Ekran http://localhost:3355/ , API http://localhost:3354/ , soket `ws://localhost:6502/room`. Docker gerekmez. [Oda anlatımı](Socket/Chd.Room.Api/README.tr.md).

**Ne kazanırsınız:**

- Tek kayıtla (`AddWebSocketServices<T>()`) gerçek zamanlı bir sunucu elde edersiniz; ayarlar `WebSocketConfig` bölümünden okunur.
- `WebSocketConnectionManager` sınıfından türetip `OnOpen`, `OnMessage` ve `OnClose` metotlarını override ederek bağlantı açıldığında, mesaj geldiğinde ve bağlantı kapandığında çalışacak kodu yazarsınız. Gelen bir mesaj varsayılan olarak açık olan tüm bağlantılara iletilir.
- `BroadcastMessage` ile sunucu da konuşabilir: API, istek beklemeden bütün ekranlara haber verir.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-8-book-search"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 8. Book search</h3></summary>

<blockquote>

[Chd.ElasticSearch](https://www.nuget.org/packages/Chd.ElasticSearch) ile sekiz Türkçe ve yedi İngilizce hadis külliyatında tam metin arama yapılır. Kitaplar canlı ilerleme göstergesiyle indirilir ve Lucene ile sayfa sayfa diske indekslenir; aranan kelimenin geçtiği her sayfa, kitap adı ve sayfa numarasıyla bulunur.

**Nasıl çalıştırılır:** menü **8**. Ekran http://localhost:3357/ , API http://localhost:3356/ , Lucene indeksleri `Search/Chd.Books.Api/data` klasöründe tutulur. Docker gerekmez. [Kitap arama anlatımı](Search/Chd.Books.Api/README.tr.md).

**Ne kazanırsınız:**

- Arama kümesi (cluster) kurmadan arama yaparsınız; indeks diskteki bir klasördür.
- Her dil, kendi analyzer'ıyla indekslenir ve aranır.
- Bir sınıfı indekslemek de sorgulamak da tek çağrıdır; sonuçlarda sayfa sayfa gezebilirsiniz.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-9-climate-sensor"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 9. Climate sensor</h3></summary>

<blockquote>

Simüle edilmiş bir oda sensörü sıcaklık ve nem bilgisini yayınlar; ekran her okumayı termometre ve nem damlası üzerinde, bir de yazıyla gösterir. [Chd.MQTT](https://www.nuget.org/packages/Chd.MQTT) kullanılır.

**Nasıl çalıştırılır:** menü **9**. Ekran http://localhost:3359/ , API http://localhost:3358/ , broker localhost:3360 (`sensor` / `sensor`). Docker gerekmez. Sensör 5 saniyede bir gönderir; aralığı ekrandan değiştirebilirsiniz. [İklim sensörü anlatımı](Mqtt/Chd.Climate.Api/README.tr.md).

**Ne kazanırsınız:**

- MQTT broker'ı ve subscriber, uygulamanızla birlikte başlar; sensör doğrudan sizin sürecinize yayın yapabilir.
- Tek kayıt (`AddMQTTServer<ClimateHandler, MQTTServerServiceBase>("sensors/room")`) ikisini de kurar.
- Handler'ınız her mesajı düz metin olarak alır; ne yapacağına siz karar verirsiniz.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-10-identity-server-symmetric"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 10. Chd Identity Server (simetrik)</h3></summary>

<blockquote>

Kullanıcılar, roller ve uygulamalar `service_authorization_db` içinde düzenlenir. Ofis ekranı token'ı kimlik API'sinden ister ve Orders, Payroll, Supplies ve Notices sayfalarını token'daki role göre açar. [Chd.Security](https://www.nuget.org/packages/Chd.Security) ve [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) kullanılır.

**Nasıl çalıştırılır:** menü **10**. Tablolar http://localhost:3365/ , kimlik API'si http://localhost:3364/ , ofis ekranı http://localhost:3363/ . Parola, kullanıcı adıyla aynıdır. Hesaplar `admin`, `selman`, `selim`, `taha` ve `munibe`, uygulama `Office`. Docker Desktop açık olmalıdır. [Chd Identity Server anlatımı](Security/Chd.Identity.Api/README.tr.md).

**Ne kazanırsınız:**

- JWT tek kayıtla devreye girer: ofis API'sinde tek bir `UseJwtTokenAuthorization` satırı yeterlidir.
- Rol token'ın üzerinde taşınır; her sayfa onu okuyup kullanıcının neyi açabileceğine karar verir.
- Şema ve başlangıç satırları migration olarak yazıldığı için veritabanı her seferinde aynı şekilde kurulur.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-11-identity-server-asymmetric"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 11. Chd Identity Server (asimetrik RSA)</h3></summary>

<blockquote>

Aynı ekranlar, farklı bir güven modeliyle çalışır. Kimlik API'si token'ı RSA private key ile imzalar; ofis API'si yalnızca public key ile doğrular. [Chd.Security](https://www.nuget.org/packages/Chd.Security) ve [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) kullanılır.

**Nasıl çalıştırılır:** menü **11**. Tablolar http://localhost:3365/ , kimlik API'si http://localhost:3367/ , ofis ekranı http://localhost:3363/ , ofis API'si http://localhost:3368/ . Ekranlar menü 10 ile aynı adreslerdedir; aynı anda yalnızca birini çalıştırın. Docker Desktop açık olmalıdır. [Asimetrik kimlik anlatımı](Security/Chd.Identity.Asymmetric.Api/README.tr.md) ve [asimetrik ofis anlatımı](Security/Chd.Office.Asymmetric.Api/README.tr.md).

**Ne kazanırsınız:**

- Token'ı doğrulayan servise private key hiç verilmez; bu servis yalnızca public key'i bilir.
- Ofis kodu yine aynı tek satırdır (`builder.Services.UseJwtTokenAuthorization(builder.Configuration);`); değişen tek şey `Jwt` bölümünün `"Mode": "Asymmetric"` olmasıdır.
- Birden çok servis aynı token'ları doğrulayabilir ama token üretemez.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-12-distributed-coordination"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 12. Distributed Coordination</h3></summary>

<blockquote>

Tek bir ekran [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination) içindeki üç Redis yapısını birlikte gösterir: stoktaki son ürün için dağıtık kilit altında yarışan alıcılar, aynı idempotency anahtarıyla gönderilen tekrarlı ödeme istekleri ve sonraki bir adım hata verdiğinde tamamlanan adımları ters sırada geri alan üç adımlı sipariş sagası.

**Nasıl çalıştırılır:** menü **12**. Ekran http://localhost:3371/ , API http://localhost:3370/ , Redis localhost:3334. Docker Desktop açık olmalıdır; Redis çalışmıyorsa launcher başlatır. [Distributed Coordination anlatımı](Coordination/Chd.Checkout.Api/README.tr.md).

**Ne kazanırsınız:**

- Aynı stok anahtarına gelen eşzamanlı istekler Redis üzerinde sıraya girer ve stok eksiye düşmez.
- Aynı anahtarla gelen tekrarlı ödeme istekleri yalnızca bir kez işlenir ve aynı makbuzu döndürür.
- `saga.Step(name, action, compensate)` ile kaydedilen telafiler, sonraki bir adım hata verdiğinde tamamlanan adımları ters sırada geri alır.

</blockquote>

</details>

</blockquote>

</details>

## Örneklerde nasıl ilerlemeli?

Demolar:

1. **Workflow Before** ile **Workflow After**'ı karşılaştırın. Birinde onay rotası kodun içindedir, diğerinde Designer'dan düzenlenir.
2. **Chd Auto UI** içinde önbelleği, logu, migration'ı ve üretilen ekranı birlikte inceleyin.
3. Bir entegrasyon demosu açın: dosya saklama, notlar, mesaj kuyrukları, soket odası, kitap arama, iklim sensörü veya Chd Identity Server.

Benchmark'lar:

1. **B1**'i çalıştırın: aynı 50 ms'lik iş hem ayrı kilitlerle hem de tek ortak kilitle ölçülür.
2. **B2** ve **B3** ile tekrarlı ödemeyi ve üç adımlı siparişi ayrı ayrı izleyin.
3. **B6**, **B7** ve **B8** ile CHD'yi AutoMapper, Castle ve MediatR ile karşılaştırın.

## Projeleri çalıştırma

Demolar ve launcher .NET 10 hedefler; önce .NET 10 SDK'yı kurun.

Visual Studio'da `Chd.Tutorials.Launcher` projesini başlangıç projesi seçip F5'e basın.

| Başlangıç projesi | Ne yapar? |
|---|---|
| `Chd.Tutorials.Launcher` | **Launching Demos** (1–12) veya **Benchmarks** (B1–B8). Grafana: http://localhost:3347 (`admin` / `admin`). |

PostgreSQL kullanan demolar için Docker Desktop açık olmalıdır. Launcher, PostgreSQL'i 3333 portunda başlatır ve eksik veritabanlarını oluşturur. POS demosu ayrıca Redis'i 3334 portunda kullanır; Graylog olayları 3335 portuna gönderilir.

Coordination ve yük testleri de 3334 portundaki aynı Redis'i kullanır.

<details>
<summary><h2><a id="kutuphaneler-hangi-iste-ne-saglar"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Kütüphaneler: hangi işte ne sağlar?</h2></summary>

<blockquote>

| Kütüphane | Ne kazandırır? | Depodaki örnek |
|---|---|---|
| [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination) | Dağıtık kilit ve idempotency ile eşzamanlı/tekrarlı işleri yönetir; Saga adımlarını izler | [Sipariş, stok ve ödeme](Coordination/README.md) |
| [Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) | DTO ile entity arasındaki atama kodunu derleme sırasında üretir; atamalar düz C# olarak yazılır, desteklenen mapping hataları build sırasında görünür ve bu dönüşüm için IMapper ya da profil kurmanız gerekmez | [POS API ve 1.000 öğelik eşleme yük testi](AutoUI/Chd.Pos.Api/README.tr.md) |
| [Chd.Mediator.Roslyn](https://www.nuget.org/packages/Chd.Mediator.Roslyn) | Derleme zamanında sıfır-reflection `Send`, `Publish` ve pipeline behavior yönlendirmesi üretir; Native AOT uyumlu, MIT lisanslı MediatR alternatifi | [Mediator demosu ve B8 benchmark](Mediator/ChdRoslynMediator.Demo/README.md) |
| [Chd.Logging](https://www.nuget.org/packages/Chd.Logging) | `[Logged]` ile ortak metot loglarını yazar; logları dosyaya ve Graylog'a yönlendirir | [POS ürün işlemleri](AutoUI/Chd.Pos.Api/README.tr.md) |
| [Chd.Caching](https://www.nuget.org/packages/Chd.Caching) | Redis önbelleğini ve geçersiz kılmayı attribute'larla tanımlar; elle get/set kodu yazma ihtiyacını azaltır | [30 saniyelik ürün listesi önbelleği](AutoUI/Chd.Pos.Api/README.tr.md) |
| [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) | Şema ve veri değişikliklerini sürümlü, tekrarlanabilir C# adımlarıyla yönetir | [POS PostgreSQL kurulumu](AutoUI/Chd.Pos.Api/README.tr.md) |
| [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) | Koda gömülü adım seçimini düzenlenebilir workflow tanımına taşır | [Satın alma onayı](Docs/Chd.Workflow.Purchasing.tr.md) |
| [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI) | C# modelindeki alan tanımlarından form ve tablo üretir; ekran tanımını hem API'de hem React'ta ayrı ayrı tutmanız gerekmez | [POS yönetim ekranları](AutoUI/Chd.Pos.Api/README.tr.md) |
| [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) | S3 uyumlu depolama ve yükleme stream'i üzerinde görsel işleme; kurulum tek satırdır, ek paket gerekmez | [Object storage](ObjectStorage/Chd.Gallery.Api/README.tr.md) |
| [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) | Yapılandırmadan okunan ve doğru yaşam döngüsüyle paylaşılan MongoDB bağlantısı; `IMongoDatabase` ihtiyaç duyduğunuz yere enjekte edilir | [NoSQL notes](NoSql/Chd.Notes.Api/README.tr.md) |
| [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) | Tek çağrıyla JSON mesaj gönderme; arka planda çalışan tipli consumer'lar, yeniden deneme ve dead-letter topic | [MessageBrokers](MessageBrokers/Chd.Dispatch.Api/README.tr.md) |
| [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) | Chd.Kafka ile aynı kurulumla RabbitMQ için tipli producer ve consumer; yeniden deneme ve dead-letter kuyruğu | [MessageBrokers](MessageBrokers/Chd.Dispatch.Api/README.tr.md) |
| [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) | Yapılandırmadan açılan WebSocket sunucusu; bağlantı olayları için metotlar, tüm bağlantılara yayın ve sunucudan bildirim | [WebSocket room](Socket/Chd.Room.Api/README.tr.md) |
| [Chd.ElasticSearch](https://www.nuget.org/packages/Chd.ElasticSearch) | Uygulamaya gömülü tam metin arama: sınıfları tek çağrıyla indeksler ve arar, ayrı bir arama sunucusu gerekmez | [Book search](Search/Chd.Books.Api/README.tr.md) |
| [Chd.MQTT](https://www.nuget.org/packages/Chd.MQTT) | Uygulamayla birlikte başlayan MQTT broker'ı ve subscriber'ı; sensör, okumalarını doğrudan sizin sürecinize gönderir | [İklim sensörü](Mqtt/Chd.Climate.Api/README.tr.md) |
| [Chd.Security](https://www.nuget.org/packages/Chd.Security) | Tek kayıtla JWT. Rol token'ın üzerinde taşınır, sayfa onu okur. | [Chd Identity Server](Security/Chd.Identity.Api/README.tr.md) |

<details>
<summary><h3><a id="chdcoordination"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Coordination</h3></summary>

<blockquote>

Paketi ekleyin, servislere bir kez kaydedin; sonra kullanacağınız yerde `ICoordinator`'ı enjekte edin.

```csharp
services.AddCoordination(opt =>
{
	opt.RedisConnectionString = "localhost:3334";
});
```

**Kilit.** Aynı anahtar için aynı anda yalnızca bir iş kritik bölüme girer; diğer çağrılar, kilit bırakılana ya da TTL dolana kadar bekler. Farklı anahtarlar birbirini engellemez. İki sunucu aynı stok kaydını güncelliyorsa, bu kayıp güncelleme ve çakışma riskini azaltır.

```csharp
await coordinator.Lock.RunAsync(
	key: "inventory:product-123",
	ttl: TimeSpan.FromSeconds(10),
	async ct => await UpdateStock(ct));
```

**Idempotency.** Aynı anahtarla gelen bir ödeme isteği gibi tekrarlanabilen istekler, belirlenen TTL süresince bir kez daha çalıştırılmaz. İstemci zaman aşımından sonra isteği yeniden gönderse bile aynı işin ikinci kez yapılmasını engeller.

```csharp
await coordinator.Idempotency.RunAsync(
	key: "payment:456",
	ttl: TimeSpan.FromMinutes(10),
	async () => await ProcessPayment());
```

**Saga.** Bir siparişte stok ayırma, ödeme alma ve gönderim gibi adımlar tek bir veritabanı işlemine sığmaz. Saga bu adımları ayrı ayrı izler; süreç yarıda kalırsa hangi adımda durduğunu bulur, devam etme ya da telafi etme mantığını kurmanız kolaylaşır.

```csharp
await coordinator.Saga.RunAsync("order:789", async saga =>
{
	await saga.Step("reserve", async () => await Reserve());
	await saga.Step("charge", async () => await Charge());
	await saga.Step("ship", async () => await Ship());
});
```

Konsol menüsünden kilit, idempotency ya da saga örneğini veya üçünü birleştiren senaryoyu seçin.

```bash
cd Coordination/Chd.Coordination.Tutorials
dotnet run
```

Üç yapıyı tarayıcı üzerinden denemek için `Chd.Tutorials.Launcher` içinde **12. Distributed Coordination** seçeneğini açın (http://localhost:3371).

Bu çağrıların testleri `Chd.UnitTest` projesindedir. Kurulum ve örnekler için [Chd.Coordination rehberine](./Docs/Chd.Coordination.md) bakın.

**Çalışan örnekler:**

- [Distributed Coordination web demosu: kilit, idempotency ve telafili saga](./Coordination/Chd.Checkout.Api/README.tr.md)
- [Coordination konsol örnekleri: kilit, idempotency, saga ve birleşik senaryolar](./Coordination/README.md#chdcoordination-in-this-demo) (yalnızca İngilizce)
- [B1–B5 benchmark'ları](#benchmark-olcumleri) aynı çağrıları yük altında çalıştırır
- [Chd.UnitTest](./Benchmarks/Chd.UnitTest/README.md) bunları test eder

</blockquote>

</details>

<details>
<summary><h3><a id="chdmappingroslyn"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Mapping.Roslyn</h3></summary>

<blockquote>

[Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) DTO ile entity arasındaki özellik atamalarını derleme sırasında üretir. DTO'yu `[MapTo]` ile işaretleyin ve kaynak sınıfı `partial` tanımlayın; derleyici iki yönde de implicit conversion operatörü üretir. Ortaya çıkan şey, çalışma anında profil arayan ya da reflection kullanan bir mapper değil; projenizle birlikte derlenen sıradan C# atama kodudur.

```bash
dotnet add package Chd.Mapping.Roslyn
```

Elle yazarsanız her dönüşüm, özellikleri tek tek atadığınız bir kod bloğu olur:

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

Aynı adlı özellikler otomatik olarak aktarılır. `[MapProperty]` ifadesi kaynakta olmayan bir üyeye başvurursa source generator hatayı derleme sırasında bildirir.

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

`Chd.Pos.Api` içindeki ürün akışı bu şekilde çalışır: `Product product = dto` veritabanına yazılacak entity'yi, `ProductDto dto = product` ise ekrana dönecek modeli oluşturur. Yalnızca DTO'da bulunan `CategoryName` gibi alanları dönüşümden sonra ayrıca doldurursunuz.

Bu dönüşüm operatörleri derleme sırasında üretilir ve uygulamanızda sıradan C# olarak doğrudan çağrılır. DTO'dan entity'ye dönüşüm `Product product = dto` kadar kısadır; alanları elle kopyalamazsınız, iki yön için ayrı kod da tutmazsınız. Bu dönüşümde çalışma anında mapper profili ya da reflection devreye girmez. Source generator'ın yakalayabildiği mapping hataları uygulama çalışırken değil, build sırasında ortaya çıkar; üretilen atamaları açıp inceleyebilir, hata ayıklayabilirsiniz. 1.000 öğelik toplu karşılaştırmayı `Chd.LoadTests` menüsündeki 6. seçenekle Grafana'da deneyebilirsiniz (http://localhost:3347, `admin` / `admin`). Kısa BenchmarkDotNet testi ile yük testi farklı şeyleri ölçer; ayrıntılarını [karşılaştırma yazısında](./Docs/Chd.Mapping.Comparison.tr.md) anlattım.

Hesaplanan bir alan için `[MapProperty("Price * (Tax + 100) / 100 - Discount")]` ifadesini kullanabilirsiniz. `Price = 100`, `Tax = 18` ve `Discount = 2` olduğunda sonuç `116` çıkar.

Kurulum, listeler ve derleyici hataları için [Chd.Mapping rehberine](./Docs/Chd.Mapping.tr.md); AutoMapper ile ölçüm ve karşılaştırma için [karşılaştırma yazısına](./Docs/Chd.Mapping.Comparison.tr.md) bakın.

Ölçüm örneğini Release modunda çalıştırın:

```bash
cd Benchmarks/Chd.Mapping.Bechmark
dotnet run -c Release
```

**Çalışan örnekler:**

- [POS: Bu demoda Chd.Mapping.Roslyn](./AutoUI/Chd.Pos.Api/README.tr.md#bu-demoda-chdmappingroslyn)
- [B6 benchmark'ı](#benchmark-olcumleri) ve [mapping benchmark raporu](./Benchmarks/Chd.Mapping.Bechmark/README.md) bunu AutoMapper ile karşılaştırır (rapor İngilizcedir)

</blockquote>

</details>

<details>
<summary><h3><a id="chdmediatorroslyn"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Mediator.Roslyn</h3></summary>

<blockquote>

`Chd.Mediator.Roslyn`, handler yönlendirmesini ve DI kaydını derleme zamanında üreten, sıfır reflection ve Native AOT uyumlu, MIT lisanslı bir MediatR alternatifidir.

```csharp
services.AddChdMediator();

var product = await mediator.Send(new GetProductQuery(1));
await mediator.Publish(new OrderCreatedNotification(1001, 2, 3));
```

Arayüz isimleri (`IRequest<T>`, `IRequestHandler<,>`, `INotification`, `IPipelineBehavior<,>`, `IMediator`) MediatR ile aynıdır; çoğu dosyada sadece `using` satırını değiştirmek yeterlidir. Aynı request için iki handler yazıldığında çalışma anını beklemeden `CHDM001` derleme hatası verir.

- [ChdRoslynMediator.Demo](./Mediator/ChdRoslynMediator.Demo/README.md) tüm kullanım senaryolarını ve MediatR karşılaştırmasını çalıştırır
- [B8 benchmark'ı](#benchmark-olcumleri) `Send` ve `Publish` hızını Grafana'da MediatR ile karşılaştırır

</blockquote>

</details>

<details>
<summary><h3><a id="chdlogging"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Logging</h3></summary>

<blockquote>

Her metoda log kodunu elle eklemek iş kodunu altyapı çağrılarıyla doldurur, üstelik bir yerde unutulmasına da yol açar. [Chd.Logging](https://www.nuget.org/packages/Chd.Logging) ile izlemek istediğiniz metotları `[Logged]` ile işaretlersiniz; ortak log düzeni kendiliğinden uygulanır. Yapılandırmadaki Graylog hedefi sayesinde tüm kayıtları tek yerde toplayabilirsiniz.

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

`[Logged]`, derleme sırasında Fody ile metoda işlenir; çağrı çalışma anında bir proxy üzerinden yönlendirilmez. Bu aspect'in yazdığı log için metoda `ILogger` enjekte etmeniz, servisleri proxy ile sarmanız ya da DI'a her servis için ayrı bir interceptor kaydetmeniz gerekmez. Logger'ı `app.UseLogger()` ile bir kez başlatır, uygulama adını, dosyayı ve Graylog adresini `LogConfig` içinde belirlersiniz. POS demosunda loglar `logs/chd-pos.txt` dosyasına ve `localhost:3335` adresindeki Graylog'a gider.

Böylece ortak metot logları iş koduna dağılmaz: hangi metotların izleneceği attribute'larda, logların nereye yazılacağı ise uygulama yapılandırmasında görünür. POS API'deki `ILogger` çağrıları uygulamaya özel ek loglardır; `[Logged]` bunları yazmanızı gerektirmez. Ürün metotlarında iki yaklaşımı yan yana inceleyebilirsiniz.

**Çalışan örnekler:**

- [POS: Bu demoda Chd.Logging](./AutoUI/Chd.Pos.Api/README.tr.md#bu-demoda-chdlogging)
- [B7 benchmark'ı](#benchmark-olcumleri) `[Logged]` özniteliğini Castle ile karşılaştırır

</blockquote>

</details>

<details>
<summary><h3><a id="chdcaching"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Caching</h3></summary>

<blockquote>

Redis önbelleğini elle yönetmek; anahtar üretme, okuma/yazma ve veri değişince temizleme kodunu her yerde doğru tutmak demektir. [Chd.Caching](https://www.nuget.org/packages/Chd.Caching) ile okuma metoduna TTL'li `[Cache]`, veriyi değiştiren metoda `[UnCache]` yazarsınız; iş kısa ve okunaklı kalır.

```bash
dotnet add package Chd.Caching
```

POS API'de `GetAll` metodunun üzerinde `[Cache(30, "products")]` vardır; ürün ekleme, güncelleme ve silme metotlarının üzerinde ise `[UnCache("products")]` bulunur.

`app.UseRedis()` uygulamada bir kez çağrılır. POS örneği `localhost:3334` adresindeki Redis'i kullanır. `GetAll` sonucu 30 saniye saklanır; bu süre içinde önbellekte kayıt varsa ürün sorgusu ve DTO dönüşümü tekrarlanmaz. Ürün ekleme, güncelleme ve silme metotları aynı `products` grubunu temizler, böylece değişiklikten sonra eski liste gösterilmez. Redis'e gidip gelmenin de bir maliyeti vardır: önbellek, sık okunan ve üretimi pahalı sonuçlarda asıl işi tekrar yapmaktan daha ucuza gelir. Bu yüzden doğru TTL ve temizleme kuralı önemlidir.

**Çalışan örnek:** [POS: Bu demoda Chd.Caching](./AutoUI/Chd.Pos.Api/README.tr.md#bu-demoda-chdcaching)

</blockquote>

</details>

<details>
<summary><h3><a id="chdmigrations"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Migrations</h3></summary>

<blockquote>

[Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) ile veritabanı değişikliği, bir defalık SQL dosyası ya da elle hazırlanmış bir kurulum adımı olmaktan çıkar; uygulamayla birlikte sürümlenen bir C# migration'ına dönüşür. `Up` değişikliği uygular, `Down` geri alır. Aynı migration sınıfları PostgreSQL, SQL Server, Oracle ve SQLite üzerinde çalışabilir. Böylece geliştirme ve kurulum ortamlarında hangi şema ve veri adımlarının uygulanacağını izleyebilirsiniz.

Şema değişiklikleri 1'den, veri değişiklikleri 1000000'den başlayan sürüm numaralarıyla yazılır.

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

Örnek, 3333 portundaki PostgreSQL'i kullanır. `SchemaChanges1` tabloları oluşturur; `DataChanges1` ise Türk kahvesi, çay ve defter örnek kayıtlarını ekler.

**Çalışan örnekler:**

- [POS: Bu demoda Chd.Migrations](./AutoUI/Chd.Pos.Api/README.tr.md#bu-demoda-chdmigrations)
- [Chd Identity Server (simetrik): Bu demoda Chd.Migrations](./Security/Chd.Identity.Api/README.tr.md#bu-demoda-chdmigrations)
- [Chd Identity Server (asimetrik RSA): Bu demoda Chd.Migrations](./Security/Chd.Identity.Asymmetric.Api/README.tr.md#bu-demoda-chdmigrations)

</blockquote>

</details>

<details>
<summary><h3><a id="chdworkflow"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Workflow</h3></summary>

<blockquote>

Bir satın alma talebinin sonraki adımı tutara, kategoriye, departmana ya da bir istisnaya bağlıysa karar ağacı kısa sürede servis koduna gömülür. Aynı kurallar çoğu zaman geçmiş açıklamalarında ve ekran durumlarında da yeniden yazılır. Bir eşik değiştiğinde bütün kopyaları bulup güncellemeniz, akışı yeniden test etmeniz ve yeni sürüm yayımlamanız gerekir.

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow), **adım seçme ve koşullu yönlendirme kurallarını** kayıtlı bir workflow tanımına taşır. Uygulama talep verisini alır, doğrulamaları ve asıl işi yürütür; sıradaki adımı ise motor, tanıma bakarak seçer. Yetkili kullanıcı adımları ve koşulları Designer'dan düzenleyebilir. Yalnızca yönlendirme kuralı değişiyorsa kodu güncellemeniz ya da yeni sürüm çıkarmanız gerekmez. Yeni bir alan, doğrulama, entegrasyon ya da iş davranışı eklemek istediğinizde ise yine kodu değiştirirsiniz.

İki demo aynı satın alma akışını karşılaştırır: **Workflow Before**'da `Route` sonraki adımı C# koşullarıyla seçer, **Workflow After**'da motor kararı veritabanındaki tanımdan alır. After uygulamasında **General Manager** rolüyle Designer'ı açıp bir geçiş koşulunu değiştirin. Yeni talepler güncel tanımla başlar; açık talepler, başladıkları tanım kopyasıyla devam eder. Ayrıntılar: [Chd.Workflow rehberi](./Docs/Chd.Workflow.tr.md) ve [satın alma Before/After incelemesi](./Docs/Chd.Workflow.Purchasing.tr.md).

`Chd.Tutorials.Launcher`'ı başlangıç projesi yapıp F5'e basın. Menü 2 `Chd.Purchasing`, menü 3 `Chd.Purchasing.Workflow` demosunu açar. Kurulumu ve workflow kavramlarını [Türkçe Chd.Workflow rehberinde](./Docs/Chd.Workflow.tr.md) bulabilirsiniz.

**Çalışan örnek:** [After demosu Chd.Workflow'u nasıl kullanır](./Docs/Chd.Workflow.Purchasing.tr.md#after-demosu-chdworkflowu-nasıl-kullanır) (menü 3)

</blockquote>

</details>

<details>
<summary><h3><a id="chdautoui"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.AutoUI</h3></summary>

<blockquote>

Her CRUD modülünde benzer bir form ve tabloyu baştan yazmak, asıl iş kuralına ayıracağınız zamanı yer. Chd.AutoUI'da alanı, zorunluluğu ve sütun sırasını C# modelinin attribute'larında tanımlarsınız; API bu bilgileri yayınlar, React bileşenleri de formu ve tabloyu çizer.

Ekran tanımı modelin yanında durur ve ortak CRUD davranışı yeniden kullanılır. Her arayüzü özelleştirme ihtiyacı ortadan kalkmaz; ama standart yönetim ekranlarında aynı alan ve sütun tanımlarını API ve React tarafında ayrı ayrı tutmanız gerekmez.

```csharp
[AutoCRUD(Title = "Products", Route = "/products")]
[CreatePermission("Admin", "Manager")]
[UpdatePermission("Admin", "Editor")]
[DeletePermission("Admin")]
public class ProductDto
{
	[GridColumn(Order = 1)]
	[FormField(Label = "Product Name", Type = FieldType.Text, Required = true)]
	public string Name { get; set; }
}
```

Giriş sınıfı `AuthenticationTokenProvider`'dır. `IUserTokenProvider` uygular. Parola `test` kabul edilir. `Admin` User ve Admin, `Manager` User ve Manager, `User` ise User rolünü alır.

```csharp
using Chd.AutoUI.Extensions;
using Chd.Security.DTOs;
using Chd.Security.Models;

class AuthenticationTokenProvider : IUserTokenProvider
{
	public Task<UserDTO?> GetUserTokenInfoAsync(UserModel userDTO)
	{
		var userResultDto = new UserDTO { Roles = new(), UserName = userDTO.UserName, ExpirationSecond = 50000000 };
		if (userDTO.Password != "test")
			return Task.FromResult<UserDTO?>(null);

		switch (userDTO.UserName)
		{
			case "Admin":
				userResultDto.Roles.AddRange(new List<string> { "User", "Admin" });
				break;
			case "Manager":
				userResultDto.Roles.AddRange(new List<string> { "User", "Manager" });
				break;
			case "User":
				userResultDto.Roles.AddRange(new List<string> { "User" });
				break;
		}

		return Task.FromResult<UserDTO?>(userResultDto);
	}
}
```

Bu sınıfı, DTO'ların bulunduğu assembly ile kaydedin.

```csharp
var app = builder.UseAutoUI<AuthenticationTokenProvider>(typeof(ProductDto).Assembly);
```

React paketi [qp-auto-ui-react](https://www.npmjs.com/package/qp-auto-ui-react), .NET paketi ise [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI)'dır.

`Chd.Tutorials.Launcher`'ı başlangıç projesi yapıp F5'e basın ve **Chd Auto UI**'ı seçin. Arayüz `http://localhost:4000/`, API `http://localhost:5218/` adresinde açılır. POS uygulamasının ayrıntıları için [Türkçe kullanım rehberine](./AutoUI/Chd.Pos.Api/README.tr.md) bakın.

**Çalışan örnek:** [POS: Bu demoda Chd.AutoUI](./AutoUI/Chd.Pos.Api/README.tr.md#bu-demoda-chdautoui)

</blockquote>

</details>

<details>
<summary><h3><a id="chdminio"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Min.IO</h3></summary>

<blockquote>

[Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO), tek satırlık kurulumla her .NET uygulamasına eksiksiz bir medya altyapısı kazandırır. Amazon S3 protokolünü kullanır ve ihtiyaç duyduğu her şeyi pakette getirir: depolama için MinIO SDK'sı, görsel işleme için Magick.NET. Görsel, yükleme stream'i üzerinde bellekte işlenir ve son haliyle doğrudan bucket'a yazılır. Depolama alanınız şişmez, sayfalarınız hızlı açılır, ekibiniz tek satır görsel işleme kodu yazmaz.

`app.UseMinIO()`, `Minio` bölümünü okur; istemcinin yaşam döngüsü, bucket ve içerik türleri sizin yerinize hazırlanır. Sonrasında `FileUtils` ve `ImageUtils` ile ihtiyaç duyduğunuz her yerde tek çağrıyla çalışırsınız.

**Neden Chd.Min.IO**

- **Depolama ve bant genişliğinde on kata varan tasarruf, kendiliğinden.** Telefon ekran görüntüleri ve dışa aktarılan grafikler çoğunlukla hiç saydamlık içermeyen PNG dosyaları olarak gelir; bu dosyalar JPEG karşılıklarından on kata kadar ağır olabilir. Otomatik modda kütüphane her görseli inceler, PNG'yi yalnızca gerçekten saydamlık varsa korur, gerisini JPEG olarak saklar. Hiçbir ayar yapmasanız da her yükleme doğru ağırlıkta depoya girer.
- **Boyut sınırına kesin uyum.** KB cinsinden bir sınır verirsiniz; görsel bu sınıra sığana kadar adım adım küçültülür. 6 MB'lık bir kamera fotoğrafı, bucket'a ulaşmadan birkaç yüz KB'a iner. JPEG, GIF ve BMP dosyaları varsayılan olarak 2 MB'ın altında tutulur.
- **Kesin ölçüler, aynı çağrıda.** Genişliği, yüksekliği, yüzdeyi, çözünürlük yoğunluğunu ve bit derinliğini belirtirsiniz; görsel ya en-boy oranı korunarak ya da sabit bir çerçeveye oturtularak işlenir. Ürün kartları, profil fotoğrafları ve bannerlar ilk yüklemeden itibaren tek tip olur.
- **Tek orijinal, istediğiniz her boyut.** `ImageUtils.Get` saklanan görseli %50, 320×180, `16/9` ya da tam kare olarak sunar. Küçük resim üreten işlere, boyutlandırma servislerine ve aynı görselin kopyalarına projede ihtiyaç kalmaz.
- **Stream üzerinde işleme: daha az bellek, daha az gecikme.** Görsel, gelen akış üzerinde dönüştürülüp doğrudan yüklenir; sunucu geçici dosya tutmaz ve veriyi ikinci kez okumaz.
- **Geri alınabilen değişiklikler.** `Update` önceki sürümü `updated/` altında saklar, `Delete` nesneyi `deleted/` altına taşır, `Remove` ise kalıcı olarak siler. Yanlış yaptığınız bir değişikliği tek adımda geri alabilirsiniz.
- **Temiz ve güvenli dosya adları.** Türkçe ve özel karakterler dönüştürülür, uzun adlar 80 karaktere kısaltılır, uzantı her zaman korunur. Böylece her nesnenin anahtarı URL'de sorunsuz kullanılır.
- **Her S3 hedefiyle ve dosya sunucusuyla çalışır.** Kendi sunucunuzdaki MinIO'ya, S3 uyumlu herhangi bir servise ya da aynı çağrılarla yerel klasöre ve ağ paylaşımına yazabilirsiniz. SSL ve sertifika doğrulaması yapılandırmadan yönetilir.

Menü 4, http://localhost:3349/ adresindeki nesne deposunu açar. Telefondan bir fotoğrafı KB sınırıyla yükleyin, saklanan boyutu orijinaliyle karşılaştırın, ardından %50 ve 16:9 olarak açın. Her düğme ve arkasındaki çağrı [anlatımda](./ObjectStorage/Chd.Gallery.Api/README.tr.md) listelenir.

**Çalışan örnek:** [Nesne deposu: ekranda çalışan çağrılar](./ObjectStorage/Chd.Gallery.Api/README.tr.md#ekranda-çalışan-çağrılar)

</blockquote>

</details>

<details>
<summary><h3><a id="chdmongoclient"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Mongo.Client</h3></summary>

<blockquote>

[Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client), uygulamanızı tek satırda MongoDB'ye bağlar ve yük altında da hızlı tutar. `AddMongoDB()`, `MongoDB` bölümünü okur, bağlantı metnini oluşturur ve paylaşılan tek bir `MongoClient` ile `IMongoDatabase` örneğini kaydeder. MongoDB sürücüsü ve sıkıştırma kütüphaneleri pakete dahildir.

**Neden Chd.Mongo.Client**

- **İlk günden canlıya hazır bağlantı.** Tek istemci, tek bağlantı havuzu demektir; MongoDB sürücüsünün önerdiği yapı da budur. Yoğun trafikte hazır bağlantılar yeniden kullanılır; her istekte yeni istemci açan kodun yol açtığı bağlantı yığılmasından veritabanı korunur.
- **Kimlik bilgileri yapılandırmada durur.** Sunucu, port, kullanıcı, parola ve veritabanı `appsettings` içinden okunur. Aynı build her ortamda çalışır ve kodda tek bir bağlantı metni bulunmaz.
- **Dependency injection ile uyumlu.** `IMongoDatabase`, `Program.cs`'teki kayıttan itibaren container'dadır. Controller ve servisler onu constructor'da ister; testlerde de aynı kolaylıkla mock ile değiştirilir.
- **Sürücünün bütün gücü elinizde.** `database.GetCollection<Note>(nameof(Note))` size `IMongoCollection<T>` verir; filtre, projeksiyon, indeks, transaction ve aggregation resmi dokümantasyonda gösterildiği gibi çalışır. Ekibiniz bildiği her şeyi olduğu gibi kullanır.
- **Yeni alan aynı gün canlıda.** Sınıfa bir özellik eklersiniz; belge, bir sonraki yazmada onu taşımaya başlar. Ürün değişiklikleri migration ve kesinti olmadan yayına çıkar.
- **Container dışından da erişim.** Konsol araçları ve eski yardımcı sınıflar gibi static kodlar da aynı paylaşılan bağlantıya `ConnectionManager` üzerinden ulaşır.

Menü 5, http://localhost:3351/ adresindeki not ekranını açar. Bir not kaydedin, düzenleyin ve silin; her çağrı, controller'ın constructor'da aldığı `IMongoDatabase` üzerinde çalışır. Kurulum [not anlatımında](./NoSql/Chd.Notes.Api/README.tr.md) yer alır.

**Çalışan örnek:** [NoSQL notları: ekranın çalıştırdığı çağrılar](./NoSql/Chd.Notes.Api/README.tr.md#ekranın-çalıştırdığı-çağrılar)

</blockquote>

</details>

<details>
<summary><h3><a id="chdkafka"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Kafka</h3></summary>

<blockquote>

[Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) ile servisleriniz milisaniyeler içinde cevap verir. E-posta, stok güncellemesi, indeksleme ve diğer takip işleri, iki kayıtla bir Kafka topic'ine devredilir; kullanıcı, olay yayınlanır yayınlanmaz cevabını alır. Confluent.Kafka pakete dahildir; producer ve consumer ayarları `Kafka` bölümünden okunur.

**Neden Chd.Kafka**

- **Cevap süresi, tek bir yayın kadar.** `IKafkaProducer.PublishAsync(topic, value)` herhangi bir nesneyi JSON'a çevirip Kafka'ya teslim eder. Zincirdeki en yavaş adım, ödeme sayfanızın hızını belirlemez.
- **Consumer tek bir metottur.** `AddKafkaConsumer<TConsumer, TMessage>(topic)`, consumer'ı uygulamayla birlikte açılıp kapanan bir arka plan servisi olarak çalıştırır. `KafkaConsumerBase<TMessage>` sınıfından türetir, `HandleAsync` metodunu yazarsınız ve mesajı hazır nesne olarak alırsınız.
- **Yeniden deneme ve dead-letter topic.** `HandleAsync` hata fırlatırsa mesaj yeniden denenir (varsayılan `MaxRetries` 3'tür). Yine başarısız olursa `DeadLetterTopic` ile belirtilen topic'e gönderilir; böylece bozuk tek bir mesaj arkasındakileri bekletmez. Her mesaj kendi DI scope'unda işlenir, bu yüzden `DbContext` ya da `ILogger` constructor'a enjekte edilebilir.
- **Consumer geç gelse de hiçbir olay kaybolmaz.** Kafka mesajları saklar; yeni bir consumer en eski mesajdan başlar. Worker'ı API'den sonra deploy edebilir, sürüm sırasında yeniden başlatabilirsiniz; yayınlanan her mesajı eksiksiz işler.
- **Serileştirme kodu yazmazsınız.** Nesne JSON olarak gider, JSON olarak gelir. Producer ve consumer, bakımını yapmanız gereken özel bir serializer olmadan aynı sözleşmeyi paylaşır.

Menü 6, http://localhost:3353/ adresindeki MessageBrokers ekranını açar. Kafka sütunundan bir not gönderin; not, arka plandaki consumer onu aldığı anda listede belirir. Producer ve consumer kurulumu [MessageBrokers anlatımında](./MessageBrokers/Chd.Dispatch.Api/README.tr.md) yer alır.

**Çalışan örnek:** [MessageBrokers: Bu demoda Chd.Kafka](./MessageBrokers/Chd.Dispatch.Api/README.tr.md#bu-demoda-chdkafka)

</blockquote>

</details>

<details>
<summary><h3><a id="chdmq"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.MQ</h3></summary>

<blockquote>

[Chd.MQ](https://www.nuget.org/packages/Chd.MQ) ile RabbitMQ'yu tipli, güvenli ve kısa bir API üzerinden kullanırsınız. Fiş, depo pusulası ya da ertelenmiş dosya işleme tek satırla kuyruğa bırakılır; uygulama cevap verirken iş bir worker'da yürür. RabbitMQ.Client pakete dahildir, bağlantı `MQ` bölümünden kurulur.

**Neden Chd.MQ**

- **Hata yüzünden hiçbir iş kaybolmaz.** Mesaj, ancak `HandleAsync` başarıyla bittiğinde onaylanır. İşlem hata verirse mesaj yeniden denenir (varsayılan `MaxRetries` 3'tür) ve ardından `DeadLetterQueue` ile belirtilen kuyruğa taşınabilir. Fiş yazılırken çöken bir worker, fişi bir sonraki denemeye bırakır.
- **Baştan sona kendi tipleriniz.** `IMQProducer.PublishAsync` nesneyi yayınlar, `MQConsumerBase<TMessage>` onu `TMessage` olarak teslim alır. Channel, byte dizisi ve JSON dönüşümüyle kütüphane ilgilenir.
- **Tek satırla gönderim.** `MQUtils.PublishAsync(queue, value)`, ayrıca bir kayıt yapmadan istediğiniz kuyruğa mesaj gönderir; konsol uygulamaları ve yeni bir servisteki ilk iş için idealdir.
- **Kafka ile aynı kurulum.** `AddMQProducer()` ve `AddMQConsumer<TConsumer, TMessage>(queue)`, Kafka kayıtlarının birebir karşılığıdır; broker değiştirmek kodunuzun düzenini değiştirmez.
- **Kuyruk ve exchange sizin elinizde.** Kuyruğu her çağrıda adlandırabilir ya da bir exchange üzerinden yayınlayabilirsiniz; başarısız gönderimde yeniden denemeyi de açabilirsiniz.
- **Yüksek hacme hazır.** Consumer'lar arka plan servisi olarak asenkron çalışır; worker'lar mesajları baştan sona asenkron kodla işler.

Menü 6, http://localhost:3353/ adresindeki MessageBrokers ekranını açar. Aynı notu Kafka ve RabbitMQ üzerinden gönderin. Her sütun, ilgili broker'ın consumer'ı notu aldığında dolar; ekran gerçek teslimi gösterir. Üç gönderim yolu [MessageBrokers anlatımında](./MessageBrokers/Chd.Dispatch.Api/README.tr.md) yer alır.

**Çalışan örnek:** [MessageBrokers: Bu demoda Chd.MQ](./MessageBrokers/Chd.Dispatch.Api/README.tr.md#bu-demoda-chdmq)

</blockquote>

</details>

<details>
<summary><h3><a id="chdwebsocket"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Web.Socket</h3></summary>

<blockquote>

[Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) tek bir kayıtla bütün ekranlarınızı canlı hale getirir. Sipariş panosu, destek masası ve fiyat ekranı bir değişiklik olduğu anda onu gösterir; sunucu da yeni bir bilgi olduğunda bağlı her istemciye kendisi ulaşır. websocket-sharp pakete dahildir; socket sunucusu API'nin yanında kendi portunda çalışır.

**Neden Chd.Web.Socket**

- **Anlık güncelleme, çok daha az trafik.** Her istemci için açık duran tek bir bağlantı, periyodik yenilemenin yerini alır. Sunucu binlerce "yeni bir şey var mı?" isteğiyle uğraşmaz, kullanıcı değişikliği gerçek zamanlı görür.
- **Tek satırda gerçek zamanlı sunucu.** `AddWebSocketServices<T>()`, `WebSocketConfig` bölümünü (adres, port, endpoint) okur ve uygulamayla birlikte başlar. Handshake, session yönetimi ve frame işleme sizin yerinize yapılır.
- **Herkes aynı şeyi görür.** Her mesaj, gönderen dahil bağlı tüm istemcilere iletilir. Kullanıcının kendi ekranında gördüğü satır, herkese ulaşan satırın ta kendisidir.
- **Backend'in her yerinden bildirim.** `WebSocketClient`'ı enjekte edip `BroadcastMessage`'ı bir controller'dan, arka plan işinden ya da kuyruk consumer'ından çağırabilirsiniz. Fiyat değişikliği ya da yeni sipariş, bütün ekranlara aynı anda düşer.
- **Kimin çevrimiçi olduğunu bilirsiniz.** Her istemci bir `token` ile bağlanır. `OnOpen`, `OnMessage` ve `OnClose` metotlarını override ederek bağlantının tüm yaşam döngüsüne müdahale edebilir; çevrimiçi kullanıcı listesi, denetim kaydı ya da oda yapısı kurabilirsiniz.
- **Her istemcinin anlayacağı sözleşme.** Mesajlar sade bir `{ ClientId, Data }` JSON'udur; tarayıcı, mobil ve masaüstü istemcilerle olduğu gibi çalışır.

Menü 7, http://localhost:3355/ adresindeki odayı açar; soket `ws://localhost:6502/room`. Ada ve Can'ı bağlayın, bir masadan gönderin ve satırın iki masaya da ulaştığını görün. Ardından API'den duyuru yapın. Docker gerekmez. Ekran [oda anlatımında](./Socket/Chd.Room.Api/README.tr.md) açıklanır.

**Çalışan örnek:** [WebSocket odası: Bu demoda Chd.Web.Socket](./Socket/Chd.Room.Api/README.tr.md#bu-demoda-chdwebsocket)

</blockquote>

</details>

<details>
<summary><h3><a id="chdelasticsearch"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.ElasticSearch</h3></summary>

<blockquote>

[Chd.ElasticSearch](https://www.nuget.org/packages/Chd.ElasticSearch), tam metin arama motorunu uygulamanızın içine yerleştirir. Elasticsearch tarzı aramanın arkasındaki motor olan Lucene.Net, analyzer'ları ve query parser'ıyla birlikte pakette gelir. İndeks diskte bir klasörde durur; arama için cluster, JVM, container ya da aylık fatura gerekmez.

Kurulum bir klasör yolundan ibarettir. `new Indexer(path)` yapılandırmanın tamamıdır; ardından indeksi yazmak da aramak da tek çağrıdır.

**Neden Chd.ElasticSearch**

- **Ek altyapı yok.** Motor uygulamanızın sürecinde çalışır, indeks de bir klasördür. Uygulamayı yayına aldığınızda arama da onunla birlikte gelir; ister sunucuda, ister masaüstünde, ister tek bir container'da.
- **Her sınıf olduğu gibi indekslenir.** `WriteIndex(items, deleteAll)` her public özelliği aranabilir ve saklanan bir alana dönüştürür. Adının başına `_` koyduğunuz özellik, birebir eşleşen bir anahtar olarak tutulur. Mapping dosyası, şema ya da attribute gerekmez.
- **Tek satırda tipli arama.** `Search<BookPage>(text, page => page.Text)` alanı lambda ile belirtir; özelliğin adı değişirse derleme hatası alırsınız, sonuç sessizce boş dönmez.
- **Ekrana hazır sonuçlar.** Her eşleşme, saklanan tüm alanlarıyla ve skoruyla gelir. Sonuç listesini doğrudan indeksten çizersiniz, veritabanına ikinci kez gitmezsiniz.
- **Türkçe ve İngilizce hazır.** `WriteIndex` ve `Search` çağrılarına `SearchLanguage.Turkish` verdiğinizde indeks, harfleri Türkçe kurallarla küçültür: `ilim` araması *İlim*, `ışık` araması *Işık* kelimesini bulur; *ve*, *bir* gibi kelimeler indekse girmez. `SearchLanguage.English` ise İngilizce'deki sık geçen kelimeleri ayıklar. Dil parametresi bir overload olduğundan mevcut çağrılar aynen çalışmaya devam eder.
- **Kelimenin çekimli halleri de bulunur.** Arama kelimenin başından eşleşir; `namaz` araması *namazı*, *namazını* ve *namazda* kelimelerini de bulur.
- **Kullanıcı girdisi sorguyu bozamaz.** Arama metni query parser'a ulaşmadan önce escape edilir; kullanıcının yazdığı tırnak, iki nokta ya da parantez sorguyu bozmaz.
- **Baştan kurun ya da üzerine ekleyin.** `deleteAll: true` indeksi sıfırdan kurar, `false` yeni kayıtları mevcut indekse ekler. Büyük kaynakları parça parça indeksleyip ilerlemeyi gösterebilirsiniz.
- **Yeniden başlatınca kaybolmaz.** İndeks diskte kalır; uygulama yeniden açıldığı anda arama hazırdır.

Menü 8, http://localhost:3357/ adresindeki kitap aramayı açar. Türkçe ve İngilizce, 6.500'den fazla sayfa ve 66.000'den fazla hadis içeren on beş külliyatı indeksleyin, arama dilini seçin, ardından bir kelime arayıp sayfalar arasında gezinin. Her düğme ve arkasındaki çağrı [kitap arama anlatımında](./Search/Chd.Books.Api/README.tr.md) yer alır.

**Çalışan örnek:** [Kitap arama: ekranda çalışan çağrılar](./Search/Chd.Books.Api/README.tr.md#ekranda-çalışan-çağrılar)

</blockquote>

</details>

<details>
<summary><h3><a id="chdmqtt"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.MQTT</h3></summary>

<blockquote>

[Chd.MQTT](https://www.nuget.org/packages/Chd.MQTT), küçük bir MQTT broker'ını uygulamanızın içine yerleştirir. MQTTnet pakete dahildir. Sensör bir okuma yayınlar, aynı süreçteki bir handler onu alır. Kurmanız gereken bir Mosquitto, ayakta tutacağınız bir container ya da ayrıca deploy edeceğiniz bir servis yoktur.

Kurulum, `appsettings.json` içindeki `MQTT` bölümünden ibarettir: adres, port, kullanıcı adı ve parola. Kayıt tek satırdır.

**Neden Chd.MQTT**

- **Broker uygulamayla birlikte gelir.** `AddMQTTServer<ClimateHandler, MQTTServerServiceBase>("sensors/room")` broker'ı yapılandırmadaki portta başlatır ve o topic'e abone olur. Uygulamayı deploy ettiğinizde broker da onunla birlikte gider.
- **Gelen her okuma tek bir metotta karşınıza çıkar.** `MQTTClientServiceBase` sınıfından türetirsiniz. Handler, topic ile birlikte dependency injection üzerinden oluşturulur; constructor'ı kayıtlı başka servisleri de alabilir. O topic'teki her mesajın içeriği `ApplicationMessageReceivedAsync` metoduna gelir.
- **Kimlik bilgileri yapılandırmada durur.** Adres, port, kullanıcı adı ve parola `appsettings.json` dosyasından okunur. Sensör, broker'ın doğruladığı aynı değerlerle bağlanır.
- **İsteyen her cihaz yayın yapabilir.** Topic'i bilen bir sensör, ikinci bir servis ya da bir MQTT masaüstü istemcisi aynı handler'ı besleyebilir.
- **Gönderim sıklığını cihaz belirler.** Simülatör kendi zamanlayıcısıyla yayın yapar. Sıklığı değiştirmek broker'ı ya da subscriber'ı yeniden başlatmaz.

Menü 9, http://localhost:3359/ adresindeki iklim sensörünü açar. Bir oda sensörü 5 saniyede bir sıcaklık ve nem yayınlar. Termometrenin ve nem damlasının güncellenişini izleyin, aynı sayıları yazıda okuyun ve aralığı değiştirin. Her çağrı [iklim sensörü anlatımında](./Mqtt/Chd.Climate.Api/README.tr.md) yer alır.

**Çalışan örnek:** [İklim sensörü: ekranda çalışan çağrılar](./Mqtt/Chd.Climate.Api/README.tr.md#ekranda-çalışan-çağrılar)

</blockquote>

</details>

<details>
<summary><h3><a id="chdsecurity"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Security</h3></summary>

<blockquote>

[Chd.Security](https://www.nuget.org/packages/Chd.Security), JWT'yi tek kayıtla devreye alır. Kimlik API'si kullanıcıyı `service_authorization_db` içinde bulur ve `BuildToken`'ı çağırır. Rol, token üzerindeki bir claim'dir. Ofis ekranı bu token'ı geri gönderir ve üzerindeki rolleri okur.

`Jwt` bölümü anahtarı, issuer'ı ve audience'ı tutar. `UseJwtTokenAuthorization` onu okur. Kimlik API'si ile ofis API'si aynı bölümü paylaşır; ofis API'si, kimlik API'sinin imzaladığı token'ı kabul eder.

```csharp
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
```

`AddMigration` ilk açılışta kimlik migration'larını uygular ve `admin`, `selman`, `selim`, `taha` ile `munibe` hesaplarını, Orders, Payroll, Supplies, Notices ve Reader rollerini ve `Office` uygulamasını yazar.

Menü 10, http://localhost:3365/ adresindeki tabloları açar. http://localhost:3363/ adresindeki ofis ekranında `taha` / `taha`, uygulama `Office` ile girip bir malzeme satırı ekleyin. `selman` / `selman` ile girince diğer sayfalar kapalı kalır. Chd Identity Server'da bir rol ekleyip yeniden girin. Her çağrı [Chd Identity Server anlatımında](./Security/Chd.Identity.Api/README.tr.md) yer alır.

**Çalışan örnekler:**

- [Chd Identity Server (simetrik): Bu demoda Chd.Security](./Security/Chd.Identity.Api/README.tr.md#bu-demoda-chdsecurity)
- [Chd Identity Server (asimetrik RSA): Bu demoda Chd.Security](./Security/Chd.Identity.Asymmetric.Api/README.tr.md#bu-demoda-chdsecurity)
- [Ofis API'si: API ne çağırır](./Security/Chd.Office.Api/README.tr.md#api-ne-çağırır)
- [Ofis API'si (asimetrik RSA): Bu demoda Chd.Security](./Security/Chd.Office.Asymmetric.Api/README.tr.md#bu-demoda-chdsecurity)
- [POS: Bu demoda Chd.Security](./AutoUI/Chd.Pos.Api/README.tr.md#bu-demoda-chdsecurity), Chd.AutoUI üzerinden gelir

</blockquote>

</details>

</blockquote>

</details>

## Lisans

MIT. Ayrıntı için [LICENSE](LICENSE) dosyasına bakın.
