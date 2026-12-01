# Chd.Workflow

[Türkçe](./Chd.Workflow.md)

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) stores a definition and the running copy of a piece of work. The definition is the tree drawn in Designer. A node is a step: purchase, finance, compliance, general manager. A transition is an action: submit, approve, reject, revise. The transition's target is the next node. `AllowedRoles` on the node says who may act on that step.

Each request is an instance. The instance carries the definition as it was when the request opened. That copy is `DefinitionSnapshot`. It also carries the current node, the form data, and the history. A later Save in Designer leaves a request already on the path alone. A new request opens on the new drawing.

The screen is in [qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react). `TreeDesigner` draws the tree. `WorkflowInbox` lists the work waiting on a role. `WorkflowRunner` opens the form and the actions of the current node.

The two shapes of the purchase code are on this page, under [The code before](#the-code-before).

## What it is for

The service does not return the next status. It passes an action name and the request fields to `TransitionAsync`. Several arrows may share that action. The engine walks them by `Order` and takes the first whose condition is empty or true. An empty condition is the remaining case and belongs last. Then the transition's action handler runs.

`[WorkflowAction]` is for a step written for the workflow. `[WorkflowLegacyAction]` is for a method that already exists. The method signature stays, and the method appears in the designer's list. The handler reads the node the engine reached from `WorkflowActionContext.TargetNode` and writes the row for that node.

Approve writes the history. The arrow on the tree is the order. The business layer conducts: it names the action. Which chair enters is the saved tree.

The screen keeps no step list of its own. The detail draws the tree stored with the request and marks the current node. The manager opens the same picture in Designer.

## When to use it

Use it when the next step depends on a role, an amount, a department, a category, urgency, or an exception. When more than one person approves. When the owner of the rule does not read code. When a new step will appear during the year, a role will be skipped, or a threshold will move.

A record that one person owns, that never branches, and that nobody will change later stays a status field. Chd.Workflow is for the work whose order itself will change. Purchase, leave, and support are that work.

## A manager asks, and the code cannot answer

The general manager says: “IT above 15.000 goes to security. International goes to finance even when the amount is small. A small, non-urgent sales request ends with the department manager. 40.000 and international stops at compliance.”

You open `Route`. The manager sits beside you. You are both looking at the same screen. They hear their sentences. You see nested `if`s. The first match wins. A true sentence further down never runs, because an earlier branch already returned. Explaining that means reading the method from the top, holding the amount and the flags in your head.

The meeting ends with neither of you sure. They stated the policy. You have not yet built which line wins. The change was a sentence. The work became a reading.

## What the code forces on you

`Route` chooses the next chair. Amount, department, category, urgency, an international flag, and a revision each open another branch. The order of the lines is the policy. Swap 15.000 and 25.000 and the branches underneath take a different request. The compiler does not call that an error.

The same decision is written again for the history note. “A revision of 10.000 or more returns to finance” builds the same condition as one `if` above. Change one and leave the other, and the note describes a destination the request never reached.

The screen keeps the path in its own list. A new chair (compliance) is an enum value, a label, an inbox filter, and a report column. Until the three agree, the process is half changed.

In this demo the spread is still inside one service. `Route` runs past sixty lines. The method that writes the note builds the same decision again. In a real purchase, leave, or support process those branches spread across services, screens, and reports. “Why did this request reach the general manager?” means reading all of those lines with the real amount and flags. In a complex company that reading runs to thousands of lines.

## Why a change is hard

- The owner of the rule does not read code. They ask you for the policy, then wait while you read.
- Finding the right line means tracing the method until a branch wins. Search is not enough. Order matters.
- Moving a threshold is a build, a test, and a release. The manager waits for a version to move a number.
- Requests already on the path and the new rule share one method. Keeping the old request on the old rule is something you have to write. Usually you do not. The method is the only copy.
- The test is a matrix: department, amount, international, urgent, revision, current status. Each cell is a call. Holding the matrix in your head is reading the code.
- A new approver is a status, a role check, a screen, and a report. Skipping a chair is the same work.
- When the person who knows the process is away, the process is frozen. The answer is inside `Route`, and it is not there.
- What you read together is not a picture the manager can change. A ticket is opened. You schedule it. The rule waits.

## What the later code leaves behind

The screen still calls submit, approve, reject, and revise. The service still saves the request. It passes amount, department, category, urgency, international, and revision to the engine. It does not choose the next chair.

The engine walks the arrows of that action by `Order`. It takes the first whose condition is empty or true. An empty condition is the remaining case and belongs last. If none match, the action is rejected.

“IT, and 15.000 or international, goes to security” is an arrow leaving the purchase node. The condition sits on the arrow: `category == 'IT' AND (amount >= 15000 OR isInternational == true)`. The manager hovers the line and reads it. They click the line and edit that arrow. They change 15.000 to 20.000 and press Save. The database takes the new definition. There is no build.

A request already walking carries the definition from the moment it opened. The new drawing applies to the next request. You can tell the manager that without writing an exception inside the method.

The record method stays. It reads the node the engine reached from `context.TargetNode` and writes the history row for that node. The note and the path do not each build a condition. The path is the arrow. The note is the node that was reached.

A new fact (“framework contract”) is still a field. The service writes it, and the condition can see it. The chair and the threshold stay on the arrow.

## Looking at the same picture

You and the manager look at the same tree in Designer. They see the chair. You see the condition that will be saved. “This arrow goes to finance because it is international and 40.000” is the condition on the line.

When the tree gets crowded, the view changes. Tree lays the steps in rows. Radial lays them in rings. Custom is the arrangement you get by dragging a node. Zoom sits on the same bar.

The role sits on the node. A person who is not on that list does not see the action, and the transition is rejected. Approve is still one button. The split is the conditions on the arrows that leave it.

## What the packages give you

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) stores the definition, the running copy, the history, and the choice of arrow. [qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react) supplies the screens: designer, inbox, runner, forms, and notification settings. An application that does not want to build those screens takes them.

This sample wrote its own Request, Inbox, and detail, so menu 3 and menu 4 look like the same application. The ready screens stay in the package. The next process (leave, support) does not open a second `Route` method. It uses the same engine and the same designer.

The developer writes the side effect once: record the row, pass the fields. They stop being the editor of the org chart. The policy is a version of the definition. It is not the git history of `Route`.

## One step

`TransitionAsync` does the following:

1. It rejects the call when `AllowedRoles` on the current node does not include the user.
2. It orders the arrows of that action by `Order` and takes the first whose `Guard` is empty or true. An empty guard is the remaining case and belongs last. If none match, the action is rejected.
3. It runs `GuardHandlers` on the chosen arrow. The output is written on `instance.Data` under the guard's name. The guard may stop the transition or name another target node.
4. `RuleHandler`, `ActionCondition`, and `RuleMappings` may still change the target. The designer edits the arrow condition and does not draw a second condition box.
5. `ActionHandler` runs. In the purchase demo this is the record method marked with `[WorkflowLegacyAction]`.
6. The current node becomes the target, and a history row is written.

## Run

Set `Chd.Demo.Launcher` as the startup project, press F5, and choose Workflow. The API and the screen open together at http://localhost:5088. Docker has to be running. When PostgreSQL is missing, the sample starts `postgres:16` and creates the `chd_workflow_sample` database.

| Piece | Path | Address |
|---|---|---|
| API | `Workflow/Chd.Workflow.Sample` | http://localhost:5088 |
| Swagger | the same process | http://localhost:5088/swagger |
| Screen | `Workflow/chd-workflow-sample-ui` | http://localhost:5174 |

The API opens with `builder.AddWorkflow`. The sample reads identity from the `X-Workflow-User` and `X-Workflow-Roles` headers.

Three flows are ready to click:

- Leave. An employee enters days and a reason. A manager approves or rejects.
- Purchase. Amounts under 10.000 go to a manager. 10.000 and above go to finance.
- Support. High priority goes to a supervisor. The rest goes to operations.

Sample notes: [Workflow/Chd.Workflow.Sample/README.md](../Workflow/Chd.Workflow.Sample/README.md).

The purchase screens before and after workflow are separate menu items. Menu 4 needs Docker.

| Menu | Screen | API | What it shows |
|---|---|---|---|
| 3. Workflow Before Implementing Demo | http://localhost:3337 | http://localhost:3336 | `Chd.Purchasing`. SQLite. `Route` chooses the next status. |
| 4. Workflow After Implementing Demo | http://localhost:3339 | http://localhost:3338 | `Chd.Purchasing.Workflow`. PostgreSQL database `chd_purchasing_workflow`. The same screens. The stored tree chooses the order. |

On menu 4, choose General Manager. Designer sits beside Request and Inbox. The tree fills the area under the header.

## The code before

`Submit` and `Approve` do not know the approvers. They hand the request to `Route`.

```csharp
public Task<PurchaseRequest> Submit(int id, AppRole role) =>
    Move(id, role, "Submitted", static (request, from) => Route(request, from));

public Task<PurchaseRequest> Approve(int id, AppRole role, string? note) =>
    Move(id, role, "Approved", static (request, from) => Route(request, from), note);
```

The process is `Route`. Amount, department, category, urgency, an international flag, and a revision each open another branch.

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

`Explain` repeats those branches so the history note can be written. A revision of 10.000 or more returns to finance. IT at 15.000 or more goes to security. 40.000 and international goes to compliance. Each of those sentences builds the same condition as one if above. If the condition changes in one place and stays in the other, the note describes a destination the request never reached.

## The code after

The screen still calls submit, approve, reject, and revise. Those methods ask the engine for one step.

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

The methods that update the purchase row stay. `[WorkflowLegacyAction]` puts them on the designer’s list. The designer selects them on a transition.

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

`Record` writes the history row for the node the engine reached. It reads that node from `context.TargetNode`. It does not choose it.

Choose **General Manager** in the role list. **Designer** sits beside Request and Inbox. That screen is `TreeDesigner`. The purchase flow is already open. Change a node or a transition and press Save. The save writes the workflow to the database.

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

Open both menus on the same purchase. Sunucu alımı still walks IT security, finance, compliance, and the general manager. On menu 3 that walk is the status `Route` returned. On menu 4 it is the current node on the stored tree.
