# Chd.Workflow Reference

Detailed reference for [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow/). The package README covers installation and the main usage.

[![NuGet](https://img.shields.io/nuget/v/Chd.Workflow.svg)](https://www.nuget.org/packages/Chd.Workflow/)
[![Downloads](https://img.shields.io/nuget/dt/Chd.Workflow.svg)](https://www.nuget.org/packages/Chd.Workflow/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![npm](https://img.shields.io/npm/v/qp-workflow-react.svg)](https://www.npmjs.com/package/qp-workflow-react)

**Chd.Workflow** is a lightweight workflow engine for ASP.NET Core applications. It helps you model business processes as a tree of nodes and transitions instead of spreading workflow logic across controllers, services, and large `if/else` blocks.

The package is designed for practical business applications. You define the process structure once, then let the engine manage state movement, validation, transition execution, history, runtime data, and API exposure.

[Chd.Workflow](#architecture) is the engine. [qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react) is the UI. [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials) is the host that runs both.

Typical usage areas include:

- approval flows,
- budget and purchase requests,
- leave and HR processes,
- document review,
- onboarding or operational checklists,
- internal admin workflows.

The package is a business process engine. The screens and methods you already have stay in place. The `if` and `else` that choose the next step move into the stored definition, and a process owner changes them from the designer.

---

## Table of Contents

- [A small process and every menu](#a-small-process-and-every-menu)
- [How the engine works](#how-the-engine-works)
- [Connecting an existing project](#connecting-an-existing-project)
- [Why this package exists](#why-this-package-exists)
- [Main capabilities](#main-capabilities)
- [Architecture](#architecture)
- [Installation](#installation)
- [Quick start](#quick-start)
- [Hosting model](#hosting-model)
- [Configuration with `ChdWorkflowOptions`](#configuration-with-chdworkflowoptions)
- [Identity and stage roles](#identity-and-stage-roles)
- [Participant directory and notifications](#participant-directory-and-notifications)
- [REST API overview](#rest-api-overview)
- [Fields the designer saves](#fields-the-designer-saves)
- [Database providers and persistence](#database-providers-and-persistence)
- [Frontend integration](#frontend-integration)
- [Sample, tests, and demo](#sample-tests-and-demo)
- [Migration advice](#migration-advice)
- [Troubleshooting](#troubleshooting)
- [License](#license)

---

## A small process and every menu

Leave, purchase, budget, and document review are business processes. Someone acts, and the next step depends on the request. In application code that choice is a chain of `if` and `else`. Chd.Workflow stores that chain. Your method still validates the request, writes the database, and sends the mail. The engine only answers which step comes next.

The screen you already have keeps its buttons. Changing a limit is a save in the designer. It is not a new application build. [How the engine works](#how-the-engine-works) and [Connecting an existing project](#connecting-an-existing-project) come after the menus.

The menus are the same on a large process and on a four-step one. **Add** opens this process. It is unsaved until **Save**. **Flow** lays the steps from left to right.

![Add opens Start, Review, Approve, and Reject. Flow is selected.](https://raw.githubusercontent.com/mehmet-yoldas/Chd.Tutorials/master/Docs/images/designer-new-tree.png)

- Start goes to Review with `submit`.
- Review goes to Approve with `approve`.
- Review goes to Reject with `reject`.

The line under the toolbar is the whole gesture set: pull a line from the bottom handle, right-click for properties, double-click to rename.

### On a step

Move onto a box.

| Gesture | Result |
|---|---|
| Hover | The step name appears. |
| Click | The step is selected. The lines stay where they are. |
| Double-click | The name becomes editable. |
| Right-click | The property menu opens. |

Right-click Review:

![Right-click on Review. Outgoing lines, new steps, roles, and form.](https://raw.githubusercontent.com/mehmet-yoldas/Chd.Tutorials/master/Docs/images/designer-node-menu.png)

The menu, from top to bottom:

| Menu | What it is for |
|---|---|
| **TRANSITIONS** | The arrows that leave this step. Each row shows the action, the target step, the **Action** list, and **Rule Condition**. The **Action** list holds the methods your project marked with an attribute. More than two rows scroll inside a window about two and a half rows tall. |
| **Choose node action** | Where the form reads prefilled values when someone opens this step. This is not the arrow. |
| **ADD CHILD NODE** | Adds a new step and an arrow to it. Approve, Reject, Pending, Submit, and Cancel are the built-in actions. A button is hidden when that action already leaves this step. **Custom...** asks for a state name and adds that step. |
| **Roles / groups** | Who may act on this step. An empty list means anyone. |
| **Form** | The inputs of this step, such as amount or department. The designer saves them with the process. The rule rows use those names. |
| **Rename Node** | Changes the title. |
| **Delete** | Removes the step. |

Click away from the menu to close it.

**Form** is where this step gets its inputs. On Review those are Amount, Department, and Urgent. **Save** writes that form into the workflow database together with the steps and the arrows. [Fields the designer saves](#fields-the-designer-saves) is the JSON in those rows. The screen you already have keeps sending the same values.

The purple handle under a box draws an arrow to a step that already exists. If that target already has an arrow from this box, draw the second condition inside the rule window instead of a second line.

### On a line

Hover a line to read its rule. A new line has none. Click the line and **Rule builder** opens on top of the diagram. The title names the action. On the new Approve line it says **Transition: approve**, and the condition is empty.

![Clicking the Approve line opens an empty Rule builder.](https://raw.githubusercontent.com/mehmet-yoldas/Chd.Tutorials/master/Docs/images/designer-line-click.png)

| Control | What it does |
|---|---|
| **Select rule...** | A C# check marked with `[WorkflowGuard]` in your project. It runs after the condition rows match. Leave it empty when the rows are enough. |
| Field, operator, value | One comparison. Operators are `==`, `!=`, `<`, `>`, `<=`, `>=`. Text values stay in quotes. Numbers and `true` / `false` do not. |
| **+ AND** | Another row inside the parentheses. Every row in the set must be true. |
| **+ OR** | Another row inside the parentheses. One true row is enough. |
| **+ ( OR )** | Opens a second parenthesized set. The arrow matches when either set is true. |
| **+ ( AND )** | Opens a second set that must also be true. |
| **Join groups** | Switches the link between two sets to OR or AND. |
| **Clear** | Removes the condition. An empty condition always matches, so put that arrow last. |
| **Preview** | The text that will be stored. |
| **Fail msg** | Shown when the rule does not match. |
| **Done** | Closes the window. Escape does the same. |

The same window opens from **Rule Condition** on a transition row.

Parentheses are one set. One set can be a single comparison. The other can be two comparisons that must both be true. Two sets on one arrow replace two arrows to the same step. On the Approve line, a request is approved when the amount is under 1000, or when the department is Sales and the request is not urgent:

```text
(amount < 1000) OR (department == 'Sales' AND isUrgent == false)
```

![One comparison, or two comparisons inside the second parentheses.](https://raw.githubusercontent.com/mehmet-yoldas/Chd.Tutorials/master/Docs/images/designer-simple-or.png)

Several arrows may share one action. The engine tries them from top to bottom and takes the first condition that is true. The narrow rule stays above the wide one.

**Save** writes the definition. New requests use it. A request already open keeps the copy it started with.

## How the engine works

The designer stores the process. The engine runs it.

`POST /instances` starts a request. The engine copies the current definition onto that request (`DefinitionSnapshot`), puts it on the Start step, and writes the first history row. Later designer saves do not change a request that is already open.

Your screen still has **Submit**, **Approve**, **Reject**. It calls `POST /instances/{id}/transition` with that action name and the fields (`amount`, `department`, `isUrgent`). The engine:

1. Loads the request and the snapshot it started with.
2. Checks that the user may act on this step (**Roles / groups**).
3. Merges the submitted fields into the request data.
4. Collects every arrow that leaves this step with that action, ordered from top to bottom.
5. Takes the first arrow whose condition is empty or true. An empty condition always matches, so it stays last. If none match, the transition is rejected.
6. Runs a C# `[WorkflowGuard]` only if you picked one on **Select rule...**. That is for a check the rows cannot express, such as calling another system. A deny comes back as `400` with `code = "GUARD_FAILED"`.
7. Runs the method you picked on the **Action** list of that arrow. That method writes your database, sends mail, updates status.
8. Moves the request to the target step, appends history, and notifies the host if you registered a notifier.

The engine does not choose the next step in C#. The arrows and their conditions do. Your method does the work after the arrow is chosen.

## Connecting an existing project

Keep the screen. Keep the methods that validate, save, and send mail. Move only the `if` / `else` that picks the next status into the designer.

`builder.AddWorkflow()` scans the calling assembly. A method with an attribute appears in the designer **Action** list. You pick it on the arrow. You do not write the process JSON by hand.

Put `[WorkflowLegacyAction]` on a method that already exists:

```csharp
[WorkflowLegacyAction("approve-purchase", DisplayName = "Approve purchase", Category = "Purchase")]
public async Task Approve(int id, AppRole role, string? note)
{
    // your existing code: check the role, update your table, send mail
}
```

A new class can use `[WorkflowAction("approve-purchase", ...)]` and `IWorkflowAction` the same way. The designer lists both.

On the arrow, choose that name in **Action**. The button on the old screen still sends `approve`. The engine finds the arrow, then calls `Approve`. The signature stays as it was. `WorkflowActionContext` is optional: add it as a parameter only when the method needs the target node, user, or comment.

A C# `[WorkflowGuard]` is optional. It appears under **Select rule...**. Leave it empty when the condition rows on the line are enough.

The host still starts and moves the request:

```csharp
var instance = await engine.CreateInstanceAsync("purchase-approval", fields, userId);
await engine.TransitionAsync(instance.Id, "submit", fields, userId, comment, userRoles: roles);
```

That is the same call the existing **Submit** button already makes, with the action name it already uses.

A limit change is a save in the designer. The next new request uses it. The application is not rebuilt for that change.

## Why this package exists

Many applications start with a very small process:

- Draft
- Submitted
- Approved
- Rejected

Over time, that process grows:

- some requests need manager approval,
- others need finance approval,
- large amounts need one more step,
- different tenants need different routing,
- each step needs a different form,
- audit and history become mandatory.

When that happens, workflow logic often becomes hard to follow. The state machine is no longer in one place. It is spread across controllers, services, validation code, and database logic.

**Chd.Workflow** solves that by giving you one structured workflow model:

- nodes describe steps,
- transitions describe possible movements,
- several arrows may share one action, and the first true condition is the route,
- actions contain business side effects,
- guards perform extra checks on the chosen arrow,
- the engine stores state and history.

This makes workflows easier to maintain, easier to visualize, and easier to evolve.

---

## Main capabilities

### Tree-based definitions
A workflow is built around a `RootNode`, and every step can contain child nodes.

### Dynamic forms
Each node can define its own fields and form behavior.

### Transition actions
Transitions can execute backend methods through `[WorkflowAction]` classes.

### Guard support
A transition can carry a `Guard` expression and, on the chosen arrow, one or more guard handlers.

### Conditions choose the arrow
Several arrows may share one action. `Order` is the priority. The engine takes the first arrow whose `Guard` is empty or true. An empty guard is the remaining case, so it belongs last. If none match, the transition is rejected.

### Rule mappings on the chosen arrow
`RuleHandler`, `ActionCondition`, and `RuleMappings` still exist. They run after an arrow has been chosen, and a matching mapping can still change the target node. The designer edits the arrow condition. It does not draw a second condition box on the line.

### Runtime instance data
Workflow instances keep runtime data and history.

### Built-in API surface
The package can expose minimal API endpoints automatically.

### Multi-provider persistence
Use in-memory storage for simple scenarios, or relational storage for real environments.

### Inbox and history
List running instances, keep a transition history, and pin each instance to the definition snapshot it started with.

### Stage permissions
`Node.AllowedRoles` hides actions and rejects transitions when the current user is not in that list. An empty list means anyone.

### Identity
The API reads the user from JWT claims first, then from `X-Workflow-User` / `X-Workflow-Roles`.

### Timeouts
`Timeout` and `TimeoutAction` remain on the node so older definitions still load. The engine does not move a step because a timeout elapsed. A step changes when an action is submitted and an arrow condition matches.

### React companion package
The engine is designed to work with **`qp-workflow-react`**: visual designer, runner, inbox, and hooks. See [Architecture](#architecture).

---
---

## Architecture

Chd.Workflow, the React package, and Chd.Tutorials share one API contract. Each package has a separate responsibility.

| Piece | Role | Start here |
|---|---|---|
| [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) | .NET engine. Definitions, instances, actions, guards, and the REST API. | [Installation](#installation) |
| [qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react) | React designer, inbox, and runner for that API. It does not store workflow state. | [package](https://www.npmjs.com/package/qp-workflow-react) · [sample](https://github.com/mehmet-yoldas/Chd.Tutorials) |
| [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials) | Open sample that hosts both. A purchase approval demo (Before and After) you can click through. | [API](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Workflow/Chd.Purchasing.Workflow) · [UI](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Workflow/chd.purchasing.workflow.web) · [how to run](https://github.com/mehmet-yoldas/Chd.Tutorials/blob/master/Docs/Chd.Workflow.Purchasing.md) |

Chd.Workflow persists definitions and instances and exposes the REST API. The React package renders the designer, inbox, and runner. Chd.Tutorials references both and includes the purchase approval workflow.

Continue with [Installation](#installation), [Frontend integration](#frontend-integration), or the [runnable sample](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Workflow/Chd.Purchasing.Workflow).

---

## Installation

Backend (this package):

```bash
dotnet add package Chd.Workflow --version 10.1.7
```

```xml
<PackageReference Include="Chd.Workflow" Version="10.1.7" />
```

React UI companion (separate npm package):

```bash
npm install qp-workflow-react@1.0.23
```

- NuGet: https://www.nuget.org/packages/Chd.Workflow
- npm: https://www.npmjs.com/package/qp-workflow-react
- Open sample (host + UI): https://github.com/mehmet-yoldas/Chd.Tutorials

Target frameworks: **.NET 8** and **.NET 10**. License: MIT.

---

## Quick start

The smallest useful setup is only a few lines.

```csharp
using Chd.Workflow.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddWorkflow();

var app = builder.Build();

await app.UseChdWorkflowAsync();

app.Run();
```

A common matching configuration looks like this:

```json
{
  "DatabaseProvider": "PostgreSQL",
  "ConnectionStrings": {
    "PostgreSQL": "Host=localhost;Database=workflow;Username=postgres;Password=secret",
    "SqlServer": "Server=localhost;Database=Workflow;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

What this setup does:

1. registers the engine,
2. resolves the storage provider,
3. optionally runs packaged migrations,
4. maps the API under the configured prefix.

---

## Hosting model

The current package uses a single main registration style:

```csharp
builder.AddWorkflow();
```

You can also use typed overloads when the host application wants to provide custom participant resolution or custom notification behavior.

### Basic host

Pass options to change the route prefix or other settings:

```csharp
builder.AddWorkflow(options =>
{
    options.RoutePrefix = "api/workflow";
});
```

### Host with participant directory

The first type argument registers the participant directory:

```csharp
builder.AddWorkflow<MyParticipantDirectory>(options =>
{
    options.AutoMigrate = true;
});
```

### Host with participant directory and notifier

The second type argument registers the state change notifier:

```csharp
builder.AddWorkflow<MyParticipantDirectory, MyStateChangeNotifier>();
```

Then complete the startup with:

```csharp
await app.UseChdWorkflowAsync();
```

This second call is responsible for startup-time workflow behavior such as migrations and endpoint mapping.

---

## Configuration with `ChdWorkflowOptions`

`ChdWorkflowOptions` is the main configuration object for the package.

| Property | Description |
|---|---|
| `DatabaseProvider` | Optional provider override. Common values: `InMemory`, `SqlServer`, `PostgreSQL`. |
| `ConnectionString` | Explicit connection string override. |
| `AutoMigrate` | If `true`, packaged workflow migrations run during startup. |
| `MapEndpoints` | If `true`, workflow minimal APIs are mapped automatically. |
| `RoutePrefix` | Route prefix for the workflow API. Default: `api/workflow`. |
| `RequireAuthorization` | If `true`, mapped endpoints require the host authentication scheme. Identity still prefers claims. |
| `WorkflowDatabaseSchema` | Schema used for workflow tables. Default: `work_flow`. |
| `WorkflowTableNaming` | Naming convention for workflow tables. |

Example:

```csharp
builder.AddWorkflow(options =>
{
    options.DatabaseProvider = "SqlServer";
    options.ConnectionString = builder.Configuration.GetConnectionString("SqlServer");
    options.RoutePrefix = "api/workflow";
    options.AutoMigrate = true;
});
```

You can also register host integrations through the options object:

```csharp
builder.AddWorkflow(options =>
{
    options.UseParticipantDirectory<MyParticipantDirectory>();
    options.UseStateChangeNotifier<MyNotifier>();
});
```

---

## Identity and stage roles

The engine does not implement login. The host does.

### How the user is resolved

1. Authenticated claims: `NameIdentifier` / `sub` / `Name`, and `ClaimTypes.Role`
2. Fallback headers: `X-Workflow-User`, `X-Workflow-Roles` (comma-separated)
3. Optional `userId` on the request body

For testing without login, send the user in headers:

```http
X-Workflow-User: employee
X-Workflow-Roles: Employee
```

Set `RequireAuthorization = true` if endpoints must go through the host auth scheme.

The **Roles / groups** menu on a step decides who may act. An empty list means anyone. A user outside that list does not see the step's actions, and a submit from that user is rejected.

---

## Participant directory and notifications

The engine can work together with the host for user/group resolution and notification handling.

### `IWorkflowParticipantDirectory`
This interface is the bridge between the workflow engine and your own identity or role data source.

It is useful for:

- resolving node roles to users,
- feeding designer pickers,
- preparing recipients for notifications,
- mapping a user id to role names for `AllowedRoles`.

Main methods:

```csharp
Task<IReadOnlyList<WorkflowUser>> ResolveUsersInGroupsAsync(
    IReadOnlyList<string> groupOrRoleNames,
    CancellationToken cancellationToken = default);

Task<IReadOnlyList<string>> GetRoleNamesForUserAsync(
    string userId,
    CancellationToken cancellationToken = default);

Task<IReadOnlyList<WorkflowGroup>> ListGroupsAsync(
    CancellationToken cancellationToken = default);
```

There is also a convenience base class:

```csharp
public abstract class WorkflowParticipantDirectoryBase : IWorkflowParticipantDirectory
```

### Example participant directory

This directory reads the users of the requested roles from the host database:

```csharp
public sealed class HostParticipantDirectory : WorkflowParticipantDirectoryBase
{
    private readonly AppDbContext _db;

    public HostParticipantDirectory(AppDbContext db)
    {
        _db = db;
    }

    public override async Task<IReadOnlyList<WorkflowUser>> ResolveUsersInGroupsAsync(
        IReadOnlyList<string> groupOrRoleNames,
        CancellationToken cancellationToken = default)
    {
        return await _db.UserRoles
            .Where(x => groupOrRoleNames.Contains(x.RoleName))
            .Select(x => new WorkflowUser
            {
                Id = x.UserId,
                Email = x.Email,
                DisplayName = x.DisplayName
            })
            .ToListAsync(cancellationToken);
    }
}
```

### `IWorkflowStateChangeNotifier`
This interface lets the host react to successful transitions.

Typical uses include:

- sending email,
- sending SMS,
- writing integration logs,
- pushing notifications to other systems.

### Notification admin endpoints
The package exposes notification admin endpoints under `/admin/notification-settings` when the host has the required notification settings service registered.

---

## REST API overview

By default, endpoints are exposed under:

```text
/api/workflow
```

The designer reads and writes the process on this API. **Save** persists that JSON, fields included, in the workflow database. An existing screen starts a request with `POST /instances` and moves it with `POST /instances/{id}/transition`, sending the action name the button already uses (`submit`, `approve`, `reject`). `GET /instances` is the inbox.

---

## Fields the designer saves

**Form** on a step builds the inputs. **Save** writes the definition, fields included, into the workflow tables. What follows is that JSON. The names in a rule, such as `amount`, `department`, and `isUrgent`, are the `name` values stored here. A request already open keeps the copy it started with. The next **Save** is what new requests read.

One input from the Review form, as it sits in the database:

```json
{
  "name": "amount",
  "label": "Amount",
  "type": "Number",
  "required": false,
  "readOnly": false,
  "order": 1,
  "layoutSpan": 12
}
```

| JSON | What the form stored |
|---|---|
| `name` | Key the rule and the request use |
| `label` | Title on the screen |
| `type` | Pool type, listed below |
| `required` | Must be filled |
| `readOnly` | Shown and not edited |
| `order` | Position on the form |
| `placeholder` | Hint inside the box |
| `defaultValue` | Starting value |
| `helpText` | Text under the input |
| `min`, `max` | Limits for a number |
| `maxLength` | Limit for text |
| `validationPattern`, `validationMessage` | Pattern check and its message |
| `options` | Fixed choices on a dropdown, radio, or multi-select |
| `optionsQuery` | SQL that fills those choices. The statement stays in the database. The runner loads the list from `/instances/{id}/field-options/{fieldName}` |
| `layoutSpan` | Width from 1 to 12. 12 is a full row |
| `layoutColumn` | `0` left or `1` right, after a Split |
| `visibilityGuard` | Comparison that hides the input when it is false |
| `accept`, `multiple` | File and image limits |

`visibilityGuardHandler` and `visibilityGuardHandlers` sit beside `visibilityGuard` when the form stored a handler name as well.

Types the pool writes: `Text`, `TextArea`, `Number`, `Decimal`, `Date`, `DateTime`, `Time`, `Checkbox`, `Radio`, `Dropdown`, `MultiSelect`, `File`, `Image`, `RichText`, `Hidden`, `Section`, `Split`, `Email`, `Phone`, `Currency`.

`File` and `Image` values land on the request as `name`, `contentType`, and `dataUrl`. Keep them around 4 MB. Large files belong in your own store.

The step also stores how the form is drawn:

| `formType` | What was saved |
|---|---|
| `Dynamic` | The `fields` array. The runner draws it. |
| `External` | `formUrl`, a URL or route |
| `Component` | `formComponent`, a frontend component name |
| `None` | This step has no form |

---

## Database providers and persistence

The package supports several persistence strategies.

### In-memory
Useful for:

- development,
- demos,
- tests,
- quick prototypes.

### SQL Server
Useful when the host runs on Microsoft SQL Server.

### PostgreSQL
Useful when the host runs on PostgreSQL.

### Migrations
If `AutoMigrate` is enabled, packaged FluentMigrator migrations run during `UseChdWorkflowAsync()`.

### Custom repository
If you need a custom persistence model, replace the default repository registration with your own `IWorkflowRepository` implementation.

```csharp
builder.AddWorkflow(o =>
{
    o.DatabaseProvider = "InMemory";
});

builder.Services.AddScoped<IWorkflowRepository, MyCustomRepository>();
```

The last registration wins, so the engine will use your repository.

---

## Frontend integration

This package is designed to work with the React companion on npm:

- **`qp-workflow-react`**
- https://www.npmjs.com/package/qp-workflow-react
- React only (no Vue)

The source folder in this repo is `chd-workflow-react`. The npm package name is `qp-workflow-react`.

A common full-stack usage pattern is:

1. host the backend with `Chd.Workflow`,
2. expose the workflow API,
3. use `TreeDesigner` to manage definitions,
4. use `WorkflowInbox` to list instances,
5. use `WorkflowRunner` to execute the selected instance.

Send identity headers on every client:

```ts
const headers = {
  'X-Workflow-User': 'employee',
  'X-Workflow-Roles': 'Employee',
};
```

### Example React designer

`TreeDesigner` edits a definition through the workflow API:

```tsx
import { TreeDesigner } from 'qp-workflow-react';

<TreeDesigner
  apiUrl="http://localhost:3338/api/workflow"
  headers={headers}
  initialDefinitionId="leave-request"
  locale="en"
  enableFormEditor
  onSaved={(definition) => console.log(definition.id)}
/>
```

### Example inbox + runner

`WorkflowInbox` lists instances and `WorkflowRunner` shows the selected one:

```tsx
import { WorkflowInbox, WorkflowRunner } from 'qp-workflow-react';

<WorkflowInbox
  apiUrl="http://localhost:3338/api/workflow"
  headers={headers}
  locale="en"
  theme="dark"
  onSelect={(row) => setInstanceId(row.id)}
/>

<WorkflowRunner
  apiUrl="http://localhost:3338/api/workflow"
  headers={headers}
  instanceId={instanceId}
  locale="en"
  theme="dark"
/>
```

---

## Sample, tests, and demo

| Path | Purpose |
|---|---|
| [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials) | Open host + UI. Purchase approval demo: API on port 3338, UI on port 3339. See [Architecture](#architecture). |
| `chd-workflow-demo` | Larger in-repo playground against `Chd.Web.API.Test` (port 5066 / 53114) |

Start the purchase approval demo from the launcher:

```bash
# from a clone of https://github.com/mehmet-yoldas/Chd.Tutorials
# needs Docker Desktop (PostgreSQL); choose "3. Workflow After Implementing Demo"
cd Chd.Tutorials.Launcher
dotnet run
```

Walkthrough: [Docs/Chd.Workflow.Purchasing.md](https://github.com/mehmet-yoldas/Chd.Tutorials/blob/master/Docs/Chd.Workflow.Purchasing.md).

---

## Migration advice

If you already have manual workflow logic in a legacy project, move gradually. The attributes and the engine call are in [Connecting an existing project](#connecting-an-existing-project).

### Suggested migration steps

1. find the `if` / `else` that chooses the next step,
2. draw that process in the designer, with the condition on the arrow,
3. leave the existing methods where they are,
4. start with one process,
5. remove the old `if` / `else` after the new flow is stable.

### Good first migration targets
These are usually good first candidates:

- leave requests,
- expense approval,
- procurement requests,
- budget approval,
- internal review flows,
- onboarding forms.

---

## Troubleshooting

### Notification settings endpoint returns 503
This usually means the host has not registered the required notification admin settings service.

### Participant groups are empty in the designer
Implement `IWorkflowParticipantDirectory.ListGroupsAsync(...)` and register the participant directory in the host.

### Inbox is empty or actions are missing
`GET /instances` lists summaries. A step's **Roles / groups** list hides its actions from other users. Send `X-Workflow-User` / `X-Workflow-Roles` or real JWT claims.

### In-flight instance ignored a designer save
That is expected. A request keeps the process copy it started with.

---

## License

MIT License. See [LICENSE](LICENSE).

---

[React package](https://www.npmjs.com/package/qp-workflow-react) · [open sample](https://github.com/mehmet-yoldas/Chd.Tutorials) · [Architecture](#architecture).
