# Harness · One conversation, delegated decisions

This historical proposal preserves the original design discussion. For the implemented workflow start with the [current diagram](architecture.md#current-workflow), [product decisions](product-decisions.md), [delivery status](roadmap.md) and [walkthrough](workflow.md). Some options below were narrowed or deferred.

Proposed implementation plan • December 5, 2026 • Reviewed against local main at `176cba0`

## Product contract

Open a project and say what you need. The primary agent answers, investigates or prepares work as the request requires. Keep one conversation per project, with individually tracked requests underneath it. A quick interruption can be answered while a long job continues. The project view shows the work. The global Inbox shows decisions across projects in the current account boundary. Agents shows background work.

Turn on workflow autonomy to let the Developer Proxy occupy the developer’s seat. It can answer, request evidence, negotiate revisions, approve, reject or defer at every developer decision point covered by policy. The same question and the same implementation document appear whichever actor is responsible. Turn autonomy off to take back outstanding decisions. Already-dispatched work retains its GitHub identity.

## Proposed architecture

```mermaid
flowchart TD
  U[Developer] <--> C[One project conversation]
  C <--> P[Primary Copilot agent]
  P <--> K[(Project records and source references)]
  P <--> T[Read tools · code · web · MCP]
  P -->|Answer or research result| C
  P -->|Structured next step| O[C# workflow orchestrator]
  O -->|Missing fact or decision| Q[One versioned decision]
  Q --> C
  Q --> I[Global developer Inbox]
  Q --> R{Who can decide?}
  R -->|Off or outside policy| U
  R -->|Autonomy on and allowed| X[Developer Proxy]
  X -->|Unresolved or forbidden| U
  U -->|Explain or verify| V[Primary agent checks sources]
  X -->|Explain or verify| V
  V -->|Evidence and revised explanation| Q
  U -->|Answer or request revision| O
  X -->|Answer or request revision| O
  O -->|Plan or revise| P
  O --> D[Versioned task plan and dependency graph]
  D -->|Decision needed| Q
  D -->|Approved and prerequisites satisfied| G{C# checks policy, revision and budget}
  G -->|Authorized| W[GitHub Copilot cloud task]
  G -->|Needs a decision| Q
  W --> E[Draft PR · actual files · CI · screenshots]
  E --> J[Independent review]
  J -->|Findings or acceptance decision| O
  O -->|Progress and result| C
  O -->|Events| H[(Run history and evidence)]
  H --> L[Live project graph and task drawer]
  H -.->|Completed request or manual replay| B[Background Improver]
  B --> A[Agents · runs and results]
  B -->|Findings only| I
  I -->|Apply fix · new request in target project| C
```

The graph shows logical responsibilities. Only the host and its queue need to stay running. Investigation and planning are two activities of the primary agent. The proxy and reviewer use fresh sessions for independent judgments. The Improver has a separate queue. A database change or a Jira update, if permitted, uses a narrowly scoped integration adapter. Application code is implemented in GitHub’s cloud environment.

## What already exists

The current composer offers Ask, Investigate, Plan and Improve. Ask and Investigate use related instructions with read-only discovery. Plan requests a structured response and can ask questions before creating tasks. Improve returns a suggestion. These are choices in the same discussion handler. Changing the selector changes the next request. It does not start a team of agents.

The current board supports one to twelve tasks per plan, dependencies within a batch, structured question forms, recorded decisions, a manual continuation button, exact path approval, one active cloud implementation per host, PR checks and independent review. The right rail contains activity and delivery status. Work plan contains expandable tasks. Existing Delegated mode can reuse an identical recent answer and request review. Each new cloud job still needs human approval. The existing improvement rules detect repeated outcomes. They do not perform a complete retrospective.

Key implementation references include `client/src/delivery/Composer.tsx`, `Board.tsx`, `Workflow.tsx`, `Task.tsx`, `src/Harness.Application/Delivery/AgentBrief.cs`, `DiscussProject/DiscussProjectCommandHandler.cs`, `ExecutionService.cs`, `src/Harness.Domain/Delivery/DeliveryBoard.cs`, `src/Harness.Infrastructure.Ai/AgentSessions.cs` and `src/Harness.Web/Delivery/DeliveryWorker.cs`.

## The shortest path for each request

| Example request | Expected behavior | Completion |
| --- | --- | --- |
| Explain this exception | Read the stack trace and relevant code. Ask for missing evidence only if it changes the diagnosis. | Likely cause, evidence, uncertainty and next check. No work queue by default. |
| Research whether this is feasible | Consult available documentation, web, Jira or repository sources. Distinguish evidence from assumptions. | Cited recommendation and trade-offs. Stop unless asked to implement. |
| Complete a ticket | Read the source ticket, extract acceptance criteria, resolve ambiguities and propose the smallest testable change. | Approved cloud work, verification and a decision on the result. |
| Build an application from a long brief | Preserve the entire request, identify each requirement and unknown, agree on cross-cutting decisions, then plan ready work in batches. | Each requirement links to evidence, a recorded deferral or a visible blocker. |
| Change one reporting rule mid-run | Identify the affected decision and dependent plans. Show the impact before expanding scope. | A new plan revision for affected work. Unrelated tasks keep their approvals. |

The primary call can answer directly, use a read tool, ask for input or return a structured action. A separate model call to classify every message would add avoidable latency. Use a fresh specialist only for independent review, an isolated research problem or a measured context or latency benefit. Display the inferred intent in the trace and allow correction in ordinary language. Never treat a feasibility question as permission to implement.

## Memory without replaying the entire conversation

Today, PostgreSQL holds a project registration and a versioned board. The knowledge field is manually supplied text. The board also contains linked repositories and folders, an account label, skill preferences, settings, saved chat entries, questions, answers, tasks, evidence and improvement records. Screenshots reside on disk. The board holds image references and attachment names. There is no comprehensive index of Jira, company documents or repository contents.

The current prompt builder includes the goal, context and decisions plus up to 10 recent messages of 1,800 characters each, 8 open questions, 20 task summaries and 5 improvement suggestions. These limits affect future recall. A long initial request can lose important details from the next turn. The cloud handoff includes approved task fields. It does not send the full board.

### Proposed context assembly

1. **Preserve the original.** Save the complete request, corrections, decisions and referenced evidence under stable IDs. For approved attachments keep a controlled local copy or mark the reference unavailable. Show users what was retained. Apply account separation, retention and redaction rules.
2. **Extract once and update incrementally.** The primary agent proposes requirements, assumptions, dependencies, open questions and amendments as structured records tied to exact messages or document sections. Use a small model for compaction when needed. A summary cannot approve anything or silently change a developer decision.
3. **Choose context by task.** C# selects the applicable standards, original request sections, active decisions, open blockers, task and approved dependency versions. Add relevant recent turns and retrieved evidence within a size budget. Include the complete short conversation when it fits. Isolate unrelated projects even when repositories overlap.
4. **Make missing evidence visible.** If a critical source is missing, stale or contradictory, retrieve it or ask a verification question. A new summary never becomes the only surviving source. Provide a Context tab listing included records, sources, truncation, omissions and why they were selected.
5. **Invalidate only affected work.** Track which requirement and decision revisions each task consumed. An edit marks those plans and their downstream dependencies for review. Shared architecture changes can legitimately affect many tasks. A narrowly scoped reporting decision should not invalidate authentication. For dispatched work preserve its original brief and prevent stale acceptance.
6. **Freeze the cloud handoff.** Build a self-contained brief from the approved revision. Include the relevant conventions, required behavior, interfaces, exact paths, exclusions, test commands, expected outcomes and source commit. Redact sensitive data. Do not assume the worker can retrieve a private Jira ticket.

Example: “Only export filtered rows” from the opening message becomes requirement R7 with a source link. A later question about PDF formatting still receives R7 after 100 messages. If R7 changes, only plans consuming R7 and their dependents require a new decision.

## Decision and clarification protocol

Every developer-facing decision has one ID, revision, project, parent request, affected tasks, status, owner, evidence, answer history and blocking scope. Chat and Inbox render the same record. A proxy-handled question appears in resolved history without an unread interruption. A developer can override it. Use version checks to prevent a delayed proxy response overwriting a newer human answer.

**Example question Q7 · Reporting → PDF export**

**Context** — The screen currently shows 38 filtered rows out of 420. The ticket asks for an export without defining which rows to include.

**Why it matters** — Exporting all rows would give the user a different dataset from the one on screen. Access rules apply to both options.

**Recommendation** — Match the filtered report. The existing CSV export follows that rule. The ticket still needs verification.

**Impact** — Blocks the PDF query and its tests. The unrelated dashboard layout can continue.

**Which rows should the PDF include?**

- [ ] All rows matching the active filters, across pages
- [ ] Only the current page
- [ ] All authorized rows
- [ ] Other

Actions include **Answer**, **Explain**, **Verify against a source**, **Ask a follow-up** and **Defer**. Use the existing single-choice, checkbox, yes/no, date, number and text fields. The prompt ends with the form. Include a recommendation only when justified. A factual answer without a decision requires no form.

“I don’t understand” is a clarification. The question remains open. A plain-language explanation can be immediate. “Does Jira specify this?” requests a source check. Attach the result to Q7, preserve the earlier wording, and return it to the current authorized decision maker. If a new question has to be answered first, link it to Q7 as a prerequisite. Avoid recursive loops by escalating when evidence stops changing or the retry budget is reached. Resume affected tasks automatically after the final answer is saved. An unanswered blocking question is never silently treated as assent.

## Autonomy and permissions

Keep one switch for **Workflow autonomy**. Off routes decisions to you. On routes every eligible developer decision to the proxy, including scope, questions, revision requests, acceptance and integration when authorized. Use Shadow during evaluation to compare the proxy's proposed decisions with yours. Shadow makes no decisions on your behalf. Never let a model widen its own authorization.

The separate **Copilot tool permissions** control governs eligible tool calls. Use automatic approval for trusted, available tools within authorized scope. No routine tool pop-ups. If an action exceeds the scope, the host blocks it and creates one understandable decision about the effect. Apply the same checks to direct APIs, MCP calls, alternate tools and retries. Unknown side effects require a decision. A named tool or model instruction alone cannot enforce a read-only boundary.

| Proxy may decide about | Proposed initial setting when enabled |
| --- | --- |
| Technical choices, plan revisions, test sufficiency and review findings within the brief | Delegate |
| Business rules, visible behavior, public contracts and changes to scope | Ask me |
| External integrations and API destinations | Allow configured reads, ask for new destinations or sensitive transfers |
| External writes such as Jira changes, messages or updates to shared services | Ask me |
| Database access | Separate off, approved read, data write, schema change and destructive access per environment. Start off. |
| Code delivery | Set a ceiling per project from plans only through cloud changes and draft PRs, then merge, then deployment. Start at plans only. |
| Security, identity, access and sensitive data decisions | Ask me |

The code delivery grant explicitly covers a scoped cloud branch and draft PR when enabled. It does not grant unrelated external writes. A migration file can require both code and schema approval. Applying it to a live database is a separate environment decision. If several rules apply, all must permit the action. Enforce project, account, repository, environment, spending, time and retry bounds in C#. Naming, folder structure and established coding standards always apply. No toggle is needed.

Set the project’s definition of done before leaving. A verified draft PR, a merged change and a deployed release are different outcomes. Dependent changes that require a merge wait if integration is outside the granted policy. Turning autonomy off revokes pending proxy authority. Remote work already started remains visible. A sleeping laptop cannot advance a local orchestrator. For uninterrupted overnight use, later move the same worker to an authorized always-on host with explicit identity and tool access.

## Work plans and visibility

Keep the 12-task limit per detailed planning batch. Preserve a full requirement inventory with stable links before detailing large work. Each requirement is planned, in progress, verified, blocked, deferred or explicitly excluded. Show unmapped requirements before implementation. Dependencies can cross batches and repositories. Generate another batch as work becomes ready. Keep one cloud writer initially. Consider parallel dispatch only after cross-repository isolation and conflicting base revisions are tested.

The right side of chat opens a versioned document per task. Include purpose, requirement links, assumptions, proposed file tree with create/edit/delete actions, repository and base, dependencies, ordered changes, contracts, risks, exclusions, validation commands, expected failures and successes, visual evidence and rollback. Offer revision comparison, Markdown export, comments on a section and a link to the exact revision sent. Keep the previous revision available after a change.

The live graph and list share the same event stream. Show queued, active, blocked, waiting for a decision, reviewing, accepted, integrated and failed states. Selecting a node opens its plan, context, questions, trace, changes, CI, screenshots and provider links. Record attempts and timing, failures, redacted tool activity and the source of each decision. Show what GitHub actually reports and link out for provider logs. Distinguish missing events from inactivity. Provide reconnect after refresh and show the last observed status. Keep private model reasoning, credentials and raw sensitive tool payloads out of the trace.

## Copilot and VS Code compatibility

Discover native Copilot user and project MCP configuration, plugins, local skills, eligible VS Code profile and workspace definitions, and the actual tools reported by the runtime on each machine. Deduplicate by source and identity. Import compatible definitions into a local effective configuration without deleting or overwriting editor settings. Resolve secrets only through supported local authentication. Validate workspace trust before launching newly discovered executables.

Settings should show source, connection and authentication state, effective tools, last successful check and a specific reason for missing access. Provide Test, Refresh and Sign in where supported, or Open setup when a provider needs an external flow. Explicitly show editor-only capabilities that need a running extension or bridge. Discovered, authenticated and successfully exercised are separate states. Avoid reconnecting every server on every chat turn.

The primary agent and proxy can use all applicable research sources. Investigation and planning need read capabilities. Independent review starts from the plan, diff and evidence, with a targeted read if it needs to check a claim. The Improver reads workflow records only. The cloud handoff carries no desktop credentials or local MCP configuration. The GitHub environment can supply its own tools.

The previous local check found 11 VS Code profile definitions while Harness reported no MCP servers. That comparison demonstrates a discovery gap. It does not prove those servers work on the personal laptop or establish what the employer account permits. Validate on a managed work machine separately. Compare against the actual active editor profile and a real read-only operation per required integration.

Official references include [VS Code configuration and forwarding](https://code.visualstudio.com/docs/agents/reference/mcp-configuration), [Copilot tool controls](https://code.visualstudio.com/docs/agents/run/approvals), [SDK MCP support](https://docs.github.com/en/copilot/how-tos/copilot-sdk/features/mcp) and [cloud defaults](https://docs.github.com/en/copilot/concepts/customizations/mcp?tool=webui).

## Independent background agents

Run the small-model Improver on demand or once when an entire parent request reaches its terminal outcome. A separate durable job reads a redacted timeline and evidence snapshot. It can never delay acceptance or alter the original delivery result. Deduplicate by request and completed revision. A manual rerun creates a linked attempt.

**Agents → Improver → Runs** lists trigger, source request, model, timing, cost when known, inputs, timeline, result and report. Completed reviews always say **Findings** or **No findings**. Failed, cancelled or incomplete reviews remain distinct and retryable. A clean result stays in Agents. Findings appear in the global Inbox with a link back to the trace.

Each report identifies the expected workflow, observed behavior, supporting event IDs, impact, likely cause and uncertainty, smallest proposed fix, target project, reproduction, successful control, measures of improvement and rollback. Group repeated findings. A workflow defect belongs in Harness. Application work belongs in the application project. Account boundaries still apply.

**Apply fix** creates one linked request against the confirmed target, opens its implementation plan and uses normal policy, cloud execution and independent review. A Harness change must not silently alter a running process or grant its own permissions. Validate with the failed replay and a known-good case, then record whether the finding was actually resolved. Avoid automatic chains of self-generated fixes.

## Build sequence and exit criteria

| Phase | Deliverable | Acceptance evidence |
| --- | --- | --- |
| 1. One chat | Remove user-facing workflow modes. Keep model, attachments, dictation, effective tool permissions and workflow autonomy distinct. Route naturally through the existing discussion handler. | A diagnostic request answers directly. A research request cites sources. A ticket reaches a plan. No unintended implementation call. |
| 2. Capability registry | Discover compatible tools by account and project, expose connection health and add the central no-prompt permission policy. | Compare against an actual VS Code inventory. Exercise a safe read, expired authentication, an editor-only capability and a denied external write. |
| 3. Durable request state | Add structured requirements, source links, scoped decisions, dependency records, context inspection and resumable events. | An opening constraint survives 100 later messages. Two projects sharing a repo stay separate. A reporting change preserves unrelated approvals. |
| 4. Unified decisions | Render one record in chat and Inbox. Add Explain, Verify, follow-up, deferral, dependency-aware blocking and automatic continuation. | Answering in either place updates both. Verification returns to the same question. A duplicate response cannot resume twice. |
| 5. Plans and live workflow | Add versioned documents, coverage, cross-batch dependencies, graph, task detail and trace replay. | A synthetic 50-feature brief has no silent omissions. Each cloud handoff matches the approved revision. Reload restores task state. |
| 6. Proxy | Implement the shared developer decision interface, Shadow comparisons, delegation rules and bounded unattended dispatch. | Test an allowed answer, a plan sent back for revision, a disputed fact, a forbidden write, a mid-run off switch and an expired budget. No duplicate job or implicit approval. |
| 7. Background reviews | Add Agents, completed-request trigger, manual replay, structured reports and linked Apply fix. | A clean, defective and failed review produce three distinct outcomes. A repeated click creates one repair request. Original delivery remains complete. |
| 8. Unattended pilot | Run supervised, Shadow and delegated versions of comparable tasks. Start with synthetic data and one cloud worker. | Resume after restart, reject stale checks, wait on a blocked dependency and deliver the declared completion level. Measure attention, defects, rework, elapsed time and cost. |

### Engineering decisions before enabling delegation

Keep the existing React, C#, Mediator, PostgreSQL and Copilot boundaries. Use additive EF migrations and stable identifiers. Keep legacy boards readable and backfill source references where available. Move high-volume events and background runs outside the single board document to avoid collisions. Use a transactional queue and idempotency keys for resume, decision submission, cloud dispatch and repair creation. Preserve uncertain submissions for reconciliation. Prove restart recovery before enabling unattended work.

Revise ADR 0003 before enabling proxy-authorized cloud submission. Revise ADR 0005 for durable, reconnectable turns and scoped context. Record new decisions for permission enforcement and background jobs. Roll out by project. Fall back to supervised decisions, disable new background claims and preserve existing evidence and remote IDs if a rollout fails. Never roll back by erasing active jobs.

The primary success measure remains total active human minutes across all attempts divided by accepted changes. Also track defects, human reversals of proxy decisions, missed requirements, time blocked, first-response latency and model spend. Separate synthetic agent-only exercises from human attention measurements.

## Context snapshot example

The workflow inspector exports YAML 1.2 with quoted values. This abbreviated example uses synthetic data. Each export is a point-in-time view. Editing a download has no effect on decisions or approval.

```yaml
project: "Example"
source: "request-1"
original_request: "Support overnight durations"
corrections: []
project_knowledge: "Local time, minute precision"
context_sources: ["Original request", "Project goal", "1 decision"]
requirements: [{"id":"R1","text":"Calculate elapsed minutes across midnight"}]
decisions: [{"id":"q1","question":"How should equal times behave?","answer":"Zero minutes","owner":"developer","version":1}]
plans: [{"title":"Calculate elapsed minutes","revision":1,"requirements":["R1"],"files":["clock.js"],"state":"Draft","verified":false,"integrated":false}]
```

The original message, developer context and provider events are recorded at their source. Copilot extracts requirements, proposes questions and plans, and explains evidence. The developer or authorized proxy owns decisions. Harness validates links and permissions, records revisions, and checks GitHub evidence. A model summary alone cannot prove execution. Keep exported context private.
