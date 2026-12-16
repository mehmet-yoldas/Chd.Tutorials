# Chd.Workflow: From changing code paths to editable process rules

[Turkish version](./Chd.Workflow.Purchasing.tr.md)

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) stores a definition and the running copy of a piece of work. The definition is the tree drawn in Designer. A node is a step: purchase, finance, compliance, general manager. A transition is an action: submit, approve, reject, revise. The transition's target is the next node. `AllowedRoles` on the node says who may act on that step.

Each request is an instance. The instance carries the definition as it was when the request opened. That copy is `DefinitionSnapshot`. It also carries the current node, the form data, and the history. A later Save in Designer leaves a request already on the path alone. A new request opens on the new drawing.

The screen is in [qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react). `TreeDesigner` draws the tree. `WorkflowInbox` lists the work waiting on a role. `WorkflowRunner` opens the form and the actions of the current node.

The two shapes of the purchase code are on this page, under [The code before](#the-code-before). The running Before/After demo is at `http://localhost:3339/` for the workflow version.

## The value is not limited to purchase approvals

Purchase is a concrete example of a broader problem: changing business processes are often encoded as long conditional paths inside an application. Menu 2 puts that logic in `Route`; `Explain` repeats conditions to describe the history, and the screen keeps its own understanding of status and roles. In a larger system, answering "why did this request go there?" can mean reading hundreds of lines across multiple layers.

Menu 3 removes the routing branches from the service. The application sends an action and the request data to `TransitionAsync`; the engine reads the stored definition and chooses the next node. The attributed methods hold the business checks and side effects, and `Act` writes the status and the history row, but none of them calculates the route. The service becomes easier to follow, and the same decision is no longer reimplemented in routing code and history explanations.

A process owner can edit and save a route in Designer without tracing the application code or shipping a code release for that policy change. Validation, persistence, payments, and other business side effects remain in the application. Chd.Workflow moves the **process sequence and conditional routing policy** to an editable definition; it does not move all business logic into a screen.

The service passes an action name and the request fields to `TransitionAsync`. Several transitions may share that action. The engine evaluates them by `Order` and selects the first whose condition is empty or true. An empty condition is the fallback and belongs last. Then the transition's action handler runs.

`[WorkflowAction]` is for a step written for the workflow. `[WorkflowLegacyAction]` is for a method that already exists. The method keeps its original name and parameters and appears directly in the Designer's list — its parameters (`id`, `role`, `note`) are bound automatically from the transition data passed to `TransitionAsync`.

The application submits an action and its business data. The workflow definition selects the next step. The attributed method checks the actor and applies its side effect, and `Act` then writes the new status and the history row. The UI shows the current step and the actions available to the current role.

Each running request keeps the definition snapshot it started with. The detail screen can show that same definition and highlight the current node; a process owner edits the current definition in Designer.

## When to use it

Use it when the next step depends on a role, an amount, a department, a category, urgency, or an exception. When more than one person approves. When the owner of the rule does not read code. When a new step will appear during the year, a role will be skipped, or a threshold will move.

A record that one person owns, that never branches, and that nobody will change later stays a status field. Chd.Workflow is for the work whose order itself will change. Purchase, leave, and support are that work.

## What the hard-coded version requires

The Before implementation chooses the next status in `Route`, a method of more than 60 lines with branches for amount, department, category, urgency, international purchases, and revisions. The order of the conditions matters, but the compiler cannot identify a rule that is in the wrong order.

`Explain` then repeats many of those decisions to produce the history text. The screen also maintains its own status and role behavior. A change to a threshold or approval step therefore requires tracing the routing logic and keeping the history, screen, and tests consistent. In a larger application, those decisions can be spread across hundreds of lines and several services.

## What changes in the workflow version

The process owner can see the steps and conditions in Designer and change a route there. A threshold change no longer requires finding the corresponding `if`, updating a duplicate condition in the history method, rebuilding, and deploying the application. New requests use the saved definition; existing requests keep the definition snapshot they started with.

This does not remove application responsibilities. Validation, persistence, payment operations, and other side effects stay in code. The workflow definition owns the sequence of steps and conditional routing; the application invokes actions and handles their business effects.

## The application code after the change

The screen still calls submit, approve, reject, and revise. The service still saves the request and passes its fields to the engine; it no longer selects the next status. That routing logic has moved out of the service, which is why the application code is shorter and easier to follow: `PurchaseApprovalService.cs` is 253 lines in Menu 3 against 275 in Menu 2.

For an action, the engine evaluates its transitions in `Order` and selects the first whose condition is empty or true. An empty condition is the fallback and belongs last. If no transition matches, the action is rejected.

“IT, and 15.000 or international, goes to security” is an arrow leaving the purchase node. The condition sits on the arrow: `category == 'IT' AND (amount >= 15000 OR isInternational == true)`. The manager hovers the line and reads it. They click the line and edit that arrow. They change 15.000 to 20.000 and press Save. The database takes the new definition. There is no build.

A request already walking carries the definition from the moment it opened. The new drawing applies to the next request. You can tell the manager that without writing an exception inside the method.

`Act` reads the node the engine reached (`instance.CurrentNodeId`) and writes the history row for that node. The note and the path do not each build a condition. The path is the arrow. The note is the node that was reached.

A new fact (“framework contract”) is still a field. The service writes it, and the condition can see it. The chair and the threshold stay on the arrow.

## Looking at the same picture

You and the manager look at the same tree in Designer. They see the chair. You see the condition that will be saved. “This arrow goes to finance because it is international and 40.000” is the condition on the line.

When the tree gets crowded, the view changes. Tree lays the steps in rows. Radial lays them in rings. Custom is the arrangement you get by dragging a node. Zoom sits on the same bar.

The role sits on the node. A person who is not on that list does not see the action, and the transition is rejected. Approve is still one button. The split is the conditions on the arrows that leave it.

## What the packages give you

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) stores the definition, the running copy, the history, and the choice of arrow. [qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react) supplies the screens: designer, inbox, runner, forms, and notification settings. An application that does not want to build those screens takes them.

This sample wrote its own Request, Inbox, and detail, so menu 2 and menu 3 look like the same application. The ready screens stay in the package. The next process (leave, support) does not open a second `Route` method. It uses the same engine and the same designer.

The developer writes the side effect once: record the row, pass the fields. They stop being the editor of the org chart. The policy is a version of the definition. It is not the git history of `Route`.

## One step

`TransitionAsync` does the following:

1. It rejects the call when `AllowedRoles` on the current node does not include the user.
2. It orders the arrows of that action by `Order` and takes the first whose `Guard` is empty or true. An empty guard is the remaining case and belongs last. If none match, the action is rejected.
3. It runs `GuardHandlers` on the chosen arrow. The output is written on `instance.Data` under the guard's name. The guard may stop the transition or name another target node.
4. `RuleHandler`, `ActionCondition`, and `RuleMappings` may still change the target. The designer edits the arrow condition and does not draw a second condition box.
5. `ActionHandler` runs. In the purchase demo this is the method marked with `[WorkflowLegacyAction]`: `Submit`, `Approve`, `Reject`, or `Revise`.
6. The current node becomes the target, and a history row is written.

## How the After demo uses Chd.Workflow

The After demo is `Workflow/Chd.Purchasing.Workflow` (menu 3). It references one Chd package, [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow). Menu 2 (`Chd.Purchasing`) has no Chd package at all.

**Where it is wired.** `Program.cs` registers the engine with the PostgreSQL connection and its own `work_flow` schema, and starts it after the app is built:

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

**Where the process comes from.** The route is a stored definition. A FluentMigrator migration (`Migrations/PurchaseWorkflowDefinition.cs`) inserts the definition `purchase-approval` into `work_flow.workflow_definitions` from the embedded file `purchase-approval.json`, and `PurchaseWorkflowConditions.cs` updates its conditions. `Program.cs` runs them with `MigrateUp()` after the engine has started. This is plain FluentMigrator; the demo does not use the Chd.Migrations package.

**How the service uses it.** `PurchaseApprovalService` gets `IWorkflowEngine` and `IWorkflowRepository` from dependency injection. A new request creates an instance and the service only names the action:

```csharp
var instance = await _engine.CreateInstanceAsync("purchase-approval", Fields(request), EmployeeName);
// ...
return await _engine.TransitionAsync(instanceId, action, data, ActorName(role), note, userRoles: [role.ToString()]);
```

The four existing service methods become workflow actions with `[WorkflowLegacyAction]`, shown in [The code after](#the-code-after).

**See it working.** Run menu **3**, create a request and send it through the approvals. Open **Designer** as **General Manager** and edit a transition of the `purchase-approval` definition: the next request follows the new rule without a code change. The definition itself is a row in `chd_purchasing_workflow`, table `work_flow.workflow_definitions`.

## Run the Before / After comparison

Set `Chd.Tutorials.Launcher` as the startup project, press F5, and choose one of the two purchase demos:

| Menu | Screen | API | Routing decision |
|---|---|---|---|
| **2. Workflow Before Implementing Demo** | http://localhost:3337/ | http://localhost:3336/ | C# conditions in `Route` |
| **3. Workflow After Implementing Demo** | http://localhost:3339/ | http://localhost:3338/ | Workflow definition stored in PostgreSQL |

Menu 2 uses SQLite. Menu 3 requires Docker Desktop and uses the `chd_purchasing_workflow` database. Select **General Manager**, open **Designer**, and edit a transition from the purchase node. Save it and test the changed route with a new request.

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

The screen still calls submit, approve, reject, and revise. The controller hands each call to one method, `Act`, and `Act` asks the engine for one step.

```csharp
[HttpPost("requests/{id:int}/submit")]
public Task<ActionResult<RequestRow>> Submit(int id) => Act(id, role => _approvals.Act(id, role, "submit"));

[HttpPost("requests/{id:int}/approve")]
public Task<ActionResult<RequestRow>> Approve(int id, Decision? decision) =>
    Act(id, role => _approvals.Act(id, role, "approve", decision?.Note));
```

`reject` and `revise` follow the same pattern, and `PurchasingSeed` fills the demo data with the same `approvals.Act(...)` calls.

The four service methods keep the exact names and parameters they had in Menu 2. `[WorkflowLegacyAction]` registers each one directly in the Designer so any transition can invoke it as-is.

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

`Check` is the one private helper the four share. It throws when the role is not the one the current status requires. Menu 2 returned `Task<PurchaseRequest>` from these methods; here they return `Task`, and `Act` returns the updated request.

`Act` is the one place that starts a transition. It passes the request fields plus `id`, `role`, and `note` to `TransitionAsync`, then reads the node the engine reached and writes the status and the history row. Only the start and the end of the method are shown.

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
    // ... adds the ApprovalHistory row for from -> to, then SaveChangesAsync()
    return request;
}

// inside Send:
return await _engine.TransitionAsync(instanceId, action, data, ActorName(role), note, userRoles: [role.ToString()]);
```

`PurchaseApprovalService.cs` is **253 lines** in Menu 3 and **275 lines** in Menu 2, and the Menu 3 file also holds the live `Flow` helper (19 lines) that marks the current step on the diagram. `Route` (64 lines in Menu 2) and `Explain` (38 lines) are gone.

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

Open both menus for the same purchase. A server purchase still goes through IT security, finance, compliance, and the general manager. In menu 2, `Route` returns each next status. In menu 3, the stored workflow definition selects the next node.
