using Chd.Purchasing.Workflow.Data;
using Chd.Purchasing.Workflow.Models;
using Chd.Workflow.Attributes;
using Chd.Workflow.Models;
using Chd.Workflow.Engine;
using Chd.Workflow.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Chd.Purchasing.Workflow.Services;

public class PurchaseApprovalService
{
    public const string EmployeeName = "Ayşe Yılmaz";
    public const string ItSecurityName = "Kerem Aslan";
    public const string DeptManagerName = "Mehmet Demir";
    public const string FinanceName = "Zeynep Kaya";
    public const string GeneralManagerName = "Selim Arslan";

    private readonly PurchasingDbContext _db;
    private readonly IWorkflowEngine _engine;
    private readonly IWorkflowRepository _workflows;

    public PurchaseApprovalService(PurchasingDbContext db, IWorkflowEngine engine, IWorkflowRepository workflows)
    {
        _db = db;
        _engine = engine;
        _workflows = workflows;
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

    public async Task<FlowNode?> Flow(string? instanceId)
    {
        var instance = string.IsNullOrWhiteSpace(instanceId) ? null : await _workflows.GetInstanceAsync(instanceId);
        if (instance == null)
            return null;

        var definition = instance.DefinitionSnapshot ?? await _workflows.GetDefinitionAsync(instance.DefinitionId);
        if (definition?.RootNode == null)
            return null;

        var visited = instance.History.Select(entry => entry.ToNodeId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        FlowNode Build(Node node) => new(
            node.Id,
            string.IsNullOrWhiteSpace(node.Title) ? node.Name : node.Title,
            string.Equals(node.Id, instance.CurrentNodeId, StringComparison.OrdinalIgnoreCase),
            visited.Contains(node.Id),
            node.Children.Select(Build).ToList());
        return Build(definition.RootNode);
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

        var instance = await _engine.CreateInstanceAsync("purchase-approval", Fields(request), EmployeeName);
        request.WorkflowInstanceId = instance.Id;
        await _db.SaveChangesAsync();
        await Send(request.WorkflowInstanceId, "start", Fields(request), AppRole.Employee, null);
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

    // The engine picks the next step, so Menu 2's Route and Explain are gone.
    // These four keep their Menu 2 names and parameters. The attribute makes each one a workflow action:
    // the engine calls it by name ("id", "role", "note" are filled in by Act) right before the request moves.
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

    // Starts the transition. The engine runs the action above, then Act writes the status and the history row.
    public async Task<PurchaseRequest> Act(int id, AppRole role, string action, string? note = null)
    {
        var request = await Find(id);
        var from = request.Status;
        var data = new Dictionary<string, object?>(Fields(request)) { ["id"] = id, ["role"] = role, ["note"] = note };
        var instance = await Send(request.WorkflowInstanceId, action, data, role, note);
        await _db.Entry(request).ReloadAsync();

        var to = StatusOf(instance.CurrentNodeId);
        var reason = to switch
        {
            RequestStatus.Rejected => "The request was rejected.",
            RequestStatus.RevisionRequested => "The request was sent back for revision.",
            _ => "The workflow moved the request."
        };
        request.Status = to;
        request.UpdatedAt = DateTime.UtcNow;
        _db.History.Add(new ApprovalHistory
        {
            PurchaseRequestId = request.Id,
            ActorName = ActorName(role),
            ActorRole = role,
            Action = action switch { "submit" => "Submitted", "approve" => "Approved", "reject" => "Rejected", _ => "RevisionRequested" },
            FromStatus = from,
            ToStatus = to,
            Note = string.IsNullOrWhiteSpace(note) ? reason : note.Trim() + " " + reason,
            CreatedAt = request.UpdatedAt
        });
        await _db.SaveChangesAsync();
        return request;
    }

    private async Task Check(int id, AppRole role)
    {
        var from = (await Find(id)).Status;
        if (RequiredRole(from) != role)
            throw new InvalidOperationException($"{role} cannot act on a request that is {from}.");
    }

    private async Task<WorkflowInstance> Send(string? instanceId, string action, Dictionary<string, object?> data, AppRole role, string? note)
    {
        if (string.IsNullOrWhiteSpace(instanceId))
            throw new InvalidOperationException("This request has no workflow.");

        try
        {
            return await _engine.TransitionAsync(instanceId, action, data, ActorName(role), note, userRoles: [role.ToString()]);
        }
        catch (WorkflowException ex)
        {
            throw new InvalidOperationException(ex.Message);
        }
    }
    private static RequestStatus StatusOf(string? nodeId) => nodeId switch
    {
        "draft" => RequestStatus.Draft,
        "revision" => RequestStatus.RevisionRequested,
        "it-security" => RequestStatus.PendingItSecurity,
        "dept-manager" => RequestStatus.PendingDeptManager,
        "finance" => RequestStatus.PendingFinance,
        "compliance" => RequestStatus.PendingCompliance,
        "general-manager" => RequestStatus.PendingGeneralManager,
        "approved" => RequestStatus.Approved,
        "rejected" => RequestStatus.Rejected,
        _ => throw new InvalidOperationException($"Unknown workflow step '{nodeId}'.")
    };

    private static Dictionary<string, object?> Fields(PurchaseRequest request) => new()
    {
        ["requestId"] = request.Id,
        ["amount"] = request.Amount,
        ["department"] = request.Department,
        ["category"] = request.Category,
        ["isUrgent"] = request.IsUrgent,
        ["isInternational"] = request.IsInternational,
        ["isRevision"] = request.IsRevision
    };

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
