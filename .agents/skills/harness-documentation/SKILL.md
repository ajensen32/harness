---
name: harness-documentation
description: Refresh the Harness engineering reference or revise design decisions.
---

# Harness documentation

Compare behavior to docs/architecture.md and docs/roadmap.md. Move work from proposed to implemented only with evidence. Run `node scripts/reference.mjs --write`, inspect the resulting diff, then run `node scripts/reference.mjs`. For changed decisions record the trade-off and what would trigger reconsideration. Review prose manually even when all links resolve.

See [the engineering guide](../../../docs/README.md) for current commands and related policies.

Use the [decision template](../../../docs/templates/decision.md) for each significant change. Add an ordered ADR and link the decision from architecture. Keep generated lists out of handwritten guides.
