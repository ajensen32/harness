---
name: harness-verification
description: Plan and report Harness regression, HTTP, database and browser checks.
---

# Harness verification

Start with an observable failure or acceptance example. Select tests at the layer that owns each behavior using docs/testing.md. Favor a new database context or SQL assertion over a page assertion for persistence. List the actual commands, outcomes, gaps and external effects in the pull request. Distinguish SDK echo tests from live model and cloud evidence.

See [the engineering guide](../../../docs/README.md) for current commands and related policies.

Use the [evidence template](../../../docs/templates/verification.md). Never convert a missing GitHub check to a pass from a local test. Distinguish speaker fixtures and real dictation.
