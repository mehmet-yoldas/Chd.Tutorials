# Chd.Workflow

This document explains when to use [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow), what problem it solves in the purchase-approval demo, and how to run the example.

Related documents:

- [Turkish overview](./Chd.Workflow.tr.md)
- [Purchasing Before/After comparison](./Chd.Workflow.Purchasing.md)
- [Turkish purchasing comparison](./Chd.Workflow.Purchasing.tr.md)

## What the library manages

Chd.Workflow stores two separate things:

- **A definition:** nodes, transitions, conditions, guards, and allowed roles drawn in Designer.
- **An instance:** a running request that keeps the definition snapshot from the moment it started.

If a node or condition is edited and saved, existing requests continue with their original snapshot. New requests start with the updated definition.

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

## What problem does it solve?

A purchase process often branches on amount, department, category, urgency, and international status. A hard-coded implementation repeats those branches across routing methods, history notes, screen lists, reports, and tests.

Changing a threshold or moving a branch may require a code change, compilation, deployment, and scenario testing. There is no compiler error when a branch is reordered incorrectly. The application team must reconstruct which request should have gone where.

Workflow moves that routing policy into a saved visual definition. The business owner can review the nodes and conditions in Designer, while developers retain responsibility for handlers, data fields, integrations, and persistence.

Chd.Workflow is not a replacement for every status property. A simple record with one permanent status may be better represented by an enum.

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

Changing 15,000 to 20,000 means changing the transition condition and saving the definition. There is no application code change for that threshold. A request that opened before the save keeps its original snapshot.

## React UI components

[qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react) provides:

- `TreeDesigner` for editing workflow definitions.
- `WorkflowInbox` for requests assigned to the current role.
- `WorkflowRunner` for the current form and available actions.

Chd.Workflow is responsible for definitions and engine state. The React package renders the interface and calls the API.

## Run the demo

Set `Chd.Demo.Launcher` as the startup project, press F5, and choose **Workflow**.

| Piece | Path | Address |
|---|---|---|
| API | `Workflow/Chd.Workflow.Sample` | http://localhost:5088 |
| Swagger | same process | http://localhost:5088/swagger |
| UI | `Workflow/chd-workflow-sample-ui` | http://localhost:5174 |

Docker Desktop must be running. PostgreSQL and the `chd_workflow_sample` database are prepared automatically when needed.

Try the three built-in flows:

- Leave: an employee submits dates and a reason; a manager approves or rejects.
- Purchase: amounts below 10,000 go to a manager; 10,000 and above go to finance.
- Support: high-priority tickets go to a supervisor; remaining tickets go to operations.

The purchase Before/After comparison is available as:

- [Menu 3 - hard-coded purchase flow](./Chd.Workflow.Purchasing.md)
- [Menu 4 - workflow purchase flow](./Chd.Workflow.Purchasing.md)
