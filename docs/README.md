# Engineering guide

Start with [the architecture review](architecture.md) and [delivery status](roadmap.md). Distinguish implemented features from proposals awaiting approval.

- [Run the local workspace and tests](development.md)
- [Verification by change type](testing.md)
- [Generated project, use case, migration and skill index](reference.md)
- [Agent instructions](../AGENTS.md)

When changing a feature, update its tests and the relevant guide in the same branch. Regenerate the inventory with `node scripts/reference.mjs --write` and check it with `node scripts/reference.mjs`. Human review covers claims that automation cannot validate.
