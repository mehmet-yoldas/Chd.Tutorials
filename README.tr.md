<p align="center">
  <img src="Docs/images/logo.gif" alt="Project logo" width="200" />
</p>

# CHD Tutorials

**Her .NET projesi, ilk özellik çıkmadan önce aynı temeli yeniden kurar. CHD bu temeli gevşek bağlı (loosely coupled) paketlere ayırır; ekibiniz doğrudan iş problemine odaklanır. Bir framework dayatması olmadan gerekli tüm araçları sunar — yalnızca ihtiyacınız olan paketi tek başına mevcut projenize ekleyip kullanabilirsiniz.**

- **Hız.** Projenin altyapıya harcadığı zaman ürüne kalır. Ekip ilk çalışan özelliğe günler içinde ulaşır, sonraki her özellik de aynı avantajla başlar. *Örneğin mesaj broker'ı `Program.cs` içinde tek satırdır.*
- **Tek bir çalışma biçimi.** Önbellek, log, yapılandırma ve mesajlaşma her serviste aynı düzeni izler. Kod incelemesi iş mantığına odaklanır, ekipte herkes herkesin servisini okuyabilir. *Örneğin `[Cache]` onu kullanan her metotta aynı görünür.*
- **Tasarlamanız gerekmeyen mimari.** Dependency injection, yapılandırma ve arka plan servisleri baştan kararlaştırılmıştır. Yeni gelen geliştirici ilk haftasında verimli olur, yeni proje ekibin zaten güvendiği bir yapıyla başlar. *Örneğin her tüketici, aynı biçimde kaydedilen bir arka plan servisidir.*
- **Üretimde daha az sürpriz.** Zor durumlar kütüphanenin içinde çözülür: eşzamanlı istekler, yeniden denemeler, başarısız mesajlar ve güvensiz girdi. Genelde gerçek yük altında ortaya çıkan hatalar yayından önce kapanır. *Örneğin aynı ödeme iki kez işlenemez.*
- **Daha düşük işletme maliyeti.** Kurulacak, yönetilecek ve ödenecek altyapı azalır. Bazı yetenekler uygulamanın içinde çalışır, saklanan veri daha az yer tutar. *Örneğin tam metin arama diskteki bir klasörden çalışır.*
- **Sürüm beklemeden değişen iş.** Sık değişen kurallar ve ekranlar tanımlarda durur. İş birimi saatler içinde uyum sağlar, geliştiriciler yeni işte kalır. *Örneğin onay rotası Designer'da düzenlenir.*

Yazılacak daha az kod, incelenecek daha az kod ve hatanın saklanabileceği daha az yer: CHD teslimi böyle hızlandırır.

## İçindekiler

- [Demo Uygulamalar ve Performans Testleri](#demolar-benchmarklar)
  - [Her benchmark ne ölçer?](#demolar-benchmarklar)
  - [Bu depoda hangi sorunlara çözüm bulabilirsiniz?](#demolar-benchmarklar)
- [Önce çalışan demoyu görün](#önce-çalışan-demoyu-görün)
- [Demo Bilgileri](#demo-bilgileri)
- [Örneklerde nasıl ilerlemeli?](#örneklerde-nasıl-ilerlemeli)
- [Projeleri çalıştırma](#projeleri-çalıştırma)
- [Kütüphaneler ve kullanım alanları](#kütüphaneler-hangi-işte-ne-sağlar)
- [Chd.Coordination](#chdcoordination)
- [Chd.Mapping.Roslyn](#chdmappingroslyn)
- [Chd.Logging](#chdlogging)
- [Chd.Caching](#chdcaching)
- [Chd.Migrations](#chdmigrations)
- [Chd.Workflow](#chdworkflow)
- [Chd.AutoUI](#chdautoui)
- [Chd.Min.IO](#chdminio)
- [Chd.Mongo.Client](#chdmongoclient)
- [Chd.Kafka](#chdkafka)
- [Chd.MQ](#chdmq)
- [Chd.Web.Socket](#chdwebsocket)
- [Chd.ElasticSearch](#chdelasticsearch)
- [Chd.MQTT](#chdmqtt)
- [Chd.Security](#chdsecurity)
- [Lisans](#lisans)

<details>
<summary><h2><a id="demolar-benchmarklar"></a>Demo Uygulamalar ve Performans Testleri</h2></summary>


Bu eğitim demo uygulamalar ve benchmark testlerinden oluşur. İkisini de `Chd.Tutorials.Launcher` açar. Projeyi başlangıç projesi yapıp F5'e basın.

**Demo uygulamalar, menü 1–11.** Bir ekran ve bir API. İşi ekranda yaparsınız, sonra o işi yapan koda bakarsınız.

**Benchmark testleri, menü B1–B7.** Aynı kütüphaneler yük altında ölçülür. Her test kendi Grafana ekranını açar: http://localhost:3347 (`admin` / `admin`). İlk sayılar gelene kadar üst satır neyin ölçüldüğünü yazar. Grafiklerin okunuşu o ekranın en altındadır.

<details>
<summary><h2><a id="benchmark-olcumleri"></a>Her benchmark ne ölçer?</h2></summary>

| Menü | Ne çalışır? | Neyi karşılaştırır? | Bir sayı ne demektir? |
|---|---|---|---|
| **B1** Kilit | 60 saniye. Her çağrı Redis'ten kilit alır, 50 ms bekler, kilidi bırakır. Dört çağrının kendi kilidi vardır. Dört çağrı tek kilidi paylaşır. | **Own key:** her çağrının kendi kapısı vardır, kimse beklemez. **Shared key:** tek kapı. Diğerleri dışarıda bekler. İş aynı 50 ms'dir. | Shared/own üzerinde **3**, ortak kilidin yaklaşık üç kat uzun sürdüğünü gösterir. **0,05** saniye, 50 milisaniyedir. |
| **B2** Idempotency | 60 saniye, aynı anda 8 çağrı. Aynı ödeme numarası tekrar gönderilir. İlk çağrı 30 ms'lik işi yapar ve Redis'e "yapıldı" yazar. Sonrakiler bu kaydı okur, işi yeniden yapmaz. | Tek iş. İki kütüphane yan yana değildir. | Çağrı sayısı, çağrılar bittikçe yükselir. **p50** sıradan çağrı, **p95** yavaş çağrıdır. **0,04** saniye, 40 milisaniyedir. İşin kendisi 30 milisaniyedir. |
| **B3** Saga | 2 dakika, aynı anda 10 sipariş. Her sipariş üç adımı Redis'e yazar: stok ayır (20 ms), ödeme al (30 ms), sevkiyat aç (25 ms). | Tek iş. Grafik, bir siparişin ilk adımdan son adıma süresidir. | Üç adım **0,075** saniyedir. Bunun üstü Redis kaydıdır. |
| **B4** Karışık | 3 dakika. Kilit, tekrarlı ödeme ve saga aynı anda yürür. | Üçü birlikteyken her birinin hızı. Bu çalışmada ortak kilit yoktur. | Shared key çizgisi boş kalır. Bu testte böyledir. |
| **B5** Kilit, idempotency, saga ve karışık | Bu dördü sırayla çalışır. Yaklaşık 10 dakika. Mapping ve logging bu çalıştırmada yoktur. | Zaman çizelgesidir. Biri bitince çizgisi düzleşir, sonrakinin çizgisi yükselir. | Kilit bölümü B1 gibi okunur. Ödeme ve saga bölümleri kendi testleri başlayınca dolar. |
| **B6** Mapping | Aynı 1.000 sipariş satırını iki kütüphane kopyalar. Fiyat, vergi, iskonto ve Active/Passive aynı formüldedir. 20 saniye 1 kopya, 20 saniye 2 kopya, 20 saniye 4 kopya. | **CHD:** kopya proje derlenirken üretilir. **AutoMapper:** kopya çalışma anında yapılır. Çizgisi yüksek olan saniyede daha çok satır kopyalar. | Yavaşlama **2** ise AutoMapper yavaş satırda yaklaşık iki kat uzun sürmüştür. Batch sayısı, yavaş 1.000 satırlık kopyanın saniyesidir. Küçük sayı daha hızlıdır. |
| **B7** Logging | Aynı iki metot 60 saniye loglanır. Biri iki sayıyı toplar, biri hata fırlatır. İki kütüphane de aynı alanları ayrı dosyaya yazar. 20 saniye 1 kopya, 20 saniye 2, 20 saniye 4. | **Castle** interceptor enjeksiyonunun tamamını kurar. **CHD** metodun üstündeki `[Logged]` ve kurulumdaki `UseLogger` ile çalışır. Enjeksiyon yoktur. Castle bir tık yavaştır. | Castle/CHD oranı **1,5** ise Castle yavaş çağrıda yaklaşık yüzde 50 uzun sürmüştür. **entry** metot başlarken yazılan log, **exception** metot hata verince yazılan logdur. |

</details>

<details>
<summary><h2><a id="cozumler"></a>Bu depoda hangi sorunlara çözüm bulabilirsiniz?</h2></summary>

| Uygulamada sık karşılaşılan ihtiyaç | CHD'nin yaklaşımı | Günlük geliştirmedeki karşılığı |
|---|---|---|
| Birden fazla sunucu aynı sipariş veya ödemeyi eşzamanlı işliyor | Redis tabanlı kilit, idempotency ve Saga | Aynı işi çakıştırmadan yürütmek; yarım kalan çok adımlı işlemin nerede olduğunu izlemek |
| DTO ile entity arasında alanları tekrar tekrar kopyalamak | Derlemede üretilen, doğrudan C# atamalarından oluşan eşlemeler | `Product product = dto` ile iki yönlü dönüşüm; çalışma anında mapper profili veya reflection yok |
| Her metoda log kodu eklemek ve olayları merkezi sisteme ayrı ayrı bağlamak | `[Logged]` ile ortak metot kayıtları, tek uygulama yapılandırmasıyla Graylog çıkışı | Her metot için ayrı log altyapısı yazmadan aynı kayıt düzenini kullanmak |
| Redis okuma/yazma kodu yazmak, değişiklikten sonra önbelleği temizlemeyi unutmamak | TTL'li `[Cache]` ve aynı gruba bağlı `[UnCache]` | Ürün listesi önbellekte bulunduğunda veritabanı sorgusu tekrarlanmaz; ürün değişikliğinde ilgili grup temizlenir |
| Veritabanı şemasını ve başlangıç verisini ortamlarda aynı sırayla kurmak | Sürümlü `Up` / `Down` C# migration'ları | POS tabloları ve örnek veriler için tekrarlanabilir kurulum/değişiklik adımları |
| Karmaşık yönlendirme kuralları değiştikçe kodun farklı yerlerini güncellemek | Adımlar ve koşullu geçişler kayıtlı workflow tanımında; Designer'dan düzenlenir | Süreç sahibi, mevcut kurallar içinde akışı değiştirebilir; sırf yönlendirme kuralı için yeni sürüm gerekmez |
| Her CRUD ekranı için form ve tabloyu baştan yazmak | C# modelindeki alan tanımlarını API üzerinden React ekranına taşımak | Alan ve sütun tanımı tekrar etmez; aynı CRUD arayüzü ortak biçimde üretilir |
| Dosyaları saklamak, görselleri doğru boyut ve ağırlıkta sunmak | S3 uyumlu depolama; yüklerken ve okurken stream üzerinde görsel işleme | Kullanıcının yüklediği ham görsel, depoya istenen biçim ve boyutta girer; ayrı bir medya servisi gerekmez |
| Sürekli değişen veriyi migration'sız tutmak | Paylaşılan MongoDB bağlantısı, dependency injection'a hazır `IMongoDatabase` | Yeni alan, sınıfa eklendiği anda belgeye yansır; bağlantı tek satırla hazırdır |
| Kullanıcıya hızlı cevap verip ağır işi arkaya bırakmak | Kafka'ya tek çağrıyla yayın, arka plan tüketicisi; RabbitMQ'da tipli kuyruk | E-posta, stok ve fiş kullanıcıyı bekletmeden işlenir |
| Değişikliği tüm ekranlara anında yansıtmak | Yapılandırmadan açılan WebSocket sunucusu, yayın ve sunucudan bildirim | Pano, destek masası ve fiyat ekranı yenilemeye ihtiyaç duymadan güncel kalır |
| Kendi içeriğinizde arama sunucusu kurmadan tam metin arama yapmak | Diskte duran gömülü Lucene indeksi; yazma da arama da tek çağrı | Binlerce sayfalık içerikte aranan kelime, kitabı ve sayfasıyla bulunur |
| Sensör okumasını ayrı bir broker kurmadan toplamak | Uygulamayla birlikte başlayan MQTT broker'ı ve abonesi | İklim sensörü |
| Bir sayfayı kimin açacağına karar vermek | Kimlik sunucusundan gelen token; role onun üzerinde taşınır | Chd Identity Server |

</details>

</details>

## Önce çalışan demoyu görün

Demolar menü 1–11'dir. Benchmark'lar B1–B7'dir; ne ölçtükleri yukarıdaki tablodadır. İkisini de `Chd.Tutorials.Launcher` açar:

1. **Workflow After**, **Chd Auto UI**, **Object storage**, **NoSQL notes**, **MessageBrokers** ve **Chd Identity Server** için Docker Desktop'ı açın. **Workflow Before**, **WebSocket room**, **Book search** ve **Climate sensor** Docker gerektirmez.
2. Visual Studio'da `Chd.Tutorials.Launcher` projesini başlangıç projesi seçin.
3. F5'e basıp menüden bir demo açın.
4. Önce ekranı kullanarak işi deneyin; sonra kararın verildiği API ve kaynak kodunu inceleyin.

<details>
<summary><h2><a id="demo-bilgileri"></a>Demo Bilgileri</h2></summary>

`Chd.Tutorials.Launcher` projesini başlangıç projesi yapıp **F5**'e basın; sonra her demonun altında yazan menü numarasını seçin.


<details>
<summary><h3>1. Chd Auto UI</h3></summary>

Ürün, kategori, müşteri, tedarikçi, satış ve stok hareketi ekranları olan bir satış noktası uygulaması. Her form ve tablo, bir C# sınıfı üzerindeki attribute'lardan gelir: API bu tanımı yayınlar, tek bir React paketi de ekrana çizer.

**Nasıl çalıştırılır:** menü **1**. Ekran http://localhost:4000/ , API http://localhost:5218/ , veriler `chd_pos` içinde. Docker Desktop açık olmalıdır. [POS anlatımı](AutoUI/Chd.Pos.Api/README.tr.md).

**Ne kazanırsınız:**

- Yeni bir ekran, birkaç [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI) attribute'u olan bir C# sınıfıdır; zamanınız sayfa tasarımına değil veriye ve sürece gider.
- Her modül aynı form ve tabloyu alır; hepsini tek bir React paketi, [qp-auto-ui-react](https://www.npmjs.com/package/qp-auto-ui-react), çizer.
- Aynı uygulamada [Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) (DTO ve entity atamaları proje derlenirken üretilir), [Chd.Logging](https://www.nuget.org/packages/Chd.Logging), [Chd.Caching](https://www.nuget.org/packages/Chd.Caching) ve [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) birlikte çalışır.

</details>

<details>
<summary><h3>2–3. Workflow: satın alma onayı</h3></summary>

Aynı satın alma talebi ekranları iki kez yapılmıştır. Talep; IT güvenliği, departman yöneticisi, finans, uyumluluk ve genel müdür adımlarından geçer. Sıradaki onaylayıcı; tutara, departmana, kategoriye, aciliyete ve alımın yurt dışı olup olmadığına göre belirlenir.

**Nasıl çalıştırılır:** menüdeki iki seçeneği açıp karşılaştırın.

- **Chd.Workflow Entegre Edilmeden Önceki Hali (geleneksel yaklaşım):** menü **2**. Sıradaki onay adımını API kaynak kodundaki `Route` içinde yer alan C# koşulları belirler. Ekran http://localhost:3337/ , API http://localhost:3336/ , bağımsız SQLite veritabanı. Docker gerekmez.
- **Chd.Workflow Entegre Edildikten Sonraki Hali:** menü **3**. Sıradaki onay adımı, veritabanında saklanan [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) tanımından gelir; yetkili bir kullanıcı bu tanımı Designer'dan değiştirebilir. Ekran http://localhost:3339/ , API http://localhost:3338/ , veriler `chd_purchasing_workflow` içinde. Docker Desktop açık olmalıdır.

**Ne kazanırsınız:**

- Onay rotası Designer'daki bir çizimdir. Yönlendirme kuralını değiştirmek için kod güncellemesi veya yeni sürüm gerekmez.
- Rotanın üzerinde ilerleyen bir talep kendi rota kopyasını korur; yeni talep yeni rotayla başlar.
- Servis yalnızca eylemin adını verir (gönder, onayla, reddet, revize iste). Motor eşleşen geçişi alır, guard ile handler'ı çalıştırır ve geçmişe bir satır yazar.

Ayrıntılar için [Chd.Workflow rehberine](./Docs/Chd.Workflow.tr.md) ve [öncesi/sonrası kod karşılaştırmasına](./Docs/Chd.Workflow.Purchasing.tr.md) bakın.

</details>

<details>
<summary><h3>4. Object storage</h3></summary>

Fotoğraf, video ve dosyalar [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) ile S3 uyumlu MinIO'ya gider. Görseller yükleme stream'i üzerinde işlenir: biçim, boyut sınırı ve ölçüler; okurken de yeniden boyutlandırılır.

**Nasıl çalıştırılır:** menü **4**. Ekran http://localhost:3349/ , API http://localhost:3348/ , MinIO konsolu http://localhost:3341/ (`minioadmin` / `minioadmin`, bucket `gallery`). Docker Desktop açık olmalıdır. [Object storage anlatımı](ObjectStorage/Chd.Gallery.Api/README.tr.md).

**Ne kazanırsınız:**

- Görseller son haliyle saklanır; depolama hafif kalır, sayfalar hızlı açılır ve ekibiniz görsel işleme kodu yazmaz.
- Saklanan tek bir orijinal, okurken her boyut ve en-boy oranında sunulur.
- Saydamlığı olmayan PNG ekran görüntüsü JPEG olarak saklanır; PNG yalnızca saydamlık gerçekten varsa korunur. Kartta görünen saklanan boyut kazancı gösterir.
- Değiştirilen dosyanın önceki sürümü kalır, silinen dosya geri alınabilir durumda durur ve aynı çağrılar yerel bir dosya sunucusu klasörüne de yazabilir.

</details>

<details>
<summary><h3>5. NoSQL notes</h3></summary>

[Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) ile MongoDB üzerinde çalışan bir not ekranı. Controller `IMongoDatabase`'i dependency injection ile alır ve sürücünün tüm imkânlarını kullanır.

**Nasıl çalıştırılır:** menü **5**. Ekran http://localhost:3351/ , API http://localhost:3350/ , MongoDB 3342 portunda (`mongoadmin` / `mongoadmin`, veritabanı `notes`). Docker Desktop açık olmalıdır. [Not anlatımı](NoSql/Chd.Notes.Api/README.tr.md).

**Ne kazanırsınız:**

- Tek çağrı, `AddMongoDB()`, `MongoDB` bölümünü okur; paylaşılan bir istemciyi ve `IMongoDatabase`'i kaydeder.
- Filtre, projeksiyon ve sürücünün diğer tüm özellikleri açıktır, çünkü doğrudan sürücüyle çalışırsınız.
- Yeni alan, sınıfa eklendiği anda belgeye yansır; migration gerekmez.

</details>

<details>
<summary><h3>6. MessageBrokers</h3></summary>

İş, [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) ve [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) ile Kafka'ya ve RabbitMQ'ya bırakılır. API hemen cevap verir; her not, ilgili tüketici aldığı anda ekranda görünür.

**Nasıl çalıştırılır:** menü **6**. Ekran http://localhost:3353/ , API http://localhost:3352/ , Kafka 3343, RabbitMQ 3344 (`rabbitadmin` / `rabbitadmin`, yönetim http://localhost:3345/). Docker Desktop açık olmalıdır. [MessageBrokers anlatımı](MessageBrokers/Chd.Dispatch.Api/README.tr.md).

**Ne kazanırsınız:**

- Kullanıcı hızlı cevap alır; sonraki iş arka planda yürür.
- Kafka tüketicisi, arka plan servisi olarak çalışan tek bir metottur; yayın da tek çağrıdır.
- RabbitMQ üreticileri ve tüketicileri tiplidir; mesaj ancak kodunuz başarıyla bittiğinde onaylanır. İşlem hata verirse mesaj kuyruğa geri döner.

</details>

<details>
<summary><h3>7. WebSocket room</h3></summary>

İki istemci bağlı kalır, her mesaj ikisine de ulaşır ve API kendiliğinden duyuru gönderebilir. [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) kullanılır.

**Nasıl çalıştırılır:** menü **7**. Ekran http://localhost:3355/ , API http://localhost:3354/ , soket `ws://localhost:6502/room`. Docker gerekmez. [Oda anlatımı](Socket/Chd.Room.Api/README.tr.md).

**Ne kazanırsınız:**

- Tek kayıtla, `AddWebSocketServices<T>()`, `WebSocketConfig` bölümünden yapılandırılan gerçek zamanlı bir sunucu.
- `OnOpen`, `OnMessage` ve `OnClose` kancaları ve açık her bağlantıya yayın.
- `BroadcastMessage` ile sunucudan bildirim: API, istek beklemeden her ekrana haber verebilir.

</details>

<details>
<summary><h3>8. Book search</h3></summary>

[Chd.ElasticSearch](https://www.nuget.org/packages/Chd.ElasticSearch) ile sekiz Türkçe ve yedi İngilizce hadis külliyatında tam metin arama. Kitaplar canlı ilerleme göstergesiyle indirilir, Lucene ile sayfa sayfa diske indekslenir; aranan kelimenin geçtiği her sayfa kitap adı ve sayfa numarasıyla bulunur.

**Nasıl çalıştırılır:** menü **8**. Ekran http://localhost:3357/ , API http://localhost:3356/ . Docker gerekmez. [Kitap arama anlatımı](Search/Chd.Books.Api/README.tr.md).

**Ne kazanırsınız:**

- Arama kümesi kurmadan arama: indeks diskteki bir klasördür.
- Her dil, kendi analizörüyle indekslenir ve aranır.
- Bir sınıfı indekslemek ve sorgulamak birer çağrıdır; sonuçlar sayfa sayfa gezilir.

</details>

<details>
<summary><h3>9. Climate sensor</h3></summary>

Simüle edilmiş bir oda sensörü sıcaklık ve nem yayınlar; ekran her okumayı termometre ve nem damlası üzerinde ve yazıyla gösterir. [Chd.MQTT](https://www.nuget.org/packages/Chd.MQTT) kullanılır.

**Nasıl çalıştırılır:** menü **9**. Ekran http://localhost:3359/ , API http://localhost:3358/ , broker localhost:3360 (`sensor` / `sensor`). Docker gerekmez. Sensör 5 saniyede bir gönderir, aralık ekrandan değiştirilebilir. [İklim sensörü anlatımı](Mqtt/Chd.Climate.Api/README.tr.md).

**Ne kazanırsınız:**

- MQTT broker'ı ve abone uygulamanızla birlikte başlar; sensör doğrudan sizin sürecinize yayın yapabilir.
- Tek kayıt, `AddMQTTServer<ClimateHandler, MQTTServerServiceBase>("sensors/room")`, ikisini de kurar.
- Handler'ınız her mesajı düz metin olarak alır ve ne yapılacağına siz karar verirsiniz.

</details>

<details>
<summary><h3>10. Chd Identity Server (simetrik)</h3></summary>

Kullanıcılar, roller ve uygulamalar `service_authorization_db` içinde düzenlenir. Ofis ekranı token'ı kimlik API'sinden ister ve Orders, Payroll, Supplies ve Notices sayfalarını token'daki role göre açar. [Chd.Security](https://www.nuget.org/packages/Chd.Security) ve [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) kullanılır.

**Nasıl çalıştırılır:** menü **10**. Tablolar http://localhost:3365/ , kimlik API'si http://localhost:3364/ , ofis ekranı http://localhost:3363/ . Parola adın aynısıdır. Hesaplar `admin`, `selman`, `selim`, `taha` ve `munibe`, uygulama `Office`. Docker Desktop açık olmalıdır. [Chd Identity Server anlatımı](Security/Chd.Identity.Api/README.tr.md).

**Ne kazanırsınız:**

- Tek kayıtla JWT: ofis API'sinde yalnızca bir `UseJwtTokenAuthorization` satırı yeterlidir.
- Rol token'ın üzerinde taşınır; her sayfa onu okuyup kullanıcının neyi açabileceğine karar verir.
- Şema ve başlangıç satırları migration'dır; veritabanı her seferinde aynı şekilde kurulur.

</details>

<details>
<summary><h3>11. Chd Identity Server (asimetrik RSA)</h3></summary>

Aynı ekranlar, token'a güvenmenin farklı bir yoluyla. Kimlik API'si token'ı RSA private key ile imzalar; ofis API'si yalnızca public key ile doğrular. [Chd.Security](https://www.nuget.org/packages/Chd.Security) ve [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) kullanılır.

**Nasıl çalıştırılır:** menü **11**. Tablolar http://localhost:3365/ , kimlik API'si http://localhost:3367/ , ofis ekranı http://localhost:3363/ , ofis API'si http://localhost:3368/ . Ekranlar menü 10 ile aynı adreslerdedir; ikisinden birini çalıştırın. Docker Desktop açık olmalıdır. [Asimetrik kimlik anlatımı](Security/Chd.Identity.Asymmetric.Api/README.tr.md) ve [asimetrik ofis anlatımı](Security/Chd.Office.Asymmetric.Api/README.tr.md).

**Ne kazanırsınız:**

- Token'ı doğrulayan servis private key'i hiç taşımaz; ona yalnızca public key verilir.
- Ofis kodu aynı tek satır olarak kalır, `builder.Services.UseJwtTokenAuthorization(builder.Configuration);`, yalnızca `Jwt` bölümü `"Mode": "Asymmetric"` olur.
- Birden çok servis aynı token'ları doğrulayabilir, ama token üretemez.

</details>

</details>

## Örneklerde nasıl ilerlemeli?

Demolar:

1. **Workflow Before** ile **Workflow After**'ı karşılaştırın. Birinde onay rotası koddadır. Diğerinde rota Designer'da düzenlenir.
2. **Chd Auto UI** içinde önbellek, log, migration ve üretilen ekranı birlikte izleyin.
3. Bir entegrasyon demosu açın: dosya saklama, notlar, mesaj kuyrukları, soket odası, kitap arama, iklim sensörü veya Chd Identity Server.

Benchmark'lar:

1. **B1**'i çalıştırın. Aynı 50 ms'lik iş, ayrı kilitte ve tek ortak kilitte ölçülür.
2. **B2** ve **B3** ile tekrarlı ödemeyi ve üç adımlı siparişi tek başına görün.
3. **B6** ve **B7** ile CHD'yi AutoMapper'a ve Castle'a karşı görün.

## Projeleri çalıştırma

Visual Studio'da `Chd.Tutorials.Launcher` projesini başlangıç projesi seçip F5'e basın.

| Başlangıç projesi | Ne yapar? |
|---|---|
| `Chd.Tutorials.Launcher` | **Launching Demos** (1–11) veya **Benchmarks** (B1–B7). Grafana: http://localhost:3347 (`admin` / `admin`). |

### POS ve satın alma demoları

| Menü | Tarayıcı | API ve veri |
|---|---|---|
| **Chd Auto UI** | http://localhost:4000 | API http://localhost:5218 adresinde; veri `chd_pos` veritabanında |
| **Workflow Before** | http://localhost:3337 | API http://localhost:3336 adresinde; SQLite kullanır |
| **Workflow After** | http://localhost:3339 | API http://localhost:3338 adresinde; `chd_purchasing_workflow` veritabanını kullanır |
| **Object storage** | http://localhost:3349 | [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO). API http://localhost:3348 adresinde; resim ve video MinIO'da, port 3340. [Anlatım](ObjectStorage/Chd.Gallery.Api/README.tr.md) |
| **NoSQL notes** | http://localhost:3351 | [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client). API http://localhost:3350 adresinde; belgeler MongoDB'de, port 3342. [Anlatım](NoSql/Chd.Notes.Api/README.tr.md) |
| **MessageBrokers** | http://localhost:3353 | [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) ve [Chd.MQ](https://www.nuget.org/packages/Chd.MQ). API http://localhost:3352 adresinde; Kafka port 3343, RabbitMQ port 3344. [Anlatım](MessageBrokers/Chd.Dispatch.Api/README.tr.md) |
| **WebSocket room** | http://localhost:3355 | [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket). API http://localhost:3354 adresinde; soket ws://localhost:6502/room. [Anlatım](Socket/Chd.Room.Api/README.tr.md) |
| **Book search** | http://localhost:3357 | [Chd.ElasticSearch](https://www.nuget.org/packages/Chd.ElasticSearch). API http://localhost:3356 adresinde; Lucene indeksleri `Search/Chd.Books.Api/data` altında. [Anlatım](Search/Chd.Books.Api/README.tr.md) |
| **Climate sensor** | http://localhost:3359 | [Chd.MQTT](https://www.nuget.org/packages/Chd.MQTT). API http://localhost:3358 adresinde; broker localhost:3360. [Anlatım](Mqtt/Chd.Climate.Api/README.tr.md) |
| **Chd Identity Server** | http://localhost:3365 | [Chd.Security](https://www.nuget.org/packages/Chd.Security) ve [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations). Kimlik API'si http://localhost:3364 adresinde; satırlar `service_authorization_db` içindedir. Ofis ekranı http://localhost:3363. [Anlatım](Security/Chd.Identity.Api/README.tr.md) |

PostgreSQL kullanan demolar için Docker Desktop açık olmalıdır. Launcher, PostgreSQL'i 3333 portunda başlatır ve eksik veritabanlarını oluşturur. POS demosu ayrıca Redis'i 3334 portunda kullanır; Graylog olayları 3335 portuna gönderilir.

Coordination ve yük testleri aynı Redis'i kullanır, port 3334.

## Kütüphaneler: hangi işte ne sağlar?

| Kütüphane | Ne kazandırır? | Depodaki örnek |
|---|---|---|
| [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination) | Dağıtık kilit ve idempotency ile eşzamanlı/tekrarlı işleri yönetir; Saga adımlarını izler | Sipariş, stok ve ödeme |
| [Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) | DTO/entity kopyalama kodunu derlemede üretir; doğrudan atama, build'de görünen desteklenen hatalar, bu dönüşüm için IMapper/profil kurulumu yok | POS API ve 1.000 öğelik eşleme yük testi |
| [Chd.Logging](https://www.nuget.org/packages/Chd.Logging) | `[Logged]` ile ortak metot kayıtlarını uygular; logları dosyaya ve Graylog'a yönlendirir | POS ürün işlemleri |
| [Chd.Caching](https://www.nuget.org/packages/Chd.Caching) | Redis önbelleği ve geçersiz kılmayı attribute'larla tanımlar; elle get/set kodunu azaltır | 30 saniyelik ürün listesi önbelleği |
| [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) | Şema ve veri değişikliklerini sürümlü, tekrarlanabilir C# adımlarıyla yönetir | POS PostgreSQL kurulumu |
| [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) | Koda gömülü adım seçimini düzenlenebilir workflow tanımına taşır | İzin, destek ve satın alma |
| [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI) | C# modelindeki alan tanımlarından form ve tablo üretir; ekran tanımını iki yerde tutma ihtiyacını azaltır | POS yönetim ekranları |
| [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) | S3 uyumlu depolama ve yükleme stream'i üzerinde görsel işleme; tek satırlık kurulum, ek paket yok | [Object storage](ObjectStorage/Chd.Gallery.Api/README.tr.md) |
| [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) | Yapılandırmadan gelen, doğru ömürle paylaşılan MongoDB bağlantısı; `IMongoDatabase` ihtiyaç duyulan yere enjekte edilir | [NoSQL notes](NoSql/Chd.Notes.Api/README.tr.md) |
| [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) | Tek çağrıyla JSON yayını ve uygulamayla birlikte çalışan arka plan tüketicileri | [MessageBrokers](MessageBrokers/Chd.Dispatch.Api/README.tr.md) |
| [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) | RabbitMQ için tipli üretici ve tüketici; başarılı işte onay, hatada kuyruğa geri dönüş | [MessageBrokers](MessageBrokers/Chd.Dispatch.Api/README.tr.md) |
| [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) | Yapılandırmadan açılan WebSocket sunucusu; bağlantı olayları, yayın ve sunucudan bildirim | [WebSocket room](Socket/Chd.Room.Api/README.tr.md) |
| [Chd.ElasticSearch](https://www.nuget.org/packages/Chd.ElasticSearch) | Uygulamaya gömülü tam metin arama: her sınıfı tek çağrıda indeksler ve arar, arama sunucusu gerektirmez | [Book search](Search/Chd.Books.Api/README.tr.md) |
| [Chd.MQTT](https://www.nuget.org/packages/Chd.MQTT) | Uygulamayla birlikte başlayan MQTT broker'ı ve abonesi; sensör okuması doğrudan sürecinize yayınlanır | [İklim sensörü](Mqtt/Chd.Climate.Api/README.tr.md) |
| [Chd.Security](https://www.nuget.org/packages/Chd.Security) | Tek kayıtla JWT. Role token üzerinde gider, sayfa onu okur. | [Chd Identity Server](Security/Chd.Identity.Api/README.tr.md) |

## Chd.Coordination

Paketi ekleyip servislere bir kez kaydedin; kullanacağınız yerde `ICoordinator` bağımlılığını alın.

```csharp
services.AddCoordination(opt =>
{
	opt.RedisConnectionString = "localhost:3334";
});
```

**Kilit.** Aynı anahtar için aynı anda yalnızca bir iş kritik bölüme girer; diğer çağrı kilit bırakılana veya TTL dolana kadar bekler. Farklı anahtarlar birbirini engellemez. Örneğin iki sunucu aynı stok kaydını güncellerken kayıp güncelleme ve çakışma riskini azaltır.

```csharp
await coordinator.Lock.RunAsync(
	key: "inventory:product-123",
	ttl: TimeSpan.FromSeconds(10),
	async ct => await UpdateStock(ct));
```

**Idempotency.** Aynı anahtarla gelen ödeme gibi yinelenebilir istek, belirlenen TTL boyunca tekrar yürütülmez. İstemci zaman aşımından sonra isteği yeniden gönderse bile aynı işin ikinci kez yapılmasını önlemeye yarar.

```csharp
await coordinator.Idempotency.RunAsync(
	key: "payment:456",
	ttl: TimeSpan.FromMinutes(10),
	async () => await ProcessPayment());
```

**Saga.** Siparişte stok ayırma, ödeme alma ve gönderim gibi adımlar tek bir veritabanı işlemi değildir. Saga adımları ayrı ayrı izler; süreç yarıda kalırsa hangi adımda durduğunu bulup devam/uzlaştırma mantığını kurmak kolaylaşır.

```csharp
await coordinator.Saga.RunAsync("order:789", async saga =>
{
	await saga.Step("reserve", async () => await Reserve());
	await saga.Step("charge", async () => await Charge());
	await saga.Step("ship", async () => await Ship());
});
```

Konsol menüsünden kilit, idempotency, saga örneklerinden birini veya üçünü birleştiren senaryoyu seçin.

```bash
cd Coordination
dotnet run
```

Bu çağrıların testleri `Chd.UnitTest` projesindedir. Kurulum ve örnekler için [Chd.Coordination rehberine](./Docs/Chd.Coordination.md) bakın.

## Chd.Mapping.Roslyn

[Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) DTO ile entity arasındaki özellik atamalarını derleme sırasında üretir. DTO'yu `[MapTo]` ile işaretleyin ve kaynak sınıfı `partial` tanımlayın; derleyici iki yönde de implicit conversion operatörü oluşturur. Sonuç, çalışma anında profil arayan veya reflection kullanan ayrı bir mapper değil, projede derlenen sıradan C# atama kodudur.

```bash
dotnet add package Chd.Mapping.Roslyn
```

Elle yazıldığında her dönüşüm, özellikleri tek tek atadığınız bir kod bloğudur:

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

Üretilen eşlemede aynı adlı özellikler otomatik aktarılır. `[MapProperty]` ifadesi kaynakta bulunmayan bir üyeye başvurursa jeneratör hatayı derleme sırasında bildirir.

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

Bu kullanım `Chd.Pos.Api` içindeki ürün akışında yer alır: `Product product = dto` veritabanına yazılacak entity'yi, `ProductDto dto = product` ise ekrana dönecek modeli oluşturur. Yalnızca DTO'da bulunan `CategoryName` gibi alanlar dönüşümden sonra ayrıca doldurulur.

Bu dönüşüm operatörleri derlemede üretilir ve uygulamada sıradan C# olarak doğrudan çağrılır. DTO'dan entity'ye dönüşüm `Product product = dto` kadar kısadır; alanları elle kopyalayıp iki yön için ayrı kod tutmazsınız. Bu dönüşüm için çalışma anında mapper profili veya reflection gerekmez. Jeneratörün yakalayabildiği eşleme hataları uygulama çalışırken değil build sırasında çıkar; üretilen atamaları açıp inceleyebilir, hata ayıklayabilirsiniz. 1.000 öğelik toplu karşılaştırmayı `Chd.LoadTests` menüsündeki 6. seçenekle Grafana'da deneyin (http://localhost:3347, `admin` / `admin`). Kısa BenchmarkDotNet testi ile yük testi farklı işleri ölçer; ayrıntıları [karşılaştırma yazısında](./Docs/Chd.Mapping.Comparison.tr.md) anlattım.

Hesaplanan alan için `[MapProperty("Price * (Tax + 100) / 100 - Discount")]` ifadesi kullanılabilir. `Price = 100`, `Tax = 18`, `Discount = 2` olduğunda sonuç `116` olur.

Kurulum, listeler ve derleyici hataları için [Chd.Mapping rehberine](./Docs/Chd.Mapping.tr.md); AutoMapper ölçüm ve karşılaştırması için [karşılaştırma yazısına](./Docs/Chd.Mapping.Comparison.tr.md) bakın.

Ölçüm örneğini Release kipinde çalıştırın:

```bash
cd Benchmarks/Chd.Mapping.Bechmark
dotnet run -c Release
```

## Chd.Logging

Log kaydını her metoda elle eklemek hem iş kodunu altyapı çağrılarıyla doldurur hem de bir yerde unutulmasına yol açar. [Chd.Logging](https://www.nuget.org/packages/Chd.Logging), seçilen metotları `[Logged]` ile işaretleyip ortak kayıt düzenini uygular; uygulama yapılandırmasındaki Graylog hedefiyle kayıtları tek yerde toplamanızı sağlar.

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

`[Logged]` derleme sırasında Fody ile metoda işlenir; çağrıyı çalışma anında proxy üzerinden yönlendirmez. Bu aspect'in eklediği kayıt için metoda ayrıca `ILogger` enjekte etmek, servisleri proxy ile sarmak veya DI'a her servis için ayrı interceptor kaydetmek gerekmez. Logger'ı `app.UseLogger()` ile bir kez başlatıp `LogConfig` içinde uygulama adı, dosya ve Graylog adresini belirlersiniz. POS demosunda kayıtlar dosyaya `logs/chd-pos.txt` yoluyla ve `localhost:3335` adresindeki Graylog'a gider.

Böylece ortak metot kayıtları iş koduna dağılmaz; hangi metotların izleneceği özniteliklerde, kayıt hedefleri ise uygulama yapılandırmasında görünür. POS API'deki `ILogger` çağrıları uygulamaya özel ek kayıtlardır; `[Logged]` bunları yazma zorunluluğu getirmez. Ürün metotlarında iki yaklaşımın kullanımını inceleyebilirsiniz.

## Chd.Caching

Redis önbelleğini elle uygulamak; anahtar üretme, okuma/yazma ve veri değişince temizleme kodunu her yerde doğru tutmak demektir. [Chd.Caching](https://www.nuget.org/packages/Chd.Caching) okuma metoduna TTL'li `[Cache]`, veriyi değiştiren metoda `[UnCache]` ekleyerek bu işi kısa ve açık hale getirir.

```bash
dotnet add package Chd.Caching
```

POS API'de `GetAll` metodunun üzerinde `[Cache(30, "products")]`; ürün ekleme, güncelleme ve silme metotlarının üzerinde ise `[UnCache("products")]` bulunur.

Uygulamada `app.UseRedis()` bir kez çağrılır. POS örneği `localhost:3334` adresindeki Redis'i kullanır. `GetAll` sonucu 30 saniye saklanır; bu süre içinde önbellekte kayıt bulunduğunda ürün sorgusu ve DTO dönüşümü tekrarlanmaz. Ürün ekleme, güncelleme ve silme metotları aynı `products` grubunu temizler; böylece değişiklikten sonra eski liste sunulmaz. Redis'e gidip gelmenin de maliyeti vardır: önbellek, sık okunan ve üretimi pahalı sonuçlarda asıl işi tekrar yapmaktan kazandırır. Bu nedenle doğru TTL ve temizleme kuralı önemlidir.

## Chd.Migrations

[Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations), veritabanı değişikliğini bir defalık SQL dosyası veya elle hazırlanmış kurulum adımı olmaktan çıkarıp uygulamayla birlikte sürümlenen C# migration'ı haline getirir. `Up` değişikliği uygular, `Down` geri alır; aynı migration sınıfları PostgreSQL, SQL Server, Oracle ve SQLite üzerinde çalışabilir. Böylece geliştirme ve kurulum ortamlarında hangi şema/veri adımlarının uygulanacağı izlenebilir.

Şema değişiklikleri 1'den, veri değişiklikleri 1000000'den başlayan sürüm numaraları kullanır.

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

Örnek PostgreSQL'i 3333 portunda kullanır. `SchemaChanges1` tabloları oluşturur; `DataChanges1` ise Türk kahvesi, çay ve defter örnek kayıtlarını ekler.

## Chd.Workflow

Bir satın alma talebinin sonraki adımı tutara, kategoriye, departmana veya istisnaya bağlıysa karar ağacı kısa sürede servis koduna gömülür. Üstelik aynı kurallar geçmiş açıklamalarında ve ekran durumlarında yeniden yazılabilir. Bir eşik değiştiğinde bütün kopyaları bulup güncellemek, akışı sınamak ve yeni sürüm yayımlamak gerekir.

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow), **adım seçme ve koşullu yönlendirme kurallarını** kaydedilen iş akışı tanımına taşır. Uygulama talep verisini alır, doğrulamaları ve gerçek işi yürütür; motor tanıma göre sıradaki adımı seçer. Yetkili kullanıcı mevcut adımları ve koşulları Designer'dan düzenleyebilir. Yalnızca yönlendirme kuralı değişiyorsa kodu güncellemek ve yeni sürüm çıkarmak gerekmez. Yeni alan, doğrulama, entegrasyon veya iş davranışı eklenecekse geliştirici yine kodu değiştirir.

İki demo aynı satın alma akışını karşılaştırır: **Workflow Before**'da `Route` sonraki adımı C# koşullarıyla seçer; **Workflow After**'da motor kararı veritabanındaki tanımdan alır. After uygulamasında **General Manager** rolüyle Designer'ı açıp bir geçiş koşulunu değiştirin. Yeni talepler güncel tanımla başlar; açık talepler başladıkları tanım kopyasıyla devam eder. Ayrıntılar: [Chd.Workflow rehberi](./Docs/Chd.Workflow.tr.md) ve [satın alma Before/After incelemesi](./Docs/Chd.Workflow.Purchasing.tr.md).

`Chd.Demo.Launcher` başlangıç projesi seçilip F5'e basılır. Menü 2 `Chd.Purchasing`, menü 3 `Chd.Purchasing.Workflow` demosudur. Kurulum ve workflow kavramları [Türkçe Chd.Workflow rehberinde](./Docs/Chd.Workflow.tr.md) açıklanır.

## Chd.AutoUI

Bir CRUD modülünde benzer form ve tabloyu yeniden yazmak, asıl iş kuralına ayrılacak zamanı alır. Chd.AutoUI'da alan, zorunluluk ve sütun sırası C# modelinin özniteliklerinde tanımlanır; API bu bilgileri yayımlar, React bileşenleri de form ve tabloyu oluşturur.

Ekran tanımı modelle birlikte kalır ve ortak CRUD davranışı tekrar kullanılabilir. Bu, her arayüzü özelleştirme ihtiyacını ortadan kaldırmaz; ancak standart yönetim ekranlarında aynı alan ve sütun tanımlarını API ile React tarafında ayrı ayrı tutma yükünü azaltır.

```csharp
[AutoCRUD(Title = "Products", Route = "/products")]
public class ProductDto
{
	[GridColumn(Order = 1)]
	[FormField(Label = "Product Name", Type = FieldType.Text, Required = true)]
	public string Name { get; set; }
}
```

DTO sınıflarını içeren assembly'yi kaydedin.

```csharp
builder.UseAutoUI<UserRepoesitory>(typeof(ProductDto).Assembly);
```

React paketi [qp-auto-ui-react](https://www.npmjs.com/package/qp-auto-ui-react), .NET paketi ise [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI)'dır.

`Chd.Demo.Launcher`'ı başlangıç projesi yapıp F5'e basın ve **Chd Auto UI**'ı seçin. Arayüz `http://localhost:4000/`, API `http://localhost:5218/` adresinde açılır. POS uygulamasının ayrıntıları için [Türkçe kullanım rehberine](./AutoUI/Chd.Pos.Api/README.tr.md) bakın.

## Chd.Min.IO

[Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO), tek satırlık kurulumla her .NET uygulamasına eksiksiz bir medya altyapısı kazandırır. Amazon S3 protokolünü destekler ve ihtiyaç duyduğu her şeyi içinde getirir: depolama için MinIO SDK'sı, görsel işleme için Magick.NET. Görsel, yükleme stream'i üzerinde bellekte işlenir ve son haliyle doğrudan bucket'a yazılır. Depolama alanınız şişmez, sayfalarınız hızlı açılır, ekibiniz tek satır görsel işleme kodu yazmaz.

`app.UseMinIO()` `Minio` bölümünü okur ve mimari hazırdır: istemcinin yaşam döngüsü, bucket ve içerik türleri sizin yerinize kurulur. Bundan sonra `FileUtils` ve `ImageUtils`, ihtiyaç duyduğunuz her yerde tek çağrı uzaklığındadır.

**Neden Chd.Min.IO**

- **Kendiliğinden on kata varan depolama ve bant genişliği tasarrufu.** Telefon ekran görüntüleri ve dışa aktarılan grafikler çoğu zaman hiç saydamlık içermeyen PNG dosyaları olarak gelir; bu dosyalar JPEG karşılıklarından on kata kadar ağırdır. Otomatik modda kütüphane her görseli inceler, PNG'yi yalnızca gerçekten saydamlık varsa korur, geri kalanını JPEG olarak saklar. Siz hiçbir ayar yapmadan her yükleme doğru ağırlıkta depoya girer.
- **Garanti edilen boyut sınırı.** Bir KB sınırı verirsiniz, görsel o sınıra sığana kadar adım adım küçültülür. 6 MB'lık bir kamera fotoğrafı bucket'a ulaşmadan birkaç yüz KB'a iner. JPEG, GIF ve BMP varsayılan olarak 2 MB'ın altında tutulur.
- **Aynı çağrıda kesin ölçüler.** Genişlik, yükseklik, yüzde, çözünürlük yoğunluğu ve bit derinliği; en-boy oranı korunarak ya da sabit bir çerçeveye oturtularak. Ürün kartları, profil fotoğrafları ve bannerlar ilk yüklemeden itibaren tek tip çıkar.
- **Tek orijinal, istenen her boyut.** `ImageUtils.Get` saklanan görseli %50, 320×180, `16/9` ya da tam kare olarak sunar. Küçük resim üreten işler, boyutlandırma servisleri ve aynı görselin kopyaları projeden tamamen çıkar.
- **Stream üzerinde işleme, daha az bellek ve gecikme.** Görsel gelen akış üzerinde dönüştürülür ve doğrudan yüklenir; sunucu geçici dosya tutmaz, veriyi ikinci kez okumaz.
- **Geri alınabilen değişiklikler.** `Update` önceki sürümü `updated/` altında arşivler, `Delete` nesneyi `deleted/` altına taşır, `Remove` kalıcı olarak siler. Yanlış bir değişiklik tek adımda geri alınır.
- **Temiz ve güvenli dosya adları.** Türkçe ve özel karakterler dönüştürülür, uzun adlar 80 karaktere kısaltılır, uzantı her zaman korunur. Her nesne URL'de sorunsuz kullanılan bir anahtar kazanır.
- **Her S3 hedefi ve dosya sunucusu.** Kendi sunucunuzdaki MinIO, S3 uyumlu herhangi bir servis ya da aynı çağrılarla yerel klasör ve ağ paylaşımı. SSL ve sertifika doğrulaması yapılandırmadan yönetilir.

Menü 4, http://localhost:3349/ adresindeki nesne deposunu açar. Telefondan bir fotoğrafı KB sınırıyla yükleyin, saklanan boyutu orijinaliyle karşılaştırın, ardından %50 ve 16:9 olarak açın. Her düğme ve arkasındaki çağrı [anlatımda](./ObjectStorage/Chd.Gallery.Api/README.tr.md) listelenir.

## Chd.Mongo.Client

[Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client), uygulamanızı tek satırda MongoDB'ye bağlar ve yük altında da hızlı tutar. `AddMongoDB()` `MongoDB` bölümünü okur, bağlantı metnini oluşturur, paylaşılan tek bir `MongoClient` ile `IMongoDatabase` örneğini kaydeder. MongoDB sürücüsü ve sıkıştırma kütüphaneleri pakete dahildir.

**Neden Chd.Mongo.Client**

- **İlk günden canlı ortama hazır bağlantı.** Tek istemci, tek bağlantı havuzu demektir; MongoDB sürücüsünün önerdiği yapı budur. Yoğun trafikte hazır bağlantılar yeniden kullanılır, her istekte istemci açan kodun yarattığı bağlantı fırtınasından veritabanı korunur.
- **Kimlik bilgileri yapılandırmada.** Sunucu, port, kullanıcı, parola ve veritabanı `appsettings` içinden gelir. Aynı derleme her ortamda çalışır, kodda tek bir bağlantı metni yer almaz.
- **Dependency injection için tasarlandı.** `IMongoDatabase`, `Program.cs`'in ilk satırından itibaren container'dadır. Controller ve servisler onu constructor'da ister; testlerde aynı kolaylıkla mock ile değiştirilir.
- **Sürücünün bütün gücü elinizde.** `database.GetCollection<Note>(nameof(Note))` `IMongoCollection<T>` döndürür; filtre, projeksiyon, indeks, transaction ve aggregation resmi dokümantasyonda gösterildiği gibi çalışır. Ekibiniz bildiği her şeyi aynen kullanır.
- **Yeni alan aynı gün canlıda.** Sınıfa bir özellik eklersiniz, belge bir sonraki yazmada onu taşır. Ürün değişiklikleri migration ve kesinti olmadan yayına çıkar.
- **Container dışından da erişim.** Konsol araçları ve eski yardımcı sınıflar gibi statik kodlar aynı paylaşılan bağlantıya `ConnectionManager` üzerinden ulaşır.

Menü 5, http://localhost:3351/ adresindeki not ekranını açar. Bir not kaydedin, düzenleyin ve silin; her çağrı, controller'ın constructor'da aldığı `IMongoDatabase` üzerinde çalışır. Kurulum [not anlatımında](./NoSql/Chd.Notes.Api/README.tr.md) yer alır.

## Chd.Kafka

[Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka), servislerinizin milisaniyeler içinde cevap vermesini sağlar. E-posta, stok güncellemesi, indeksleme ve diğer bütün takip işleri iki kayıtla Kafka topic'ine taşınır; kullanıcı, olay yayınlandığı anda cevabını alır. Confluent.Kafka pakete dahildir, üretici ve tüketici ayarlarını `Kafka` bölümünden okur.

**Neden Chd.Kafka**

- **Cevap süresi tek bir yayın kadar.** `Produce(topic, value)` herhangi bir nesneyi JSON'a çevirip Kafka'ya teslim eder. Zincirdeki en yavaş adım artık ödeme sayfanızın hızını belirlemez.
- **Tüketici tek bir metot.** `AddKafkaConsumer<T>(topic)` tüketiciyi uygulamayla birlikte açılıp kapanan bir arka plan servisi olarak kendi iş parçacığında çalıştırır. Siz yalnızca `OnMessageDelivered` metodunu yazar, iş kuralına odaklanırsınız.
- **Hataya dayanıklı yapı.** Broker hataları `OnErrorOccured` metoduna düşer, tüketici okumaya devam eder. Kısa bir ağ kesintisi akışınızı durdurmaz.
- **Tüketici geldiğinde her olay onu bekler.** Kafka mesajları saklar, yeni bir tüketici en eski mesajdan başlar. İşçiyi API'den sonra yayına alın, sürüm sırasında yeniden başlatın; yayınlanan her şeyi eksiksiz işler.
- **Sıfır serileştirme kodu.** Nesne JSON olarak gider, JSON olarak gelir. Üretici ve tüketici, bakımı gereken özel bir serileştirici olmadan aynı sözleşmeyi paylaşır.

Menü 6, http://localhost:3353/ adresindeki MessageBrokers ekranını açar. Kafka sütunundan bir not gönderin; not, arka plandaki tüketici onu aldığı anda listede belirir. Üretici ve tüketici kurulumu [MessageBrokers anlatımında](./MessageBrokers/Chd.Dispatch.Api/README.tr.md) yer alır.

## Chd.MQ

[Chd.MQ](https://www.nuget.org/packages/Chd.MQ), RabbitMQ'yu tipli, güvenli ve kısa bir API ile kullanmanızı sağlar. Fiş, depo pusulası ya da ertelenmiş dosya işleme tek satırda kuyruğa bırakılır; uygulama cevap verirken iş bir işçide yürür. RabbitMQ.Client pakete dahildir, bağlantı `MQ` bölümünden kurulur.

**Neden Chd.MQ**

- **Hiçbir iş hatada kaybolmaz.** `ConsumerBase<T>` mesajı ancak kodunuz başarıyla bittiğinde onaylar. İşlem hata verirse mesaj kuyruğa geri döner ve yeniden denenir. Fiş yazılırken çöken bir işçi, fişi bir sonraki denemeye bırakır.
- **Baştan sona kendi tipleriniz.** `Producer<T>` nesneyi yayınlar, `ReceiveAction` onu `T` olarak alır. Kanal, byte dizisi ve JSON dönüşümü kütüphanenin içinde kalır.
- **Tek satırda gönderim.** `MQUtils.Send(value)` hiçbir kayıt gerektirmeden varsayılan kuyruğa yayınlar; yeni bir servisteki ilk iş için idealdir.
- **Broker'ın kabulünü anında bilirsiniz.** `SendMessage` mesaj kabul edildiğinde `true` döndürür; API kullanıcıya hemen onay verir ya da alternatif yola geçer.
- **Kuyruk ve exchange sizin elinizde.** Kuyruğu her çağrıda adlandırır ya da bir exchange üzerinden yayınlarsınız; başarısız gönderimde yeniden deneme de açılabilir.
- **Yüksek hacme hazır.** `AddMQ()` asenkron tüketici dağıtımını açar; işçiler mesajları baştan sona asenkron kodla işler.

Menü 6, http://localhost:3353/ adresindeki MessageBrokers ekranını açar. Aynı notu Kafka ve RabbitMQ üzerinden gönderin. Her sütun, ilgili broker'ın tüketicisi notu aldığında dolar; ekran gerçek teslimi gösterir. Üç gönderim yolu [MessageBrokers anlatımında](./MessageBrokers/Chd.Dispatch.Api/README.tr.md) yer alır.

## Chd.Web.Socket

[Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket), tek kayıtla bütün ekranlarınızı canlı hale getirir. Sipariş panosu, destek masası ve fiyat ekranı değişikliği oluştuğu anda gösterir; sunucu da yeni bir bilgi olduğunda bağlı her istemciye kendisi ulaşır. websocket-sharp pakete dahildir, soket sunucusu API'nin yanında kendi portunda çalışır.

**Neden Chd.Web.Socket**

- **Anlık güncelleme, çok daha az trafik.** Her istemci için açık tek bir bağlantı, periyodik yenilemenin yerini alır. Sunucu binlerce "yeni bir şey var mı?" isteğinden kurtulur, kullanıcı değişikliği gerçek zamanlı görür.
- **Tek satırda gerçek zamanlı sunucu.** `AddWebSocketServices<T>()` `WebSocketConfig` bölümünü (adres, port, uç nokta) okur ve uygulamayla birlikte başlar. El sıkışma, oturumlar ve çerçeveleme sizin yerinize yönetilir.
- **Her ekranda aynı gerçek.** Her mesaj, gönderen dahil bağlı tüm istemcilere yayınlanır. Kullanıcının kendi ekranında gördüğü satır, herkese ulaşan satırın ta kendisidir.
- **Backend'in her yerinden bildirim.** `WebSocketClient` enjekte edilir, `BroadcastMessage` bir controller'dan, arka plan işinden ya da kuyruk tüketicisinden çağrılır. Fiyat değişikliği ya da yeni sipariş, bütün ekranlara aynı anda düşer.
- **Kimin çevrimiçi olduğunu bilirsiniz.** Her istemci bir `token` ile bağlanır; `OnOpen`, `OnMessage` ve `OnClose` ile çevrimiçi listesi, denetim kaydı ya da oda yapısı kurmak için bütün yaşam döngüsü elinizdedir.
- **Her istemcinin konuşabildiği sözleşme.** Mesajlar sade `{ ClientId, Data }` JSON'udur; tarayıcı, mobil ve masaüstü istemciler için hazırdır.

Menü 7, http://localhost:3355/ adresindeki odayı açar; soket `ws://localhost:6502/room`. Ada ve Can'ı bağlayın, bir masadan gönderin ve satırın iki masaya da ulaştığını görün. Ardından API'den duyuru yapın. Docker gerekmez. Ekran [oda anlatımında](./Socket/Chd.Room.Api/README.tr.md) açıklanır.

## Chd.ElasticSearch

[Chd.ElasticSearch](https://www.nuget.org/packages/Chd.ElasticSearch), tam metin arama motorunu uygulamanızın içine yerleştirir. Elasticsearch tarzı aramanın arkasındaki motor olan Lucene.Net; analizörleri ve sorgu ayrıştırıcısıyla birlikte pakete dahildir. İndeks diskte bir klasörde durur; arama için küme, JVM, container ya da aylık fatura gerekmez.

Kurulum bir klasör yolundan ibarettir. `new Indexer(path)` yapılandırmanın tamamıdır; ardından indeksi yazmak da aramak da tek çağrıdır.

**Neden Chd.ElasticSearch**

- **Sıfır altyapı.** Motor uygulamanızın sürecinde çalışır, indeks bir klasördür. Uygulamayı yayına aldığınızda arama da onunla birlikte gelir; sunucuda, masaüstünde ya da tek bir container'da.
- **Her sınıf olduğu gibi indekslenir.** `WriteIndex(items, deleteAll)` her public özelliği aranabilir ve saklanan bir alana dönüştürür. Başına `_` konan özellik birebir eşleşen anahtar olarak tutulur. Eşleme dosyası, şema ya da attribute gerekmez.
- **Tek satırda tipli arama.** `Search<BookPage>(text, page => page.Text)` alanı lambda ile belirtir; özelliğin adı değişirse derleme hatası alırsınız, sessizce boş sonuç dönmez.
- **Gösterime hazır sonuçlar.** Her eşleşme, saklanan tüm alanlarıyla ve skoruyla gelir. Sonuç listesi doğrudan indeksten çizilir, veritabanına ikinci kez gidilmez.
- **Türkçe ve İngilizce hazır.** `WriteIndex` ve `Search` çağrılarına `SearchLanguage.Turkish` verdiğinizde indeks Türkçe kurallarla küçük harfe çevirir: `ilim` araması *İlim*, `ışık` araması *Işık* kelimesini bulur; *ve*, *bir* gibi kelimeler indekse girmez. `SearchLanguage.English` İngilizce sık kelimeleri ayıklar. Dil parametresi bir overload'dur; mevcut çağrılar aynen çalışır.
- **Kelimenin çekimleri kendiliğinden bulunur.** Her arama kelimenin başından eşleşir; `namaz` araması *namazı*, *namazını* ve *namazda* kelimelerini de bulur.
- **Kullanıcı girdisine karşı güvenli.** Arama metni sorgu ayrıştırıcısına ulaşmadan önce kaçışlanır; kullanıcının yazdığı tırnak, iki nokta ya da parantez sorguyu bozmaz.
- **Baştan kur ya da üzerine ekle.** `deleteAll: true` indeksi sıfırdan kurar, `false` yeni kayıtları mevcut indekse ekler. Büyük kaynaklar parça parça ve ilerleme göstererek indekslenir.
- **Yeniden başlatmada kaybolmaz.** İndeks diskte kalır; uygulama yeniden açıldığı anda arama hazırdır.

Menü 8, http://localhost:3357/ adresindeki kitap aramayı açar. Türkçe ve İngilizce, 6.500'den fazla sayfa ve 66.000'den fazla hadis içeren on beş külliyatı indeksleyin, arama dilini seçin, ardından bir kelime arayıp sayfalar arasında gezinin. Her düğme ve arkasındaki çağrı [kitap arama anlatımında](./Search/Chd.Books.Api/README.tr.md) yer alır.

## Chd.MQTT

[Chd.MQTT](https://www.nuget.org/packages/Chd.MQTT), küçük bir MQTT broker'ını uygulamanızın içine yerleştirir. MQTTnet pakete dahildir. Sensör bir okuma yayınlar, aynı süreçteki bir işleyici onu alır. Kurulacak bir Mosquitto, yaşatılacak bir container ya da ayrıca yayına alınacak bir servis yoktur.

Kurulum, `appsettings.json` içindeki `MQTT` bölümüdür: adres, port, kullanıcı adı, parola. Kayıt tek satırdır.

**Neden Chd.MQTT**

- **Broker uygulama ile birlikte gelir.** `AddMQTTServer<ClimateHandler, MQTTServerServiceBase>("sensors/room")` broker'ı yapılandırmadaki portta başlatır ve o konuya abone olur. Uygulamayı yayına aldığınızda broker da onunla birlikte gelir.
- **Okuma tek metotta elinize ulaşır.** `MQTTClientServiceBase` sınıfından türetin. İşleyici konuyla oluşturulur; o konudaki her mesajın içeriği `ApplicationMessageReceivedAsync` metoduna gelir.
- **Kimlik bilgileri yapılandırmada durur.** Adres, port, kullanıcı adı ve parola `appsettings.json` dosyasından okunur. Sensör, broker'ın denetlediği aynı değerlerle bağlanır.
- **İsteyen her cihaz yayınlayabilir.** Konuyu bilen bir sensör, ikinci bir servis ya da bir MQTT masaüstü istemcisi aynı işleyiciyi besleyebilir.
- **Gönderim sıklığı cihaza aittir.** Simülatör kendi sayacında yayınlar. Sıklığı değiştirmek broker'ı ya da aboneyi yeniden başlatmaz.

Menü 9, http://localhost:3359/ adresindeki iklim sensörünü açar. Bir oda sensörü 5 saniyede bir sıcaklık ve nem yayınlar. Termometrenin ve nem damlasının güncellenişini izleyin, aynı sayıları yazıda okuyun ve aralığı değiştirin. Her çağrı [iklim sensörü anlatımında](./Mqtt/Chd.Climate.Api/README.tr.md) yer alır.

## Chd.Security

[Chd.Security](https://www.nuget.org/packages/Chd.Security), JWT'yi tek kayıtla açar. Kimlik API'si kullanıcıyı `service_authorization_db` içinde bulur ve `BuildToken` çağırır. Role, token üzerindeki bir claim'dir. Ofis ekranı bu token'ı geri gönderir ve üzerindeki rolleri okur.

`Jwt` bölümü anahtarı, issuer'ı ve audience'ı tutar. `UseJwtTokenAuthorization` onu okur. Kimlik API'si ile ofis API'si aynı bölümü paylaşır; ofis API'si, kimlik API'sinin imzaladığı token'ı kabul eder.

```csharp
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
```

`AddMigration` ilk açılışta kimlik migration'larını uygular ve `admin`, `selman`, `selim`, `taha` ile `munibe` hesaplarını, Orders, Payroll, Supplies, Notices ve Reader rollerini ve `Office` uygulamasını yazar.

Menü 10, http://localhost:3365/ adresindeki tabloları açar. http://localhost:3363/ adresindeki ofis ekranında `taha` / `taha`, uygulama `Office` ile girip bir malzeme satırı ekleyin. `selman` / `selman` ile girince diğer sayfalar kapalı kalır. Chd Identity Server'da bir rol ekleyip yeniden girin. Her çağrı [Chd Identity Server anlatımında](./Security/Chd.Identity.Api/README.tr.md) yer alır.

## Lisans

MIT. Ayrıntı için [LICENSE](LICENSE) dosyasına bakın.
