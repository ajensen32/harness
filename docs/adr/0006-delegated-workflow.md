# ADR 0006 · Scoped decisions, cloud delivery and background review

Accepted for a local, single-user pilot. Updates [cloud authorization](0003-copilot.md), [session ownership](0005-live-chat.md) and [storage](0002-storage.md).

## Choice

Use one conversation, a primary Copilot call per user turn, a deterministic request worker and one cloud writer. The primary can research and propose a plan in the same role. A bounded proxy handles permitted developer decisions. Separate Copilot calls provide independent review and workflow retrospectives. Fresh sessions receive the original brief, corrections, scoped questions and decisions, current work and selected project context. The primary extracts requirements. C# checks IDs, paths, repository membership, dependencies, counts, state, account and evidence. The proxy cannot change project settings.

The user selects a delivery ceiling. Plans requires manual dispatch. Draft permits a cloud task and draft PR. Merge also allows integration of an accepted proxy-approved change with independent review, a fresh evidence check and a matching head SHA. The host calls GitHub's [ready-for-review mutation](https://docs.github.com/en/graphql/reference/mutations#markpullrequestreadyforreview) and [merge endpoint](https://docs.github.com/en/rest/pulls/pulls#merge-a-pull-request). Branch protections still apply. The separate integration action lets a developer promote a completed draft after raising the ceiling. There is no deployment provider.

Decision categories govern the proxy. Database and external-write answers grant no credentials and issue no arbitrary side effects. Selected MCP reads must pass host checks. Tool metadata is supplied by the server. Trust a definition and its source before enabling it. Restrict service accounts independently. Editor extensions, OS credentials and enterprise sign-in are machine-specific. A credentialed project should run under its own OS identity.

## Persistence and recovery

The host saves the request and a claim before inference, and the cloud claim before dispatch. Browser disconnect closes streaming. An Auto turn continues while the host is alive. Stop uses the active turn ID. A stuck claim becomes an interruption after six minutes. The operator checks the evidence before retrying. Never dispatch a second cloud task to resolve an unknown receipt.

WorkflowRecord stores append-only history by project and position, plus a separate snapshot per background run. The first successful board update evacuates legacy inline history and reviews. EF saves records, version and queue flags together. Active and BackgroundPending let the workers find work. A board version remains the concurrency fence, so simultaneous changes can require refresh. The queue assumes one host per database. Back up the database before migration. A schema downgrade dropping WorkflowRecord would discard history. Restore the matching backup and reconcile remote work instead.

## Alternatives and limits

Full transcript replay grows with every turn. A rolling summary alone can lose a binding decision. Retain source records and expose the selected context. Each detailed batch has at most twelve tasks. Up to 200 requirement records fit a request, subject to the prompt size budget. A unique numeric feature count is a lower bound. Coverage checks cannot infer all omissions from ambiguous prose.

Move to a dedicated queue and coordinated leases before supporting multiple hosts. Add an authenticated editor bridge for editor-only tools. Re-evaluate parallel dispatch after measuring human attention, rework and overlapping writes. Disable autonomy and automatic reviews to roll back delegation. Pause new dispatch and inspect existing GitHub tasks independently.
