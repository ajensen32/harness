---
name: harness-copilot
description: Change Copilot SDK integration, execution providers or runtime checks.
---

# Harness copilot

Keep Microsoft.Copilot types inside Infrastructure.Ai and application contracts provider-neutral. Distinguish transport, inference and cloud entitlement in tests and UI. Check cancellation, child-process disposal, scope of forwarded context and account isolation. For external task creation, persist correlation before submission and reconcile unknown outcomes before retry. A runtime ping never establishes model access. Do not spend credits or submit a cloud job without scope for a live run.

See [the engineering guide](../../../docs/README.md) for current commands and related policies.

Use [the Copilot decision](../../../docs/adr/0003-copilot.md). Keep cloud creation single-path. Resolve task artifact IDs to repository PR numbers before inspecting a head. Verify all supported models against the current account.
