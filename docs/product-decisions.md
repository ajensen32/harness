# Why Harness works this way

The goal is to reduce **human attention per accepted change** while keeping the developer able to inspect, correct and stop work. The [current diagram](architecture.md#current-workflow) shows the implementation. This guide records the product choices behind it. The [original proposal](workflow-plan.md) preserves the earlier design, including ideas that remain open.

## What a fresh checkout carries

| Travels with Git | Stays on the original computer or with its provider |
|---|---|
| Source, agent instructions, repository skills, tests, migrations, diagrams, engineering decisions and operating guides | The design chat itself, local configuration, sign-ins, secrets, MCP installations, user skills, browser preferences and screenshots |
| Code that builds context and stores project records | The local PostgreSQL database, including real projects, requests, answers, work plans, traces and reports |
| Code for submitting and inspecting GitHub work | Repository access, organization policies, cloud task history, branches, PRs and checks held by GitHub |

On another computer, follow [desktop setup](development.md) and the [first change walkthrough](workflow.md). Use the account authorized for the project's data. Verify the identity, repository access and discovered connections there. Start a new local board for the project. A clone alone cannot resume a job running under another installation. Avoid submitting a second copy of work already underway.

## One conversation, multiple requests

One desktop host serves several projects. Each project has its own knowledge, decisions and defaults. A project can link a service, UI and deployment repository. Two projects can reuse the same deployment repository with different folder scopes. Sharing a repository does not transfer the other project's decisions. Each cloud task targets one repository.

The developer describes the outcome in Discussion. A single primary role can answer, investigate, ask questions and plan. Combining investigation and planning avoids making the developer pick a mode or paying for a second agent to rediscover the same facts. Separate calls have a purpose when a decision needs independent judgment or a different level of authority.

| Who | Responsibility | Implementation |
|---|---|---|
| Primary Copilot session | Interpret intent, use eligible reads, propose requirements, forms and tasks | [Primary instructions](../src/Harness.Application/Delivery/AI/Primary/PrimaryInstructions.cs) |
| Local C# host | Save state, validate responses, enforce scope and authority, schedule the next eligible step and recover interrupted work | [Request runner](../src/Harness.Application/Delivery/AI/RequestRunner.cs) and [board rules](../src/Harness.Domain/Delivery/DeliveryBoard.Requests.cs) |
| Developer or Developer Proxy | Answer, seek evidence, defer, review a plan or assess a result within policy | [Proxy decisions](../src/Harness.Application/Delivery/AI/DeveloperProxy/ProxyAgent.cs) |
| GitHub Copilot cloud worker | Implement an approved brief and return a GitHub artifact | [Execution service](../src/Harness.Application/Delivery/ExecutionService.cs) |
| Independent reviewer | Assess the recorded diff and evidence, report findings and limitations | [Review instructions](../src/Harness.Application/Delivery/AI/Reviewer/IndependentReview.cs) |
| Improver | Examine a completed workflow for process problems | [Improver service](../src/Harness.Application/Agents/Improver/ImproverService.cs) |

### What keeps context across sessions?

The transcript helps the developer retrace decisions. Each fresh primary session receives a [context assembled by the host](../src/Harness.Application/Delivery/AI/Primary/RequestContext.cs). The original request, corrections, requirements, scoped answers, project knowledge, shared decisions and task state survive beyond the recent-message window. Copilot proposes structured records. The host preserves their sources and enforces limits. See [who produces each record](architecture.md#what-generates-each-record).

Recent conversation from other requests supplements this material within 12,000 characters. The host also selects up to three related requests using terms from the brief. It rejects a serialized context over 180,000 characters. A model can still miss a requirement. Put enduring constraints in project knowledge or decisions and restate critical attachment details in text. Attachment bytes apply to the first turn only. Inspect the selected sources in **Plans & files**. YAML and Markdown exports are snapshots.

## Three requests in practice

**An exception during support duty.** Ask what could explain the exception. The primary can inspect eligible evidence and answer directly. If a trusted issue tracker is unavailable, verify what the answer actually cites. Missing evidence may require a follow-up. An explanation alone needs no work plan or cloud task.

**A single ticket.** Ask for the change and its tests. Resolve any ambiguous behavior in a form. Read the task's versioned plan, exact paths, exclusions, dependencies and acceptance checks before approving. One small change may need only one task. The advanced Add task action is for an independent draft. A plan version identifies a revision of a task.

**An application with 20 features.** Inspect the requirement inventory before relying on the task count. Related features can share a task. A [planning batch](../src/Harness.Application/Delivery/AI/Primary/PlanBatch.cs) holds 1–12 tasks. Further batches must map outstanding requirements. The request can hold up to 200 requirements within the context budget. Coverage checks validate IDs and counts. A developer still needs to check that the inventory captures the intended meaning.

For example, a service contract might precede a UI and a nightly reporting job. A task that depends on that contract waits for its acceptance and integration. If only the report format changes, request a [revision](../src/Harness.Application/Delivery/AI/Primary/PlanRevision.cs) on the reporting task. Review affected dependents. A project-wide decision can invalidate pending work more broadly. Editing a message cannot rewrite an already dispatched GitHub task.

## Who answers the next question?

Discussion and Inbox show the same question. The global Inbox gathers decisions across projects even with autonomy off. It also surfaces interruptions, reviews and improvement findings. The point of delegation is to let the proxy take the developer's place at eligible decisions, including asking for verification.

```mermaid
flowchart TD
    Q["Question with context and choices"] --> Policy{"Who can decide?"}
    Policy -->|Supervised or outside authority| Human["Developer in Discussion or Inbox"]
    Policy -->|Shadow| Suggest["Proxy recommends"] --> Human
    Policy -->|Delegated and permitted| Proxy["Developer Proxy"]
    Human -->|Explain or verify| Evidence["Attach clarification to the same question"]
    Proxy -->|Verify within limits| Evidence
    Evidence --> Policy
    Proxy -->|Defer or reach a limit| Human
    Human -->|Answer| Save["Host validates and records the answer"]
    Proxy -->|Authorized answer| Save
    Save --> Next["Resume when required answers are in"]
```

The form can collect a selection, multiple choices, a yes/no answer, a number, a date or text. Some allow **Other**. Asking for clarification keeps the question open. A blocking decision holds its parent request. Other eligible requests can continue. The proxy's verification loop is bounded by policy, call budget and clarification count.

Three controls answer different questions.

| Control | What it governs |
|---|---|
| Discussion wrench | Which eligible tools, trusted servers and skills a local session can use for this project and account. Settings shows discovery, restrictions and connection checks. |
| Autonomy and [decision policy](../src/Harness.Domain/Delivery/DecisionPolicy.cs) | Whether the proxy can act, and on which technical, business, security, external read/write or database decisions. Naming and layout follow repository conventions in every mode. |
| [Delivery authority](adr/0006-delegated-workflow.md) | Plans leaves dispatch to the developer. Draft permits paid cloud implementation. Merge adds tightly checked integration. Task and call limits, expiry and pause can stop progress before completion. |

Permission to answer a database or external-write question grants no credentials. The pilot has no general database, external-write or deployment executor. Turning autonomy off prevents further delegated approvals. Check already submitted work on GitHub.

## What counts as evidence?

The desktop coordinates GitHub Copilot using the [C# SDK](adr/0003-copilot.md). Inference uses the provider. The host runs one cloud writer at a time to reduce overlapping changes and simplify recovery. GitHub gets the approved brief. The desktop's MCP configuration, local credentials and full conversation stay out of that handoff. Include everything the implementer needs in the plan.

The host checks the repository, base, changed paths, current PR head and CI. Missing checks remain incomplete even if a reviewer reports success. [Browser checks and screenshots](adr/0007-local-verification.md) add local evidence. They use isolated previews with restricted network access. Workflow shows observed events and provider links. It cannot reconstruct unreported tool activity. Acceptance records the result. Integration changes the target branch and requires its own checks.

## How the workflow improves

The Improver runs manually or after completion when enabled. It reads a redacted snapshot without project tools. Agents records progress, findings or a clean assessment, and failures separately. A failure cannot count as a clean assessment. A finding reaches the Inbox. **Apply fix** asks for a target project in the same account and starts a new request through the usual approval path. A Harness defect usually belongs in Harness itself. The report cannot edit the project, change the original result or grant itself permissions.

Judge a change using [attention per accepted change](workflow.md#attention-per-accepted-change). Include effort on cancelled and superseded attempts. Correct the task estimate for work performed elsewhere. Compare similar requests and check rework, overrides and missed requirements alongside time saved.

## Decisions to revisit

- Consider parallel cloud writers only after measuring queue delays, overlapping changes and rework. Unattended operation across computers needs shared identity, isolation and coordinated job ownership.
- Revisit an editor bridge if missing extension-only tools block real work. An MCP discovery test reports what the server exposed at that time. It cannot promise ongoing authentication or complete VS Code parity.
- Evaluate the proxy on comparable supervised and delegated work before expanding authority. Scheduled cross-project learning and automatic changes to Harness itself remain future ideas.

Use the [delivery status](roadmap.md) for rollout gaps and the [engineering guide](README.md) for maintaining these decisions. When behavior changes, update the relevant guide and diagram together. Record significant boundary changes in an [architecture decision](templates/decision.md).
