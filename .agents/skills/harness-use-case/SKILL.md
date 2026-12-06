---
name: harness-use-case
description: Implement one Harness command or query within a business area.
---

# Harness use case

Use the existing Projects operations as a template. Place the record, handler and validator together in Harness.Application/Area/Operation. Use ICommand or IQuery and inject only the ports you consume. Model invalid transitions in Domain. Pass cancellation to every asynchronous port. Verify valid dispatch and blocked invalid input through Web, then regenerate the engineering reference.

See [the engineering guide](../../../docs/README.md) for current commands and related policies.

Use the [query and command templates](../../../docs/templates/operation.md) to name files and connect Mediator. Check the matching handler, validator and route tests.
