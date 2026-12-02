namespace Chd.Purchasing.Workflow.Models;

public enum RequestStatus
{
    Draft,
    Submitted,
    PendingItSecurity,
    PendingDeptManager,
    PendingFinance,
    PendingCompliance,
    PendingGeneralManager,
    RevisionRequested,
    Approved,
    Rejected
}

public enum AppRole
{
    Employee,
    ITSecurity,
    DeptManager,
    Finance,
    GeneralManager
}

public class PurchaseRequest
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public string Department { get; set; } = "";
    public string Category { get; set; } = "";
    public bool IsUrgent { get; set; }
    public bool IsInternational { get; set; }
    public bool IsRevision { get; set; }
    public int RevisionCount { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Draft;
    public string CreatedBy { get; set; } = "";
    public string? WorkflowInstanceId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<ApprovalHistory> History { get; set; } = [];
}

public class ApprovalHistory
{
    public int Id { get; set; }
    public int PurchaseRequestId { get; set; }
    public PurchaseRequest? PurchaseRequest { get; set; }
    public string ActorName { get; set; } = "";
    public AppRole ActorRole { get; set; }
    public string Action { get; set; } = "";
    public RequestStatus FromStatus { get; set; }
    public RequestStatus ToStatus { get; set; }
    public string Note { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public record SaveRequest(
    string Title,
    string Description,
    decimal Amount,
    string Department,
    string Category,
    bool IsUrgent,
    bool IsInternational);

public record Decision(string? Note);

public record HistoryRow(
    int Id,
    string ActorName,
    string ActorRole,
    string Action,
    string FromStatus,
    string ToStatus,
    string Note,
    DateTime CreatedAt);

public record RequestRow(
    int Id,
    string Title,
    string Description,
    decimal Amount,
    string Department,
    string Category,
    bool IsUrgent,
    bool IsInternational,
    bool IsRevision,
    int RevisionCount,
    string Status,
    string CreatedBy,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string? WorkflowInstanceId,
    IReadOnlyList<string> Actions);

public record FlowNode(string Id, string Title, bool Current, bool Visited, IReadOnlyList<FlowNode> Next);

public record RequestDetail(RequestRow Request, IReadOnlyList<HistoryRow> History, FlowNode? Flow);
