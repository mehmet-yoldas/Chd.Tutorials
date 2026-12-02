# Chd.Workflow: yönlendirme kuralını koddan çıkarın

Satın alma onayının ilk halinde birkaç koşul yeterli olabilir. Sürece tutar eşikleri, departmanlar, ürün kategorileri ve istisnalar eklendikçe sıradaki onaycıyı belirleyen kararlar servis kodunda büyür. Aynı kararlar geçmiş notlarında ve ekranda da tekrarlandığında, tek bir kural değişikliği birden fazla yeri güncellemeyi, yolları yeniden sınamayı ve yeni sürüm yayımlamayı gerektirir.

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow), **talebin hangi adımda devam edeceğini belirleyen geçişleri ve koşulları** saklanan bir iş akışı tanımında toplar. Yetkili kullanıcı mevcut akışı Designer'da görür ve koşullarını değiştirebilir. Uygulama talep verisini, doğrulamaları ve işi gerçekten yapan kodu çalıştırmaya devam eder. Böylece süreçteki yönlendirme kuralı değiştiğinde C# dallarını ve aynı kararın kopyalarını tek tek düzenlemek gerekmez.

Farkı görmek için `Chd.Demo.Launcher`'ı başlatın. Menüde **3. Workflow Before Implementing Demo** kod içindeki `Route` kararlarını, **4. Workflow After Implementing Demo** ise veritabanındaki iş akışı tanımını kullanır. After uygulamasında **General Manager** rolünü seçip **Designer** sekmesinde bir geçiş koşulunu değiştirin. Adresler ve veritabanı gereksinimleri aşağıdaki tabloda.

Aynı senaryonun kod farkı [satın alma Before/After incelemesinde](./Chd.Workflow.Purchasing.tr.md) gösterilmiştir.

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

## Neden yalnızca kodu kısaltmak değil?

Satın alma Before uygulamasında `Route`, talebin mevcut durumuna ve alanlarına bakarak sonraki durumu seçer. `Explain` benzer koşulları geçmiş notu için yeniden kurar. Ekran da durum ve rolleri yorumlar. Eşik ya da öncelik değiştiğinde geliştirici kararın geçtiği her yeri bulmalı, aynı kuralı tutarlı biçimde güncellemeli ve etkilenen yolları sınamalıdır.

After uygulamasında servis eylemi ve talep verisini `TransitionAsync` metoduna verir; hedef durumu C# içinde hesaplamaz. Workflow motoru kaydedilmiş tanımdaki geçişleri değerlendirir ve uygun adımı seçer. Böylece yönlendirme kararı tek bir tanımda tutulur; yetkili kullanıcı var olan adımları ve koşulları Designer'dan değiştirebilir. Değişiklik yalnızca bu tanımlı yönlendirmeyle sınırlıysa kodu derleyip yeni uygulama sürümü yayımlamak gerekmez.

Bu, iş katmanının tamamını arayüze taşımak değildir. Talep doğrulama, veritabanına yazma, ödeme ve diğer yan etkiler uygulama kodunda kalır. Designer, uygulamanın tanıttığı alan ve eylemler arasında **hangi adımın hangi koşulda izleneceğini** düzenler; yeni bir iş yeteneği veya entegrasyon eklemez. Süreç sabit ve dallanmıyorsa enum daha yalın olabilir.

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

## Akışı arayüzden değiştirmek

Menü 4'te **General Manager** rolüyle **Designer**'ı açın ve satın alma adımından çıkan geçişlerden birini seçin. Örneğin IT kategorisi için 15.000 TL olan eşiği 20.000 TL yapıp `Save` düğmesine basın. Değişiklik veritabanındaki iş akışı tanımına kaydedilir ve yeni talepler bu kuralı kullanır. Açık talepler başladıkları `DefinitionSnapshot` ile devam eder.

Bu düzenleme yeni bir iş alanı eklemez, ödeme veya veri doğrulaması gibi yan etkileri değiştirmez. Sadece Designer'da tanımlanmış olan adım sırasını ve geçiş koşulunu değiştirir. Uygulama tarafında yeni bir alan, entegrasyon veya handler davranışı gerekiyorsa geliştirici kodu yine günceller.

## Bir eylem nasıl ilerler?

`TransitionAsync` çağrısında motor, mevcut düğümün `AllowedRoles` değerini kontrol eder; istenen action için `Order` sırasındaki geçiş koşullarını değerlendirir ve uygun ilk geçişi seçer. Guard ve action handler çalıştıktan sonra instance hedef düğüme taşınır ve geçmiş kaydı oluşur. Hiçbir koşul karşılanmıyorsa geçiş reddedilir.

## Önce ve sonra: kod farkı

Önceki uygulamada sıradaki adımı `Route` belirler; `Explain` benzer koşulları geçmiş notu için yeniden kurar. Sonraki uygulamada servis eylemi motora gönderir, `Record` ise motorun seçtiği `context.TargetNode` değerini kaydeder. İş kuralları ortadan kalkmaz; yönlendirme, uygulama kodu yerine düzenlenebilir iş akışı tanımında tutulur.

Kodun Before/After farkı: [Satın alma akışının karşılaştırması](./Chd.Workflow.Purchasing.tr.md).

## Before / After demolarını çalıştırın

Visual Studio'da `Chd.Demo.Launcher`'ı başlangıç projesi yapıp F5'e basın. Aynı satın alma uygulamasının iki sürümü menüde ayrı seçeneklerdir:

| Menü | Ekran | API | Akış kararı |
|---|---|---|---|
| **3. Workflow Before Implementing Demo** | http://localhost:3337/ | http://localhost:3336/ | `Route` içindeki C# koşulları |
| **4. Workflow After Implementing Demo** | http://localhost:3339/ | http://localhost:3338/ | PostgreSQL'de saklanan workflow tanımı |

Before SQLite kullanır ve Docker gerektirmez. After için Docker Desktop gerekir; launcher PostgreSQL'i ve `chd_purchasing_workflow` veritabanını hazırlar. After'da **General Manager** rolünü seçin, **Designer** sekmesini açıp satın alma düğümünden çıkan bir okun koşulunu değiştirin. Kaydettikten sonra değişikliği yeni bir taleple deneyin.
