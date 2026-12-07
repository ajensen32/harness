# Engineering guide

Start with the [current architecture diagram](architecture.md#current-workflow), [product decisions and examples](product-decisions.md), [delivery status](roadmap.md) and the [first change walkthrough](workflow.md). The [generated index](reference.md) links operations, tests, migrations, decisions and skills. [AGENTS.md](../AGENTS.md) describes the development workflow.

| Task | Read first | Working example |
|---|---|---|
| Start a checkout | [Development](development.md) | [Desktop launcher](../scripts/start.ps1) |
| Extend an agent | [Workflow and policy](adr/0006-delegated-workflow.md) | [Primary](../src/Harness.Application/Delivery/AI/Primary) and [Improver](../src/Harness.Application/Agents/Improver) |
| Add a use case or HTTP endpoint | [Operation template](templates/operation.md) | [ConfigureProject](../src/Harness.Application/Delivery/ConfigureProject) |
| Change project or delivery storage | [Persistence template](templates/persistence.md) | [Project configuration](../src/Harness.Infrastructure.Persistence/Projects/ProjectConfiguration.cs) |
| Modify the dashboard | [UI conventions](adr/0004-ui.md) | [Delivery client](../client/src/delivery/api.ts) |
| Change planning or cloud submission | [Execution decision](adr/0003-copilot.md) | [Execution service](../src/Harness.Application/Delivery/ExecutionService.cs) |
| Prove behavior | [Verification matrix](testing.md) | [Tests and evidence template](templates/verification.md) |
| Change a boundary | [Layer and naming rules](adr/0001-layout.md) | [Decision template](templates/decision.md) |

Keep a single authoritative explanation per rule. A skill should link to its template. Record a new decision if changing a dependency direction, storage strategy, provider boundary or authorization rule. For inventory changes run `node scripts/reference.mjs --write`, review the diff and run `node scripts/reference.mjs`. Keep generated output free of secrets and local machine state.

See the [workspace design guide](ui-proposal.md) for navigation, controls and responsive layouts.

See [component notices](notices.md).
