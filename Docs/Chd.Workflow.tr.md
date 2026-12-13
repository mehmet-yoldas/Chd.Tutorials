# Chd.Workflow: yönlendirme kuralını koddan çıkarın

## İçindekiler

- [Designerdan workflow tanımlama](#designerdan-workflow-tanimlama)
- [Sıfırdan ağaç](#sifirdan-agac)
- [Çizgiye basınca kural](#cizgiye-basinca-kural)
- [Parantez](#parantez)
- [Flow'da okumak](#flowda-okumak)
- [Paket neyi yönetir?](#paket-neyi-yonetir)
- [Neden yalnızca kodu kısaltmak değil?](#neden-yalnizca-kodu-kisaltmak-degil)
- [Uygulama ile iş akışının görev paylaşımı](#uygulama-ile-is-akisinin-gorev-paylasimi)
- [Akışı arayüzden değiştirmek](#akisi-arayuzden-degistirmek)
- [Bir eylem nasıl ilerler?](#bir-eylem-nasil-ilerler)
- [Önce ve sonra: kod farkı](#once-ve-sonra-kod-farki)
- [Before / After demolarını çalıştırın](#before-after-demolarini-calistirin)

Satın alma onayının ilk halinde birkaç koşul yeterli olabilir. Sürece tutar eşikleri, departmanlar, ürün kategorileri ve istisnalar eklendikçe sıradaki onaycıyı belirleyen kararlar servis kodunda büyür. Aynı kararlar geçmiş notlarında ve ekranda da tekrarlandığında, tek bir kural değişikliği birden fazla yeri güncellemeyi, yolları yeniden sınamayı ve yeni sürüm yayımlamayı gerektirir.

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow), **talebin hangi adımda devam edeceğini belirleyen geçişleri ve koşulları** saklanan bir iş akışı tanımında toplar. Yetkili kullanıcı mevcut akışı Designer'da görür ve koşullarını değiştirebilir. Uygulama talep verisini, doğrulamaları ve işi gerçekten yapan kodu çalıştırmaya devam eder. Böylece süreçteki yönlendirme kuralı değiştiğinde C# dallarını ve aynı kararın kopyalarını tek tek düzenlemek gerekmez.

Farkı görmek için `Chd.Tutorials.Launcher`'ı başlatın. Menüde **2. Workflow Before Implementing Demo** kod içindeki `Route` kararlarını, **3. Workflow After Implementing Demo** ise veritabanındaki iş akışı tanımını kullanır. After uygulamasında **General Manager** rolünü seçip **Designer** sekmesinde **Flow** görünümünü açın. Adresler ve veritabanı gereksinimleri aşağıdaki tabloda.

Aynı senaryonun kod farkı [satın alma Before/After incelemesinde](./Chd.Workflow.Purchasing.tr.md) gösterilmiştir.

<a id="designerdan-workflow-tanimlama"></a>

## Designerdan workflow tanımlama

Menü **3** ekranı `http://localhost:3339` adresinde açar. Rolü **General Manager** yapın, **Designer** sekmesine geçin, **Flow** düğmesini seçin. Düğme mor kalır. Ekrandaki yazılar İngilizcedir.

İş akışı kutulardan ve oklardan kurulur. Kutu bir adımdır. Ok, o adımda yapılan bir eylemin hangi kutuya gideceğini söyler. Çizginin üstünde eylem adı ve ikon durmaz. Çizginin üzerine gelince kural metni görünür. Çizgiye tıklayınca **Rule builder** açılır ve kural orada yazılır.

Hazır satın alma ağacı Flow'da şöyle durur. Aynı kurmayla sıfırdan da ağaç kurulur.

![Purchase approval akışı Flow görünümünde](./images/designer-flow.png)

<a id="sifirdan-agac"></a>

## Sıfırdan ağaç

Kurulum dört hareketten ibarettir. **Add** ile ağaç gelir. Kutunun üstüne gelince sağ tık menüsü açılır. Çizginin üstüne basılınca kural penceresi açılır. **Save** tanımı yazar.

### 1. Add

**Add** yeni bir tanım açar. Kayıt henüz yoktur. Üstte adın yanında **Unsaved** yazar. **Flow** mor kalır. Ekrana dört kutu gelir:

- Start kutusundan Review kutusuna `submit` oku gider.
- Review kutusundan Approve kutusuna `approve` oku gider.
- Review kutusundan Reject kutusuna `reject` oku gider.

![Add ile gelen ağaç. Flow seçili, kayıt henüz yok.](./images/designer-new-tree.png)

Üstteki ad kutusuna işin adını yazın. Örnek: `İzin onayı`. Tuvalin üstündeki satır üç hareketi yazar: alttaki tutamaçtan çizgi çekin, sağ tıkla özellikleri açın, çift tıklayınca adı değiştirin.

### 2. Kutunun üstüne gelince sağ tık

İmleci kutunun üstüne getirin. Kutunun adı belirir. Kutunun altındaki mor yuvarlak, okun çekildiği tutamaçtır.

Kutunun üstündeyken üç tıklama vardır:

| Tıklama | Ne olur |
|---|---|
| Bir kez | Kutu seçilir. Oklar yerinde kalır. |
| Çift | Ad yazılır. Review kutusunu Departman yöneticisi, Approve kutusunu Approved yapabilirsiniz. |
| Sağ | Özellik menüsü açılır. |

Review kutusunun üstüne gelip sağ tıklayınca menü kutunun yanında açılır.

![Kutunun üstünde sağ tık. Geçişler, yeni kutu, rol.](./images/designer-node-menu.png)

Menü yukarıdan aşağı şöyledir:

- **TRANSITIONS.** Bu kutudan çıkan oklar. Her satırda eylem, gittiği kutu ve **Rule Condition** vardır. İkiden fazla okta liste 2,5 satır gösterir, gerisi o kutunun içinde kayar. Review'da iki ok vardır: `approve` Approve kutusuna, `reject` Reject kutusuna gider. İkisinin de kuralı yoktur, satırda **Rule: none** yazar.
- **Choose node action.** Bu adımın formu açılınca doldurulacak değerlerin kaynağı. Geçiş okuyla karışmaz.
- **ADD CHILD NODE.** Yeni kutu ve bu kutudan oraya ok ekler. Approve ve Reject Review'da olduğu için o iki düğme listede yoktur. Kalanlar Pending, Submit, Cancel ve **Custom...** durur. Custom... için State name yazılır.
- **Roles / groups.** Bu adımda işlemi kim yapar.
- **Form.** Bu adımda doldurulan alanlar. Kural satırındaki alan adları buradan gelir.
- **Rename Node** adı değiştirir. **Delete** kutuyu siler.

Menünün dışı tıklanınca menü kapanır.

Var olan iki kutuyu bağlamak için kaynak kutunun altındaki tutamaçtan çizgi çekilip hedef kutuya bırakılır. Bir hedefin yolu varsa ikinci tutamaç aynı kutuya çizilmez. İkinci koşul, o okun kural penceresine yeni parantez olarak yazılır.

### 3. Çizginin üstüne basınca kural penceresi

İmleci çizginin üstüne getirin. Kural yazılıysa metni belirir. Yeni okta kural yoktur.

Çizgiye basın. **Rule builder** açılır. Ağacın üstüne gelir. Başlıkta hangi ok olduğu yazar. Review'dan Approve'a giden çizgide **Transition: approve** yazar. Kural boştur. Alan seçilmemiştir.

![Approve çizgisine basılınca açılan boş kural penceresi.](./images/designer-line-click.png)

Pencerenin parçaları şunlardır:

- **Select rule...** Hazır bir kural handler seçer. Koşul satırlarından ayrıdır. Boş bırakılabilir.
- Parantez bir koşul kümesidir. İçindeki ilk satır alan, operatör ve değerdir. **Select field...** alanı seçer. Yanındaki kutu operatördür: `==`, `!=`, `<`, `>`, `<=`, `>=`.
- **+ AND** aynı paranteze satır ekler. Satırların hepsi doğru olmalıdır.
- **+ OR** aynı paranteze satır ekler. Satırlardan biri doğru olsa yeter.
- **+ ( OR )** ikinci parantezi açar. Önceki küme veya bu küme doğruysa ok geçerlidir.
- **+ ( AND )** ikinci parantezi açar. İki küme de doğru olmalıdır.
- **Done** veya Escape pencereyi kapatır. Yazdığınız kural okun üzerinde durur.
- **Save** bütün tanımı veritabanına yazar.

Aynı pencere ikinci yoldan da açılır. Kutunun üstüne gelip sağ tıklayın, geçiş satırındaki **Rule Condition** düğmesine basın.

Satır boşsa ok her zaman geçerlidir. Aynı eylemde birden çok ok varsa motor üstten alta dener ve koşulu tutan ilk oku seçer. Koşulsuz oku en alta koyun. Yazı değerleri tırnak içinde durur: `department == 'Sales'`. Sayı ve `true` / `false` tırnaksız yazılır.

**Save** tanımı veritabanına yazar. Yeni talepler bu tanımı kullanır. Daha önce açılmış talepler başladıkları kopyayla yürür. Add ile açılan ağaç, Save basılmadan listede kalmaz.

<a id="cizgiye-basinca-kural"></a>

## Çizgiye basınca kural

Yeni ağaçta pencere boş açılır. Satın alma tanımında aynı pencere dolu gelir. Department manager kutusundan Approved kutusuna giden `approve` çizgisine basın. İki parantez hazırdır. İlk parantez Sales kümesidir.

![Rule builder. İlk parantez ve AND satırları.](./images/designer-rule-builder.png)

Penceredeki her satır üç parçadır: alan, operatör, değer. Operatörler `==`, `!=`, `<`, `>`, `<=`, `>=` şeklindedir. Yazı değerleri tırnak içinde durur: `department == 'Sales'`. Sayı ve `true` / `false` tırnaksız yazılır: `amount < 15000`, `isUrgent == false`.

Satır boşsa ok her zaman geçerlidir. Aynı eylemde birden çok ok varsa motor listedeki sırayla dener ve koşulu tutan ilk oku seçer. Koşulu dar olan ok üstte, koşulsuz ok altta durur.

**Clear** kuralı siler. Pencerenin altındaki yeşil satır, kayda girecek metindir. Pencerenin dışına tıklamak veya Escape pencereyi kapatır. **Save** bütün tanımı yazar.

<a id="parantez"></a>

## Parantez

Parantez bir koşul kümesidir. Kümenin içindeki satırlar birlikte okunur. İki küme tek okun üstünde birleşir. Aynı hedefe iki ok çizmek gerekmez.

Kümenin içinde:

- **+ AND** satır ekler. Kümedeki satırların hepsi doğru olmalıdır.
- **+ OR** satır ekler. Kümedeki satırlardan biri doğru olsa yeter.

Kümelerin arasında:

- **+ ( OR )** yeni parantez açar. Önceki küme veya bu küme doğruysa ok geçerlidir.
- **+ ( AND )** yeni parantez açar. Önceki küme de bu küme de doğru olmalıdır.
- İki parantezin arasındaki **OR / AND** kutusu sonradan değiştirilebilir.

Departman yöneticisinin küçük talebi bitirmesi bu düzendedir. Sales ve 15.000 altı, yerel ve acil olmayan talep Approved'a gider. Sales olmayan departmanda sınır 10.000'dir. Approved'a giden `approve` çizgisine tıklayın.

İlk paranteze sırayla yazın. Her yeni satır **+ AND** ile gelir.

```text
department == 'Sales'
amount < 15000
isInternational == false
isUrgent == false
```

**+ ( OR )** ile ikinci parantezi açın. Onun içine de **+ AND** ile şunları yazın.

```text
department != 'Sales'
amount < 10000
isInternational == false
isUrgent == false
```

Pencerenin altı ikinci parantezi, kümeler arasındaki **OR** kutusunu, **+ ( OR )** ve **+ ( AND )** düğmelerini ve yeşil önizlemeyi gösterir.

![İkinci parantez, küme düğmeleri ve yeşil önizleme.](./images/designer-rule-groups.png)

Yeşil satır şöyle durur. Bu tek ok, iki kümeden biri tutunca Approved'a gider.

```text
(department == 'Sales' AND amount < 15000 AND isInternational == false AND isUrgent == false)
OR
(department != 'Sales' AND amount < 10000 AND isInternational == false AND isUrgent == false)
```

IT alımı aynı pencereyle kurulur. Purchase request kutusundan IT security kutusuna giden `submit` çizgisine tıklayın. Talep IT kategorisindedir ve tutar 15.000 ya da üzeridir, veya alım uluslararasıdır.

İlk parantez tek satırdır: `category == 'IT'`. **+ ( AND )** ikinci parantezi açar. İçine `amount >= 15000` yazın, **+ OR** ile `isInternational == true` ekleyin.

```text
(category == 'IT')
AND
(amount >= 15000 OR isInternational == true)
```

Tek koşulda ikinci parantez açılmaz. 50.000 ve üzeri genel müdüre giden `submit` okunda yalnız `amount >= 50000` vardır.

Before'da bu üç karar `Route` içindedir. After'da aynı metin, çizgiye basınca açılan kuraldır.

<a id="flowda-okumak"></a>

## Flow'da okumak

Flow adımları soldan sağa dizer. Start soldadır. Aynı derinlikteki adımlar alt alta durur. Satın alma tanımında Finance, Department manager, General manager ve IT security bir kolondadır. Approved, Compliance, Rejected ve Revision bir sonraki kolondadır. İleri giden ok sağa doğru düz gider. Geri dönen ok, diyagramın altından kesik çizgiyle sola döner. Aynı kolondaki kutular arasında ok yukarı veya aşağı iner.

Kutunun sağ üstündeki sayı, o adımdan çıkan ok adedidir. Department manager üzerinde 6 yazar. Hangi okun nereye gittiği çizginin ucundan okunur. Eylem adı ve kural, çizgiye tıklanınca açılan pencerededir.

<a id="paket-neyi-yonetir"></a>

## Paket neyi yönetir?

Chd.Workflow iki ayrı şeyi saklar:

- **İş akışı tanımı:** Designer'da belirlenen adımları, geçişleri, koşulları ve rolleri içerir.
- **Talep örneği:** Talep açıldığı sıradaki tanımın bir kopyasını taşır.

Bu nedenle Designer'da yapılan değişiklikler yeni taleplere uygulanır; devam eden talepler başladıkları tanım kopyasıyla ilerler.

Bir süreç örneği şöyledir:

```text
Başvurulan talep
  -> Departman yöneticisi
  -> IT güvenlik
  -> Finans
  -> Uyum
  -> Genel müdür
  -> Tamamlandı
```

Düğüm sürecin bir adımını, geçiş ise bir eylemi temsil eder. Geçiş koşulu, talebin hangi adıma ilerleyeceğini belirler. `submit`, `approve`, `reject` ve `revise` motorun tanıdığı eylem adlarıdır.

<a id="neden-yalnizca-kodu-kisaltmak-degil"></a>

## Neden yalnızca kodu kısaltmak değil?

Satın alma Before uygulamasında `Route`, talebin mevcut durumuna ve alanlarına bakarak sonraki durumu seçer. `Explain` benzer koşulları geçmiş notu için yeniden kurar. Ekran da durum ve rolleri yorumlar. Eşik ya da öncelik değiştiğinde geliştirici kararın geçtiği her yeri bulmalı, aynı kuralı tutarlı biçimde güncellemeli ve etkilenen yolları sınamalıdır.

After uygulamasında servis eylemi ve talep verisini `TransitionAsync` metoduna verir; hedef durumu C# içinde hesaplamaz. Workflow motoru kaydedilmiş tanımdaki geçişleri değerlendirir ve uygun adımı seçer. Böylece yönlendirme kararı tek bir tanımda tutulur; yetkili kullanıcı var olan adımları ve koşulları Designer'dan değiştirebilir. Değişiklik yalnızca bu tanımlı yönlendirmeyle sınırlıysa kodu derleyip yeni uygulama sürümü yayımlamak gerekmez.

Bu, iş katmanının tamamını arayüze taşımak değildir. Talep doğrulama, veritabanına yazma, ödeme ve diğer yan etkiler uygulama kodunda kalır. Designer, uygulamanın tanıttığı alan ve eylemler arasında **hangi adımın hangi koşulda izleneceğini** düzenler; yeni bir iş yeteneği veya entegrasyon eklemez. Süreç sabit ve dallanmıyorsa enum daha yalın olabilir.

<a id="uygulama-ile-is-akisinin-gorev-paylasimi"></a>

## Uygulama ile iş akışının görev paylaşımı

Uygulama `submit`, `approve` veya `reject` gibi eylemleri ve karar için gereken talep alanlarını motora gönderir. Motor rol yetkisini kontrol eder, kayıtlı koşulları değerlendirir ve hedef adımı seçer. Handler talebi ve işlem geçmişini veritabanına yazar. Designer ise sürecin adımlarını ve bu adımlar arasındaki mevcut geçişleri düzenler.

```text
Uygulama  -> eylemi ve talep verisini gönderir
İş akışı  -> koşula göre sıradaki adımı seçer
Handler   -> talebi ve işlem geçmişini kaydeder
Designer  -> adımları ve geçiş koşullarını düzenler
```

`[WorkflowAction]`, iş akışı için yazılan eylemleri; `[WorkflowLegacyAction]` ise var olan bir metodu Designer'da seçilebilir hale getirmeyi sağlar. Her iki durumda da kayıt, ödeme ve benzeri yan etkiler uygulama kodundadır. Motorun seçtiği hedefi servis içinde ikinci bir koşul ağacıyla yeniden hesaplamazsınız.

Talep açıldığı anda iş akışı tanımının kopyası (`DefinitionSnapshot`) oluşturulur. Sonradan Designer'da yapılan değişiklik yeni taleplere uygulanır; açık talepler başladıkları tanım kopyasıyla ilerler. Arayüzde akış tasarımcısı, gelen kutusu ve işlem ekranı için [qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react) bileşenleri kullanılabilir.

Bu yaklaşım; sonraki adımın tutara, departmana, role, kategoriye veya istisnaya bağlı olduğu ve süreç kurallarının iş tarafınca da takip edilmesi gerektiği durumlarda yararlıdır. Akışın sabit ve dallanmayan birkaç durumdan ibaret olduğu yerde enum daha basit bir seçimdir.

<a id="akisi-arayuzden-degistirmek"></a>

## Akışı arayüzden değiştirmek

Menü 3'te **General Manager** rolüyle **Designer**'ı açın. Purchase request kutusundan IT security kutusuna giden çizgiye tıklayın. **Rule builder** içinde `15000` değerini `20000` yapıp **Save** düğmesine basın. Değişiklik veritabanındaki iş akışı tanımına kaydedilir ve yeni talepler bu kuralı kullanır. Açık talepler başladıkları `DefinitionSnapshot` ile devam eder.

Bu düzenleme yeni bir iş alanı eklemez, ödeme veya veri doğrulaması gibi yan etkileri değiştirmez. Sadece Designer'da tanımlanmış olan adım sırasını ve geçiş koşulunu değiştirir. Uygulama tarafında yeni bir alan, entegrasyon veya handler davranışı gerekiyorsa geliştirici kodu yine günceller.

<a id="bir-eylem-nasil-ilerler"></a>

## Bir eylem nasıl ilerler?

`TransitionAsync` çağrısında motor, mevcut düğümün `AllowedRoles` değerini kontrol eder; istenen action için `Order` sırasındaki geçiş koşullarını değerlendirir ve uygun ilk geçişi seçer. Guard ve action handler çalıştıktan sonra instance hedef düğüme taşınır ve geçmiş kaydı oluşur. Hiçbir koşul karşılanmıyorsa geçiş reddedilir.

<a id="once-ve-sonra-kod-farki"></a>

## Önce ve sonra: kod farkı

Önceki uygulamada sıradaki adımı `Route` belirler; `Explain` benzer koşulları geçmiş notu için yeniden kurar. Sonraki uygulamada `Act` eylemi motora gönderir; mevcut `Submit`, `Approve`, `Reject` ve `Revise` metotlarına yalnızca `[WorkflowLegacyAction]` eklenir; imzaları değişmeden doğrudan Designer'a bağlanır. `Act`, motorun vardığı düğümden yeni durumu ve işlem geçmişi satırını yazar; `PurchaseApprovalService.cs` 275 satırdan 253 satıra iner. İş kuralları ortadan kalkmaz; yönlendirme, uygulama kodu yerine düzenlenebilir iş akışı tanımında tutulur.

Kodun Before/After farkı: [Satın alma akışının karşılaştırması](./Chd.Workflow.Purchasing.tr.md).

<a id="before-after-demolarini-calistirin"></a>

## Before / After demolarını çalıştırın

Visual Studio'da `Chd.Tutorials.Launcher`'ı başlangıç projesi yapıp F5'e basın. Aynı satın alma uygulamasının iki sürümü menüde ayrı seçeneklerdir:

| Menü | Ekran | API | Akış kararı |
|---|---|---|---|
| **2. Workflow Before Implementing Demo** | http://localhost:3337/ | http://localhost:3336/ | `Route` içindeki C# koşulları |
| **3. Workflow After Implementing Demo** | http://localhost:3339/ | http://localhost:3338/ | PostgreSQL'de saklanan workflow tanımı |

Before SQLite kullanır ve Docker gerektirmez. After için Docker Desktop gerekir; launcher PostgreSQL'i ve `chd_purchasing_workflow` veritabanını hazırlar. After'da **General Manager** rolünü seçin, **Designer** sekmesini açıp satın alma düğümünden çıkan bir okun koşulunu değiştirin. Kaydettikten sonra değişikliği yeni bir taleple deneyin.
