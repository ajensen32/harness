---
name: harness-architecture
description: Review a Harness boundary, package reference or structural change.
---

# Harness architecture

Compare the intended dependency direction with docs/architecture.md and the actual project files. Identify the behavior requiring a new dependency. Trace one request to storage or the provider. Describe migration, rollback and a failure mode. Run the architecture suite, and update its rules only when the underlying decision has changed. Inspect runtime dependencies that project-file tests cannot see.

See [the engineering guide](../../../docs/README.md) for current commands and related policies.
