# Satın alma onayı: kural kodda mı, düzenlenebilir akışta mı?

Bu karşılaştırmada aynı satın alma sürecinin iki sürümü var. **Workflow Before** uygulamasında `Route`, talep alanlarına ve mevcut duruma bakarak sonraki onay adımını C# koşullarıyla seçer. **Workflow After** uygulamasında servis eylemi ve talep verisini Chd.Workflow motoruna gönderir; motor hedef adımı veritabanında saklanan tanımdan belirler.

Bu ayrım, kural değiştiğinde önem kazanır. Kodda tutulan yönlendirme büyüdükçe koşulların kopyalarını ve bu karara bağlı geçmiş/ekran davranışlarını birlikte güncellemek gerekir. Workflow sürümünde mevcut adımlar ve geçiş koşulları Designer'dan düzenlenebilir. Yönlendirme kuralı değişikliği için C# kodunu düzenleyip yeni uygulama sürümü yayımlamak gerekmez.

Arayüze taşınan bütün iş mantığı değildir: talep doğrulama, veritabanı güncelleme ve diğer yan etkiler uygulama kodunda kalır. Designer, uygulamanın sağladığı alan ve eylemler arasındaki **adım sırasını ve koşullu yönlendirmeyi** değiştirir.

After uygulamasında **General Manager** rolünü seçin, **Designer**'ı açın ve bir geçiş koşulunu değiştirin. Her iki uygulamanın arayüz ve API adresleri aşağıdaki çalıştırma tablosunda.

[Kütüphane ve çalışma modeli](./Chd.Workflow.tr.md)

## Before: karar ağacı uygulama kodunda

Satın alma talebi IT kategorisindeyse ve tutarı eşik değeri aşıyorsa güvenlik onayına gidebilir; departman, uluslararası alım veya acil olma durumu da sonraki adımı etkileyebilir. Before sürümünde bu kararlar `Route` metodundaki sıralı koşullarla verilir. Hangi koşulun önce geldiği sonucu değiştirebildiğinden kuralı düzenlemek yalnızca bir eşiği bulup değiştirmek değildir.

`Explain` benzer koşulları geçmiş notunu oluşturmak için tekrarlar; arayüz de durum ve rolleri kendi mantığıyla yorumlar. Aynı karar farklı yerlerde tutulduğunda bir yerde güncellenip diğerinde unutulabilir. Böyle bir durumda talep doğru adımda olsa bile geçmiş açıklaması veya ekran yanlış bilgi verebilir.

Bu yapıda yönlendirme kuralını değiştirmek için:

- İlgili `Route` koşullarını bulup doğru öncelikle düzenlemek,
- Geçmiş açıklamasında veya ekranda yinelenen kararları eşitlemek,
- Etkilenen senaryoları sınamak,
- Değişikliği yeni uygulama sürümüyle yayımlamak gerekir.

Yeni bir onay adımı eklemek rol ve ekran tarafını da etkileyebilir. Ayrıca devam eden taleplerin eski mi yeni mi kuralla tamamlanacağı uygulama davranışı olarak ayrıca ele alınır.

## After: aynı karar saklanan tanımdan

Ekran `submit`, `approve`, `reject` veya `revise` gibi eylemleri göndermeye devam eder. Servis talep verisini motora iletir, ancak hedef adımı C# içinde seçmez. Motor, ilgili eyleme ait geçişleri `Order` sırasıyla değerlendirir ve koşulu sağlayan ilk geçişi uygular. Uygun geçiş bulunmazsa işlem reddedilir.

Örneğin IT alımlarının hangi tutardan sonra güvenlik onayına gideceği Designer'daki koşulda tanımlıdır. Yetkili kullanıcı bu eşiği değiştirip kaydeder; yalnızca yönlendirme kuralı değişiyorsa uygulama koduna veya yeni sürüme ihtiyaç yoktur.

Yeni talepler güncel tanımla başlar. Açık talepler oluşturuldukları andaki tanım kopyasıyla (`DefinitionSnapshot`) devam eder. `[WorkflowLegacyAction]` ile işaretlenen mevcut servis metotları (`Submit`, `Approve`, `Reject`, `Revise`) kendi imzalarını koruyarak doğrudan Designer'a bağlanır. Motor geçişi yaptıktan sonra `Act`, motorun vardığı düğümden yeni durumu ve işlem geçmişi satırını yazar. Aynı hedef seçimi için servis ve geçmiş notunda ikinci bir koşul ağacı tutulmaz.

Designer, uygulamanın tanıttığı alan ve eylemler arasındaki yönlendirmeyi değiştirir. Yeni bir alan, doğrulama, entegrasyon veya yan etki gerekiyorsa geliştirici kodu günceller.

## Designer'da kuralı deneyin

Workflow After uygulamasında **General Manager** rolünü seçin. Rol listesinin yanında görünen **Designer**'ı açın, satın alma adımından çıkan geçişi seçin ve koşulunu düzenleyip kaydedin. Örneğin IT alımlarının güvenlik onayına gideceği tutar eşiğini değiştirin. Yeni bir talep oluşturarak değişikliğin yönlendirmeye yansıdığını görebilirsiniz.

Chd.Workflow iş akışı tanımını, çalışan talepleri ve işlem geçmişini yönetir. Ekrandaki Designer, gelen kutusu ve talep adımı satın alma demosunun parçasıdır. Yetkilendirme, talep kaydı ve diğer iş yan etkileri uygulama kodunda kalır; süreç sahibi yalnızca uygulamanın tanımladığı adım ve koşulları değiştirir.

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

Ekran yine `submit`, `approve`, `reject` ve `revise` eylemlerini çağırır. Controller her çağrıyı tek bir metoda, `Act`'e verir; `Act` da motordan tek bir adım ister.

```csharp
[HttpPost("requests/{id:int}/submit")]
public Task<ActionResult<RequestRow>> Submit(int id) => Act(id, role => _approvals.Act(id, role, "submit"));

[HttpPost("requests/{id:int}/approve")]
public Task<ActionResult<RequestRow>> Approve(int id, Decision? decision) =>
    Act(id, role => _approvals.Act(id, role, "approve", decision?.Note));
```

`reject` ve `revise` aynı kalıbı izler; `PurchasingSeed` de demo verisini aynı `approvals.Act(...)` çağrılarıyla oluşturur.

Dört servis metodu Menü 2'deki adları ve parametreleriyle yerinde durur. `[WorkflowLegacyAction]` her birini doğrudan Designer'ın listesine ekler ve geçişler bu metotları olduğu gibi çağırır.

```csharp
[WorkflowLegacyAction("submit-purchase", DisplayName = "Submit purchase", Category = "Purchase")]
public Task Submit(int id, AppRole role) => Check(id, role);

[WorkflowLegacyAction("approve-purchase", DisplayName = "Approve purchase", Category = "Purchase")]
public Task Approve(int id, AppRole role, string? note) => Check(id, role);

[WorkflowLegacyAction("reject-purchase", DisplayName = "Reject purchase", Category = "Purchase")]
public Task Reject(int id, AppRole role, string? note) => Check(id, role);

[WorkflowLegacyAction("revise-purchase", DisplayName = "Revise purchase", Category = "Purchase")]
public async Task Revise(int id, AppRole role, string? note)
{
    await Check(id, role);
    var request = await Find(id);
    request.IsRevision = true;
    request.RevisionCount += 1;
    await _db.SaveChangesAsync();
}
```

`Check`, dört metodun paylaştığı tek özel yardımcıdır: eylemi yapan rol, mevcut durumun beklediği rol değilse hata fırlatır. Menü 2'de bu metotlar `Task<PurchaseRequest>` döndürüyordu; burada `Task` döndürürler, güncellenen talebi `Act` verir.

`Act` geçişi başlatan tek yerdir. Talep alanlarını ve `id`, `role`, `note` değerlerini `TransitionAsync`'e verir, motorun vardığı düğümden yeni durumu bulur ve durumla işlem geçmişi satırını yazar. Aşağıda metodun yalnızca başı ve sonu var.

```csharp
public async Task<PurchaseRequest> Act(int id, AppRole role, string action, string? note = null)
{
    var request = await Find(id);
    var from = request.Status;
    var data = new Dictionary<string, object?>(Fields(request)) { ["id"] = id, ["role"] = role, ["note"] = note };
    var instance = await Send(request.WorkflowInstanceId, action, data, role, note);
    await _db.Entry(request).ReloadAsync();

    var to = StatusOf(instance.CurrentNodeId);
    request.Status = to;
    // ... from -> to için ApprovalHistory satırını ekler, ardından SaveChangesAsync()
    return request;
}

// Send içinde:
return await _engine.TransitionAsync(instanceId, action, data, ActorName(role), note, userRoles: [role.ToString()]);
```

`PurchaseApprovalService.cs` Menü 3'te **253 satır**, Menü 2'de **275 satırdır**. Menü 3 dosyası, geçerli adımı diyagramda işaretleyen canlı `Flow` yardımcısını (19 satır) da içerir. Menü 2'deki `Route` (64 satır) ve `Explain` (38 satır) metotları kalkmıştır.

Rol listesinden **General Manager** seçildiğinde Request ve Inbox sekmelerinin yanında **Designer** görünür.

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

## After demosu Chd.Workflow'u nasıl kullanır

After demosu `Workflow/Chd.Purchasing.Workflow` projesidir (menü 3). Tek bir Chd paketine başvurur: [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow). Menü 2 (`Chd.Purchasing`) hiçbir Chd paketi kullanmaz.

**Nerede bağlanıyor?** `Program.cs`, motoru PostgreSQL bağlantısı ve kendi `work_flow` şemasıyla kaydeder ve uygulama kurulduktan sonra başlatır:

```csharp
builder.AddWorkflow(options =>
{
    options.DatabaseProvider = "PostgreSQL";
    options.ConnectionString = connectionString;
    options.AutoMigrate = true;
    options.WorkflowDatabaseSchema = "work_flow";
    options.RoutePrefix = "api/workflow";
});
// ...
await app.UseChdWorkflowAsync();
```

**Süreç nereden geliyor?** Akış saklanan bir tanımdır. Bir FluentMigrator migration'ı (`Migrations/PurchaseWorkflowDefinition.cs`), gömülü `purchase-approval.json` dosyasından `purchase-approval` tanımını `work_flow.workflow_definitions` tablosuna ekler; `PurchaseWorkflowConditions.cs` tanımın koşullarını günceller. `Program.cs` bunları motor başladıktan sonra `MigrateUp()` ile çalıştırır. Bu düz FluentMigrator'dır; demo Chd.Migrations paketini kullanmaz.

**Servis bunu nasıl kullanır?** `PurchaseApprovalService`, bağımlılık enjeksiyonundan `IWorkflowEngine` ve `IWorkflowRepository` alır. Yeni bir talep bir örnek oluşturur; servis yalnızca eylemin adını söyler:

```csharp
var instance = await _engine.CreateInstanceAsync("purchase-approval", Fields(request), EmployeeName);
// ...
return await _engine.TransitionAsync(instanceId, action, data, ActorName(role), note, userRoles: [role.ToString()]);
```

Mevcut dört servis metodu `[WorkflowLegacyAction]` ile iş akışı eylemine dönüşür; bkz. [Sonraki kod](#sonraki-kod).

**Çalışırken görmek için.** Menü **3**'ü çalıştırın, bir talep oluşturun ve onaylardan geçirin. **General Manager** olarak **Designer**'ı açın ve `purchase-approval` tanımındaki bir geçişi düzenleyin: sonraki talep, kod değişmeden yeni kuralı izler. Tanımın kendisi `chd_purchasing_workflow` veritabanında `work_flow.workflow_definitions` tablosundaki bir satırdır.

## Demoyu çalıştırın

Visual Studio'da `Chd.Tutorials.Launcher` projesini başlangıç projesi yapıp F5'e basın. Aynı satın alma sürecinin iki seçeneği menüdedir:

| Menü seçeneği | Arayüz | API | Akış kararı |
|---|---|---|---|
| **2. Workflow Before Implementing Demo** | http://localhost:3337/ | http://localhost:3336/ | `Chd.Purchasing`; `Route` içindeki C# koşulları; SQLite |
| **3. Workflow After Implementing Demo** | http://localhost:3339/ | http://localhost:3338/ | `Chd.Purchasing.Workflow`; PostgreSQL'deki `chd_purchasing_workflow` tanımı |

Before demosu Docker gerektirmez. After için Docker Desktop açık olmalıdır; PostgreSQL veritabanı launcher tarafından hazırlanır.

After uygulamasında **General Manager** rolünü seçin ve **Designer**'ı açın. Satın alma adımından çıkan geçişi seçip koşulu düzenleyin; `Save` tanımı veritabanına yazar. Ardından yeni bir taleple değişen yönlendirmeyi sınayın. İki uygulama aynı satın alma senaryosunu gösterir: Before hedef durumu `Route` metodundan, After ise saklanan tanımdan alır.
