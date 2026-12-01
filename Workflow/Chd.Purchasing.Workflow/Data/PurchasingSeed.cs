using Chd.Purchasing.Workflow.Models;
using Chd.Purchasing.Workflow.Services;

namespace Chd.Purchasing.Workflow.Data;

public static class PurchasingSeed
{
    public static async Task Ensure(PurchasingDbContext db, PurchaseApprovalService approvals)
    {
        if (db.Requests.Any())
            return;

        var laptop = await approvals.Create(new SaveRequest("Dizüstü bilgisayar", "Saha ekibi için bir adet.", 8000, "IT", "IT", false, false));

        var stationery = await approvals.Create(new SaveRequest("Kırtasiye", "Çeyrek dönem kırtasiye.", 12000, "Sales", "Office", false, false));
        await approvals.Submit(stationery.Id, AppRole.Employee);

        var trip = await approvals.Create(new SaveRequest("Yurt dışı fuar", "İstanbul ekibi, Berlin.", 22000, "HR", "Travel", false, true));
        await approvals.Submit(trip.Id, AppRole.Employee);
        await approvals.Approve(trip.Id, AppRole.DeptManager, null);

        var servers = await approvals.Create(new SaveRequest("Sunucu alımı", "İki sunucu, yurt dışı tedarik.", 60000, "IT", "IT", true, true));
        await approvals.Submit(servers.Id, AppRole.Employee);
        await approvals.Approve(servers.Id, AppRole.ITSecurity, null);
        await approvals.Approve(servers.Id, AppRole.Finance, null);
        await approvals.Approve(servers.Id, AppRole.GeneralManager, null);

        var chairs = await approvals.Create(new SaveRequest("Ofis koltuğu", "İki koltuk.", 4000, "Sales", "Office", false, false));
        await approvals.Submit(chairs.Id, AppRole.Employee);
        await approvals.Approve(chairs.Id, AppRole.DeptManager, null);

        var training = await approvals.Create(new SaveRequest("Eğitim", "Satış eğitimi, tarih değişecek.", 9000, "Sales", "Services", false, false));
        await approvals.Submit(training.Id, AppRole.Employee);
        await approvals.Revise(training.Id, AppRole.DeptManager, "Tarihi netleştir.");

        _ = laptop;
    }
}
