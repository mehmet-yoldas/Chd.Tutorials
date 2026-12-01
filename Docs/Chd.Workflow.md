# Chd.Workflow

[English](./Chd.Workflow.Purchasing.md)

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) bir işin tanımını ve o işin çalışan kopyasını saklar. Tanım, Designer’da çizilen ağaçtır. Düğüm bir adımdır: satın alma, finans, uyum, genel müdür. Geçiş bir eylemdir: submit, approve, reject, revise. Geçişin hedefi bir sonraki düğümdür. Düğümün `AllowedRoles` listesi o adımda kimin işlem yapacağını söyler.

Çalışan her talep bir instance’tır. Instance açıldığı andaki tanımın kopyasını taşır. Bu kopya `DefinitionSnapshot`’tır. Üzerinde bulunulan düğüm, form verisi ve geçmiş durur. Designer’da sonradan basılan Save, yoldaki talebi değiştirmez. Yeni talep yeni çizimle açılır.

Ekran [qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react) paketindedir. `TreeDesigner` ağacı çizer. `WorkflowInbox` role düşen işi listeler. `WorkflowRunner` bulunulan düğümün formunu ve eylemlerini açar.

Aynı satın alma ekranının önceki ve sonraki kodu [Türkçe](./Chd.Workflow.Purchasing.tr.md) sayfasındadır.

## Ne işe yarar

Servis bir sonraki durumu döndürmez. `TransitionAsync` çağrısına eylemin adını ve talebin alanlarını verir. Aynı eylemin birden fazla oku olabilir. Motor onları `Order` ile yürür, koşulu boş olan veya koşulu tutan ilk oku alır. Boş koşul kalan durumdur ve sonda durur. Ardından geçişin action handler’ı çalışır.

`[WorkflowAction]` yeni yazılan bir adım içindir. `[WorkflowLegacyAction]` eldeki metot içindir. Metot imzası durur, tasarımcının listesine çıkar. Handler, varılan düğümü `WorkflowActionContext.TargetNode` üzerinden okur ve satırı o düğüme göre yazar.

Approve’un işi geçmişi yazmaktır. Sıranın işi ağaçtaki oktur. İş katmanı orkestra şefi gibi eylemi söyler. Hangi sandalyenin gireceği, kaydedilen ağaçtadır.

Ekran kendi adım listesini tutmaz. Detay, taleple saklanan ağacı ve bulunulan düğümü gösterir. Yönetici aynı resmi Designer’da açar.

## Ne zaman kullanılır

Sonraki adım role, tutara, departmana, kategoriye, aciliyete veya bir istisnaya göre değişiyorsa. Birden fazla kişi onaylıyorsa. Kuralın sahibi kodu okumuyorsa. Yıl içinde yeni bir adım girecekse, bir rol atlanacaksa, bir eşiğin yeri değişecekse.

Tek kişinin elindeki, sapmayan ve sonradan değişmeyecek bir kayıt bir durum alanıyla durur. Chd.Workflow, sıranın kendisinin değişeceği iş içindir. Satın alma, izin ve destek bu iştir.

## Yönetici ağaca bakar

Süreç bir metotta toplandığında ilk uyan `if` kazanır. Aynı dallar geçmiş notu için bir kez daha, ekrandaki sabit liste için bir kez daha yazılır. Eşiği değiştiren kişi metodu baştan okur. 15.000 ile 25.000 yer değiştirirse alttaki dallar yanlış talebi alır.

Bu demoda dağılma henüz bir servisin içindedir. `Route` altmış satırı geçer, `Explain` aynı kararı kırk satıra yakın tekrarlar. Gerçek bir satın alma, izin veya destek sürecinde aynı dallar servislere, ekranlara ve raporlara yayılır. En küçük değişiklik, önce hangi dalın kazandığını bulmak için o satırların tamamını okumayı gerektirir. Karmaşık bir senaryoda bu okuma binlerce satıra çıkar.

O metodu yöneticiye okutamazsınız. “Yurt dışı ve 40.000 ve üstü uyuma gider” cümlesi, finans durumunun içindeki bir `if`’tir. Yönetici resmi göremez ve düzeltmeyi kendisi yapamaz.

Designer’da aynı cümle bir düğüm ve bir oktur. Genel müdür oku kaydırır, Save’e basar. Kayıt veritabanına yazılır. Ekran listesi ayrıca güncellenmez. Yoldaki talep eski kopyasında kalır.

Sayı da okun koşulunda durur. Satın alma demosunda tutar, departman ve yurt dışı o koşuldur. 40.000’i 25.000 yapmak o okun üzerindeki sayıyı değiştirmektir. Yönetici çizginin üzerine gelir, koşulu okur, çizgiye basıp kaydeder.

Eski durumda bir kural değişikliği okuma, servis, not, seed ve ekrandır. Derleme gerekir, yönetici bekler. Yeni durumda yönetici işleyişi kendisi değiştirir. Geliştirici koda, koşulun göreceği yeni bir alan eklenecekse girer.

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
