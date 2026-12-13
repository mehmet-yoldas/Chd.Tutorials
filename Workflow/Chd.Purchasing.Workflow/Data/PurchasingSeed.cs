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
        await approvals.Act(stationery.Id, AppRole.Employee, "submit");

        var trip = await approvals.Create(new SaveRequest("Yurt dışı fuar", "İstanbul ekibi, Berlin.", 22000, "HR", "Travel", false, true));
        await approvals.Act(trip.Id, AppRole.Employee, "submit");
        await approvals.Act(trip.Id, AppRole.DeptManager, "approve");

        var servers = await approvals.Create(new SaveRequest("Sunucu alımı", "İki sunucu, yurt dışı tedarik.", 60000, "IT", "IT", true, true));
        await approvals.Act(servers.Id, AppRole.Employee, "submit");
        await approvals.Act(servers.Id, AppRole.ITSecurity, "approve");
        await approvals.Act(servers.Id, AppRole.Finance, "approve");
        await approvals.Act(servers.Id, AppRole.GeneralManager, "approve");

        var chairs = await approvals.Create(new SaveRequest("Ofis koltuğu", "İki koltuk.", 4000, "Sales", "Office", false, false));
        await approvals.Act(chairs.Id, AppRole.Employee, "submit");
        await approvals.Act(chairs.Id, AppRole.DeptManager, "approve");

        var training = await approvals.Create(new SaveRequest("Eğitim", "Satış eğitimi, tarih değişecek.", 9000, "Sales", "Services", false, false));
        await approvals.Act(training.Id, AppRole.Employee, "submit");
        await approvals.Act(training.Id, AppRole.DeptManager, "revise", "Tarihi netleştir.");

        _ = laptop;
    }
}
