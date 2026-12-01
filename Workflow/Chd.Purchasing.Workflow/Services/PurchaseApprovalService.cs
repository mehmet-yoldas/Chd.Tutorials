using System.Text.Json;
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
        if (string.IsNullOrWhiteSpace(instanceId))
            return null;

        var instance = await _workflows.GetInstanceAsync(instanceId);
        if (instance == null)
            return null;

        var definition = instance.DefinitionSnapshot ?? await _workflows.GetDefinitionAsync(instance.DefinitionId);
        if (definition?.RootNode == null)
            return null;

        var visited = instance.History.Select(entry => entry.ToNodeId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var nodes = new Dictionary<string, Node>(StringComparer.OrdinalIgnoreCase);
        Collect(definition.RootNode, nodes);
        return Build(definition.RootNode.Id, instance.CurrentNodeId, visited, nodes, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
    }

    private static void Collect(Node node, Dictionary<string, Node> nodes)
    {
        nodes[node.Id] = node;
        foreach (var child in node.Children)
            Collect(child, nodes);
    }

    private static FlowNode Build(string id, string currentId, HashSet<string> visited, Dictionary<string, Node> nodes, HashSet<string> path)
    {
        var node = nodes[id];
        var next = new List<FlowNode>();
        if (!path.Add(id))
        {
            return new FlowNode(
                node.Id,
                string.IsNullOrWhiteSpace(node.Title) ? node.Name : node.Title,
                string.Equals(node.Id, currentId, StringComparison.OrdinalIgnoreCase),
                visited.Contains(node.Id),
                next);
        }

        foreach (var child in node.Children)
        {
            if (nodes.ContainsKey(child.Id))
                next.Add(Build(child.Id, currentId, visited, nodes, path));
        }
        path.Remove(id);

        return new FlowNode(
            node.Id,
            string.IsNullOrWhiteSpace(node.Title) ? node.Name : node.Title,
            string.Equals(node.Id, currentId, StringComparison.OrdinalIgnoreCase),
            visited.Contains(node.Id),
            next);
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
        await Move(request.WorkflowInstanceId, "start", Fields(request), AppRole.Employee, null);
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

    public async Task<PurchaseRequest> Reject(int id, AppRole role, string? note)
    {
        var request = await Find(id);
        await Move(request.WorkflowInstanceId, "reject", Fields(request), role, note);
        return await Find(id);
    }

    public async Task<PurchaseRequest> Revise(int id, AppRole role, string? note)
    {
        var request = await Find(id);
        await Move(request.WorkflowInstanceId, "revise", Fields(request), role, note);
        return await Find(id);
    }

    [WorkflowLegacyAction("submit-purchase", DisplayName = "Submit purchase", Category = "Purchase")]
    public Task RecordSubmit(WorkflowActionContext context) => Record(context, "Submitted", false);

    [WorkflowLegacyAction("approve-purchase", DisplayName = "Approve purchase", Category = "Purchase")]
    public Task RecordApprove(WorkflowActionContext context) => Record(context, "Approved", false);

    [WorkflowLegacyAction("reject-purchase", DisplayName = "Reject purchase", Category = "Purchase")]
    public Task RecordReject(WorkflowActionContext context) => Record(context, "Rejected", false);

    [WorkflowLegacyAction("revise-purchase", DisplayName = "Revise purchase", Category = "Purchase")]
    public Task RecordRevise(WorkflowActionContext context) => Record(context, "RevisionRequested", true);

    private async Task Move(string? instanceId, string action, Dictionary<string, object?> data, AppRole role, string? note)
    {
        if (string.IsNullOrWhiteSpace(instanceId))
            throw new InvalidOperationException("This request has no workflow.");

        try
        {
            await _engine.TransitionAsync(instanceId, action, data, ActorName(role), note, userRoles: [role.ToString()]);
        }
        catch (WorkflowException ex)
        {
            throw new InvalidOperationException(ex.Message);
        }
    }

    private async Task Record(WorkflowActionContext context, string action, bool revision)
    {
        var request = await Find(ReadInt(context.Instance.Data, "requestId"));
        var from = request.Status;
        var to = StatusOf(context.TargetNode?.Id);
        if (revision)
        {
            request.IsRevision = true;
            request.RevisionCount += 1;
        }

        var reason = action switch
        {
            "Rejected" => "The request was rejected.",
            "RevisionRequested" => "The request was sent back for revision.",
            _ => "The workflow moved the request."
        };
        request.Status = to;
        request.UpdatedAt = DateTime.UtcNow;
        _db.History.Add(new ApprovalHistory
        {
            PurchaseRequestId = request.Id,
            ActorName = string.IsNullOrWhiteSpace(context.UserId) ? ActorName(RoleOf(context)) : context.UserId,
            ActorRole = RoleOf(context),
            Action = action,
            FromStatus = from,
            ToStatus = to,
            Note = string.IsNullOrWhiteSpace(context.Comment) ? reason : context.Comment.Trim() + " " + reason,
            CreatedAt = request.UpdatedAt
        });
        await _db.SaveChangesAsync();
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

    private static AppRole RoleOf(WorkflowActionContext context)
    {
        foreach (var role in context.UserRoles)
        {
            if (Enum.TryParse<AppRole>(role, out var parsed))
                return parsed;
        }
        return AppRole.Employee;
    }

    private static int ReadInt(IDictionary<string, object?> data, string key)
    {
        if (!data.TryGetValue(key, out var raw) || raw == null)
            throw new InvalidOperationException("The workflow is missing the purchase request.");
        if (raw is JsonElement json)
            return json.ValueKind == JsonValueKind.Number ? json.GetInt32() : int.Parse(json.GetString() ?? "0");
        return Convert.ToInt32(raw);
    }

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
