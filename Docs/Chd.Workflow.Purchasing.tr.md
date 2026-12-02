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

Yeni talepler güncel tanımla başlar. Açık talepler oluşturuldukları andaki tanım kopyasıyla (`DefinitionSnapshot`) devam eder. Talep satırını ve işlem geçmişini güncelleyen handler uygulamada kalır; motorun seçtiği `context.TargetNode` değerini kullanır. Aynı hedef seçimi için servis ve geçmiş notunda ikinci bir koşul ağacı tutulmaz.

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

## Demoyu çalıştırın

Visual Studio'da `Chd.Demo.Launcher` projesini başlangıç projesi yapıp F5'e basın. Aynı satın alma sürecinin iki seçeneği menüdedir:

| Menü seçeneği | Arayüz | API | Akış kararı |
|---|---|---|---|
| **3. Workflow Before Implementing Demo** | http://localhost:3337/ | http://localhost:3336/ | `Chd.Purchasing`; `Route` içindeki C# koşulları; SQLite |
| **4. Workflow After Implementing Demo** | http://localhost:3339/ | http://localhost:3338/ | `Chd.Purchasing.Workflow`; PostgreSQL'deki `chd_purchasing_workflow` tanımı |

Before demosu Docker gerektirmez. After için Docker Desktop açık olmalıdır; PostgreSQL veritabanı launcher tarafından hazırlanır.

After uygulamasında **General Manager** rolünü seçin ve **Designer**'ı açın. Satın alma adımından çıkan geçişi seçip koşulu düzenleyin; `Save` tanımı veritabanına yazar. Ardından yeni bir taleple değişen yönlendirmeyi sınayın. İki uygulama aynı satın alma senaryosunu gösterir: Before hedef durumu `Route` metodundan, After ise saklanan tanımdan alır.
