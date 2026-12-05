# Product scope and delivery status

Harness should reduce developer attention per accepted change. Keep one local conversation per active project, a durable record of decisions, and independently reviewable cloud implementations. A transcript is never the only copy of approved requirements.

## Implemented for architecture review

- Local project registry, project goals, search and detail, duplicate protection and a PostgreSQL migration.
- React light and dark layouts, a local Copilot transport check, Docker Compose and automated checks.
- Instructions, skills, architecture tests and generated documentation. The application does not dispatch tasks yet.

## Proposed after approval

1. Verify a single low-risk task on a dedicated test repository. Record provider identity, environment, base revision, remote ID, status, test evidence, diff and draft PR capability. Recover after restart without duplicating a task. Check personal Codex Cloud and work Copilot Cloud separately.
2. Add a project conversation, structured questions, versioned business and technical decisions, and links to source evidence. Invalidate affected plans when a decision changes.
3. Propose a dependency graph of independently reviewable work items. Store the outcome, exclusions, acceptance examples, repository, base commit, expected paths and verification for each. Reject cycles. Bind approval to a specific revision.
4. Dispatch approved work with bounded concurrency, per-repository conflict checks and durable recovery. Persist intent before remote submission. Reconcile ambiguous results before retrying. Pause on uncertain identity or permissions. Start conservatively with one running task.
5. Track cloud results and draft PRs by immutable IDs. Verify CI and changed scope, request independent review when appropriate and keep merge approval with the owner. A sleeping local machine resumes reconciliation when it wakes.
6. Measure interventions, rework, elapsed time and accepted changes. Produce an improvement inbox with evidence, proposed changes and rollback. Evaluate changes against saved cases before enabling them.

## Pending policy decisions

Confirm approval granularity, automatic correction limits, what knowledge belongs in each target repository, and the employer's allowed cloud providers. Until decided, default to explicit approval for external changes, no automatic merges and no cross-account fallback.
