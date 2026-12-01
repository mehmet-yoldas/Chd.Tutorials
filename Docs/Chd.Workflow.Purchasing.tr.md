# Satın alma: yönetici sorar, kod cevap vermez

[Kütüphane](./Chd.Workflow.md) · [English](./Chd.Workflow.Purchasing.md)

Aynı ekranın iki kodu var. Menü 3’te sırayı `Route` seçer. Menü 4’te submit, approve, reject ve revise motordan bir adım ister. Kayıt metodu, motorun vardığı düğümü yazar. Bu sayfa o farkın neden önemli olduğunu anlatır.

## Toplantı

Genel müdür şunu söyler: “IT ve 15.000’in üstü güvenliğe gitsin. Yurt dışıysa tutar küçük olsa da finans görsün. Satışın küçük ve acil olmayan işi müdürde bitsin. 40.000 ve yurt dışı uyuma uğrasın.”

Siz `Route` metodunu açarsınız. Yönetici yanınızdadır. İkiniz de aynı ekrana bakarsınız. O, cümlelerini görür. Siz, iç içe `if` görürsünüz. İlk uyan dal kazanır. Altta duran doğru cümle, üstteki başka bir dal yüzünden hiç çalışmayabilir. Bunu anlatmak için metodu baştan, tutarı ve bayrakları aklınızda tutarak okursunuz.

Toplantı bittiğinde ikiniz de emin olmazsınız. Yönetici kuralı söylemiştir. Siz hangi satırın kazandığını henüz kuramamışsınızdır. Değişiklik bir cümleydi. İş, bir okuma oldu.

## Kod sizi neye zorlar

`Route` bir sonraki sandalyeyi seçer. Tutar, departman, kategori, aciliyet, yurt dışı ve revizyon her biri yeni bir dal açar. Satırların sırası politikadır. 15.000 ile 25.000 yer değiştirirse alttaki dallar başka talebi alır. Derleyici bunu hata saymaz.

Aynı karar geçmiş notu için bir kez daha yazılır. “Revize ve 10.000 üstü finansa döner” cümlesi, yukarıdaki bir `if` ile aynı koşuldur. Biri değişip diğeri kalırsa not, talebin gitmediği yeri anlatır.

Ekran yolu kendi listesinde tutar. Yeni bir sandalye (uyum) enum değeri, etiket, gelen kutusu süzgeci ve rapor kolonu demektir. Üç yer anlaşana kadar süreç yarım değişmiştir.

Bu demoda dağılma henüz bir servisin içindedir. `Route` altmış satırı geçer. Notu üreten metot aynı kararı bir kez daha kurar. Gerçek bir satın alma, izin veya destek sürecinde aynı dallar servislere, ekranlara ve raporlara yayılır. “Bu talep neden genel müdüre gitti?” sorusu, o satırların tamamını gerçek tutar ve bayraklarla okumaktır. Karmaşık bir şirkette bu okuma binlerce satıra çıkar.

## Değişiklik neden zordur

- Kuralın sahibi kodu okumaz. Politikayı sizden ister, sonra sizin okumanızı bekler.
- Doğru satırı bulmak, metodu kazanan dala kadar izlemektir. Arama yetmez. Sıra önemlidir.
- Eşiği değiştirmek derleme, sınama ve yayım demektir. Yönetici bir sayının yerini değiştirmek için sürüme kalır.
- Yoldaki talepler ile yeni kural aynı metodun içindedir. Eski talebin eski kuralda kalmasını istiyorsanız onu da siz yazarsınız. Genellikle yazılmaz. Metot tek kopyadır.
- Sınama bir matristir: departman, tutar, yurt dışı, aciliyet, revizyon, bulunulan durum. Her göz bir çağrıdır. Matrisi akılda kurmak, kodu okumaktır.
- Yeni bir onaycı bir durum, bir rol kontrolü, bir ekran ve bir rapordur. Atlama da öyledir.
- Süreci bilen kişi izne çıkınca süreç donar. Cevap `Route`’un içindedir ve orada değildir.
- Yöneticiyle birlikte okuduğunuz şey, onun değiştirebildiği bir resim değildir. Ticket açılır. Siz planlarsınız. Kural bekler.

## Sonraki kod neyi bırakır

Ekran yine submit, approve, reject ve revise çağırır. Servis talebi kaydeder. Tutarı, departmanı, kategoriyi, aciliyeti, yurt dışını ve revizyonu motora verir. Sonraki sandalyeyi seçmez.

Motor, aynı eylemin oklarını `Order` ile yürür. Koşulu boş olan ya da koşulu tutan ilk oku alır. Boş koşul kalan durumdur ve sonda durur. Hiçbiri tutmazsa eylem reddedilir.

“IT ve 15.000 ya da yurt dışı güvenliğe gider” cümlesi, satın alma düğümünden çıkan bir oktur. Koşul okun üzerindedir: `category == 'IT' AND (amount >= 15000 OR isInternational == true)`. Yönetici çizginin üzerine gelir, koşulu okur. Çizgiye basar, o okun koşulunu düzenler. 15.000’i 20.000 yapar, Save’e basar. Veritabanı yeni tanımı alır. Derleme yoktur.

Yoldaki talep, açıldığı andaki tanımın kopyasını taşır. Yeni çizim sonraki talebe geçer. Bunu yöneticiye metodun içinden istisna yazmadan söylersiniz.

Kayıt metodu durur. Motorun vardığı düğümü `context.TargetNode` üzerinden okur ve geçmiş satırını ona göre yazar. Not ile yol ayrı koşullar kurmaz. Yol oktur. Not, varılan düğümdür.

Yeni bir olgu (“çerçeve sözleşme”) hâlâ bir alandır. Servis onu yazar, koşul onu görür. Sandalye ve eşik okta kalır.

## Yöneticiyle aynı resme bakmak

İkiniz Designer’da aynı ağaca bakarsınız. O, sandalyeyi görür. Siz, kaydedilecek koşulu görürsünüz. “Bu ok finansa gidiyor, çünkü yurt dışı ve 40.000” cümlesi bir `if`’in yeri değil, çizginin üzerindeki koşuldur.

Ağaç kalabalıklaşırsa görünüm değişir. Tree adımları satırlara dizer. Radial onları halkalara yayar. Custom’da düğümü sürükleyip bırakırsınız. Yakınlaştırma aynı çubuktadır.

Rol düğümdedir. O listede olmayan kişi eylemi görmez ve geçiş reddedilir. Onay hâlâ tek düğmedir. Ayrım, o düğmeden çıkan okların koşulundadır.

## Paket ne verir

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) tanımı, çalışan kopyayı, geçmişi ve ok seçimini saklar. [qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react) ekranı verir: tasarımcı, gelen kutusu, çalıştırıcı, form ve e-posta ayarı. Ekranını yazmak istemeyen uygulama bunları alır.

Bu örnek kendi Request, Inbox ve detayını yazdı. Menü 3 ile menü 4 aynı uygulamayı göstermek içindir. Paketin hazır ekranları durur. Bir sonraki süreç (izin, destek) ikinci bir `Route` metodu açmaz. Aynı motor, aynı tasarımcı.

Geliştirici yan etkiyi bir kez yazar: kaydı düşmek, alanları vermek. Organizasyon şemasının editörü olmaktan çıkar. Politika tanımın sürümündedir. `Route`’un git geçmişinde değildir.

## Önceki kod

`Submit` ve `Approve` onaycıları bilmez. Talebi `Route` metoduna verir.

```csharp
public Task<PurchaseRequest> Submit(int id, AppRole role) =>
    Move(id, role, "Submitted", static (request, from) => Route(request, from));

public Task<PurchaseRequest> Approve(int id, AppRole role, string? note) =>
    Move(id, role, "Approved", static (request, from) => Route(request, from), note);
```

Süreç `Route` içindedir.

```csharp
private static RequestStatus Route(PurchaseRequest request, RequestStatus from)
{
    if (from is RequestStatus.Draft or RequestStatus.RevisionRequested)
    {
        if (request.IsRevision && request.Amount >= 10_000)
            return RequestStatus.PendingFinance;

        if (request.Category == "IT" && (request.Amount >= 15_000 || request.IsInternational))
            return RequestStatus.PendingItSecurity;

        if (request.Department == "Finance" && request.Amount >= 25_000)
            return RequestStatus.PendingGeneralManager;

        if (request.Amount >= 50_000)
            return RequestStatus.PendingGeneralManager;

        return RequestStatus.PendingDeptManager;
    }

    if (from == RequestStatus.PendingItSecurity)
    {
        if (request.Amount >= 25_000 || request.IsInternational)
            return RequestStatus.PendingFinance;

        return RequestStatus.PendingDeptManager;
    }

    if (from == RequestStatus.PendingDeptManager)
    {
        var managerLimit = request.Department == "Sales" ? 15_000m : 10_000m;
        if (request.Department == "HR" && request.IsInternational)
            return RequestStatus.PendingFinance;

        if (request.Amount < managerLimit && !request.IsInternational && !request.IsUrgent)
            return RequestStatus.Approved;

        if (request.Amount < 25_000 && !request.IsInternational)
            return RequestStatus.PendingFinance;

        if (request.Amount < 50_000)
            return RequestStatus.PendingFinance;

        return RequestStatus.PendingGeneralManager;
    }

    if (from == RequestStatus.PendingFinance)
    {
        if (request.IsInternational && request.Amount >= 40_000)
            return RequestStatus.PendingCompliance;

        if (request.Amount >= 30_000 || request.IsInternational || (request.IsUrgent && request.Amount >= 15_000))
            return RequestStatus.PendingGeneralManager;

        return RequestStatus.Approved;
    }

    if (from == RequestStatus.PendingCompliance)
        return RequestStatus.PendingGeneralManager;

    if (from == RequestStatus.PendingGeneralManager)
        return RequestStatus.Approved;

    throw new InvalidOperationException($"No route from {from}.");
}
```

## Sonraki kod

```csharp
public async Task<PurchaseRequest> Submit(int id, AppRole role)
{
    var request = await Find(id);
    await Move(request.WorkflowInstanceId, "submit", Fields(request), role, null);
    return await Find(id);
}

public async Task<PurchaseRequest> Approve(int id, AppRole role, string? note)
{
    var request = await Find(id);
    await Move(request.WorkflowInstanceId, "approve", Fields(request), role, note);
    return await Find(id);
}

private async Task Move(string? instanceId, string action, Dictionary<string, object?> data, AppRole role, string? note)
{
    await _engine.TransitionAsync(instanceId, action, data, ActorName(role), note, userRoles: [role.ToString()]);
}
```

Satın alma satırını güncelleyen metotlar durur. `[WorkflowLegacyAction]` onları tasarımcının listesine koyar.

```csharp
[WorkflowLegacyAction("submit-purchase", DisplayName = "Submit purchase", Category = "Purchase")]
public Task RecordSubmit(WorkflowActionContext context) => Record(context, "Submitted", false);

[WorkflowLegacyAction("approve-purchase", DisplayName = "Approve purchase", Category = "Purchase")]
public Task RecordApprove(WorkflowActionContext context) => Record(context, "Approved", false);

[WorkflowLegacyAction("reject-purchase", DisplayName = "Reject purchase", Category = "Purchase")]
public Task RecordReject(WorkflowActionContext context) => Record(context, "Rejected", false);

[WorkflowLegacyAction("revise-purchase", DisplayName = "Revise purchase", Category = "Purchase")]
public Task RecordRevise(WorkflowActionContext context) => Record(context, "RevisionRequested", true);
```

Rol listesinden **General Manager** seçilir. Request ve Inbox’un yanında **Designer** durur.

```tsx
{role === 'GeneralManager' && <NavLink to="/design">Designer</NavLink>}
```

```tsx
<TreeDesigner
  apiUrl="/api/workflow"
  initialDefinitionId="purchase-approval"
  headers={{
    'X-Workflow-User': 'Selim Arslan',
    'X-Workflow-Roles': 'GeneralManager'
  }}
/>
```

## Çalıştır

Başlangıç projesi olarak `Chd.Demo.Launcher` seçilip F5’e basılır.

| Menü | Ekran | API | Ne gösterir |
|---|---|---|---|
| 3. Workflow Before Implementing Demo | http://localhost:3337 | http://localhost:3336 | `Chd.Purchasing`. SQLite. Sonraki durumu `Route` seçer. |
| 4. Workflow After Implementing Demo | http://localhost:3339 | http://localhost:3338 | `Chd.Purchasing.Workflow`. PostgreSQL veritabanı `chd_purchasing_workflow`. Aynı ekranlar. Sırayı kayıtlı ağaç seçer. |

Menü 4 için Docker Desktop açık olmalıdır. Menü 3 Docker kullanmaz.

Menü 4’te General Manager seçilir. Designer, rol listesinin yanında açılır. Çizginin üzerine gelince o okun koşulu görünür. Çizgiye basınca o okun koşul editörü açılır. Save, tanımı veritabanına yazar.

Aynı satın alma için iki menü açılır. Sunucu alımı yine IT güvenlik, finans, uyum ve genel müdürden geçer. Menü 3’te bu yürüyüş `Route`’un döndürdüğü durumdur. Menü 4’te kayıtlı ağaçtaki geçerli düğümdür.
