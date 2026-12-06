# ADR 0007 · Reliable chat and local verification

**Status** Accepted. Extends [ADR 6](0006-delegated-workflow.md).

## Context

One incompatible editor server could prevent any answer. Concurrent saves could discard a successful turn. Older independent reviews included simulated tool calls and results. A developer also needs to explore local UI behavior before sending a correction.

## Decision

The desktop host imports definitions as metadata. It resolves selected integrations separately and reports skipped sources. It can retry session creation without MCP before sending a prompt. Runtime tool restrictions, project trust, read policy and identity still apply. Never infer sign-in from discovery.

The primary can make one additional tool-free request to repair malformed output within the call budget. Replaying the received answer after a save conflict requires the same claim, decision revision and serialized context. Incompatible changes require fresh review. No save recovery can submit a second cloud task.

The reviewer receives a diff and task description without execution tools. Validate a structured assessment and findings before displaying them. Reject simulated calls and common execution claims. Treat all model prose as advisory. Only the GitHub evidence checks can mark delivery verified.

The desktop browser host serializes commands for one project and session. A separate Node process owns an isolated Chromium context. Navigation is scoped to a single user-selected loopback origin. The host blocks HTTP methods other than GET and HEAD, redirects, service workers and WebSockets. Copilot can propose a short list of allowed actions ending in a visible-text assertion. The developer inspects and starts it. No generated JavaScript runs in the host. Stop or five minutes of inactivity closes the session. Only explicitly saved screenshots enter project history.

## Consequences

Browser tests require the desktop launcher, Node and Chromium or Edge. Use an isolated test site without credentials. A GET can still mutate an unsafe service. Applications requiring writes, other origins, redirects or sockets need an independent test environment. Revisit these limits with a scoped network policy and auditable consent. Local screenshots have no attested commit and cannot satisfy CI.

Existing projects keep their overrides. Account defaults include built-in choices, read confirmation behavior and model preferences. MCP trust, server URLs and skill exclusions stay project-specific. Earlier unvalidated reviews stay in storage and require a fresh assessment for display. No schema migration is required.
