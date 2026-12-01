using Chd.Purchasing.Data;
using Chd.Purchasing.Models;
using Microsoft.EntityFrameworkCore;

namespace Chd.Purchasing.Services;

public class PurchaseApprovalService
{
    public const string EmployeeName = "Ayşe Yılmaz";
    public const string ItSecurityName = "Kerem Aslan";
    public const string DeptManagerName = "Mehmet Demir";
    public const string FinanceName = "Zeynep Kaya";
    public const string GeneralManagerName = "Selim Arslan";

    private readonly PurchasingDbContext _db;

    public PurchaseApprovalService(PurchasingDbContext db)
    {
        _db = db;
    }

    public static string ActorName(AppRole role) => role switch
    {
        AppRole.Employee => EmployeeName,
        AppRole.ITSecurity => ItSecurityName,
        AppRole.DeptManager => DeptManagerName,
        AppRole.Finance => FinanceName,
        AppRole.GeneralManager => GeneralManagerName,
        _ => role.ToString()
    };

    public static AppRole? RequiredRole(RequestStatus status) => status switch
    {
        RequestStatus.Draft or RequestStatus.RevisionRequested => AppRole.Employee,
        RequestStatus.PendingItSecurity => AppRole.ITSecurity,
        RequestStatus.PendingDeptManager => AppRole.DeptManager,
        RequestStatus.PendingFinance => AppRole.Finance,
        RequestStatus.PendingCompliance => AppRole.GeneralManager,
        RequestStatus.PendingGeneralManager => AppRole.GeneralManager,
        _ => null
    };

    public static IReadOnlyList<string> ActionsFor(AppRole role, RequestStatus status)
    {
        if (role == AppRole.Employee && status is RequestStatus.Draft or RequestStatus.RevisionRequested)
            return ["edit", "submit"];

        if (RequiredRole(status) == role && status is not RequestStatus.Draft and not RequestStatus.RevisionRequested)
            return ["approve", "reject", "revise"];

        return [];
    }

    public async Task<List<PurchaseRequest>> Inbox(AppRole role)
    {
        var requests = await _db.Requests.OrderByDescending(request => request.UpdatedAt).ToListAsync();
        return requests.Where(request => RequiredRole(request.Status) == role).ToList();
    }

    public async Task<PurchaseRequest> Create(SaveRequest input)
    {
        Validate(input);
        var now = DateTime.UtcNow;
        var request = new PurchaseRequest
        {
            Title = input.Title.Trim(),
            Description = input.Description.Trim(),
            Amount = input.Amount,
            Department = input.Department,
            Category = input.Category,
            IsUrgent = input.IsUrgent,
            IsInternational = input.IsInternational,
            Status = RequestStatus.Draft,
            CreatedBy = EmployeeName,
            CreatedAt = now,
            UpdatedAt = now
        };
        _db.Requests.Add(request);
        await _db.SaveChangesAsync();
        return request;
    }

    public async Task<PurchaseRequest> Update(int id, AppRole role, SaveRequest input)
    {
        if (role != AppRole.Employee)
            throw new InvalidOperationException("Only an employee can edit a request.");

        Validate(input);
        var request = await Find(id);
        if (request.Status is not RequestStatus.Draft and not RequestStatus.RevisionRequested)
            throw new InvalidOperationException("This request can no longer be edited.");

        request.Title = input.Title.Trim();
        request.Description = input.Description.Trim();
        request.Amount = input.Amount;
        request.Department = input.Department;
        request.Category = input.Category;
        request.IsUrgent = input.IsUrgent;
        request.IsInternational = input.IsInternational;
        request.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return request;
    }

    public Task<PurchaseRequest> Submit(int id, AppRole role) =>
        Move(id, role, "Submitted", static (request, from) => Route(request, from));

    public Task<PurchaseRequest> Approve(int id, AppRole role, string? note) =>
        Move(id, role, "Approved", static (request, from) => Route(request, from), note);

    public Task<PurchaseRequest> Reject(int id, AppRole role, string? note) =>
        Move(id, role, "Rejected", static (_, _) => RequestStatus.Rejected, note);

    public Task<PurchaseRequest> Revise(int id, AppRole role, string? note) =>
        Move(id, role, "RevisionRequested", static (request, _) =>
        {
            request.IsRevision = true;
            request.RevisionCount += 1;
            return RequestStatus.RevisionRequested;
        }, note);

    private async Task<PurchaseRequest> Move(
        int id,
        AppRole role,
        string action,
        Func<PurchaseRequest, RequestStatus, RequestStatus> next,
        string? note = null)
    {
        var request = await Find(id);
        var from = request.Status;
        if (RequiredRole(from) != role)
            throw new InvalidOperationException($"{role} cannot act on a request that is {from}.");

        if (action == "Submitted" && from is not RequestStatus.Draft and not RequestStatus.RevisionRequested)
            throw new InvalidOperationException("Only a draft or a revision can be submitted.");

        var to = next(request, from);
        var reason = Explain(request, from, to);
        request.Status = to;
        request.UpdatedAt = DateTime.UtcNow;
        _db.History.Add(new ApprovalHistory
        {
            PurchaseRequestId = request.Id,
            ActorName = ActorName(role),
            ActorRole = role,
            Action = action,
            FromStatus = from,
            ToStatus = to,
            Note = string.IsNullOrWhiteSpace(note) ? reason : note.Trim() + " " + reason,
            CreatedAt = request.UpdatedAt
        });
        await _db.SaveChangesAsync();
        return request;
    }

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

    private static string Explain(PurchaseRequest request, RequestStatus from, RequestStatus to)
    {
        if (to == RequestStatus.Rejected)
            return "The request was rejected.";
        if (to == RequestStatus.RevisionRequested)
            return "The request was sent back for revision.";
        if (from is RequestStatus.Draft or RequestStatus.RevisionRequested && request.IsRevision && request.Amount >= 10_000 && to == RequestStatus.PendingFinance)
            return "A revised request of 10.000 or more restarts at finance.";
        if (to == RequestStatus.PendingItSecurity)
            return "IT category at 15.000 or more, or an international IT buy, waits for IT security.";
        if (from is RequestStatus.Draft or RequestStatus.RevisionRequested && request.Department == "Finance" && request.Amount >= 25_000 && to == RequestStatus.PendingGeneralManager)
            return "A finance-department request of 25.000 or more skips the department manager.";
        if (from is RequestStatus.Draft or RequestStatus.RevisionRequested && request.Amount >= 50_000 && to == RequestStatus.PendingGeneralManager)
            return "50.000 or more goes to the general manager.";
        if (to == RequestStatus.PendingDeptManager)
            return "The department manager is next.";
        if (request.Department == "HR" && request.IsInternational && to == RequestStatus.PendingFinance)
            return "An international HR request always waits for finance.";
        if (request.Department == "Sales" && request.Amount < 15_000 && to == RequestStatus.Approved)
            return "Sales can finish a request under 15.000 when it is local and not urgent.";
        if (request.Amount < 10_000 && to == RequestStatus.Approved)
            return "Under 10.000, local and not urgent, the department manager can finish it.";
        if (to == RequestStatus.PendingFinance)
            return "The amount or the flags send this request to finance.";
        if (to == RequestStatus.PendingCompliance)
            return "An international request of 40.000 or more waits for a compliance check.";
        if (from == RequestStatus.PendingCompliance && to == RequestStatus.PendingGeneralManager)
            return "Compliance is done. The general manager is next.";
        if (request.Amount >= 30_000 && to == RequestStatus.PendingGeneralManager)
            return "30.000 or more still needs the general manager.";
        if (request.IsInternational && to == RequestStatus.PendingGeneralManager)
            return "An international request still needs the general manager.";
        if (request.IsUrgent && request.Amount >= 15_000 && to == RequestStatus.PendingGeneralManager)
            return "An urgent request of 15.000 or more still needs the general manager.";
        if (to == RequestStatus.Approved)
            return "The last approver finished the request.";
        return $"{from} moved to {to}.";
    }

    private async Task<PurchaseRequest> Find(int id)
    {
        return await _db.Requests.FirstOrDefaultAsync(request => request.Id == id)
            ?? throw new InvalidOperationException("Request not found.");
    }

    private static void Validate(SaveRequest input)
    {
        if (string.IsNullOrWhiteSpace(input.Title) || input.Amount <= 0)
            throw new InvalidOperationException("A request needs a title and an amount.");
        if (input.Department is not ("IT" or "Sales" or "Finance" or "HR" or "Marketing"))
            throw new InvalidOperationException("Unknown department.");
        if (input.Category is not ("IT" or "Office" or "Travel" or "Services"))
            throw new InvalidOperationException("Unknown category.");
    }
}
