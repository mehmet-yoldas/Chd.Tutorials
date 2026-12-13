using Chd.Purchasing.Workflow.Data;
using Chd.Purchasing.Workflow.Models;
using Chd.Purchasing.Workflow.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Chd.Purchasing.Workflow.Controllers;

[ApiController]
[Route("api")]
public class RequestsController : ControllerBase
{
    private readonly PurchasingDbContext _db;
    private readonly PurchaseApprovalService _approvals;

    public RequestsController(PurchasingDbContext db, PurchaseApprovalService approvals)
    {
        _db = db;
        _approvals = approvals;
    }

    [HttpGet("requests")]
    public async Task<ActionResult<List<RequestRow>>> All()
    {
        if (!TryRole(out var role))
            return BadRequest();

        var requests = await _db.Requests.OrderByDescending(request => request.UpdatedAt).ToListAsync();
        return requests.Select(request => Map(request, role)).ToList();
    }

    [HttpGet("inbox")]
    public async Task<ActionResult<List<RequestRow>>> Inbox()
    {
        if (!TryRole(out var role))
            return BadRequest();

        var requests = await _approvals.Inbox(role);
        return requests.Select(request => Map(request, role)).ToList();
    }

    [HttpGet("requests/{id:int}")]
    public async Task<ActionResult<RequestDetail>> Get(int id)
    {
        if (!TryRole(out var role))
            return BadRequest();

        var request = await _db.Requests.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (request == null)
            return NotFound();

        var entries = await _db.History.AsNoTracking()
            .Where(entry => entry.PurchaseRequestId == id)
            .OrderBy(entry => entry.Id)
            .ToListAsync();
        var history = entries.Select(entry => new HistoryRow(
            entry.Id,
            entry.ActorName,
            entry.ActorRole.ToString(),
            entry.Action,
            entry.FromStatus.ToString(),
            entry.ToStatus.ToString(),
            entry.Note,
            entry.CreatedAt)).ToList();

        var flow = await _approvals.Flow(request.WorkflowInstanceId);
        return new RequestDetail(Map(request, role), history, flow);
    }

    [HttpPost("requests")]
    public async Task<ActionResult<RequestRow>> Create(SaveRequest input)
    {
        if (!TryRole(out var role) || role != AppRole.Employee)
            return BadRequest();

        try
        {
            var request = await _approvals.Create(input);
            return Map(request, role);
        }
        catch (InvalidOperationException)
        {
            return BadRequest();
        }
    }

    [HttpPut("requests/{id:int}")]
    public async Task<ActionResult<RequestRow>> Update(int id, SaveRequest input)
    {
        if (!TryRole(out var role))
            return BadRequest();

        try
        {
            var request = await _approvals.Update(id, role, input);
            return Map(request, role);
        }
        catch (InvalidOperationException ex) when (ex.Message == "Request not found.")
        {
            return NotFound();
        }
        catch (InvalidOperationException)
        {
            return Conflict();
        }
    }

    [HttpPost("requests/{id:int}/submit")]
    public Task<ActionResult<RequestRow>> Submit(int id) => Act(id, role => _approvals.Act(id, role, "submit"));

    [HttpPost("requests/{id:int}/approve")]
    public Task<ActionResult<RequestRow>> Approve(int id, Decision? decision) =>
        Act(id, role => _approvals.Act(id, role, "approve", decision?.Note));

    [HttpPost("requests/{id:int}/reject")]
    public Task<ActionResult<RequestRow>> Reject(int id, Decision? decision) =>
        Act(id, role => _approvals.Act(id, role, "reject", decision?.Note));

    [HttpPost("requests/{id:int}/revise")]
    public Task<ActionResult<RequestRow>> Revise(int id, Decision? decision) =>
        Act(id, role => _approvals.Act(id, role, "revise", decision?.Note));

    private async Task<ActionResult<RequestRow>> Act(int id, Func<AppRole, Task<PurchaseRequest>> run)
    {
        if (!TryRole(out var role))
            return BadRequest();

        try
        {
            var request = await run(role);
            return Map(request, role);
        }
        catch (InvalidOperationException ex) when (ex.Message == "Request not found.")
        {
            return NotFound();
        }
        catch (InvalidOperationException)
        {
            return Conflict();
        }
    }

    private bool TryRole(out AppRole role)
    {
        return Enum.TryParse(Request.Headers["X-Role"].ToString(), out role);
    }

    private static RequestRow Map(PurchaseRequest request, AppRole role) => new(
        request.Id,
        request.Title,
        request.Description,
        request.Amount,
        request.Department,
        request.Category,
        request.IsUrgent,
        request.IsInternational,
        request.IsRevision,
        request.RevisionCount,
        request.Status.ToString(),
        request.CreatedBy,
        request.CreatedAt,
        request.UpdatedAt,
        request.WorkflowInstanceId,
        PurchaseApprovalService.ActionsFor(role, request.Status));
}
