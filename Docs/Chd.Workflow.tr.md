# Chd.Workflow

Bu belge, [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) paketinin **neden kullanılacağını**, satın alma senaryosu üzerinden **hangi sorunu çözdüğünü** ve örneğin **nasıl çalıştırılacağını** anlatır.

İlgili sürüm karşılaştırmaları:

- [Satın alma: Before / After](./Chd.Workflow.Purchasing.tr.md)
- [English purchasing comparison](./Chd.Workflow.Purchasing.md)

## Paket neyi yönetir?

Chd.Workflow iki ayrı şeyi saklar:

- **Tanım:** Designer’da çizilen düğümler, geçişler, koşullar ve rollerden oluşur.
- **Instance:** Bir talep oluşturulduğunda tanımın o anki kopyasını taşır.

Bu ayrım sonucu: Designer’da düğüm veya koşul değiştirilirse, zaten yürürlükte olan talepler eski tanım üzerinde devam eder. Yeni talepler güncel tanımı kullanır.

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

Düğüm bir adımı, geçiş bir eylemi, transition’a bağlanan okun koşulu da o adımın hangi sıradaki düğüme geçeceğini belirler. `submit`, `approve`, `reject` ve `revise` gibi adlar motorun taşıdığı işlem adlarıdır.

## Gerçek bir problemde ne değişir?

Gelir, tutar, departman ve yurt dışı bayrağı işin yürüdüğü sırayı belirliyorsa çok sayıda `if` bloğu oluşur. Her yeni eşiğin kodu, geçmiş kaydı, ekran yolu ve raporu ayrıca güncellemesi gerekir.

Bir `if` yeniden sıralandığında veya tutar değiştiğinde derleyici hata vermez. Yanlış sıranın çalışıp çalışmadığını ancak ilgili talep senaryosunu izleyerek anlayabiliriz. Workflow’da politika ağaca taşınır; işin sürecinden sorumlu kişi Designer üzerinden koşulu, rolü veya sıralamayı görünür hale getirir.

Chd.Workflow, basit bir `orderStatus` alanının yerine geçmez. Durum üç-beş sabit değerden ibaretse ve değişmeyecekse daha fazla otomasyon gerektirmeyebilir.

## Motor akış sırasında ne yapar?

Bir talep üzerinde `TransitionAsync` çağrıldığında motor sırayla:

1. Kullanıcının `AllowedRoles` içinde olup olmadığını kontrol eder.
2. Aynı action’ın çıkışlarını `Order` sırasına göre değerlendirir.
3. Koşulu boş olan veya geçerli olan ilk geçişi seçer.
4. Geçişe bağlı guard’ları çalıştırır.
5. Kayıt/handler içinde motorun hedef düğümünü `WorkflowActionContext.TargetNode` üzerinden okur.
6. Instance’ı yeni düğüme taşır ve geçmişe bir satır ekler.

Her geçiş işlem için tek action olmalıdır. “Onayla” düğmenin sonucunu yönetir; hangi düğüme gideceği ağacın geçiş koşullarıyla belirlenir.

Çalışan her talep bir instance’tır. Instance açıldığı andaki tanımın kopyasını taşır. Bu kopya `DefinitionSnapshot`’tır. Üzerinde bulunulan düğüm, form verisi ve geçmiş durur. Designer’da sonradan basılan Save, yoldaki talebi değiştirmez. Yeni talep yeni çizimle açılır.

Ekran [qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react) paketindedir. `TreeDesigner` ağacı çizer. `WorkflowInbox` role düşen işi listeler. `WorkflowRunner` bulunulan düğümün formunu ve eylemlerini açar.

Aynı satın alma ekranının önceki ve sonraki kodu [Türkçe](./Chd.Workflow.Purchasing.tr.md) sayfasındadır.

## Uygulamanın sorumluluğu nerede?

Application katmanı **eylemin ne olduğunu**, motor **eylemin hangi düğüme çıkacağını** ve handler **varılan düğümde neyin kaydedileceğini** bilir.

```text
İş uygulaması: "approve" eylemini çağır
Workflow motoru: geçiş koşulunu değerlendir ve hedef düğümü seç
Handler: talep kaydını hedef düğüme göre güncelle
UI: mevcut düğümün formunu ve izin verilen eylemleri göster
```

Bu ayrım sayesinde bir onay kaydı ayrı bir `if` ile yeniden yazılmaz. `[WorkflowAction]` yeni bir iş adımı için, `[WorkflowLegacyAction]` mevcut metodu tasarımcının action listesine bağlamak için kullanılabilir.

Aynı satın alma eylemi 10.000 TL ve 40.000 TL için farklı düğümlere çıkabilir. Uygulama sadece `approve` adını gönderir; alttaki düğüm tanımdaki okun koşulundan belirlenir.

## Ne zaman kullanılmalı?

Workflow, aşağıdaki dört sorudan biri evet dediğinde önem kazanır:

- Bir sonraki adım tutar, departman, rol, aciliyet veya yurt dışı durumuna göre değişiyor mu?
- Aynı talepte birden fazla kişi veya departman sırayla işlem yapıyor mu?
- Süreç kuralını operasyon veya yönetim sahibi değiştiriyor mu?
- Halihazırdaki talepler eski süreci, yeni talepler yeni süreci kullanmalı mı?

Basit bir üç durumlu kayıt için statik bir enum yeterli olabilir: `Yeni`, `Gönderildi`, `Tamamlandı`. Buna rağmen role göre farklı onaycıların, koşullu dalların veya geçmişe dönük tanım gereksinimlerinin olması durumunda Workflow daha uygun bir araçtır.

## Ne zaman kullanılır

Sonraki adım role, tutara, departmana, kategoriye, aciliyete veya bir istisnaya göre değişiyorsa. Birden fazla kişi onaylıyorsa. Kuralın sahibi kodu okumuyorsa. Yıl içinde yeni bir adım girecekse, bir rol atlanacaksa, bir eşiğin yeri değişecekse.

Tek kişinin elindeki, sapmayan ve sonradan değişmeyecek bir kayıt bir durum alanıyla durur. Chd.Workflow, sıranın kendisinin değişeceği iş içindir. Satın alma, izin ve destek bu iştir.

## Designer’da kararın görünürlüğü

Hard-coded yaklaşımda “IT ve 15.000 TL’nin üstü güvenlikten geçsin” bir `if`’tir. Yönetici satırı okuyamaz; geliştirici koşulu farklı bir commit’e taşır. Sınama, publish ve veritabanı migration’ları beklenir.

Workflow’da aynı karar Designer’daki bir ok üzerinde koşul olarak görünür:

```text
Satın alma -> IT güvenlik
Koşul: category = IT AND (amount >= 15000 OR isInternational)
```

Eşik 15.000’den 20.000’e değişmek için bir `if` açıp derleme yapmak yerine okun koşulu değiştirilir ve `Save` ile kaydedilir. Yeni talepler yeni tanımı kullanır. Save’den önce açılmış talepler kendi `DefinitionSnapshot` kopyasında kalır.

Bu ayrım iki fayda sağlar:

- Politika sahibi süreci teknisyenden bağımsız olarak okuyabilir ve değiştirebilir.
- Mevcut talep hangi sürümde başlamışsa o sürümün kurallarını izler.

Geliştiricinin yine gereken işleri vardır: yeni bir veri alanı eklemek, handler davranışı yazmak, migration veya entegrasyonları sürdürmek. Workflow, tüm koddan kurtulmayı vaat etmez; değişmesi gereken iş kurallarını koddan operasyonel bir tanıma taşır.

## Bir adım

`TransitionAsync` şunları yapar:

1. Bulunulan düğümün `AllowedRoles` listesi kullanıcıya izin vermiyorsa çağrıyı reddeder.
2. O eylemin oklarını `Order` ile sıralar. Koşulu boş olan veya koşulu tutan ilk oku seçer. Boş koşul kalan durumdur, sonda durur. Hiçbiri tutmazsa eylem reddedilir.
3. Seçilen okun `GuardHandlers` listesi çalışır. Çıktı `instance.Data` içine guard’ın adıyla yazılır. Guard geçişi kesebilir veya başka bir hedef düğüm söyleyebilir.
4. `RuleHandler`, `ActionCondition` ve `RuleMappings` hedefi bir kez daha değiştirebilir. Tasarımcı okun koşulunu düzenler, çizgiye ikinci bir koşul kutusu koymaz.
5. `ActionHandler` çalışır. Satın alma demosunda bu, `[WorkflowLegacyAction]` ile işaretlenmiş kayıt metodudur.
6. Bulunulan düğüm hedefe geçer, geçmişe bir satır düşer.

## Satın alma

Menü 3’te `PurchaseApprovalService.Route` sonraki durumu döndürür. `Explain` aynı dalları not için tekrarlar. Detay sayfası yolu sabit bir dizi olarak sayar.

Menü 4’te submit, approve, reject ve revise motordan bir adım ister. Kayıt metotları durur ve tasarımcının listesine çıkar. `Record`, `context.TargetNode` düğümünü kaydeder. İki kod: [Türkçe](./Chd.Workflow.Purchasing.tr.md) · [English](./Chd.Workflow.Purchasing.md).

## Çalıştır

`Chd.Demo.Launcher` başlangıç projesidir. F5’ten sonra menüden Workflow seçilir. API ve ekran birlikte açılır: http://localhost:5088. Docker çalışıyor olmalıdır. PostgreSQL yoksa örnek, `postgres:16` ile `chd_workflow_sample` veritabanını oluşturur.

| Parça | Yol | Adres |
|---|---|---|
| API | `Workflow/Chd.Workflow.Sample` | http://localhost:5088 |
| Swagger | aynı süreç | http://localhost:5088/swagger |
| Arayüz | `Workflow/chd-workflow-sample-ui` | http://localhost:5174 |

API `builder.AddWorkflow` ile açılır. Örnek kimliği `X-Workflow-User` ve `X-Workflow-Roles` başlıklarından okur.

Üç akış tıklanabilir:

- İzin. Çalışan gün ve gerekçe girer, yönetici onaylar veya reddeder.
- Satınalma. 10.000 altı yöneticiye, 10.000 ve üstü finansa gider.
- Destek. Yüksek öncelik süpervizöre, geri kalanı operasyona gider.

Örnek notları: [Workflow/Chd.Workflow.Sample/README.md](../Workflow/Chd.Workflow.Sample/README.md).

Satın alma ekranının workflow öncesi ve sonrası ayrı menülerdedir. Menü 4 için Docker açık olmalıdır.

| Menü | Ekran | API | Ne gösterir |
|---|---|---|---|
| 3. Workflow Before Implementing Demo | http://localhost:3337 | http://localhost:3336 | `Chd.Purchasing`. SQLite. Sonraki durumu `Route` seçer. |
| 4. Workflow After Implementing Demo | http://localhost:3339 | http://localhost:3338 | `Chd.Purchasing.Workflow`. PostgreSQL veritabanı `chd_purchasing_workflow`. Aynı ekranlar. Sırayı kayıtlı ağaç seçer. |

Menü 4’te rol listesinden General Manager seçilir. Designer, Request ve Inbox’un yanında durur. Ağaç, başlığın altındaki alanı doldurur.
