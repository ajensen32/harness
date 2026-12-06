# Engineering guide

Start with [the architecture review](architecture.md) and [delivery status](roadmap.md). Read the [first change walkthrough](workflow.md) before running an agent.

- [Run the local workspace and tests](development.md)
- [Verification by change type](testing.md)
- [Generated project, use case, migration and skill index](reference.md)
- [Brand and Mediator notices](notices.md)
- [Agent instructions](../AGENTS.md)

When changing a feature, update its tests and the relevant guide in the same branch. Regenerate the inventory with `node scripts/reference.mjs --write` and check it with `node scripts/reference.mjs`. Human review covers claims that automation cannot validate.
