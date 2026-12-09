# Chd.Workflow: Move changing process rules out of application code

In a business application, a few `if` statements often decide who acts next. As a process grows, those decisions get repeated in routing services, history explanations, and screen state. A rule change then means tracing the code, updating each copy, testing the affected paths, and shipping another application version.

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) stores the process definition separately from the application code. Developers keep data validation, persistence, and business side effects in the application; the order of steps and conditional routing live in an editable workflow definition. A process owner can see and change those routes in Designer instead of asking a developer to read hundreds of lines and translate a policy into another code release.

To see the difference, start `Chd.Demo.Launcher` and choose **4. Workflow After Implementing Demo**. The purchase application opens at `http://localhost:3339/`; its API is at `http://localhost:3338/`. Select **General Manager**, then open **Designer**.

![Purchase approval flow in the Flow view](./images/designer-flow.png)

Related documents:

- [Turkish overview](./Chd.Workflow.tr.md)
- [Purchasing Before/After comparison](./Chd.Workflow.Purchasing.md)
- [Turkish purchasing comparison](./Chd.Workflow.Purchasing.tr.md)

## What the library manages

Chd.Workflow stores two separate things:

- **A definition:** nodes, transitions, conditions, guards, and allowed roles drawn in Designer.
- **An instance:** a running request that keeps the definition snapshot from the moment it started.

If a node or condition is edited and saved, existing requests continue with their original snapshot. New requests start with the updated definition.

![A new tree created with Add](./images/designer-new-tree.png)

```text
Submitted
  -> Department Manager
  -> IT Security
  -> Finance
  -> Compliance
  -> General Manager
  -> Completed
```

A node represents a step, a transition represents an action, and the condition on a transition decides which node comes next. Actions such as `submit`, `approve`, `reject`, and `revise` are names passed to the workflow engine.

## The benefit is bigger than this purchase example

The purchase demo is a concrete starting point, not the limit of the library. The general benefit is keeping changing process policy out of repeated application branches. Menu 2 chooses the next status in `Route`; `Explain` repeats much of the same decision to write history, while the screen also needs its own view of status and roles. A developer changing the process must understand how these pieces fit together. In a larger application that trace can mean hundreds of lines across several services and screens.

In menu 4, the application records the request and submits an action; the workflow engine selects the next node from the stored definition. The process owner can edit a condition or route in Designer and save it. For that kind of policy change, there is no need to read through the routing code, duplicate the updated condition in history text, rebuild, and redeploy the application.

Workflow does not move all business logic into the UI. Payments, persistence, validation, and new business data remain application responsibilities. What changes location is the **order of steps and conditional routing policy**. A fixed process with one unchanging status may still be better represented by an enum.

## How does a transition run?

When `TransitionAsync` is called, the engine:

1. Checks whether the user role is in the current node's `AllowedRoles`.
2. Evaluates transitions for the action in `Order`.
3. Selects the first transition whose condition is empty or true.
4. Runs the transition guards.
5. Runs the action handler and passes the target node through `WorkflowActionContext.TargetNode`.
6. Moves the instance to the target node and writes a history entry.

The application invokes an action. The workflow definition decides the target step. The handler persists the business result.

## When should it be used?

Workflow is useful when several of these statements are true:

- The next step depends on a role, amount, department, category, urgency, or exception.
- Several people or departments approve the same request in sequence.
- A business owner changes routing rules more often than application code.
- Existing requests must keep the rules from when they started.

It is not necessary for a small, fixed state machine with no changing policy, no dynamic branches, and no need for historical definitions.

## Why Designer is important

In a hard-coded implementation, the rule “IT and amount over 15,000 goes to security” exists inside an `if` statement. The business owner cannot change it safely, and the developer must interpret it for every other layer.

In the workflow demo, the rule is a transition condition:

```text
Purchase -> IT Security
Condition: category = IT AND (amount >= 15000 OR isInternational)
```

![Node context menu with transitions, child nodes, roles, and form](./images/designer-node-menu.png)

Hover over a transition line and click it to open the Rule builder.

![Empty Rule builder opened from the approve transition](./images/designer-line-click.png)

![Rule builder with the first condition group and AND lines](./images/designer-rule-builder.png)

A second condition group can add separate OR or AND branches to the same transition.

![Second condition group with rule buttons and green preview](./images/designer-rule-groups.png)

Changing 15,000 to 20,000 means changing the transition condition and saving the definition.
There is no application code change for that threshold. A request that opened before the save keeps its original snapshot.

## React UI components

[qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react) provides:

- `TreeDesigner` for editing workflow definitions.
- `WorkflowInbox` for requests assigned to the current role.
- `WorkflowRunner` for the current form and available actions.

Chd.Workflow is responsible for definitions and engine state. The React package renders the interface and calls the API.

## Run the Before / After comparison

Set `Chd.Demo.Launcher` as the startup project, press F5, and compare the two purchase menus:

| Menu | Screen | API | Routing decision |
|---|---|---|---|
| **3. Workflow Before Implementing Demo** | http://localhost:3337/ | http://localhost:3336/ | C# conditions in `Route` |
| **4. Workflow After Implementing Demo** | http://localhost:3339/ | http://localhost:3338/ | Workflow definition stored in PostgreSQL |

Menu 2 uses SQLite. Menu 3 requires Docker Desktop; PostgreSQL and `chd_purchasing_workflow` are prepared for it. In menu 3, select **General Manager**, open **Designer**, and edit a transition from the purchase node. Try the saved condition with a new request.

See the [purchase code comparison](./Chd.Workflow.Purchasing.md) and its [Turkish version](./Chd.Workflow.Purchasing.tr.md).
