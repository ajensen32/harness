---
name: harness-delivery
description: Prepare a small Harness branch, pull request or project handoff.
---

# Harness delivery

Read AGENTS.md and identify the base branch, dependency PRs and approved scope. Preserve unrelated work. Separate independent features into reviewable branches. Record acceptance, exclusions, evidence, risks and next decision in the PR. A child branch in a stack targets its immediate predecessor. After a parent lands, check the diff against main before retargeting. Report unverified checks explicitly.

See [the engineering guide](../../../docs/README.md) for current commands and related policies.
